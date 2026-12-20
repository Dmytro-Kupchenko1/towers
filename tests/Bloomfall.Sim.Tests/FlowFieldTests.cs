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

    // ------------------------------------------------- Cycle 2 (plan-pinned)

    [Fact]
    public void BlockedTile_Unreachable_AndNeighborsReroute()
    {
        // Hand-built open 5×5 grid, Heartwood [2,2] (impl-plan cycle 2).
        MapGrid grid = new(5, 5, Array.Empty<RootNode>(), Array.Empty<Vent>(),
            Array.Empty<Lane>(), new Heartwood(new Vec2i(2, 2), 100),
            Array.Empty<BranchLatticeSegment>());
        FlowField field = new(grid);
        field.Recompute();
        Assert.Equal(2, field.Distance(new Vec2i(2, 0)));

        grid.Blocked[2, 1] = true;
        grid.Blocked[2, 3] = true;
        field.Recompute();

        Assert.Equal(int.MaxValue, field.Distance(new Vec2i(2, 1))); // blocked → sentinel
        Assert.Equal(4, field.Distance(new Vec2i(2, 0)));            // reroute via [1,0]→[1,1]→[1,2]
        Assert.Equal(0, field.Distance(new Vec2i(2, 2)));            // Heartwood unchanged
    }

    // ------------------------------------------------- Cycle 3 (plan-pinned)

    [Fact]
    public void Gradient_Step_TieBreakXBeforeY()
    {
        // Hand-built 3×3 grid, Heartwood [1,1]: from [0,0] both orthogonal
        // neighbors [1,0] and [0,1] have distance 1 → tie → Orthogonals order
        // (+X first) wins.
        MapGrid grid = new(3, 3, Array.Empty<RootNode>(), Array.Empty<Vent>(),
            Array.Empty<Lane>(), new Heartwood(new Vec2i(1, 1), 100),
            Array.Empty<BranchLatticeSegment>());
        FlowField field = new(grid);
        field.Recompute();
        Assert.Equal(new Vec2i(1, 0), field.NextStep(new Vec2i(0, 0), new Vec2i(1, 1)));

        // Evaluator note 5: reachable-adjacent-to-seal — on the 5×5 grid with
        // [2,1]/[2,3] blocked, NextStep([1,1]) picks the unblocked
        // lowest-distance neighbor ([2,1] excluded) and never freezes.
        MapGrid blocked = new(5, 5, Array.Empty<RootNode>(), Array.Empty<Vent>(),
            Array.Empty<Lane>(), new Heartwood(new Vec2i(2, 2), 100),
            Array.Empty<BranchLatticeSegment>());
        blocked.Blocked[2, 1] = true;
        blocked.Blocked[2, 3] = true;
        FlowField blockedField = new(blocked);
        blockedField.Recompute();
        // Neighbors of [1,1]: +X [2,1] blocked; −X [0,1] d 3; +Y [1,2] d 2; −Y [1,0] d 3.
        Assert.Equal(new Vec2i(1, 2), blockedField.NextStep(new Vec2i(1, 1), new Vec2i(2, 2)));
    }

    [Fact]
    public void SealedColumn_BeelineStepsWalkThroughWalls()
    {
        // 7×5 grid, Heartwood [6,2]; block column x=3 fully (y 0–4) →
        // tiles with x < 3 unreachable (sentinel) → beeline.
        MapGrid grid = new(7, 5, Array.Empty<RootNode>(), Array.Empty<Vent>(),
            Array.Empty<Lane>(), new Heartwood(new Vec2i(6, 2), 100),
            Array.Empty<BranchLatticeSegment>());
        for (int y = 0; y < 5; y++)
            grid.Blocked[3, y] = true;
        FlowField field = new(grid);
        field.Recompute();

        Assert.Equal(int.MaxValue, field.Distance(new Vec2i(0, 0))); // sealed off

        // Pinned 8-step walk, wall traversal at [3,0]. Steps 1–5 beeline
        // (unreachable side); step 6 onward the right side of the wall is
        // reachable → gradient takes over (per pinned NextStep spec).
        // Distances on the open right side (Manhattan from [6,2]): [6,0]=2,
        // [5,0]=3, [5,1]=2, [6,1]=1. From [5,0]: +X [6,0] d2 vs +Y [5,1] d2
        // tie → Orthogonals order (+X) → [6,0], then [6,1], then [6,2].
        var expected = new[]
        {
            new Vec2i(1, 0), new Vec2i(2, 0), new Vec2i(3, 0), new Vec2i(4, 0),
            new Vec2i(5, 0), new Vec2i(6, 0), new Vec2i(6, 1), new Vec2i(6, 2),
        };
        Vec2i current = new(0, 0);
        foreach (Vec2i want in expected)
        {
            current = field.NextStep(current, new Vec2i(6, 2));
            Assert.Equal(want, current);
        }
        Assert.Equal(new Vec2i(6, 2), current);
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