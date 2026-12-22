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
    /// (joining formed piles takes the MAX of the formed ages — the formation
    /// clock survives joins; young merges start the timer at 0).</summary>
    public double AgeSeconds { get; set; }

    /// <summary>
    /// Lifecycle state (M2-001, ARCHITECTURE §3.4 three-state machine):
    /// Fresh → Decaying at the 45 s decay grant (one-shot latch) → RotTile at
    /// the 90 s rot conversion (the pile entity is then removed and a RotTile
    /// entity takes its place). Serialized on RunState (mercy checkpoint/
    /// replay, ARCHITECTURE §1).
    /// </summary>
    public CorpsePileState State { get; set; } = CorpsePileState.Fresh;
}

/// <summary>
/// Corpse pile lifecycle states (M2-001, ARCHITECTURE §3.4): Fresh (pre-decay)
/// → Decaying (45 s decay grant paid, one-shot) → RotTile (90 s rot conversion;
/// the pile is replaced by a <see cref="RotTile"/> entity).
/// </summary>
public enum CorpsePileState
{
    Fresh,
    Decaying,
    RotTile,
}