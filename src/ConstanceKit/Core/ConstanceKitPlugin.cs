using System;
using BepInEx;

namespace ConstanceKit.Core;

/// <summary>
/// The ConstanceKit plugin: initializes lifecycle hooks, the mod registry, the event patches and
/// localization at startup. With no mod registered, the game behaves exactly like vanilla.
/// </summary>
[BepInPlugin(ConstanceKitPlugin.Guid, ConstanceKitPlugin.Name, ConstanceKitPlugin.Version)]
public sealed class ConstanceKitPlugin : BaseUnityPlugin
{
    /// <summary>The library's BepInPlugin GUID and mod id.</summary>
    public const string Guid = "constance-modding.constancekit";

    /// <summary>The library's display name.</summary>
    public const string Name = "ConstanceKit";

    /// <summary>The library's version.</summary>
    public const string Version = "0.1.0";

    /// <summary>The library's own log source, shared by subsystems for debug messages.</summary>
    internal static ModLog Log = null!;

    /// <summary>Initializes every ConstanceKit subsystem; a failing subsystem is logged and skipped.</summary>
    public void Awake()
    {
        Log = ModLog.For(Guid);
        SafeInitialize("Lifecycle", () => Lifecycle.Initialize());
        SafeInitialize("Events", () => Events.Initialize(Log));
        SafeInitialize("ModRegistry", () => ModRegistry.Initialize(Guid, Name, Version, Log));
        SafeInitialize("Localization", () => Localization.Initialize(Log));
        SafeInitialize("Settings", () => Settings.Initialize(Log));
        SafeInitialize("GameVersionFile", () => GameVersionFile.Write(Version, Log));
        Log.Info($"{Name} {Version} initialized.");
    }

    /// <summary>Shuts down the subsystems started in <see cref="Awake"/>.</summary>
    public void OnDestroy()
    {
        Settings.Shutdown();
        Localization.Shutdown();
        Events.Shutdown();
        Lifecycle.Shutdown();
    }

    private static void SafeInitialize(string subsystem, Action init)
    {
        try
        {
            init();
        }
        catch (Exception ex)
        {
            Log.Error($"Failed to initialize {subsystem}: {ex}");
        }
    }
}
