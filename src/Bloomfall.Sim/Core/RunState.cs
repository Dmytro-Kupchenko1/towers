using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grafting;
using Bloomfall.Sim.Waves;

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
    /// Tick at which the current wave activated (M2-003 Cycle 6, wave-script
    /// position): the spawn block releases queue dues relative to this tick
    /// (<c>Tick - WaveActiveSinceTick</c>). Default 0 — wave 1 activates at
    /// tick 0, so due 0 releases on tick 1 (M0-002 convention preserved).
    /// Serializable (mercy checkpoint / replay, ARCHITECTURE §3).
    /// </summary>
    public long WaveActiveSinceTick { get; set; }

    /// <summary>
    /// One-shot wave-reward gate (M2-003 Cycle 6): the last wave whose sap
    /// reward was granted sim-side. Completion check requires
    /// <c>Wave &gt; LastRewardedWave</c>, so the wave-4 terminal state never
    /// re-grants. Default 0; Serializable.
    /// </summary>
    public int LastRewardedWave { get; set; }

    /// <summary>
    /// Sap wallet (§7, M1-001). Fed by the combat sap trickle (from data/
    /// fertility.json rate) and wave rewards; distinct from the Heartwood
    /// Sap Level below — wallet ops never touch SapLevel.
    /// </summary>
    public SapWallet Sap { get; set; } = new();

    /// <summary>Compost wallet (§7). From corpse decay/harvest and Maw eating (later stories); default 0 (Appendix B).</summary>
    public CompostWallet Compost { get; set; } = new();

    /// <summary>
    /// Organ samples collected this run (GDD §6.1, M3-004): rack items in
    /// acquisition order. Seeded from data/enemies.json `sample_drops`
    /// `run_start_rack`; cap/overflow rules live on Sim.SampleDropRules.
    /// </summary>
    public SampleRack Samples { get; set; } = new();

    /// <summary>
    /// Enemy type ids killed at least once this run (GDD §6.1, M3-004): the
    /// first kill of a type guarantees its primary sample (no RNG draw);
    /// repeat kills draw the secondary at the `sample_drops` chance.
    /// </summary>
    public List<string> FirstKilledTypes { get; set; } = new();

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

    /// <summary>
    /// One-shot latch for the rot bloom (M2-003 Cycle 4, GDD §7 line 142 /
    /// ARCHITECTURE §3.6): set the first time Fertility crosses above
    /// `rot_bloom_threshold` and every corpse pile converts to corpse-source
    /// rot. Subsequent ticks do not re-fire (impl-plan Cycle 4). Fully
    /// serializable (mercy checkpoint/replay, ARCHITECTURE §1).
    /// </summary>
    public bool FirstRotBloomFired { get; set; }

    /// <summary>
    /// Per-tool belt cooldowns in seconds (M2-002, GDD §8/§9, R-1). Keyed by
    /// tool id; Run fills the seven canonical data/tools.json entries at 0
    /// (all tools ready). Counts DOWN by TickClock.Dt only in Combat —
    /// Tending freezes the sim entirely (zero tick advancement,
    /// ARCHITECTURE §3.1). Fully serializable (mercy checkpoint/replay,
    /// ARCHITECTURE §1; Dictionary&lt;string, double&gt; is System.Text.Json
    /// native).
    /// </summary>
    public Dictionary<string, double> ToolCooldowns { get; set; } = new();

    /// <summary>
    /// Compost fed during the current Tending phase (M2-002, GDD §8 / AC-11).
    /// Accumulates by the spend amount per feed; compared STRICTLY GREATER
    /// against data/fertility.json feeding.overfeed_trigger_compost_per_tending_phase
    /// to trip <see cref="OverfeedTriggered"/>. Reset by Sim.ResetOverfeedCounter
    /// on the phase seam (R-6/D-2; M3-001 wires the transition). Fully
    /// serializable (mercy checkpoint/replay).
    /// </summary>
    public int CompostFedThisPhase { get; set; }

    /// <summary>
    /// Over-feed latch (M2-002 AC-11): true once CompostFedThisPhase exceeds
    /// the data trigger threshold within the current phase. Monotonic within
    /// the phase; cleared by Sim.ResetOverfeedCounter (D-2). Consumption →
    /// Feral mutation lands M5-001. Fully serializable.
    /// </summary>
    public bool OverfeedTriggered { get; set; }

    /// <summary>
    /// Dream-choice run modifiers (M3-005 D8): dream effects plus queryable
    /// future-system parameters (feral cap, Enraged Soloist, Spore Thief extra
    /// samples — D4). Additive trailing property; rides the checkpoint v1
    /// envelope wholesale (D3). Consumers read <c>State.Modifiers.*</c>.
    /// </summary>
    public RunModifiers Modifiers { get; set; } = new();

    /// <summary>
    /// Pending dream id (M3-005 D10): set at dream-wave completion (step 5b,
    /// behind the once-per-wave reward gate) from the DreamScript catalog;
    /// "" = none pending. Cleared by <c>Sim.ChooseDream</c> (D7 step 5); the
    /// ReadyCommand seam blocks while non-empty (D1). Fully serializable
    /// (mercy checkpoint/replay, ARCHITECTURE §1).
    /// </summary>
    public string PendingDreamId { get; set; } = "";

    /// <summary>
    /// Dream choices recorded this run (M3-005 D7 step 5): dream id → chosen
    /// option id (A/B). One entry per resolved dream. Fully serializable
    /// (mercy checkpoint/replay, ARCHITECTURE §1).
    /// </summary>
    public Dictionary<string, string> DreamChoices { get; set; } = new();
}