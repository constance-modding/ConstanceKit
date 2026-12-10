using System;
using System.Reflection;
using Constance;
using HarmonyLib;

namespace ConstanceKit;

[HarmonyPatch(typeof(ConAttackUtils), nameof(ConAttackUtils.PerformAttack))]
internal static class DamagePatch
{
    // ConAttackCommand_Damage.Damage is readonly at compile time; reflection assignment is the
    // only way for a mod to mutate it (works on Mono).
    private static readonly FieldInfo DamageField =
        typeof(ConAttackCommand_Damage).GetField(nameof(ConAttackCommand_Damage.Damage))!;

    private static bool Prefix(IConAttackable toAttack, ConAttackRequest request)
    {
        try
        {
            if (!Events.HasDamageHandlers)
            {
                return true;
            }
            if (!request.TryGetCommand<ConAttackCommand_Damage>(out ConAttackCommand_Damage command))
            {
                return true;
            }

            float before = command.Damage;
            DamageEventArgs args = new(request.Attacker, toAttack, request, command);
            Events.RaiseDamage(args);

            if (args.Damage != before)
            {
                DamageField.SetValue(command, args.Damage);
                if (Events.VerboseDamageLogging)
                {
                    Events.LogDebug($"Damage modified by mod: {before} -> {args.Damage} ({args})");
                }
            }
            if (args.Cancel)
            {
                if (Events.VerboseDamageLogging)
                {
                    Events.LogDebug($"Attack cancelled by mod: {args}");
                }
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            ConstanceKit.Core.ConstanceKitPlugin.Log?.Error($"Damage event failed; the attack is left vanilla: {ex.Message}");
            return true;
        }
    }
}
