using Bloomfall.Sim.Core;

namespace Bloomfall.Game.Input;

/// <summary>
/// View-side input seam glue (M3a-001 Cycle 1). The sim command records
/// (GameCommandPlantOrganism etc.) live in <c>Bloomfall.Sim.Core</c> — never
/// duplicated here; this file only carries raw input state the mapper resolves.
/// </summary>
public enum InputButton
{
    Left,
    Right,
}

/// <summary>
/// Resolved click verb. Prune/UseTool/Harvest/Plant/Feed map onto the sim
/// commands emitted by later cycles; None is a no-op click.
/// </summary>
public enum ClickAction
{
    None,
    Prune,
    UseTool,
    Harvest,
    Plant,
    Feed,
}

/// <summary>
/// A click fully resolved by <see cref="InputMapper"/>: which verb, on which
/// tile, with the currently selected tool/frame, and the feed amount (GDD
/// §7.4 compost — amount comes from fertility.json via the mapper ctor, never
/// hardcoded).
/// </summary>
/// <param name="Action">Resolved verb (<see cref="ClickAction.None"/> on a no-op click).</param>
/// <param name="Tile">Target tile of the click.</param>
/// <param name="ToolId">Selected tool belt id (null = none selected, M1-004 contract).</param>
/// <param name="FrameId">Selected frame id from data/frames.json.</param>
/// <param name="FeedAmount">Compost amount per growth stage (fertility.json compost_per_growth_stage).</param>
public readonly record struct ResolvedClick(ClickAction Action, Vec2i Tile, string? ToolId, string? FrameId, int FeedAmount);
