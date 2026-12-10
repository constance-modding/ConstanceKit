namespace ConstanceKit;

/// <summary>
/// ConstanceKit's own FR/EN strings (journal "Mods" page, version and compatibility labels),
/// registered automatically at startup under the <c>constance-modding.constancekit</c> namespace.
/// </summary>
internal static class LibStrings
{
    /// <summary>The library's mod id, used as the localization namespace.</summary>
    public const string ModId = "constance-modding.constancekit";

    /// <summary>Title of the journal "Mods" page.</summary>
    public const string ModsPageTitle = "mods.page.title";

    /// <summary>Shown on the "Mods" page when no mod has registered settings.</summary>
    public const string NoMods = "mods.empty";

    /// <summary>Prefix of the version label on a mod details row.</summary>
    public const string VersionLabel = "mods.version";

    /// <summary>Shown next to mods whose game-version range does not match the running game.</summary>
    public const string IncompatibleLabel = "mods.incompatible";

    /// <summary>The "default" option of nullable bools and sliders with a default value.</summary>
    public const string DefaultOption = "mods.option.default";

    /// <summary>Prefix of the per-mod row name entry on the "Mods" page list ("mods.list.&lt;modId&gt;").</summary>
    public const string RowNamePrefix = "mods.list.";

    /// <summary>The library's string table (FR + EN).</summary>
    public static LangTable Table { get; } = Create();

    private static LangTable Create()
    {
        var table = new LangTable(ModId);
        table.Add(ModsPageTitle, "Mods", "Mods");
        table.Add(NoMods, "Aucun mod installé.", "No mods installed.");
        table.Add(VersionLabel, "Version", "Version");
        table.Add(IncompatibleLabel, "Non compatible avec la version du jeu", "Not compatible with the game version");
        table.Add(DefaultOption, "Par défaut", "Default");
        return table;
    }
}
