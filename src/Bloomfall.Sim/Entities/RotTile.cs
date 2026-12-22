using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Entities;

/// <summary>
/// A rot tile (M2-001, GDD §7.1 / ARCHITECTURE §3.4): what a corpse pile
/// becomes at the 90 s rot conversion — the pile entity is removed and one
/// RotTile takes its place. Rot tiles age per tick (CorpseDecaySystem) and
/// poison organisms standing on them (C.1 toxic-soil trigger after 10
/// consecutive seconds). The sickle clears rot for compost with no Fertility
/// (§7.1 line 149); the Maw eats it (§7.1, AC 7). Fully serializable
/// (mercy checkpoint/replay, ARCHITECTURE §1; matches CorpsePiles/Organisms
/// list-scan convention — no dictionary keys).
/// </summary>
public sealed class RotTile
{
    /// <summary>Tile the rot occupies.</summary>
    public Vec2i Tile { get; set; }

    /// <summary>Seconds since conversion; ages += TickClock.Dt per tick.</summary>
    public double AgeSeconds { get; set; }

    /// <summary>
    /// Origin of the rot (M2-003, AC 3): "corpse" (default — corpse-pile rot
    /// conversion and fertility-driven bloom; sickle-clearable for 12 Compost)
    /// or "corruptor" (walk-poison trail; pure hazard — sickle clears it for
    /// nothing, §10). Serializable like the rest of RotTile.
    /// </summary>
    public string Source { get; set; } = "corpse";
}