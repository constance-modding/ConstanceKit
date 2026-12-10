using System;
using System.Collections.Generic;
using ConstanceKit.Core;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace ConstanceKit;

/// <summary>
/// Per-mod FR/EN localization. Mods register a <see cref="LangTable"/> (code-based, optionally
/// loaded from <c>lang/&lt;code&gt;.json</c> files in their folder); entries are injected into the
/// game's shared "UI" string table under namespaced keys (<c>&lt;modId&gt;.&lt;key&gt;</c>, the
/// approach proven by the legacy difficulty mod: Unity cannot create physical string tables at
/// runtime reliably) and re-injected whenever the selected language changes.
/// </summary>
public static class Localization
{
    private const string GameTable = "UI";

    private static readonly List<LangTable> Tables = new();
    private static ModLog? _log;
    private static bool _injectionFailed;

    /// <summary>
    /// Registers a mod's string table and injects its entries for the current language.
    /// Keys are automatically namespaced with <see cref="LangTable.ModId"/>.
    /// </summary>
    public static void Register(LangTable table)
    {
        if (table is null)
        {
            throw new ArgumentNullException(nameof(table));
        }

        lock (Tables)
        {
            Tables.Add(table);
        }
        InjectTable(table, CurrentLocaleOrNull());
    }

    /// <summary>
    /// Resolves <paramref name="key"/> for <paramref name="modId"/> in the current game language,
    /// with an English fallback and finally the key itself. Returns the key when the mod has no
    /// registered table.
    /// </summary>
    public static string Get(string modId, string key)
    {
        LangTable? table = FindTable(modId);
        return table is null ? key : table.Get(key, CurrentLanguageCode());
    }

    internal static void Initialize(ModLog log)
    {
        _log = log;
        Register(LibStrings.Table);
        try
        {
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }
        catch (Exception ex)
        {
            _log?.Warning($"Could not subscribe to language changes: {ex.Message}");
        }
        Lifecycle.GameReady += OnGameReady;
    }

    /// <summary>
    /// Re-injects every registered table for the current language. Used after adding entries at runtime
    /// (for example the dynamic mod row names of the journal "Mods" page).
    /// </summary>
    internal static void Refresh() => OnGameReady();

    internal static void Shutdown()
    {
        Lifecycle.GameReady -= OnGameReady;
        try
        {
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        }
        catch
        {
        }
        lock (Tables)
        {
            Tables.Clear();
        }
    }

    private static void OnGameReady()
    {
        Locale? locale = CurrentLocaleOrNull();
        if (locale is null)
        {
            return;
        }
        lock (Tables)
        {
            foreach (LangTable table in Tables)
            {
                InjectTable(table, locale);
            }
        }
    }

    private static void OnSelectedLocaleChanged(Locale newLocale)
    {
        if (newLocale is null)
        {
            return;
        }
        lock (Tables)
        {
            foreach (LangTable table in Tables)
            {
                InjectTable(table, newLocale);
            }
        }
    }

    private static LangTable? FindTable(string modId)
    {
        lock (Tables)
        {
            foreach (LangTable table in Tables)
            {
                if (string.Equals(table.ModId, modId, StringComparison.OrdinalIgnoreCase))
                {
                    return table;
                }
            }
        }
        return null;
    }

    private static void InjectTable(LangTable table, Locale? locale)
    {
        if (locale is null)
        {
            return;
        }

        string language = LangTable.NormalizeLanguageCode(locale.Identifier.Code);
        if (language.Length == 0)
        {
            return;
        }

        try
        {
            Locale? target = ResolveLocale(language);
            if (target is null)
            {
                return;
            }
            StringTable gameTable = LocalizationSettings.StringDatabase.GetTable((TableReference)GameTable, target);
            foreach (string key in table.Keys)
            {
                gameTable.AddEntry(table.ModId + "." + key, table.Get(key, language));
            }
            _injectionFailed = false;
        }
        catch (Exception ex)
        {
            if (!_injectionFailed)
            {
                _injectionFailed = true;
                _log?.Warning($"Could not inject localization entries for '{table.ModId}': {ex.Message} (will retry when the game is ready)");
            }
        }
    }

    private static Locale? ResolveLocale(string languageCode)
    {
        try
        {
            return LocalizationSettings.AvailableLocales?.GetLocale(new LocaleIdentifier(languageCode));
        }
        catch
        {
            return null;
        }
    }

    private static Locale? CurrentLocaleOrNull()
    {
        try
        {
            return LocalizationSettings.SelectedLocale;
        }
        catch
        {
            return null;
        }
    }

    private static string CurrentLanguageCode()
    {
        string code = LangTable.NormalizeLanguageCode(CurrentLocaleOrNull()?.Identifier.Code);
        return code.Length > 0 ? code : "en";
    }
}
