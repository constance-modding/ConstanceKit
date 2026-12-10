using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ConstanceKit.Manifests;

/// <summary>
/// A parsed and validated mod <c>manifest.json</c> (the format described in the ecosystem brief).
/// Pure data: no Unity or BepInEx dependencies, so it can be unit-tested in isolation.
/// </summary>
public sealed class ModManifest
{
    private static readonly Regex IdPattern = new("^[A-Za-z0-9_.-]+$", RegexOptions.CultureInvariant);

    private ModManifest(
        string id,
        string name,
        string author,
        SemVersion version,
        string? description,
        SemVersionRange? gameVersion,
        IReadOnlyDictionary<string, SemVersionRange> dependencies,
        IReadOnlyList<string> conflicts,
        string? repo)
    {
        Id = id;
        Name = name;
        Author = author;
        Version = version;
        Description = description;
        GameVersion = gameVersion;
        Dependencies = dependencies;
        Conflicts = conflicts;
        Repo = repo;
    }

    /// <summary>Stable mod identifier (the BepInPlugin GUID).</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Author or team name.</summary>
    public string Author { get; }

    /// <summary>Mod version (strict SemVer 2.0.0).</summary>
    public SemVersion Version { get; }

    /// <summary>Short description, or null when absent.</summary>
    public string? Description { get; }

    /// <summary>Game version range this mod supports, or null when unconstrained.</summary>
    public SemVersionRange? GameVersion { get; }

    /// <summary>Dependency mod id to version range.</summary>
    public IReadOnlyDictionary<string, SemVersionRange> Dependencies { get; }

    /// <summary>Mod ids that cannot be installed together with this one.</summary>
    public IReadOnlyList<string> Conflicts { get; }

    /// <summary>Source repository URL or owner/name shorthand, or null when absent.</summary>
    public string? Repo { get; }

    /// <summary>True when the mod declares no game-version constraint (or an always-matching one).</summary>
    public bool HasGameVersionConstraint => GameVersion is { IsAny: false };

    /// <summary>
    /// True when <paramref name="gameVersionText"/> (typically <c>Application.version</c>) is supported.
    /// An unconstrained mod, or a game version that cannot be parsed, is treated as compatible.
    /// </summary>
    public bool IsGameVersionCompatible(string? gameVersionText)
    {
        if (GameVersion is null || GameVersion.IsAny)
        {
            return true;
        }
        if (!SemVersion.TryParseGameVersion(gameVersionText, out SemVersion gameVersion))
        {
            return true;
        }
        return GameVersion.Matches(gameVersion);
    }

    /// <summary>Parses a manifest JSON document, throwing on any validation failure.</summary>
    /// <param name="json">The raw <c>manifest.json</c> content.</param>
    /// <returns>The parsed manifest.</returns>
    /// <exception cref="FormatException">The JSON is invalid or a field fails validation.</exception>
    public static ModManifest Read(string json)
    {
        if (!TryRead(json, out ModManifest? manifest, out string? error))
        {
            throw new FormatException(error);
        }
        return manifest!;
    }

    /// <summary>
    /// Tries to parse a manifest JSON document, reporting the first validation failure instead of throwing.
    /// </summary>
    /// <param name="json">The raw <c>manifest.json</c> content.</param>
    /// <param name="manifest">The parsed manifest when successful, otherwise null.</param>
    /// <param name="error">A human-readable reason when unsuccessful, otherwise null.</param>
    /// <returns>True when the manifest parsed and validated.</returns>
    public static bool TryRead(string? json, out ModManifest? manifest, out string? error)
    {
        manifest = null;
        error = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Manifest is empty.";
            return false;
        }

        MiniJsonValue root;
        try
        {
            root = MiniJsonValue.Parse(json!);
        }
        catch (MiniJsonException ex)
        {
            error = $"Invalid JSON: {ex.Message}";
            return false;
        }

        if (root.Kind != MiniJsonKind.Object)
        {
            error = "Manifest root must be a JSON object.";
            return false;
        }

        if (!root.TryGetString("id", out string id) || string.IsNullOrEmpty(id))
        {
            error = "Manifest is missing required field 'id'.";
            return false;
        }
        if (!IdPattern.IsMatch(id))
        {
            error = $"Manifest field 'id' contains invalid characters: '{id}'.";
            return false;
        }
        if (!root.TryGetString("name", out string name) || string.IsNullOrEmpty(name))
        {
            error = "Manifest is missing required field 'name'.";
            return false;
        }
        if (!root.TryGetString("author", out string author) || string.IsNullOrEmpty(author))
        {
            error = "Manifest is missing required field 'author'.";
            return false;
        }
        if (!root.TryGetString("version", out string versionText) || string.IsNullOrEmpty(versionText))
        {
            error = "Manifest is missing required field 'version'.";
            return false;
        }
        if (!SemVersion.TryParse(versionText, out SemVersion version))
        {
            error = $"Manifest field 'version' is not a valid SemVer 2.0 version: '{versionText}'.";
            return false;
        }

        string? description = root.TryGetString("description", out string desc) && desc.Length > 0 ? desc : null;
        string? repo = root.TryGetString("repo", out string repoValue) && repoValue.Length > 0 ? repoValue : null;

        SemVersionRange? gameVersion = null;
        if (root.TryGetString("gameVersion", out string gameVersionText) && !string.IsNullOrWhiteSpace(gameVersionText))
        {
            if (!SemVersionRange.TryParse(gameVersionText, out gameVersion))
            {
                error = $"Manifest field 'gameVersion' is not a valid SemVer range: '{gameVersionText}'.";
                return false;
            }
        }

        var dependencies = new Dictionary<string, SemVersionRange>(StringComparer.Ordinal);
        if (root["dependencies"] is { Kind: MiniJsonKind.Object } dependenciesNode)
        {
            foreach (string depId in dependenciesNode.FieldNames)
            {
                if (dependenciesNode[depId] is not { Kind: MiniJsonKind.String } rangeNode)
                {
                    error = $"Dependency '{depId}' must map to a SemVer range string.";
                    return false;
                }
                if (!SemVersionRange.TryParse(rangeNode.AsString(), out SemVersionRange? range))
                {
                    error = $"Dependency '{depId}' has an invalid SemVer range: '{rangeNode.AsString()}'.";
                    return false;
                }
                dependencies[depId] = range!;
            }
        }

        var conflicts = new List<string>();
        if (root["conflicts"] is { Kind: MiniJsonKind.Array } conflictsNode)
        {
            foreach (MiniJsonValue item in conflictsNode.Items)
            {
                if (item.Kind != MiniJsonKind.String)
                {
                    error = "Manifest field 'conflicts' must be an array of strings.";
                    return false;
                }
                conflicts.Add(item.AsString());
            }
        }

        manifest = new ModManifest(id, name, author, version, description, gameVersion, dependencies, conflicts, repo);
        return true;
    }
}