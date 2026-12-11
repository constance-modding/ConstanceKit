using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ConstanceKit.Core;
using UnityEngine;

namespace ConstanceKit;

/// <summary>
/// The mod settings surface: register a static settings class and its settings show up on the journal
/// "Mods" page, persisted by the game under <c>gameSettings.mods.&lt;modId&gt;.&lt;Property&gt;</c>.
/// </summary>
public static class Settings
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, List<ModSetting>> ByMod = new(StringComparer.Ordinal);
    private static readonly HashSet<Type> RegisteredTypes = new();
    private static readonly Dictionary<string, Func<string, Sprite?>> IconProviders = new(StringComparer.Ordinal);
    private static ModLog? _log;
    private static event Action<SettingChangedEventArgs>? Changed;

    /// <summary>Raised after a mod setting value changes in the game UI.</summary>
    public static event Action<SettingChangedEventArgs>? SettingChanged
    {
        add
        {
            lock (Gate)
            {
                Changed += value;
            }
        }
        remove
        {
            lock (Gate)
            {
                Changed -= value;
            }
        }
    }

    /// <summary>
    /// Registers every <see cref="SettingAttribute"/> property of <paramref name="settingsType"/>
    /// (marked with <see cref="ModSettingsAttribute"/>) as a mod setting.
    /// </summary>
    /// <param name="settingsType">The static settings class to register.</param>
    /// <param name="icon">
    /// Optional icon file name, resolved inside the mod folder (directly, or under <c>assets</c> or
    /// <c>assets/icons</c>), used for the journal "Mods" list row. Falls back to the default icon
    /// when null or missing.
    /// </param>
    public static void Register(Type settingsType, string? icon = null)
    {
        if (settingsType is null)
        {
            throw new ArgumentNullException(nameof(settingsType));
        }

        ModSettingsAttribute? container = SettingParser.GetContainer(settingsType);
        if (container is null)
        {
            _log?.Warning($"Settings type '{settingsType.FullName}' is not marked with [ModSettings]; registration ignored.");
            return;
        }

        if (!string.Equals(container.Table, SettingsKeys.DefaultTable, StringComparison.Ordinal))
        {
            _log?.Warning($"Settings type '{settingsType.FullName}' uses table '{container.Table}', but ConstanceKit injects mod strings into the '{SettingsKeys.DefaultTable}' table only; labels and categories may not resolve.");
        }

        var issues = new List<string>();
        List<ModSettingEntry> entries = SettingParser.ParseEntries(settingsType, container, issues);
        foreach (string issue in issues)
        {
            _log?.Warning($"Setting skipped on '{settingsType.FullName}': {issue}");
        }

        lock (Gate)
        {
            if (!RegisteredTypes.Add(settingsType))
            {
                _log?.Warning($"Settings type '{settingsType.FullName}' is already registered; registration ignored.");
                return;
            }

            if (!ByMod.TryGetValue(container.ModId, out List<ModSetting>? settings))
            {
                settings = new List<ModSetting>();
                ByMod[container.ModId] = settings;
            }

            foreach (ModSettingEntry entry in entries)
            {
                PropertyInfo property = settingsType.GetProperty(entry.PropertyName, BindingFlags.Static | BindingFlags.Public)!;
                var setting = new ModSetting(entry, property);
                settings.Add(setting);
                setting.ApplyInitial();
            }
        }

        ModInfo? mod = ModRegistry.Find(container.ModId) ?? ModRegistry.RegisterUnindexed(container.ModId);
        if (mod is not null)
        {
            ModRegistry.MarkHasSettings(container.ModId, true);
        }
        else
        {
            _log?.Warning($"Settings registered for unknown mod '{container.ModId}' (no BepInEx plugin and no manifest under BepInEx/plugins); it will not be listed on the Mods page.");
        }

        if (icon is not null && mod is not null && mod.SettingsIconPath is null)
        {
            TryResolveSettingsIcon(mod, container.ModId, icon);
        }

        _log?.Debug($"Registered {entries.Count} setting(s) for mod '{container.ModId}'.");

        TryInjectActiveScene();
    }

    /// <summary>
    /// Registers the icon provider of <paramref name="modId"/>, used by <see cref="ToggleGridAttribute"/>
    /// settings: it receives the <see cref="EnumIconAttribute"/> key of a cell and returns its sprite, or
    /// null to show the cell without an icon. Replaces a previously registered provider of the same mod.
    /// </summary>
    /// <param name="modId">The mod id (BepInPlugin GUID) the provider belongs to.</param>
    /// <param name="provider">Maps an icon key to a sprite; called on the main thread when the settings page is built.</param>
    public static void RegisterIconProvider(string modId, Func<string, Sprite?> provider)
    {
        if (modId is null)
        {
            throw new ArgumentNullException(nameof(modId));
        }
        if (provider is null)
        {
            throw new ArgumentNullException(nameof(provider));
        }
        lock (Gate)
        {
            IconProviders[modId] = provider;
        }
    }

    internal static Sprite? GetIcon(string modId, string iconKey)
    {
        Func<string, Sprite?>? provider;
        lock (Gate)
        {
            IconProviders.TryGetValue(modId, out provider);
        }
        if (provider is null)
        {
            return null;
        }
        try
        {
            return provider(iconKey);
        }
        catch (Exception ex)
        {
            _log?.Warning($"Icon provider of '{modId}' threw for key '{iconKey}': {ex.Message}");
            return null;
        }
    }

    private static void TryResolveSettingsIcon(ModInfo mod, string modId, string icon)
    {
        string folder = mod.FolderPath;
        string[] candidates =
        {
            Path.Combine(folder, icon),
            Path.Combine(folder, "assets", icon),
            Path.Combine(folder, "assets", "icons", icon),
        };
        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                mod.SettingsIconPath = candidate;
                return;
            }
        }
        _log?.Warning($"Icon '{icon}' not found for mod '{modId}'; using the default Mods icon.");
    }

    private static void TryInjectActiveScene()
    {
        UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        switch (scene.name)
        {
            case "ProdStartMenu":
                ModsPageInjector.TryInjectMainMenu(scene);
                break;
            case "ProdMainScene":
                ModsPageInjector.TryInjectJournal(scene);
                break;
        }
    }

    internal static void Initialize(ModLog log)
    {
        _log = log;
        Core.Lifecycle.SceneLoadedWithScene += ModsPageInjector.OnSceneLoaded;
    }

    internal static void Shutdown()
    {
        Core.Lifecycle.SceneLoadedWithScene -= ModsPageInjector.OnSceneLoaded;
        lock (Gate)
        {
            ByMod.Clear();
            RegisteredTypes.Clear();
            IconProviders.Clear();
            Changed = null;
        }
        ModIcons.Clear();
        _log = null;
    }

    internal static ModLog? Log => _log;

    internal static IReadOnlyList<ModSetting>? GetSettings(string modId)
    {
        lock (Gate)
        {
            return ByMod.TryGetValue(modId, out List<ModSetting>? settings) ? settings : null;
        }
    }

    internal static void RaiseChanged(string modId, string propertyName, object? value)
    {
        Action<SettingChangedEventArgs>? handler;
        lock (Gate)
        {
            handler = Changed;
        }
        SafeInvoke.All(handler, new SettingChangedEventArgs(modId, propertyName, value));
    }
}

/// <summary>Arguments of the <see cref="Settings.SettingChanged"/> event.</summary>
public sealed class SettingChangedEventArgs : EventArgs
{
    internal SettingChangedEventArgs(string modId, string propertyName, object? value)
    {
        ModId = modId;
        PropertyName = propertyName;
        Value = value;
    }

    /// <summary>The mod id that owns the changed setting.</summary>
    public string ModId { get; }

    /// <summary>The name of the changed static property.</summary>
    public string PropertyName { get; }

    /// <summary>The new value written into the property; null for a "default" option.</summary>
    public object? Value { get; }
}