using System.Collections.Generic;
using System.Linq;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Game.Input;

/// <summary>
/// Pure view-side input mapper (M3a-001 Cycle 1; AC 1, AC 3-selection). Zero
/// Godot types in the API (M0-003: Node2D crashes headless xunit). Holds
/// selection state and resolves input into <see cref="ResolvedClick"/>s;
/// Cycle 1 wires the 1-based tool belt hotkeys, Cycle 2 adds the Ready
/// command seam and frame cycling, Cycle 3 adds click resolution
/// (<see cref="ResolveClick"/>).
/// Belt order = data/tools.json array order; frame order = data/frames.json
/// array order; feed amount = fertility.json compost_per_growth_stage, passed
/// in via ctor — nothing hardcoded.
/// </summary>
public sealed class InputMapper
{
    private readonly IReadOnlyList<string> _toolOrder;
    private readonly IReadOnlyList<string> _frameOrder;
    private readonly HashSet<Vec2i> _rootNodeTiles; // M1-002 planting scope (M3a-001 Cycle 3).
    private int _frameIndex; // position in _frameOrder; 0 = default ("bulb").

    /// <summary>Compost per growth stage (fertility.json compost_per_growth_stage).</summary>
    public int FeedAmountPerStage { get; }

    /// <param name="toolOrder">Tool belt ids in data/tools.json array order (hotkey slot i+1).</param>
    /// <param name="frameOrder">Frame ids in data/frames.json array order; frameOrder[0] is the default selection.</param>
    /// <param name="rootNodeTiles">Root node tiles (M1-002 planting scope) — left-click Plant scope (Cycle 3).</param>
    /// <param name="feedAmountPerStage">Compost per growth stage (fertility.json compost_per_growth_stage).</param>
    public InputMapper(IReadOnlyList<string> toolOrder, IReadOnlyList<string> frameOrder,
        IEnumerable<Vec2i> rootNodeTiles, int feedAmountPerStage)
    {
        _toolOrder = toolOrder;
        _frameOrder = frameOrder;
        _rootNodeTiles = new HashSet<Vec2i>(rootNodeTiles);
        FeedAmountPerStage = feedAmountPerStage;
        SelectedToolId = null; // M1-004: no tool selected by default.
        SelectedFrameId = frameOrder[0];
    }

    /// <summary>Selected tool belt id; null = none selected (M1-004 contract).</summary>
    public string? SelectedToolId { get; private set; }

    /// <summary>Selected frame id; defaults to frameOrder[0] ("bulb").</summary>
    public string SelectedFrameId { get; private set; }

    /// <summary>
    /// Select a tool belt slot by 1-based hotkey. Out-of-range slots return
    /// false and change nothing (M1-004 no-default-selection contract).
    /// </summary>
    public bool SelectToolSlot(int slot)
    {
        if (slot < 1 || slot > _toolOrder.Count)
            return false;
        SelectedToolId = _toolOrder[slot - 1];
        return true;
    }

    /// <summary>
    /// Ready hotkey (Space and Enter): emits the sim-side
    /// <see cref="GameCommandReady"/> record itself — no duplicate, no wrapper.
    /// No phase gating here; <c>Sim.ReadyCommand</c> validates phase/dream.
    /// </summary>
    public GameCommandReady Ready() => new();

    /// <summary>
    /// Cycle the selected frame forward through the ctor-supplied
    /// <c>_frameOrder</c> (data/frames.json array order) with wrap.
    /// </summary>
    public void CycleFrame()
    {
        _frameIndex = (_frameIndex + 1) % _frameOrder.Count;
        SelectedFrameId = _frameOrder[_frameIndex];
    }

    /// <summary>
    /// Cycle 3 (ARCH §3.14): resolve a tile click against a RunState snapshot.
    /// Pure scan — no phase gating, no randomness; the sim stays the sole
    /// validator (e.g. Feed's NoOrganism gate).
    /// Right click → <see cref="ClickAction.Feed"/> unconditionally, amount =
    /// ctor-supplied compost per growth stage. Left click precedence:
    /// (a) shears + organism → Prune; (b) tool selected → UseTool;
    /// (c) Fresh/Decaying corpse pile or rot tile → Harvest;
    /// (d) empty root node → Plant(selected frame); else None.
    /// </summary>
    public ResolvedClick ResolveClick(Vec2i tile, RunState state, InputButton button)
    {
        if (button == InputButton.Right)
            return Resolve(ClickAction.Feed, tile);

        bool organismAtTile = state.Organisms.Any(organism => organism.Tile == tile);

        // (a) Prune shears on an organism beat every other left-click verb.
        if (SelectedToolId == "prune_shears" && organismAtTile)
            return Resolve(ClickAction.Prune, tile);

        // (b) Any selected tool beats pile/rot harvest and empty-root planting.
        if (SelectedToolId is not null)
            return Resolve(ClickAction.UseTool, tile);

        // (c) Fresh/Decaying corpse piles and rot tiles are harvestable.
        bool harvestable =
            state.CorpsePiles.Any(pile => pile.Tile == tile
                && pile.State is CorpsePileState.Fresh or CorpsePileState.Decaying)
            || state.RotTiles.Any(rot => rot.Tile == tile);
        if (harvestable)
            return Resolve(ClickAction.Harvest, tile);

        // (d) Empty root nodes plant the selected frame.
        if (_rootNodeTiles.Contains(tile) && !organismAtTile)
            return Resolve(ClickAction.Plant, tile);

        return Resolve(ClickAction.None, tile);
    }

    private ResolvedClick Resolve(ClickAction action, Vec2i tile) =>
        new(action, tile, SelectedToolId, SelectedFrameId, FeedAmountPerStage);
}
