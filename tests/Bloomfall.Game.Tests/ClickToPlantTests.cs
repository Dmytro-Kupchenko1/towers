using System.IO;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Godot;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M1-004 Cycle 10 regression pin: the exact click→plant chain Boot wires —
/// world px → <see cref="ViewMath.TileFromWorld"/> →
/// <see cref="Sim.PlantOrganism"/> with Bulb + Thorn (AC 1). Contract-pinning
/// (green immediately; M1-003 knowledge #6 precedent — the shapes are forced
/// by Cycles 2/9 and the golden map).
/// </summary>
public class ClickToPlantTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Boot's kickoff shape (D2): Combat phase so planting is legal.</summary>
    private static Run BootedRun()
    {
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        return run;
    }

    [Fact]
    public void Click_OnRootNode_PlantsBulbWithThorn()
    {
        Run run = BootedRun();
        // A click at the center of root node (11,8): world px = (tile + ½) × 64.
        Vector2 world = ViewMath.TileCenter(new Vec2i(11, 8));
        Vec2i tile = ViewMath.TileFromWorld(world);
        Assert.Equal(new Vec2i(11, 8), tile);

        PlantOutcome outcome = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok, outcome.Detail);
        Assert.Single(run.Sim.State.Organisms);
        Assert.Equal(new Vec2i(11, 8), run.Sim.State.Organisms[0].Tile);
        Assert.Equal("bulb", run.Sim.State.Organisms[0].FrameId);
        Assert.Equal(80, run.Sim.State.Sap.Amount); // 120 − 40 Bulb cost
    }

    [Fact]
    public void Click_OnOccupiedTile_RejectsWithDetail()
    {
        Run run = BootedRun();
        Vec2i tile = new(13, 8); // another root node
        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" })).Ok);

        PlantOutcome second = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
        Assert.False(second.Ok);
        Assert.Equal(PlantRejection.Occupied, second.Rejected);
        Assert.Contains("already has an organism", second.Detail);
    }

    [Fact]
    public void Click_OffRootNode_RejectsWithDetail()
    {
        Run run = BootedRun();
        // World px inside tile (10,8) — adjacent to the root ring, not a node.
        Vec2i tile = ViewMath.TileFromWorld(new Vector2(10.3f * 64f, 8.6f * 64f));
        Assert.Equal(new Vec2i(10, 8), tile);

        PlantOutcome outcome = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
        Assert.False(outcome.Ok);
        Assert.Equal(PlantRejection.NotRootNode, outcome.Rejected);
        Assert.Contains("not a Root Node", outcome.Detail);
        Assert.Empty(run.Sim.State.Organisms);
    }
}