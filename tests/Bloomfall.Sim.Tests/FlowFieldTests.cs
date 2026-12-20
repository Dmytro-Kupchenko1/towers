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