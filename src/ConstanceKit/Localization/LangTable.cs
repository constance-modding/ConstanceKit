using System;
using System.Collections.Generic;
using System.IO;
using ConstanceKit.Manifests;

namespace ConstanceKit;

/// <summary>
/// A per-mod FR/EN string table. Pure logic (no Unity/BepInEx), so it can be unit-tested in isolation.
/// Strings are stored per language code and resolved with an English fallback, then the key itself.
/// </summary>
public sealed class LangTable
{
    private const string FallbackLanguage = "en";

    private readonly Dictionary<string, Dictionary<string, string>> _byLanguage = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a string table for the mod identified by <paramref name="modId"/>.</summary>
    /// <param name="modId">The mod id (BepInPlugin GUID); keys are namespaced with it on injection.</param>
    public LangTable(string modId)
    {
        ModId = modId ?? throw new ArgumentNullException(nameof(modId));
    }

    /// <summary>The mod this table belongs to.</summary>
    public string ModId { get; }

    /// <summary>Language codes that have at least one entry (normalized, e.g. "fr", "en").</summary>
    public IEnumerable<string> Languages => _byLanguage.Keys;

    /// <summary>All registered keys (union across languages).</summary>
    public IEnumerable<string> Keys
    {
        get
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Dictionary<string, string> entries in _byLanguage.Values)
            {
                foreach (string key in entries.Keys)
                {
                    if (seen.Add(key))
                    {
                        yield return key;
                    }
                }
            }
        }
    }

    /// <summary>True when the table has at least one entry for the given language code.</summary>
    public bool HasLanguage(string languageCode) =>
        _byLanguage.ContainsKey(NormalizeLanguageCode(languageCode));

    /// <summary>Registers a key with both its French and English translations.</summary>
    public void Add(string key, string french, string english)
    {
        Set(key, french, "fr");
        Set(key, english, "en");
    }

    /// <summary>Registers or replaces a single translation for <paramref name="languageCode"/>.</summary>
    public void Set(string key, string value, string languageCode)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentException("Key must not be empty.", nameof(key));
        }

        string language = NormalizeLanguageCode(languageCode);
        if (language.Length == 0)
        {
            return;
        }

        if (!_byLanguage.TryGetValue(language, out Dictionary<string, string>? entries))
        {
            entries = new Dictionary<string, string>(StringComparer.Ordinal);
            _byLanguage[language] = entries;
        }
        entries[key] = value ?? string.Empty;
    }

    /// <summary>True when the key has an entry for the requested language (before fallback).</summary>
    public bool TryGet(string key, string languageCode, out string value)
    {
        string language = NormalizeLanguageCode(languageCode);
        if (_byLanguage.TryGetValue(language, out Dictionary<string, string>? entries) && entries.TryGetValue(key, out string? found))
        {
            value = found;
            return true;
        }
        value = string.Empty;
        return false;
    }

    /// <summary>
    /// Resolves <paramref name="key"/> for <paramref name="languageCode"/>, falling back to English
    /// and then to the key itself when no translation exists.
    /// </summary>
    public string Get(string key, string languageCode)
    {
        if (TryGet(key, languageCode, out string value))
        {
            return value;
        }
        if (!string.Equals(NormalizeLanguageCode(languageCode), FallbackLanguage, StringComparison.OrdinalIgnoreCase)
            && TryGet(key, FallbackLanguage, out value))
        {
            return value;
        }
        return key;
    }

    /// <summary>
    /// Loads every <c>lang/&lt;code&gt;.json</c> file under <paramref name="folderPath"/> (e.g. <c>lang/fr.json</c>).
    /// Each file is a flat JSON object mapping keys to translations. Returns the number of files loaded.
    /// </summary>
    public int TryLoadFolder(string folderPath)
    {
        if (string.IsNullOrEmpty(folderPath))
        {
            return 0;
        }

        string langDirectory = Path.Combine(folderPath, "lang");
        if (!Directory.Exists(langDirectory))
        {
            return 0;
        }

        int loaded = 0;
        foreach (string file in Directory.GetFiles(langDirectory, "*.json"))
        {
            string code = NormalizeLanguageCode(Path.GetFileNameWithoutExtension(file));
            if (code.Length == 0)
            {
                continue;
            }

            string json;
            try
            {
                json = File.ReadAllText(file);
            }
            catch (IOException)
            {
                continue;
            }

            try
            {
                MiniJsonValue root = MiniJsonValue.Parse(json);
                if (root.Kind != MiniJsonKind.Object)
                {
                    continue;
                }
                foreach (string key in root.FieldNames)
                {
                    if (root[key] is { Kind: MiniJsonKind.String } valueNode)
                    {
                        Set(key, valueNode.AsString(), code);
                    }
                }
                loaded++;
            }
            catch (MiniJsonException)
            {
            }
        }
        return loaded;
    }

    /// <summary>
    /// Normalizes a locale code or language name to a lower-case ISO-639-1 code where possible
    /// ("fr-FR", "French", "fra" all become "fr"). Unknown codes are returned lower-cased and trimmed.
    /// </summary>
    public static string NormalizeLanguageCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return string.Empty;
        }

        code = code.Trim();
        int separator = code.IndexOfAny(new[] { '-', '_' });
        if (separator >= 0)
        {
            code = code[..separator];
        }
        code = code.ToLowerInvariant();

        return code switch
        {
            "french" or "fra" or "fr" => "fr",
            "english" or "eng" or "en" => "en",
            "german" or "deu" or "de" => "de",
            "spanish" or "spa" or "es" => "es",
            "italian" or "ita" or "it" => "it",
            "japanese" or "jpn" or "ja" => "ja",
            "portuguese" or "por" or "pt" => "pt",
            "russian" or "rus" or "ru" => "ru",
            "chinese" or "zho" or "zh" => "zh",
            _ => code,
        };
    }
}