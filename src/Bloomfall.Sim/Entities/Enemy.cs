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

    /// <summary>
    /// Flat damage reduction per hit (M3-004 Cycle 2, GDD §10 "90 (armored)"
    /// husk): each projectile hit deals max(0, dmg − armor). Default 0 →
    /// armor-0 identity for the rest of the roster.
    /// </summary>
    public int Armor { get; set; }

    /// <summary>Sap Level damage dealt on reaching the Heartwood (§7).</summary>
    public int LeakDamage { get; set; }

    /// <summary>
    /// M3-004 Cycle 4 (AC 4): burrower first-organism-line latch — flips true
    /// when a burrower enters a tile occupied by an organism (list-scan hook in
    /// the Sim movement step). While false the burrower tunnels ignoring
    /// Blocked (beeline axis rule); once true it follows the normal
    /// flow-field gradient. Always false for non-burrower types.
    /// </summary>
    public bool PassedFirstLine { get; set; }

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

    /// <summary>
    /// M3a-004 Cycle 1 (AC 2): boss flag — true for the soloist (loaded from
    /// data/enemies.json `boss`). Rides RunState.Enemies wholesale (no new
    /// RunState property); future KnockedBack immunity contract keys off it.
    /// </summary>
    public bool IsBoss { get; set; }

    /// <summary>
    /// M3-004 Cycle 5 (AC 5): §6.1 sample carried by a spore thief — set when
    /// it steals the first slot-order organ from a Mature organism; resolves
    /// on kill (rack) or is lost on leak. Null for every other enemy.
    /// </summary>
    public string? CarriedSample { get; set; }

    /// <summary>
    /// M3a-004 Cycle 2 (AC 3/5): the organ id the soloist's most recent
    /// rewrite copied (highest raw DPS at fire time, A.9 — re-scanned on
    /// every fire). Null when no organisms existed at the fire (fizzle path).
    /// Non-boss enemies never set it.
    /// </summary>
    public string? CopiedOrganId { get; set; }

    /// <summary>
    /// M3a-004 Cycle 2 (AC 3/6): soloist rewrite thresholds already fired
    /// (count of rewrites so far). The CombatStep fire loop starts at this
    /// index, so a burst crossing multiple thresholds fires each exactly once
    /// and further ticks add no fires. 0 for every non-boss enemy.
    /// </summary>
    public int RewritesFired { get; set; }

    /// <summary>
    /// M3-004 Cycle 5 (AC 5): true while the thief is fleeing the Heartwood
    /// (reverse flow-field step); clears once its distance strictly exceeds
    /// the steal tile's distance, then the normal march resumes.
    /// </summary>
    public bool Fleeing { get; set; }

    /// <summary>
    /// M3-004 Cycle 5 (AC 5): the tile the thief stole from — the flee-clear
    /// yardstick (<see cref="Fleeing"/> clears past this tile's distance).
    /// </summary>
    public Vec2i FleeFromTile { get; set; }
}

/// <summary>
/// Per-type march stats loaded from `data/enemies.json` (Cycle 6). M0 subset:
/// HP / leak damage / speed; combat and behaviors land with later milestones.
/// M1-003 adds the trailing optional `Movement` (data `movement` key, default
/// "ground") — additive so existing inline constructions stay source-compatible.
/// M2-003 adds the trailing optional `SoilPoison` (data `soil_poison` key,
/// default false): corruptor walk-poison lays rot on traversed tiles.
/// M3-004 Cycle 1 adds trailing optionals `Armor` (data `armor`, husk pin 3),
/// `StealsSlottedOrgan` (data `steals_slotted_organ`, spore_thief), and the
/// §6.1 sample pair `PrimarySample`/`SecondarySample` (data
/// `primary_sample`/`secondary_sample`) — additive so inline constructions
/// stay source-compatible.
/// M3a-004 Cycle 1 adds trailing optionals `IsBoss` (data `boss`, soloist
/// pin true), `DeathCompost` (data `death_compost`, soloist pin 60), and
/// `CorpseMembers` (data `corpse_members`, soloist pin 3) — additive so
/// inline constructions stay source-compatible.
/// </summary>
public sealed record EnemyStats(int Hp, int LeakDamage, float SpeedTilesPerSec,
    string Movement = "ground", bool SoilPoison = false, int Armor = 0,
    bool StealsSlottedOrgan = false, string PrimarySample = "", string SecondarySample = "",
    bool IsBoss = false, int DeathCompost = 0, int CorpseMembers = 0);