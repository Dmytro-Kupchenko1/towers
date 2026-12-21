namespace Bloomfall.Sim.Entities;

using Bloomfall.Sim.Core;

/// <summary>
/// Corpse pile (GDD §7.1, M1-003 AC 6): dead enemies recorded at the tile
/// they died on. Adjacent entries (Chebyshev ≤ 1 — the single pinned metric)
/// merge into one pile at the triggering death's tile once the
/// members-inclusive count reaches ≥ 3; members are summed and the age timer
/// keeps running from formation (never reset by joins). Fully serializable
/// RunState entity (mercy checkpoint / replay). Decay → Compost/Fertility
/// harvest (45 s → +8 Compost / +4% Fertility) lands M2-001 — piles are inert
/// in M1-003 apart from per-tick aging.
/// </summary>
public sealed class CorpsePile
{
    /// <summary>Tile the pile forms/merges at (the triggering death's tile).</summary>
    public Vec2i Tile { get; set; }

    /// <summary>Number of dead enemies merged into this pile.</summary>
    public int Members { get; set; }

    /// <summary>Seconds since formation; starts at 0 and never resets on join
    /// (merge takes the min of merged ages).</summary>
    public double AgeSeconds { get; set; }
}