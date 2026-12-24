using System.IO;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Godot;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M1-004 Cycle 10 regression pin, updated by M3a-003-25d Cycle 2 (AC 6):
/// the exact click→plant chain Boot wires — screen px (GetViewport().
/// GetMousePosition) → <see cref="ViewMath.TileFromScreen"/> →
/// <see cref="Sim.PlantOrganism"/> with Bulb + Thorn. Golden fit: 24×16 grid,
/// viewport (1152, 648). Same sim assertions as the 2D chain (sap 80 = 120 − 40,
/// single organism, NotRootNode/Occupied rejections with detail).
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

    /// <summary>Golden fit per impl-plan Cycle 2: 24×16 grid (64 px tiles), viewport (1152, 648).</summary>
    private static ViewMath.OrthoFit GoldenFit() =>
        ViewMath.FitCamera(24 * 64, 16 * 64, new Vector2(1152, 648));

    [Fact]
    public void ClickScreenPx_RootNode_PlantsBulbWithThorn()
    {
        Run run = BootedRun();
        ViewMath.OrthoFit fit = GoldenFit();
        // Screen px of root node (11,8) center; round-trip must land on (11,8).
        Vec2i tile = new(11, 8);
        Vector2 screenPx = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(tile), fit);
        Assert.Equal(new Vec2i(11, 8), ViewMath.TileFromScreen(screenPx, fit));

        PlantOutcome outcome = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok, outcome.Detail);
        Assert.Single(run.Sim.State.Organisms);
        Assert.Equal(new Vec2i(11, 8), run.Sim.State.Organisms[0].Tile);
        Assert.Equal("bulb", run.Sim.State.Organisms[0].FrameId);
        Assert.Equal(80, run.Sim.State.Sap.Amount); // 120 − 40 Bulb cost
    }

    [Fact]
    public void ClickScreenPx_OccupiedTile_RejectsWithDetail()
    {
        Run run = BootedRun();
        ViewMath.OrthoFit fit = GoldenFit();
        Vec2i tile = new(13, 8); // another root node
        Vector2 screenPx = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(tile), fit);
        Assert.Equal(new Vec2i(13, 8), ViewMath.TileFromScreen(screenPx, fit));

        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" })).Ok);

        PlantOutcome second = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
        Assert.False(second.Ok);
        Assert.Equal(PlantRejection.Occupied, second.Rejected);
        Assert.Contains("already has an organism", second.Detail);
    }

    [Fact]
    public void ClickScreenPx_OffRootNode_RejectsWithDetail()
    {
        Run run = BootedRun();
        ViewMath.OrthoFit fit = GoldenFit();
        // Screen px of tile (10,8) center — adjacent to the root ring, not a node.
        Vec2i tile = new(10, 8);
        Vector2 screenPx = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(tile), fit);
        Assert.Equal(new Vec2i(10, 8), ViewMath.TileFromScreen(screenPx, fit));

        PlantOutcome outcome = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
        Assert.False(outcome.Ok);
        Assert.Equal(PlantRejection.NotRootNode, outcome.Rejected);
        Assert.Contains("not a Root Node", outcome.Detail);
        Assert.Empty(run.Sim.State.Organisms);
    }
}