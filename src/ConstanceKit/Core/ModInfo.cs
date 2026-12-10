using System.Collections.Generic;
using ConstanceKit.Manifests;

namespace ConstanceKit.Core;

/// <summary>
/// A mod known to the <see cref="ModRegistry"/>: its identity and metadata (from its manifest when
/// present), install location, icon, and game-version compatibility. The journal "Mods" page lists these.
/// </summary>
public sealed class ModInfo
{
    internal ModInfo(
        string id,
        string name,
        string? author,
        string? description,
        SemVersion version,
        string folderPath,
        string? iconPath,
        SemVersionRange? gameVersion,
        IReadOnlyDictionary<string, SemVersionRange> dependencies,
        bool isGameVersionCompatible,
        ModManifest? manifest)
    {
        Id = id;
        Name = name;
        Author = author;
        Description = description;
        Version = version;
        FolderPath = folderPath;
        IconPath = iconPath;
        GameVersion = gameVersion;
        Dependencies = dependencies;
        IsGameVersionCompatible = isGameVersionCompatible;
        Manifest = manifest;
    }

    /// <summary>Stable mod identifier (the BepInPlugin GUID).</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Author or team name, when known.</summary>
    public string? Author { get; }

    /// <summary>Short description, when known.</summary>
    public string? Description { get; }

    /// <summary>Mod version.</summary>
    public SemVersion Version { get; }

    /// <summary>Absolute path of the mod's install folder (<c>BepInEx/plugins/&lt;id&gt;</c>).</summary>
    public string FolderPath { get; }

    /// <summary>Absolute path of the mod's <c>icon.png</c>, or null when absent.</summary>
    public string? IconPath { get; }

    /// <summary>Game version range this mod supports, or null when unconstrained.</summary>
    public SemVersionRange? GameVersion { get; }

    /// <summary>Dependency mod id to version range.</summary>
    public IReadOnlyDictionary<string, SemVersionRange> Dependencies { get; }

    /// <summary>False when the running game version is outside this mod's declared range.</summary>
    public bool IsGameVersionCompatible { get; }

    /// <summary>The parsed manifest, or null for mods installed without one (un-indexed).</summary>
    public ModManifest? Manifest { get; }

    /// <summary>
    /// True once the mod has registered settings. Set by the Settings module; mods without settings
    /// are not listed on the journal "Mods" page.
    /// </summary>
    public bool HasSettings { get; internal set; }

    internal string? SettingsIconPath { get; set; }
}