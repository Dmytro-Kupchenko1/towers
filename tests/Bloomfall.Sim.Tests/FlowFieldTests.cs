using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Pathing;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// Flow field contract (M0-002, ARCHITECTURE §3.3): BFS distance field from the
/// Heartwood over walkable tiles, recompute reflecting the current Blocked set,
/// gradient step with pinned tie-break, and sealed-lane beeline. Golden geometry
/// per knowledge 2026-12-m0-001: 24×16, Heartwood [12,8], vent_north [12,0] (d 8),
/// vent_east [23,8] (d 11).
/// </summary>
public class FlowFieldTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenPath => Path.Combine(RepoRoot(), "data", "maps", "heartwood.json");

    /// <summary>Hand-built open grid via the full MapGrid ctor (no vents/lanes/lattice).</summary>
    private static MapGrid OpenGrid(int width, int height, Vec2i heartwood) =>
        new(width, height, Array.Empty<RootNode>(), Array.Empty<Vent>(),
            Array.Empty<Lane>(), new Heartwood(heartwood, 100),
            Array.Empty<BranchLatticeSegment>());

    // ---------------------------------------------------------------- Cycle 1

    [Fact]
    public void BFS_Distances_ExactOnGoldenGrid()
    {
        MapGrid grid = MapGridLoader.Load(GoldenPath);
        FlowField field = new(grid);
        field.Recompute();

        Assert.Equal(0, field.Distance(new Vec2i(12, 8)));  // Heartwood == 0 by definition
        Assert.Equal(8, field.Distance(new Vec2i(12, 0)));  // vent_north
        Assert.Equal(11, field.Distance(new Vec2i(23, 8))); // vent_east
        Assert.Equal(4, field.Distance(new Vec2i(12, 4)));  // spot checks
        Assert.Equal(20, field.Distance(new Vec2i(0, 0)));
        Assert.Equal(19, field.Distance(new Vec2i(23, 0)));

        Assert.True(field.IsReachable(new Vec2i(12, 0)));
        Assert.True(field.IsReachable(new Vec2i(12, 8)));
    }

    [Fact]
    public void GradientStep_Tie_BreaksToOrthogonalsArrayOrder()
    {
        // Pinned tie-break (impl-plan cycle 2): among equal finite-distance
        // neighbors, Vec2i.Orthogonals order wins: +X, −X, +Y, −Y.
        MapGrid grid = MapGridLoader.Load(GoldenPath);
        FlowField field = new(grid);
        field.Recompute();

        // [12,4] neighbors: +X [13,4] d 13, −X [11,4] d 13, +Y [12,5] d 9, −Y [12,3] d 11.
        // Lowest is +Y (d 9) — unique, not a tie test. Tie test: tile [11,7] in a
        // hand-built open grid where Heartwood [0,0]: neighbors [12,7] d 19,
        // [10,7] d 17, [11,8] d 19, [11,6] d 17. Tie between −X (d 17) and −Y (d 17);
        // Orthogonals order has −X before −Y → −X wins.
        MapGrid open = new(20, 10, Array.Empty<RootNode>(), Array.Empty<Vent>(),
            Array.Empty<Lane>(), new Heartwood(new Vec2i(0, 0), 100),
            Array.Empty<BranchLatticeSegment>());
        FlowField openField = new(open);
        openField.Recompute();
        Assert.Equal(new Vec2i(10, 7), openField.NextStep(new Vec2i(11, 7), new Vec2i(0, 0)));
    }

    [Fact]
    public void NextStep_FollowsGradient_ToHeartwood()
    {
        MapGrid grid = MapGridLoader.Load(GoldenPath);
        FlowField field = new(grid);
        field.Recompute();

        // Vent north column: gradient straight down toward Heartwood [12,8].
        Assert.Equal(new Vec2i(12, 1), field.NextStep(new Vec2i(12, 0), new Vec2i(12, 8)));
        Assert.Equal(new Vec2i(12, 8), field.NextStep(new Vec2i(12, 7), new Vec2i(12, 8)));
        // East vent row: gradient straight west.
        Assert.Equal(new Vec2i(22, 8), field.NextStep(new Vec2i(23, 8), new Vec2i(12, 8)));
    }

    [Fact]
    public void Recompute_ReflectsBlockedChanges()
    {
        MapGrid grid = MapGridLoader.Load(GoldenPath);
        FlowField field = new(grid);
        field.Recompute();
        int beforeNorth = field.Distance(new Vec2i(12, 0));
        Assert.Equal(8, beforeNorth);

        // Seal column 12 rows 0..7 (the whole vent_north lane to Heartwood).
        for (int y = 0; y <= 7; y++)
            for (int x = 11; x <= 13; x++)
                grid.Blocked[x, y] = true;
        field.Recompute();

        Assert.Equal(int.MaxValue, field.Distance(new Vec2i(12, 0)));
        Assert.False(field.IsReachable(new Vec2i(12, 4)));
        // Heartwood and vent_east still reachable through the rest of the map.
        Assert.Equal(0, field.Distance(new Vec2i(12, 8)));
        Assert.Equal(11, field.Distance(new Vec2i(23, 8)));
    }

    [Fact]
    public void NoHeartwood_AllDistancesSentinel()
    {
        // Sim's empty default map (Heartwood == null): no-op recompute, everything unreachable.
        MapGrid grid = new();
        FlowField field = new(grid);
        field.Recompute();

        Assert.Equal(int.MaxValue, field.Distance(new Vec2i(12, 8)));
        Assert.False(field.IsReachable(new Vec2i(0, 0)));
    }
}