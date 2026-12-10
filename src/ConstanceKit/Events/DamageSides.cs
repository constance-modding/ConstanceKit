namespace ConstanceKit;

// Pure side-resolution rules behind DamageEventArgs (no game types, so they stay unit-testable).
// The owner-chain walk itself lives in DamageEventArgs and uses CConEntityOwner.DetermineAggroTarget.
internal static class DamageSides
{
    internal static bool IsPlayerSide(bool attackerIsPlayer, bool ownerIsPlayer) => attackerIsPlayer || ownerIsPlayer;

    internal static bool IsSelfInflicted(bool sourceIsPlayerSide, bool targetIsPlayer) => sourceIsPlayerSide && targetIsPlayer;
}
