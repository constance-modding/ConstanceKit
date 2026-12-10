# Events

ConstanceKit exposes two event surfaces: game signals and a unified damage event. Both are
zero-cost when no handler is registered: the game behaves exactly like vanilla.

## Game signals: `Events.On<TSignal>`

The game broadcasts typed signals through its scene registry (`Constance.ConRegistrySignals`).
Subscribe with:

```csharp
using Constance;
using ConstanceKit;

IDisposable subscription = Events.On<ConRegistrySignals.JournalOpened>(signal =>
{
    // signal is the journal-opened signal struct
});

// Later, to stop receiving:
subscription.Dispose();
```

- `TSignal` must be a nested readonly struct of `Constance.ConRegistrySignals` implementing
  `IConRegistrySignal` (e.g. `JournalOpened`, `GameStarted`, `LevelDiscovered`,
  `AchievementUnlocked`, `PlayerGameOver`, ...).
- Subscriptions survive scene changes: ConstanceKit re-registers them whenever the scene
  registry wakes up.
- Dispose the returned token to unsubscribe. When the last handler of a signal type is
  removed, the bridge is unregistered from the game.

## Damage: `Events.Damage`

A single event for every attack that carries a damage command, raised before the game applies
it (Harmony prefix on `ConAttackUtils.PerformAttack`):

```csharp
Events.Damage += args =>
{
    if (!args.TargetIsPlayer)
    {
        return;
    }
    args.Damage *= 0.5f;      // mutable: written back to the game
    // args.Cancel = true;    // uncomment to cancel the whole attack
};
```

### Source/target semantics

Getting these straight is what prevents applying a multiplier to both sides of the same attack:

| Property | Meaning |
| --- | --- |
| `Source` | The attacker, the entity that DEALS the damage. Null for environmental attacks (spikes, hazards). |
| `Target` | The attackable component that RECEIVES the attack; `Target.Entity` is the entity behind it. |
| `SourceIsPlayer` | True when the attacker is on the player side: a player entity, or an entity owned by the player (projectiles, clones), resolved through the game's owner chain (`CConEntityOwner.DetermineAggroTarget`). |
| `TargetIsPlayer` | True when the entity behind the target is a player. |
| `IsSelfInflicted` | True when the player is on both sides: the source side is the player and the target is the player (e.g. Corruption paint self-damage). |

Rules of thumb:

- A "damage taken by the player" modifier must only touch attacks where `TargetIsPlayer` is true.
- A "damage dealt by the player" modifier must only touch attacks where `SourceIsPlayer` is true
  and `IsSelfInflicted` is false, so a self-inflicted hit never gets both multipliers.
- Recommended shape: `if (args.TargetIsPlayer) { ...taken... } else if (args.SourceIsPlayer) { ...dealt... }`.

### Mutable damage and cancellation

- `OriginalDamage` is the value at event time; `Damage` is what the game will apply. Changing
  `Damage` writes the new value back into the attack command (negative values heal).
- `Cancel = true` aborts the entire attack: no damage, no knockback, no on-hit effects.
- `Request`, `Command`, `AttackType` give access to the full game request (direction, hit
  info, flags, ability execution id).

### Performance notes

- With no `Events.Damage` subscriber, the patch is a single null check per attack.
- ConstanceKit only logs damage modifications and cancellations at `LogDebug` level; do not
  log per-attack at Info level from your handlers.
