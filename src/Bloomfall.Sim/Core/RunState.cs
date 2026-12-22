using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Sim.Core;

/// <summary>
/// Mutable run state: phase, wave, wallets, fertility, Heartwood Sap Level,
/// and marching enemies. Fully serializable (mercy checkpoints / replays,
/// ARCHITECTURE §1). Grows with the systems it feeds (ARCHITECTURE §3).
/// </summary>
public sealed class RunState
{
    public RunPhase Phase { get; set; } = RunPhase.Scouting;

    /// <summary>Current wave number (1-based; 0 before the first wave).</summary>
    public int Wave { get; set; }

    /// <summary>
    /// Sap wallet (§7, M1-001). Fed by the combat sap trickle (from data/
    /// fertility.json rate) and wave rewards; distinct from the Heartwood
    /// Sap Level below — wallet ops never touch SapLevel.
    /// </summary>
    public SapWallet Sap { get; set; } = new();

    /// <summary>Compost wallet (§7). From corpse decay/harvest and Maw eating (later stories); default 0 (Appendix B).</summary>
    public CompostWallet Compost { get; set; } = new();

    /// <summary>Fertility 0..1 (§7.1). Power and poison: drives growth multiplier and rot. Clamped 0–100%.</summary>
    public FertilityMeter Fertility { get; set; } = new();

    /// <summary>
    /// Live mutable Heartwood Sap Level (§7). The immutable `Heartwood` record
    /// keeps the starting value only; leaks subtract from this (clamped at 0),
    /// and reaching 0 ends the run in Defeat. Default 100 (evaluator note 3).
    /// </summary>
    public int SapLevel { get; set; } = 100;

    /// <summary>Enemies currently marching toward the Heartwood (M0-002).</summary>
    public List<Enemy> Enemies { get; set; } = new();

    /// <summary>
    /// Planted organisms (M1-002). List + per-organism tile, no
    /// Dictionary&lt;Vec2i, …&gt; keys (plan Risk 7/8): occupancy is a list-scan
    /// at 8 Root Nodes. Fully serializable (mercy checkpoint/replay, §1).
    /// </summary>
    public List<Organism> Organisms { get; set; } = new();

    /// <summary>
    /// In-flight projectiles (M1-003). Mid-flight travel state serializes with
    /// the rest of RunState (mercy checkpoint/replay); the Sim-side free-list
    /// pool stays out of RunState by design (impl-plan Risk 9).
    /// </summary>
    public List<Projectile> Projectiles { get; set; } = new();

    /// <summary>
    /// Corpse piles (M1-003, GDD §7.1): dead enemies recorded at their death
    /// tile; adjacent entries (Chebyshev ≤ 1) merge once members-inclusive
    /// count reaches ≥ 3. Fully serializable (mercy checkpoint/replay);
    /// inert apart from per-tick aging until M2-001 decay/harvest.
    /// </summary>
    public List<CorpsePile> CorpsePiles { get; set; } = new();

    /// <summary>
    /// Rot tiles (M2-001, GDD §7.1): the 90 s rot conversion replaces a corpse
    /// pile with one RotTile at its tile (idempotent on an occupied tile — no
    /// duplicates). Rot tiles age per tick and poison standing organisms after
    /// 10 consecutive seconds (C.1). Fully serializable (mercy
    /// checkpoint/replay, ARCHITECTURE §1).
    /// </summary>
    public List<RotTile> RotTiles { get; set; } = new();
}