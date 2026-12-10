using Constance;
using Leo;

namespace ConstanceKit;

/// <summary>
/// Event args for <see cref="Events.Damage"/>, raised for every attack that carries a damage command.
/// <para>
/// Semantics (keep them straight to avoid applying a multiplier twice):
/// <see cref="Source"/> is the attacker (the entity that DEALS the damage, null for environmental
/// attacks) and <see cref="Target"/> is the attackable component that RECEIVES the attack
/// (<c>Target.Entity</c> is the entity behind it). A "damage dealt" multiplier
/// must only touch attacks where <see cref="SourceIsPlayer"/> is true; a "damage taken" multiplier
/// must only touch attacks where <see cref="TargetIsPlayer"/> is true. Never apply both to the
/// same attack without checking whether the player is on both sides.
/// </para>
/// </summary>
public sealed class DamageEventArgs
{
    internal DamageEventArgs(IConEntity? source, IConAttackable target, ConAttackRequest request, ConAttackCommand_Damage command)
    {
        Source = source;
        Target = target;
        Request = request;
        Command = command;
        OriginalDamage = command.Damage;
        Damage = command.Damage;
    }

    /// <summary>The entity that deals the damage, or null for environmental attacks (spikes, hazards).</summary>
    public IConEntity? Source { get; }

    /// <summary>The attackable component that receives the attack; <c>Target.Entity</c> is the entity behind it.</summary>
    public IConAttackable Target { get; }

    /// <summary>True when <see cref="Source"/> is a player entity.</summary>
    public bool SourceIsPlayer => Source is IConPlayerEntity;

    /// <summary>True when the entity behind <see cref="Target"/> is a player.</summary>
    public bool TargetIsPlayer => Target?.Entity is IConPlayerEntity;

    /// <summary>The original game request (direction, hit info, flags, ability id).</summary>
    public ConAttackRequest Request { get; }

    /// <summary>The damage command carried by the request.</summary>
    public ConAttackCommand_Damage Command { get; }

    /// <summary>Damage value at the time the event was raised (read-only).</summary>
    public float OriginalDamage { get; }

    /// <summary>The damage value the game will apply. Mutable: changed values are written back.</summary>
    public float Damage { get; set; }

    /// <summary>Set to true to cancel the whole attack (no damage, no knockback, no effects).</summary>
    public bool Cancel { get; set; }

    /// <summary>A debug rendering of the event: original and current damage, source, target and cancel state.</summary>
    public override string ToString() =>
        $"Damage {OriginalDamage} -> {Damage} from '{Source.NullSafeName()}' to '{Target.NullSafeName()}'{(Cancel ? " [cancelled]" : string.Empty)}";
}
