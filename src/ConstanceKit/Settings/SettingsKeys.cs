namespace ConstanceKit;

/// <summary>
/// Save-key and localization-key building for mod settings. Pure logic, Unity-free.
/// </summary>
internal static class SettingsKeys
{
    /// <summary>The game string table ConstanceKit injects mod strings into.</summary>
    public const string DefaultTable = "UI";

    /// <summary>Prefix of every mod setting save key.</summary>
    public const string SaveKeyPrefix = "gameSettings.mods.";

    /// <summary>
    /// Builds the save key of a setting: <c>gameSettings.mods.&lt;modId&gt;.&lt;propertyName&gt;</c>.
    /// Namespacing by mod id keeps two mods with the same property name from overwriting each other.
    /// </summary>
    public static string BuildSaveKey(string modId, string propertyName) => SaveKeyPrefix + modId + "." + propertyName;

    /// <summary>
    /// Builds the "UI" table entry key of a mod string: <c>&lt;modId&gt;.&lt;key&gt;</c>, matching the
    /// namespaced injection scheme of <see cref="Localization"/>.
    /// </summary>
    public static string BuildLocalizationKey(string modId, string key) => modId + "." + key;
}