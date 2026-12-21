namespace Bloomfall.Sim.Core;

/// <summary>
/// Player command seam (M1-002, GDD §6 planting). Lives sim-side:
/// Bloomfall.Game references Sim, so M1-004's InputMapper emits this same
/// type — don't duplicate it (evaluator note).
/// </summary>
/// <param name="Node">Target tile — must be a Root Node (M1-002 scope).</param>
/// <param name="FrameId">Frame id from data/frames.json.</param>
/// <param name="OrganIds">Organ ids from data/organs.json, slot order; 0 allowed, duplicates allowed (plan Risk 6).</param>
public readonly record struct GameCommandPlantOrganism(Vec2i Node, string FrameId, string[] OrganIds);

/// <summary>
/// First-failure rejection reason for planting. Validation order is pinned in
/// <c>Sim.PlantOrganism</c>: phase → frame → organs → root node → occupancy →
/// sockets → sap cost (deterministic first-failure reason).
/// </summary>
public enum PlantRejection
{
    None,
    PhaseIllegal,
    UnknownFrame,
    UnknownOrgan,
    NotRootNode,
    Occupied,
    TooManyOrgans,
    InsufficientSap,
}

/// <summary>Result of a planting command: ok flag + first-failure rejection + human-readable detail.</summary>
/// <param name="Ok">True when the organism was planted and the Sap was spent.</param>
/// <param name="Rejected">First-failure rejection reason (<see cref="PlantRejection.None"/> on success).</param>
/// <param name="Detail">Why it failed (names the offending id/tile); null on success.</param>
public readonly record struct PlantOutcome(bool Ok, PlantRejection Rejected, string? Detail);