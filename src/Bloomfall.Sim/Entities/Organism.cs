using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Entities;

/// <summary>
/// A living tower (ARCHITECTURE §3.4): frame + organ slots + tile + growth
/// stage + fed-compost counter. M1-002: planted on Root Nodes via
/// Sim.PlantOrganism; static Sprouts (GrowthStage 0) until M2-002. Kill
/// ledger / Lantern coverage fields stay out (§3.4 — M2-002+/M5-002).
/// { get; set; } properties so System.Text.Json round-trips on RunState
/// (mercy checkpoint/replay contract, ARCHITECTURE §1; matches SapWallet).
/// </summary>
public sealed class Organism
{
    /// <summary>Frame id from data/frames.json (e.g. "bulb").</summary>
    public string FrameId { get; set; } = "bulb";

    /// <summary>Organ ids from data/organs.json, in slot order (≤ frame sockets).</summary>
    public string[] OrganSlots { get; set; } = System.Array.Empty<string>();

    /// <summary>Tile the organism is planted on (a Root Node in M1-002).</summary>
    public Vec2i Tile { get; set; }

    /// <summary>0=Sprout, 1=Juvenile, 2=Mature, 3=Ancient. Static Sprout until M2-002.</summary>
    public int GrowthStage { get; set; }

    /// <summary>Compost fed into this organism (M2-002+).</summary>
    public int FedCompost { get; set; }

    /// <summary>Feral organisms (M2-003+); default false.</summary>
    public bool IsFeral { get; set; }

    /// <summary>
    /// Attack cooldown in seconds (M1-003, charged convention — impl-plan pin 4):
    /// set to the full period (1/RATE) when planted via Sim.PlantOrganism, so the
    /// first shot fires on the first eligible tick; fires reset it to 0 and it
    /// counts up by TickClock.Dt per combat tick while a target is eligible
    /// (untouched — stays at the full period — while no target exists).
    /// Serialized on RunState (mercy checkpoint/replay, ARCHITECTURE §1).
    /// </summary>
    public double Cooldown { get; set; }

    /// <summary>
    /// Consecutive seconds standing on a rot tile (M2-001, GDD C.1 line 482):
    /// counts up by TickClock.Dt per tick while on rot, resets to 0 when
    /// off-tile (step-off rule). At ≥ CorpseDecaySystem.ToxicSoilSeconds (10,
    /// pinned code constant — no data key; a key belongs to M5-001) the
    /// toxic-soil trigger fires. Serialized on RunState (mercy
    /// checkpoint/replay, ARCHITECTURE §1).
    /// </summary>
    public double RotStandingSeconds { get; set; }

    /// <summary>
    /// Latches true once RotStandingSeconds reaches ToxicSoilSeconds (M2-001,
    /// GDD C.1). Exposure only — no mutation, no HP damage here (organisms
    /// have no HP; mutation is M5-001). Mirrors the §3.7
    /// CravingKind/MutationCountdown exposure pattern.
    /// </summary>
    public bool ToxicSoilTriggered { get; set; }
}