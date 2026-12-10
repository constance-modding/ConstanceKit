using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using ConstanceKit.Manifests;
using UnityEngine;

namespace ConstanceKit.Core;

/// <summary>
/// Tracks every mod installed under <c>BepInEx/plugins</c> by reading their <c>manifest.json</c>, and
/// flags those whose declared game-version range does not match the running game. Initialized by the
/// ConstanceKit plugin; the journal "Mods" page and other systems read from here.
/// </summary>
public static class ModRegistry
{
    private static readonly List<ModInfo> Mods = new();
    private static readonly Dictionary<string, ModInfo> ById = new(StringComparer.Ordinal);
    private static readonly Dictionary<Assembly, string?> AssemblyCache = new();
    private static readonly IReadOnlyDictionary<string, SemVersionRange> NoDependencies = new Dictionary<string, SemVersionRange>();
    private static ModLog? _log;

    /// <summary>All registered mods, in scan order.</summary>
    public static IReadOnlyList<ModInfo> RegisteredMods => Mods;

    /// <summary>Finds a registered mod by id, or null.</summary>
    public static ModInfo? Find(string? id)
    {
        if (id is null)
        {
            return null;
        }
        return ById.TryGetValue(id, out ModInfo? mod) ? mod : null;
    }

    internal static void Initialize(string selfId, string selfName, string selfVersion, ModLog log)
    {
        _log = log;
        string gameVersionText = SafeGameVersion();
        SemVersion? gameVersion = SemVersion.TryParseGameVersion(gameVersionText, out SemVersion parsed) ? parsed : null;
        if (gameVersionText.Length > 0 && gameVersion is null)
        {
            log.Warning($"Game version '{gameVersionText}' is not SemVer; game-version checks disabled.");
        }

        ScanPluginFolders(gameVersion, log);

        if (Find(selfId) is null)
        {
            string folder = PluginFolder(selfId);
            Register(new ModInfo(
                selfId,
                selfName,
                author: null,
                description: null,
                version: ParseVersion(selfVersion),
                folderPath: folder,
                iconPath: ResolveIcon(folder),
                gameVersion: null,
                dependencies: NoDependencies,
                isGameVersionCompatible: true,
                manifest: null));
        }
    }

    internal static void MarkHasSettings(string modId, bool value)
    {
        if (Find(modId) is ModInfo mod)
        {
            mod.HasSettings = value;
        }
    }

    /// <summary>
    /// Resolves the mod id that an assembly belongs to, by looking for <c>&lt;AssemblyName&gt;.dll</c>
    /// under each registered mod's <c>plugins</c> folder. Returns null when no match is found.
    /// </summary>
    public static string? FindModIdForAssembly(Assembly? assembly)
    {
        if (assembly is null)
        {
            return null;
        }

        if (AssemblyCache.TryGetValue(assembly, out string? cached))
        {
            return cached;
        }

        string? result = null;
        string? assemblyName = assembly.GetName().Name;
        if (assemblyName is not null)
        {
            foreach (ModInfo mod in Mods)
            {
                string candidate = Path.Combine(mod.FolderPath, "plugins", assemblyName + ".dll");
                if (File.Exists(candidate))
                {
                    result = mod.Id;
                    break;
                }
            }
        }

        AssemblyCache[assembly] = result;
        return result;
    }

    private static void ScanPluginFolders(SemVersion? gameVersion, ModLog log)
    {
        string pluginPath = Paths.PluginPath;
        if (!Directory.Exists(pluginPath))
        {
            return;
        }

        foreach (string directory in Directory.GetDirectories(pluginPath))
        {
            string manifestPath = Path.Combine(directory, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                continue;
            }

            string json;
            try
            {
                json = File.ReadAllText(manifestPath);
            }
            catch (IOException)
            {
                continue;
            }

            if (!ModManifest.TryRead(json, out ModManifest? manifest, out string? error) || manifest is null)
            {
                log.Warning($"Skipping mod folder '{Path.GetFileName(directory)}': {error}");
                continue;
            }

            bool compatible = gameVersion is null
                || manifest.GameVersion is null
                || manifest.GameVersion.IsAny
                || manifest.GameVersion.Matches(gameVersion.Value);
            if (!compatible)
            {
                log.Warning($"Mod '{manifest.Name}' ({manifest.Id}) does not support game version '{gameVersion}' (requires '{manifest.GameVersion}').");
            }

            Register(new ModInfo(
                manifest.Id,
                manifest.Name,
                manifest.Author,
                manifest.Description,
                manifest.Version,
                directory,
                ResolveIcon(directory),
                manifest.GameVersion,
                manifest.Dependencies,
                compatible,
                manifest));
        }
    }

    internal static ModInfo? RegisterUnindexed(string modId)
    {
        if (ById.TryGetValue(modId, out ModInfo? existing))
        {
            return existing;
        }

        if (!TryGetPluginInfo(modId, out PluginInfo? info) || info!.Metadata is null)
        {
            return null;
        }

        string folder = ModFolder(info.Location);
        SemVersion.TryParseGameVersion(info.Metadata.Version?.ToString(), out SemVersion version);
        ModInfo mod = new(
            info.Metadata.GUID,
            info.Metadata.Name,
            author: null,
            description: null,
            version: version,
            folderPath: folder,
            iconPath: ResolveIcon(folder),
            gameVersion: null,
            dependencies: NoDependencies,
            isGameVersionCompatible: true,
            manifest: null);

        Register(mod);
        return mod;
    }

    private static bool TryGetPluginInfo(string modId, out PluginInfo? info)
    {
        try
        {
            return Chainloader.PluginInfos.TryGetValue(modId, out info);
        }
        catch (Exception)
        {
            info = null;
            return false;
        }
    }

    private static void Register(ModInfo info)
    {
        if (ById.ContainsKey(info.Id))
        {
            _log?.Warning($"Duplicate mod id '{info.Id}' ignored.");
            return;
        }

        Mods.Add(info);
        ById[info.Id] = info;
    }

    private static string SafeGameVersion()
    {
        try
        {
            return Application.version;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static SemVersion ParseVersion(string text) => SemVersion.TryParse(text, out SemVersion version) ? version : SemVersion.Zero;

    private static string PluginFolder(string modId) => Path.Combine(Paths.PluginPath, modId);

    private static string ModFolder(string location)
    {
        string folder = Path.GetDirectoryName(location) ?? Paths.PluginPath;
        // The installed-mod layout puts the DLL in <folder>/plugins; walk up so the mod folder
        // matches what the manifest scan and icon resolution use.
        if (string.Equals(Path.GetFileName(folder), "plugins", StringComparison.OrdinalIgnoreCase)
            && Path.GetDirectoryName(folder) is string parent && !string.IsNullOrEmpty(parent))
        {
            return parent;
        }
        return folder;
    }

    private static string? ResolveIcon(string folder)
    {
        string icon = Path.Combine(folder, "icon.png");
        return File.Exists(icon) ? icon : null;
    }
}