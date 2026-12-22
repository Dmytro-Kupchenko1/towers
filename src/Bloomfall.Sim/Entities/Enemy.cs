using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Entities;

/// <summary>
/// A marching enemy (GDD §10). Plain serializable state — lives in
/// <see cref="RunState.Enemies"/> so mercy checkpoints / replays capture it.
/// </summary>
public sealed class Enemy
{
    /// <summary>Sequential spawn id within the run.</summary>
    public int Id { get; set; }

    /// <summary>Enemy table id (e.g. "cinderling"); keys into the stats dictionary.</summary>
    public string TypeId { get; set; } = "";

    public int Hp { get; set; }

    /// <summary>Sap Level damage dealt on reaching the Heartwood (§7).</summary>
    public int LeakDamage { get; set; }

    public float SpeedTilesPerSec { get; set; }

    /// <summary>
    /// Movement archetype from data/enemies.json `movement` (M1-003; default
    /// "ground"). M1-003 targeting only accepts "ground" — flying/burrower
    /// eligibility lands M3b (ARCHITECTURE §3.5).
    /// </summary>
    public string Movement { get; set; } = "ground";

    /// <summary>Current tile.</summary>
    public Vec2i Tile { get; set; }

    /// <summary>Fractional progress toward the next tile (tiles, [0,1)).</summary>
    public float Progress { get; set; }
}

/// <summary>
/// Per-type march stats loaded from `data/enemies.json` (Cycle 6). M0 subset:
/// HP / leak damage / speed; combat and behaviors land with later milestones.
/// M1-003 adds the trailing optional `Movement` (data `movement` key, default
/// "ground") — additive so existing inline constructions stay source-compatible.
/// M2-003 adds the trailing optional `SoilPoison` (data `soil_poison` key,
/// default false): corruptor walk-poison lays rot on traversed tiles.
/// </summary>
public sealed record EnemyStats(int Hp, int LeakDamage, float SpeedTilesPerSec,
    string Movement = "ground", bool SoilPoison = false);