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

/// <summary>
/// Player command seam (M2-001, GDD §7.1 sickle harvest). Lives sim-side:
/// M1-004's InputMapper emits this same type — don't duplicate it.
/// </summary>
/// <param name="Tile">Target tile — a corpse pile (Fresh/Decaying) or a rot tile.</param>
public readonly record struct GameCommandHarvestCorpsePile(Vec2i Tile);

/// <summary>
/// First-failure rejection reason for harvesting. Validation order is pinned in
/// <c>Sim.HarvestCorpsePile</c>: phase → target (deterministic first-failure
/// reason, mirroring <see cref="PlantRejection"/>).
/// </summary>
public enum HarvestRejection
{
    None,
    PhaseIllegal,
    NothingToHarvest,
}

/// <summary>Result of a harvest command: ok flag + first-failure rejection + human-readable detail.</summary>
/// <param name="Ok">True when a pile/rot was harvested and Compost/Fertility granted.</param>
/// <param name="Rejected">First-failure rejection reason (<see cref="HarvestRejection.None"/> on success).</param>
/// <param name="Detail">Why it failed (names the tile); null on success.</param>
public readonly record struct HarvestOutcome(bool Ok, HarvestRejection Rejected, string? Detail);

/// <summary>
/// Player command seam (M2-002, GDD §8/§9 tool belt): use a belt tool at a
/// tile. Lives sim-side: M1-004's InputMapper emits this same type — don't
/// duplicate it (M1-002 precedent).
/// </summary>
/// <param name="ToolId">Tool id from data/tools.json (seven canonical ids).</param>
/// <param name="Tile">Target tile (Sickle harvest center).</param>
public readonly record struct GameCommandUseTool(string ToolId, Vec2i Tile);

/// <summary>
/// First-failure rejection reason for tool use. Validation order is pinned in
/// <c>Sim.UseTool</c>: phase → catalog lookup → cooldown gate (deterministic
/// first-failure reason, mirroring <see cref="PlantRejection"/>).
/// </summary>
public enum ToolRejection
{
    None,
    PhaseIllegal,
    UnknownTool,
    ToolOnCooldown,
}

/// <summary>Result of a tool-use command: ok flag + first-failure rejection + human-readable detail.</summary>
/// <param name="Ok">True when the tool fired (behavior applied, cooldown spent).</param>
/// <param name="Rejected">First-failure rejection reason (<see cref="ToolRejection.None"/> on success).</param>
/// <param name="Detail">Why it failed, or what the stub fired (names the tool); null on success when behavior is silent.</param>
public readonly record struct ToolOutcome(bool Ok, ToolRejection Rejected, string? Detail);

/// <summary>
/// Player command seam (M2-002 C6, GDD §9 Prune Shears): prune the organism at
/// a tile. Lives sim-side: M1-004's InputMapper emits this same type — don't
/// duplicate it (M1-002 precedent).
/// </summary>
/// <param name="Tile">Target tile — must hold an organism.</param>
public readonly record struct GameCommandPruneOrganism(Vec2i Tile);

/// <summary>
/// First-failure rejection reason for pruning. Validation order is pinned in
/// <c>Sim.PruneOrganism</c>: phase → organism existence → cooldown spend
/// (deterministic first-failure reason, mirroring <see cref="PlantRejection"/>).
/// </summary>
public enum PruneRejection
{
    None,
    PhaseIllegal,
    NoOrganism,
}

/// <summary>Result of a prune command: ok flag + first-failure rejection + human-readable detail.</summary>
/// <param name="Ok">True when the prune fired (cooldown spent).</param>
/// <param name="Rejected">First-failure rejection reason (<see cref="PruneRejection.None"/> on success).</param>
/// <param name="Detail">Why it failed, or the stub's landing-point note; null on success when silent.</param>
public readonly record struct PruneOutcome(bool Ok, PruneRejection Rejected, string? Detail);

/// <summary>
/// Player command seam (M2-002 C8, GDD §8 feeding): feed Compost to the
/// organism at a tile, advancing GrowthStage. Lives sim-side: M1-004's
/// InputMapper emits this same type — don't duplicate it (M1-002 precedent).
/// </summary>
/// <param name="Tile">Target tile — must hold a non-feral organism.</param>
/// <param name="Amount">Compost offered; stages = min(floor(Amount / compost_per_growth_stage), 3 − GrowthStage).</param>
public readonly record struct GameCommandFeedOrganism(Vec2i Tile, int Amount);

/// <summary>
/// First-failure rejection reason for feeding. Validation order is pinned in
/// <c>Sim.FeedOrganism</c>: phase → organism existence → feral → stage cap →
/// Compost sufficiency (deterministic first-failure reason, mirroring
/// <see cref="PlantRejection"/>).
/// </summary>
public enum FeedRejection
{
    None,
    PhaseIllegal,
    NoOrganism,
    IsFeral,
    StageCapReached,
    InsufficientCompost,
}

/// <summary>Result of a feed command: ok flag + first-failure rejection + human-readable detail.</summary>
/// <param name="Ok">True when the feed fired (stages advanced, Compost spent).</param>
/// <param name="Rejected">First-failure rejection reason (<see cref="FeedRejection.None"/> on success).</param>
/// <param name="Detail">Why it failed (names the tile/amount); null on success.</param>
public readonly record struct FeedOutcome(bool Ok, FeedRejection Rejected, string? Detail);