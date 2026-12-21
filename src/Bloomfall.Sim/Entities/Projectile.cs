using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Entities;

/// <summary>
/// A straight pooled projectile (M1-003, ARCHITECTURE §3.4/§3.5): fired from an
/// organism's tile toward a targeted enemy, travels at the organ's
/// `projectile_speed` (tiles/sec), resolves on arrival (DamagePipeline hit or
/// fizzle when the target is dead/gone). Serializable state lives in
/// <see cref="RunState.Projectiles"/> so mercy checkpoints / replays capture
/// mid-flight travel; the free-list pool is Sim-side only (never serialized).
/// </summary>
public sealed class Projectile
{
    /// <summary>
    /// Instance id — assigned once at fresh allocation and kept across pool
    /// reuse, so reuse is observable as an id sequence that never grows for a
    /// recycled instance (impl-plan Cycle 3 pin).
    /// </summary>
    public int Id { get; set; }

    /// <summary>Target enemy id (fizzles when that enemy is dead/gone on arrival).</summary>
    public int TargetEnemyId { get; set; }

    /// <summary>Damage applied on hit (organ `dmg`; DamagePipeline clamps HP at 0).</summary>
    public int Dmg { get; set; }

    /// <summary>Distance travelled toward the target (tiles, double).</summary>
    public double Travelled { get; set; }

    /// <summary>
    /// Flight speed in tiles/sec (organ `projectile_speed`, data/organs.json).
    /// Stored so mid-flight travel state round-trips with RunState (plan Risk
    /// 4): a restored in-flight projectile keeps its speed without a Sim-side
    /// side table.
    /// </summary>
    public double Speed { get; set; }

    /// <summary>Firing organism's tile (origin for travel/arrival math).</summary>
    public Vec2i OriginTile { get; set; }
}