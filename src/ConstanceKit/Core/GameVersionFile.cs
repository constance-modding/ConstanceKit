using System;
using System.IO;
using BepInEx;
using ConstanceKit.Manifests;
using UnityEngine;

namespace ConstanceKit.Core;

internal static class GameVersionFile
{
    private const string FolderName = "constancekit";
    private const string FileName = "game.json";

    internal static void Write(string kitVersion, ModLog log)
    {
        try
        {
            string gameVersion = Application.version;
            string? gameVersionSemVer = SemVersion.TryParseGameVersion(gameVersion, out SemVersion parsed) ? parsed.ToString() : null;
            string json = "{\"gameVersion\":\"" + Escape(gameVersion)
                + "\",\"gameVersionSemVer\":" + (gameVersionSemVer is null ? "null" : "\"" + Escape(gameVersionSemVer) + "\"")
                + ",\"unityVersion\":\"" + Escape(Application.unityVersion)
                + "\",\"constanceKitVersion\":\"" + Escape(kitVersion) + "\"}";
            string directory = Path.Combine(Paths.ConfigPath, FolderName);
            string path = Path.Combine(directory, FileName);
            if (File.Exists(path) && File.ReadAllText(path) == json)
            {
                return;
            }
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, json);
            log.Debug($"Wrote game version file '{path}'.");
        }
        catch (Exception ex)
        {
            log.Warning($"Could not write the game version file: {ex.Message}");
        }
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
