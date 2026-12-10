using System.IO;
using BepInEx;
using ConstanceKit;
using ConstanceKit.Core;

namespace HelloMod;

[BepInPlugin(Plugin.Guid, Plugin.Name, Plugin.Version)]
[BepInDependency(ConstanceKitPlugin.Guid)]
public sealed class HelloModPlugin : BaseUnityPlugin
{
    public static class Plugin
    {
        public const string Guid = "constance-modding.hellomod";
        public const string Name = "Hello Mod";
        public const string Version = "0.1.0";
    }

    private static readonly LangTable Lang = new(Plugin.Guid);

    public void Awake()
    {
        Lang.Add("hello", "Bonjour !", "Hello!");
        Lang.TryLoadFolder(Path.Combine(BepInEx.Paths.PluginPath, Plugin.Guid));
        Localization.Register(Lang);

        Settings.Register(typeof(HelloSettings));

        Events.Damage += OnDamage;
        Logger.LogInfo(Localization.Get(Plugin.Guid, "hello"));
    }

    private void OnDamage(DamageEventArgs args)
    {
        if (!args.TargetIsPlayer)
        {
            return;
        }
        // Example: scale damage taken by the player. Source-side multipliers would check
        // args.SourceIsPlayer instead (it also covers player-owned projectiles and clones)
        // and skip args.IsSelfInflicted, so a multiplier is never applied to both sides.
        args.Damage *= HelloSettings.DamagePower;
        if (HelloSettings.GreetOnHit)
        {
            Logger.LogDebug(Localization.Get(Plugin.Guid, "hello") + " " + args);
        }
    }
}

[ModSettings(HelloModPlugin.Plugin.Guid)]
public static class HelloSettings
{
    [Setting("category.general", "setting.greeting")]
    public static bool GreetOnHit { get; set; } = true;

    [Setting("category.general", "setting.power")]
    [Slider(0.5, 2.0, 0.25)]
    public static float DamagePower { get; set; } = 1f;
}
