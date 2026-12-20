using Bloomfall.Game.View;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 6 (impl-plan): GridFeatureLayout derived from the loaded golden map
/// (AC 1) — geometry comes from MapGridLoader, not hardcoded. Node drawing is
/// build-verified (no editor here); the layout logic is the tested part.
/// </summary>
public class GridFeatureLayoutTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static MapGrid GoldenGrid() =>
        MapGridLoader.Load(Path.Combine(RepoRoot(), "data", "maps", "heartwood.json"));

    [Fact]
    public void Layout_DimensionsAndFeatures_MatchGoldenMap()
    {
        GridFeatureLayout layout = GridRenderer.BuildLayout(GoldenGrid());

        Assert.Equal(24, layout.Width);
        Assert.Equal(16, layout.Height);

        // Vents: ids + tiles from data/maps/heartwood.json (M0-001 note 3).
        Assert.Equal(2, layout.Vents.Count);
        Assert.Equal("vent_north", layout.Vents[0].Id);
        Assert.Equal(new Vec2i(12, 0), layout.Vents[0].Tile);
        Assert.Equal("vent_east", layout.Vents[1].Id);
        Assert.Equal(new Vec2i(23, 8), layout.Vents[1].Tile);

        // Heartwood trunk at [12,8].
        Assert.NotNull(layout.Heartwood);
        Assert.Equal(new Vec2i(12, 8), layout.Heartwood!.Tile);

        // 8 root nodes = Moore ring of the Heartwood.
        Assert.Equal(8, layout.RootNodes.Count);
        foreach (Vec2i root in layout.RootNodes)
        {
            Assert.True(Math.Abs(root.X - 12) <= 1 && Math.Abs(root.Y - 8) <= 1,
                $"root node {root} is not in the Moore ring of [12,8]");
            Assert.False(root.X == 12 && root.Y == 8, "root ring must not contain the Heartwood tile");
        }

        // Lane tiles = union of Grid.Lanes paths: lane_north column 12 y 1–6
        // (6 tiles) + lane_east row 8 x 22–14 (9 tiles) = 15 distinct tiles.
        Assert.Equal(15, layout.LaneTiles.Count);
        Assert.Contains(new Vec2i(12, 1), layout.LaneTiles);
        Assert.Contains(new Vec2i(12, 6), layout.LaneTiles);
        Assert.Contains(new Vec2i(22, 8), layout.LaneTiles);
        Assert.Contains(new Vec2i(14, 8), layout.LaneTiles);
        Assert.DoesNotContain(new Vec2i(12, 8), layout.LaneTiles); // Heartwood tile is not a lane tile
    }
}