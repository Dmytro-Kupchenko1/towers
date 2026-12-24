using System.IO;
using System.Linq;
using System.Text.Json;
using Bloomfall.Game.Input;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-001 Cycle 1: input seam skeleton + tool belt hotkeys (AC 1,
/// AC 3-selection). <c>InputMapper</c> is pure view-side input glue (zero
/// Godot types — m0-003: Node2D crashes headless xunit): 1-based hotkey
/// slots select tools in tools.json belt order; no selection by default
/// (M1-004 contract). RED state: <c>Bloomfall.Game.Input</c> does not exist
/// yet → compile error. Tool order is read from data/tools.json (RepoRoot
/// pattern, ClickToPlantTests precedent) — never hardcoded.
/// Cycle 3 adds the click-precedence matrix (AC 8 + AC 4/5/6/7 commands):
/// <c>ResolveClick</c> over a golden-map <c>Run(1234, data/)</c> snapshot —
/// RED state: <c>InputMapper.ResolveClick</c> does not exist yet → compile error.
/// </summary>
public class InputMapperTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Array-order ids from a golden data file's section (tools.json / frames.json).</summary>
    private static IReadOnlyList<string> IdsInFileOrder(string fileName, string section)
    {
        using JsonDocument doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(GoldenDataDir, fileName)));
        List<string> ids = [];
        foreach (JsonElement entry in doc.RootElement.GetProperty(section).EnumerateArray())
            ids.Add(entry.GetProperty("id").GetString()!);
        return ids;
    }

    private static InputMapper MakeMapper() => new(
        IdsInFileOrder("tools.json", "tools"),
        IdsInFileOrder("frames.json", "frames"),
        Array.Empty<Vec2i>(),
        feedAmountPerStage: 10); // fertility.json compost_per_growth_stage (M3a brief pin)

    // --- Cycle 3 fixtures: click precedence matrix (AC 8, AC 4/5/6/7) ---

    /// <summary>Compost per growth stage read from data/fertility.json
    /// (feeding.compost_per_growth_stage) — never an invented number (AC 4 pin).</summary>
    private static int CompostPerGrowthStage()
    {
        using JsonDocument doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(GoldenDataDir, "fertility.json")));
        return doc.RootElement.GetProperty("feeding")
            .GetProperty("compost_per_growth_stage").GetInt32();
    }

    /// <summary>Golden-run fixture (ClickToPlantTests.BootedRun pattern):
    /// seed 1234 + data/, Combat phase, Wave 1.</summary>
    private static Run BootedCombatRun()
    {
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        return run;
    }

    /// <summary>Mapper wired with the golden map's root-node tiles (read via
    /// Sim.Grid.RootNodes — the M1-002 planting-scope pin; heartwood has 8:
    /// (11,7)(12,7)(13,7)(11,8)(13,8)(11,9)(12,9)(13,9)) and the
    /// fertility.json feed amount.</summary>
    private static InputMapper MakeGoldenMapper(Run run) => new(
        IdsInFileOrder("tools.json", "tools"),
        IdsInFileOrder("frames.json", "frames"),
        run.Sim.Grid.RootNodes.Select(node => node.Tile),
        feedAmountPerStage: CompostPerGrowthStage());

    [Fact]
    public void Hotkeys_1_to_7_SelectTools_InToolsJsonOrder()
    {
        IReadOnlyList<string> toolOrder = IdsInFileOrder("tools.json", "tools");
        Assert.Equal(7, toolOrder.Count);
        // Pinned belt order (GDD §9 / tools.json array order):
        Assert.Equal(
            new[] { "sickle", "prune_shears", "graft_knife", "lantern",
                    "wheelbarrow", "rain_calling", "seed_cache" },
            toolOrder);

        InputMapper mapper = MakeMapper();
        for (int slot = 1; slot <= 7; slot++)
        {
            Assert.True(mapper.SelectToolSlot(slot));
            Assert.Equal(toolOrder[slot - 1], mapper.SelectedToolId);
        }
    }

    [Fact]
    public void SelectToolSlot_OutOfRange_NoChange()
    {
        InputMapper mapper = MakeMapper();
        // No selection by default (M1-004 contract).
        Assert.Null(mapper.SelectedToolId);
        Assert.False(mapper.SelectToolSlot(0));
        Assert.Null(mapper.SelectedToolId);
        Assert.False(mapper.SelectToolSlot(8));
        Assert.Null(mapper.SelectedToolId);
    }

    // --- Cycle 2: Ready keys + frame cycling (AC 2-keys, AC 7-frame) ---

    [Fact]
    public void Space_And_Enter_ProduceReadyCommand()
    {
        InputMapper mapper = MakeMapper();
        // Space and Enter both resolve to the same sim-side Ready command —
        // the sim record itself, never a duplicate (GameCommandReady.cs).
        GameCommandReady fromSpace = mapper.Ready();
        GameCommandReady fromEnter = mapper.Ready();
        Assert.IsType<GameCommandReady>(fromSpace);
        Assert.Equal(new GameCommandReady(), fromSpace);
        Assert.Equal(new GameCommandReady(), fromEnter);
    }

    [Fact]
    public void Ready_InTending_ResumesCombat()
    {
        // Golden-run fixture pattern (ClickToPlantTests precedent).
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Tending;
        run.Sim.State.Wave = 1;

        InputMapper mapper = MakeMapper();
        ReadyOutcome outcome = run.Sim.ReadyCommand(mapper.Ready());
        Assert.True(outcome.Ok, outcome.Detail);
        Assert.Equal(ReadyRejection.None, outcome.Rejected);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
    }

    [Fact]
    public void FrameCycle_Wraps_Bulb_Stalk_Maw_Bloom_Spire()
    {
        // Frame order from the ordered data/frames.json array — NOT Sim.Frames.All
        // (an unordered dictionary; AC 7 pin).
        IReadOnlyList<string> frameOrder = IdsInFileOrder("frames.json", "frames");
        Assert.Equal(5, frameOrder.Count);
        Assert.Equal(
            new[] { "bulb", "stalk", "maw", "bloom", "spire" },
            frameOrder);

        InputMapper mapper = MakeMapper();
        Assert.Equal("bulb", mapper.SelectedFrameId); // default selection
        // Five CycleFrame() presses walk the full cycle and wrap:
        // bulb → stalk → maw → bloom → spire → bulb.
        string[] expected = ["stalk", "maw", "bloom", "spire", "bulb"];
        for (int i = 0; i < 5; i++)
        {
            mapper.CycleFrame();
            Assert.Equal(expected[i], mapper.SelectedFrameId);
        }
        // Order provenance check: the walked sequence is exactly frames.json
        // order rotated back to the default (cycle wrap = frames.json array order).
        Assert.Equal("spire", frameOrder[^1]);
        Assert.Equal(frameOrder[0], mapper.SelectedFrameId);
    }

    // --- Cycle 3: click precedence matrix (AC 8; AC 4/5/6/7 commands) ---
    // Left precedence (ARCH §3.14, plan Cycle 3): (a) shears+organism → Prune,
    // (b) tool selected → UseTool, (c) pile/rot → Harvest, (d) empty root node
    // → Plant(selected frame), else None. Right → Feed unconditionally (sim
    // gates NoOrganism). No phase gating, no randomness in the mapper.

    [Fact]
    public void ShearsPlusOrganism_LeftClick_ResolvesToPrune()
    {
        Run run = BootedCombatRun();
        // Plant at (11,8) via the sim seam first (ClickToPlantTests pattern).
        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" })).Ok);

        InputMapper mapper = MakeGoldenMapper(run);
        Assert.True(mapper.SelectToolSlot(2)); // slot 2 = prune_shears (tools.json order)
        Assert.Equal("prune_shears", mapper.SelectedToolId);

        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Prune, resolved.Action);
        Assert.Equal(new Vec2i(11, 8), resolved.Tile);
    }

    [Fact]
    public void ShearsOnEmptyTile_FallsThroughToUseTool()
    {
        Run run = BootedCombatRun();
        Assert.Empty(run.Sim.State.Organisms); // (13,8) is an empty root node

        InputMapper mapper = MakeGoldenMapper(run);
        Assert.True(mapper.SelectToolSlot(2)); // prune_shears
        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(13, 8), run.Sim.State, InputButton.Left);
        // Step-2 note: pin the stub path — UseTool with the tool id, not None.
        Assert.Equal(ClickAction.UseTool, resolved.Action);
        Assert.Equal("prune_shears", resolved.ToolId);
        Assert.Equal(new Vec2i(13, 8), resolved.Tile);
    }

    [Fact]
    public void ToolSelected_LeftClick_ResolvesToUseTool()
    {
        Run run = BootedCombatRun();
        InputMapper mapper = MakeGoldenMapper(run);
        Assert.True(mapper.SelectToolSlot(1)); // slot 1 = sickle (tools.json order)
        Assert.Equal("sickle", mapper.SelectedToolId);

        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(12, 7), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.UseTool, resolved.Action);
        Assert.Equal("sickle", resolved.ToolId);
        Assert.Equal(new Vec2i(12, 7), resolved.Tile);
    }

    [Fact]
    public void CorpsePile_LeftClick_ResolvesToHarvest()
    {
        Run run = BootedCombatRun();
        InputMapper mapper = MakeGoldenMapper(run);
        Assert.Null(mapper.SelectedToolId); // no tool selected (M1-004)
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(12, 7) });

        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(12, 7), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Harvest, resolved.Action);
        Assert.Equal(new Vec2i(12, 7), resolved.Tile);
    }

    [Fact]
    public void RotTile_LeftClick_ResolvesToHarvest()
    {
        Run run = BootedCombatRun();
        InputMapper mapper = MakeGoldenMapper(run);
        Assert.Null(mapper.SelectedToolId);
        run.Sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(11, 9) });

        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(11, 9), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Harvest, resolved.Action);
        Assert.Equal(new Vec2i(11, 9), resolved.Tile);
    }

    [Fact]
    public void EmptyRootNode_LeftClick_PlantsSelectedFrame()
    {
        Run run = BootedCombatRun();
        InputMapper mapper = MakeGoldenMapper(run);
        Assert.Null(mapper.SelectedToolId);
        Assert.Empty(run.Sim.State.Organisms); // (11,8) is an empty root node

        ResolvedClick first = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Plant, first.Action);
        Assert.Equal("bulb", first.FrameId); // default selection (frames.json order)

        mapper.CycleFrame();
        ResolvedClick second = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Plant, second.Action);
        Assert.Equal("stalk", second.FrameId); // one CycleFrame() forward
    }

    [Fact]
    public void RightClick_ResolvesToFeed_AmountFromFertilityJson()
    {
        Run run = BootedCombatRun();
        InputMapper mapper = MakeGoldenMapper(run);

        // Amount comes from data/fertility.json (feeding.compost_per_growth_stage)
        // — read here, never an invented number (AC 4).
        int compostPerStage = CompostPerGrowthStage();
        Assert.Equal(compostPerStage, mapper.FeedAmountPerStage);

        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Right);
        Assert.Equal(ClickAction.Feed, resolved.Action);
        Assert.Equal(compostPerStage, resolved.FeedAmount);
        Assert.Equal(new Vec2i(11, 8), resolved.Tile);
    }

    [Fact]
    public void LeftClick_OffRootNode_EmptyTile_ResolvesToNone()
    {
        Run run = BootedCombatRun();
        InputMapper mapper = MakeGoldenMapper(run);
        Assert.Null(mapper.SelectedToolId);

        // (10,8) is not a root node (heartwood.json root_nodes pin) and empty —
        // no command; the sim stays the sole validator.
        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(10, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.None, resolved.Action);
        Assert.Equal(new Vec2i(10, 8), resolved.Tile);
    }

    // Compound tiles pin first-match-wins (AC 8).

    [Fact]
    public void Precedence_ShearsOrganism_BeatsToolAndHarvest()
    {
        Run run = BootedCombatRun();
        // (11,8): organism planted + corpse pile + shears selected — (a) wins.
        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" })).Ok);
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(11, 8) });

        InputMapper mapper = MakeGoldenMapper(run);
        Assert.True(mapper.SelectToolSlot(2)); // prune_shears
        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Prune, resolved.Action);
    }

    [Fact]
    public void Precedence_ToolSelected_BeatsPileAndPlant()
    {
        Run run = BootedCombatRun();
        // (11,8): corpse pile + rot on the same tile, no organism (empty root
        // node would Plant), sickle selected — (b) beats (c) and (d).
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(11, 8) });
        run.Sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(11, 8) });
        Assert.Empty(run.Sim.State.Organisms);

        InputMapper mapper = MakeGoldenMapper(run);
        Assert.True(mapper.SelectToolSlot(1)); // sickle
        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.UseTool, resolved.Action);
        Assert.Equal("sickle", resolved.ToolId);
    }

    [Fact]
    public void Precedence_PileBeatsEmptyRootNodePlant()
    {
        Run run = BootedCombatRun();
        // (11,8): corpse pile on a root node, no tool, no organism — (c) beats
        // (d) Plant.
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(11, 8) });
        Assert.Empty(run.Sim.State.Organisms);

        InputMapper mapper = MakeGoldenMapper(run);
        Assert.Null(mapper.SelectedToolId);
        ResolvedClick resolved = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Harvest, resolved.Action);
    }

    // --- Cycle 4: phase gating falls through to the sim; rejection details
    // (AC 9, AC 2-dream, AC 3-cooldown). The mapper adds NO client-side
    // phase/tool gating — every resolved command flows to the sim seam, which
    // owns the gates (ARCH §3.12: the belt cooldown only ticks down in
    // Combat, so a frozen-Tending cooldown keeps rejecting; M3-005 D1: the
    // dream gate blocks Ready until ChooseDream resolves it). These tests pin
    // the sim's existing behavior (contract-pinning precedent:
    // ClickToPlantTests, M1-003 knowledge #6): RED only if the mapper grew
    // any client-side phase/tool gating.

    [Fact]
    public void Scouting_PhaseAllCommands_PhaseIllegalWithDetail()
    {
        // Fresh golden run: the ctor arms Wave 1 but the phase stays Scouting
        // until BeginWave — cycle 4 pins never call BeginWave (dispatch fact).
        Run run = new(1234, GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);
        Assert.Equal(1, run.Sim.State.Wave);

        InputMapper mapper = MakeGoldenMapper(run);

        // Plant: empty root node, no tool selected → Plant (mapper precedence
        // (d)); the sim's phase gate rejects it first, with detail.
        Assert.Null(mapper.SelectedToolId);
        ResolvedClick plantClick = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Plant, plantClick.Action);
        PlantOutcome plant = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            plantClick.Tile, plantClick.FrameId!, new[] { "thorn" }));
        Assert.False(plant.Ok);
        Assert.Equal(PlantRejection.PhaseIllegal, plant.Rejected);
        Assert.NotNull(plant.Detail);

        // Feed: right-click empty tile → Feed (unconditional fall-through).
        ResolvedClick feedClick = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Right);
        Assert.Equal(ClickAction.Feed, feedClick.Action);
        FeedOutcome feed = run.Sim.FeedOrganism(new GameCommandFeedOrganism(
            feedClick.Tile, feedClick.FeedAmount));
        Assert.False(feed.Ok);
        Assert.Equal(FeedRejection.PhaseIllegal, feed.Rejected);
        Assert.NotNull(feed.Detail);

        // Prune: shears selected + organism at tile → Prune (mapper precedence
        // (a)). Planting is PhaseIllegal in Scouting, so the organism fixture
        // goes straight into State.Organisms.
        run.Sim.State.Organisms.Add(new Organism { Tile = new Vec2i(11, 8), FrameId = "bulb" });
        Assert.True(mapper.SelectToolSlot(2)); // prune_shears (tools.json order)
        Assert.Equal("prune_shears", mapper.SelectedToolId);
        ResolvedClick pruneClick = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Prune, pruneClick.Action);
        PruneOutcome prune = run.Sim.PruneOrganism(new GameCommandPruneOrganism(pruneClick.Tile));
        Assert.False(prune.Ok);
        Assert.Equal(PruneRejection.PhaseIllegal, prune.Rejected);
        Assert.NotNull(prune.Detail);

        // UseTool: sickle selected → UseTool (mapper precedence (b)); the sim
        // phase gate rejects before catalog/cooldown/behavior.
        Assert.True(mapper.SelectToolSlot(1)); // sickle
        Assert.Equal("sickle", mapper.SelectedToolId);
        ResolvedClick toolClick = mapper.ResolveClick(
            new Vec2i(13, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.UseTool, toolClick.Action);
        Assert.Equal("sickle", toolClick.ToolId);
        ToolOutcome tool = run.Sim.UseTool(new GameCommandUseTool(toolClick.ToolId!, toolClick.Tile));
        Assert.False(tool.Ok);
        Assert.Equal(ToolRejection.PhaseIllegal, tool.Rejected);
        Assert.NotNull(tool.Detail);
    }

    [Fact]
    public void Tending_PlantAndToolUse_AreLegal()
    {
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Tending;
        run.Sim.State.Wave = 1;

        InputMapper mapper = MakeGoldenMapper(run);

        // Plant is legal in Tending (AC 9 fall-through — no mapper gate).
        ResolvedClick plantClick = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.Plant, plantClick.Action);
        PlantOutcome plant = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            plantClick.Tile, plantClick.FrameId!, new[] { "thorn" }));
        Assert.True(plant.Ok, plant.Detail);
        Assert.Equal(PlantRejection.None, plant.Rejected);

        // Sickle use is legal in Tending with no cooldown (fresh run: every
        // belt cooldown starts at 0); the spend happens sim-side (ARCH §3.12).
        Assert.True(mapper.SelectToolSlot(1)); // sickle
        ResolvedClick toolClick = mapper.ResolveClick(
            new Vec2i(12, 7), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.UseTool, toolClick.Action);
        Assert.Equal("sickle", toolClick.ToolId);
        ToolOutcome tool = run.Sim.UseTool(new GameCommandUseTool(toolClick.ToolId!, toolClick.Tile));
        Assert.True(tool.Ok, tool.Detail);
        Assert.Equal(ToolRejection.None, tool.Rejected);
        Assert.True(run.Sim.State.ToolCooldowns["sickle"] > 0); // cooldown spent
    }

    [Fact]
    public void Sickle_Cooldown_RejectionSurfacesRemainingTime()
    {
        Run run = BootedCombatRun(); // Combat, Wave 1
        InputMapper mapper = MakeGoldenMapper(run);
        Assert.True(mapper.SelectToolSlot(1)); // sickle (tools.json slot 1)
        Assert.Equal("sickle", mapper.SelectedToolId);

        // First back-to-back use in Combat: ok; the sim spends the cooldown
        // (base seconds from tools.json — sickle 10; the attunement multiplier
        // is ≤ 1.0, so the spent value stays > 0 either way).
        ToolOutcome first = run.Sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(12, 7)));
        Assert.True(first.Ok, first.Detail);
        Assert.True(run.Sim.State.ToolCooldowns["sickle"] > 0);

        // Second back-to-back use, mapper-resolved: ToolOnCooldown with the
        // remaining time in the detail (ARCH §3.12 — the belt cooldown only
        // ticks down in Combat, so a frozen-Tending cooldown keeps rejecting;
        // the mapper must not pre-clear or bypass the gate).
        ResolvedClick click = mapper.ResolveClick(
            new Vec2i(12, 7), run.Sim.State, InputButton.Left);
        Assert.Equal(ClickAction.UseTool, click.Action);
        Assert.Equal("sickle", click.ToolId);
        ToolOutcome second = run.Sim.UseTool(new GameCommandUseTool(click.ToolId!, click.Tile));
        Assert.False(second.Ok);
        Assert.Equal(ToolRejection.ToolOnCooldown, second.Rejected);
        Assert.NotNull(second.Detail);
        Assert.Contains("remaining", second.Detail);
        Assert.True(run.Sim.State.ToolCooldowns["sickle"] > 0); // mapper did not clear it
    }

    [Fact]
    public void Ready_WithPendingDream_RejectsWithDetail()
    {
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Tending; // Tending is the legal phase —
        run.Sim.State.Wave = 1;                 // the dream gate is next (D1).
        run.Sim.State.PendingDreamId = "test-dream";

        InputMapper mapper = MakeMapper();
        ReadyOutcome outcome = run.Sim.ReadyCommand(mapper.Ready());
        Assert.False(outcome.Ok);
        Assert.Equal(ReadyRejection.DreamPending, outcome.Rejected);
        Assert.NotNull(outcome.Detail);
        // DreamModal (M3-005) resolves it — unchanged here.
    }

    [Fact]
    public void Ready_InCombat_RejectsPhaseIllegal()
    {
        Run run = BootedCombatRun(); // Combat — already fighting.
        InputMapper mapper = MakeMapper();
        ReadyOutcome outcome = run.Sim.ReadyCommand(mapper.Ready());
        Assert.False(outcome.Ok);
        Assert.Equal(ReadyRejection.PhaseIllegal, outcome.Rejected);
        // Sim-enforced; the mapper adds no client-side phase gate.
    }

    [Fact]
    public void Feed_NoOrganism_RejectsWithDetail()
    {
        Run run = BootedCombatRun(); // Combat — phase legal, organism gate next.
        InputMapper mapper = MakeGoldenMapper(run);
        Assert.Empty(run.Sim.State.Organisms); // (11,8) is an empty root node

        ResolvedClick click = mapper.ResolveClick(
            new Vec2i(11, 8), run.Sim.State, InputButton.Right);
        Assert.Equal(ClickAction.Feed, click.Action);
        Assert.Equal(CompostPerGrowthStage(), click.FeedAmount);

        FeedOutcome outcome = run.Sim.FeedOrganism(new GameCommandFeedOrganism(
            click.Tile, click.FeedAmount));
        Assert.False(outcome.Ok);
        Assert.Equal(FeedRejection.NoOrganism, outcome.Rejected);
        Assert.NotNull(outcome.Detail);
    }
}