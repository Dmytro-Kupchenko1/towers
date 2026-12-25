using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bloomfall.Game.View;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Godot;
using Xunit;
using static Bloomfall.Game.View.GridMeshLayout;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-003-25d Cycle 3 (AC 4): GridMeshLayout pure core — the golden heartwood
/// layout flattened row-major into 384 MultiMesh cells with feature-kind pins,
/// plus the GridRenderer Node3D/MultiMeshInstance3D source pin (SceneBindingTests
/// pattern — text parse, no Godot instantiation).
/// Compile-red at dispatch: GridMeshLayout / TileFeatureKind / GridMeshCell do
/// not exist yet; GridRenderer is still Node2D with an _Draw override.
/// Pure-core rule: layouts are constructed in plain C# (Vec2i/records), no
/// scene tree.
/// </summary>
public class GridMeshLayoutTests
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

    private static IReadOnlyList<GridMeshCell> GoldenCells() =>
        GridMeshLayout.Build(GridRenderer.BuildLayout(GoldenGrid()));

    /// <summary>Row-major lookup: index = y·Width + x (golden Width = 24).</summary>
    private static GridMeshCell KindAt(IReadOnlyList<GridMeshCell> cells, int x, int y)
    {
        GridMeshCell cell = cells[y * 24 + x];
        Assert.Equal(new Vec2i(x, y), cell.Tile);
        return cell;
    }

    /// <summary>File-convention tolerance (ViewMathTests pattern).</summary>
    private const float TolerancePx = 0.01f;

    private static void AssertClose3(Vector3 expected, Vector3 actual)
    {
        Assert.True(Math.Abs(expected.X - actual.X) <= TolerancePx &&
                        Math.Abs(expected.Y - actual.Y) <= TolerancePx &&
                        Math.Abs(expected.Z - actual.Z) <= TolerancePx,
            $"expected {expected}, got {actual} (tolerance ±{TolerancePx})");
    }

    /// <summary>AC 4: golden heartwood layout → 384 cells (24×16), index = y·24 + x.</summary>
    [Fact]
    public void Build_Produces384Cells_RowMajor()
    {
        IReadOnlyList<GridMeshCell> cells = GoldenCells();

        Assert.Equal(384, cells.Count); // 24 × 16

        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 24; x++)
                Assert.Equal(new Vec2i(x, y), cells[y * 24 + x].Tile);
    }

    /// <summary>AC 4: feature-kind pins from data/maps/heartwood.json (GDD Appendix B).</summary>
    [Fact]
    public void FeatureKinds_GoldenPins()
    {
        IReadOnlyList<GridMeshCell> cells = GoldenCells();

        // Lanes: lane_north column 12 y 1–6, lane_east row 8 x 22–14.
        Assert.Equal(TileFeatureKind.Lane, KindAt(cells, 12, 1).Kind);
        Assert.Equal(TileFeatureKind.Lane, KindAt(cells, 12, 6).Kind);
        Assert.Equal(TileFeatureKind.Lane, KindAt(cells, 22, 8).Kind);
        Assert.Equal(TileFeatureKind.Lane, KindAt(cells, 14, 8).Kind);

        // Vents: vent_north (12,0), vent_east (23,8).
        Assert.Equal(TileFeatureKind.Vent, KindAt(cells, 12, 0).Kind);
        Assert.Equal(TileFeatureKind.Vent, KindAt(cells, 23, 8).Kind);

        // Root node: all 8 Moore-ring tiles of the Heartwood (12,8).
        Vec2i[] ring =
        {
            new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7),
            new Vec2i(11, 8), new Vec2i(13, 8),
            new Vec2i(11, 9), new Vec2i(12, 9), new Vec2i(13, 9),
        };
        foreach (Vec2i root in ring)
            Assert.Equal(TileFeatureKind.RootNode, KindAt(cells, root.X, root.Y).Kind);

        // Heartwood trunk.
        Assert.Equal(TileFeatureKind.Heartwood, KindAt(cells, 12, 8).Kind);

        // Base: plain tile.
        Assert.Equal(TileFeatureKind.Base, KindAt(cells, 0, 0).Kind);
    }

    /// <summary>AC 4: golden kind counts — Base 358 + Lane 15 (6 + 9) + Vent 2 + RootNode 8 + Heartwood 1 = 384.</summary>
    [Fact]
    public void KindCounts_GoldenMap()
    {
        IReadOnlyList<GridMeshCell> cells = GoldenCells();
        Dictionary<TileFeatureKind, int> counts =
            cells.GroupBy(c => c.Kind).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(358, counts[TileFeatureKind.Base]);
        Assert.Equal(15, counts[TileFeatureKind.Lane]); // lane_north 6 + lane_east 9
        Assert.Equal(2, counts[TileFeatureKind.Vent]);
        Assert.Equal(8, counts[TileFeatureKind.RootNode]);
        Assert.Equal(1, counts[TileFeatureKind.Heartwood]);
        Assert.Equal(384, cells.Count);
    }

    /// <summary>
    /// AC 4 (defensive): Heartwood > Vent > RootNode > Lane > Base on overlapping
    /// tiles. The golden map has no overlaps; precedence is pinned here so the
    /// 3D port never depends on map data staying overlap-free. Synthetic 3×2 layout.
    /// </summary>
    [Fact]
    public void KindPrecedence_HeartwoodVentRootLaneBase()
    {
        GridFeatureLayout layout = new()
        {
            Width = 3,
            Height = 2,
            Heartwood = new Heartwood(new Vec2i(0, 0), 100),
            Vents = new[]
            {
                new Vent("vent_w", VentSide.North, new Vec2i(0, 0)),
                new Vent("vent_c", VentSide.East, new Vec2i(1, 0)),
            },
            RootNodes = new[] { new Vec2i(0, 0), new Vec2i(1, 0), new Vec2i(2, 0) },
            LaneTiles = new[] { new Vec2i(0, 0), new Vec2i(1, 0), new Vec2i(2, 0), new Vec2i(0, 1) },
        };

        IReadOnlyList<GridMeshCell> cells = GridMeshLayout.Build(layout);
        Assert.Equal(6, cells.Count);

        Assert.Equal(TileFeatureKind.Heartwood, cells[0 * 3 + 0].Kind); // Heartwood+Vent+Root+Lane → Heartwood
        Assert.Equal(TileFeatureKind.Vent, cells[0 * 3 + 1].Kind);      // Vent+Root+Lane → Vent
        Assert.Equal(TileFeatureKind.RootNode, cells[0 * 3 + 2].Kind);  // Root+Lane → RootNode
        Assert.Equal(TileFeatureKind.Lane, cells[1 * 3 + 0].Kind);      // Lane only
        Assert.Equal(TileFeatureKind.Base, cells[1 * 3 + 1].Kind);      // nothing
        Assert.Equal(TileFeatureKind.Base, cells[1 * 3 + 2].Kind);      // nothing
    }

    // ── M3a-007-25d Cycle 3 (AC 2): extruded ground boxes — top face y = 0,
    // extruding downward by ExtrusionDepth = 16 (¼ of the 64 px tile). ──

    /// <summary>AC 2: ExtrusionDepth pinned at 16f (¼ of TileSizePx = 64).</summary>
    [Fact]
    public void ExtrusionDepth_Pinned16_QuarterTile()
    {
        Assert.Equal(16f, ExtrusionDepth);
        Assert.Equal(ViewMath.TileSizePx / 4f, ExtrusionDepth);
    }

    /// <summary>
    /// AC 2: BoxMesh is centered — BoxCenterWorld puts the box center half-depth
    /// below the top face so the top face lands exactly at y = 0 and the bottom
    /// at y = −16: (0,0) → (32, −8, 32), (23,15) → (1504, −8, 992).
    /// </summary>
    [Fact]
    public void BoxGeometry_TopFaceAtZero_ExtrudesDownward()
    {
        AssertClose3(new Vector3(32, -8, 32), BoxCenterWorld(new Vec2i(0, 0)));
        AssertClose3(new Vector3(1504, -8, 992), BoxCenterWorld(new Vec2i(23, 15)));
    }

    /// <summary>
    /// AC 2: GridRenderer source pin (SceneBindingTests pattern — text parse, no
    /// Godot instantiation): the ground build swaps QuadMesh for BoxMesh and
    /// references ExtrusionDepth; TransformFormat = ... Transform3D is kept
    /// (MultiMesh 3D-transform trap); CustomAabb min.Y ≤ −16 so the fat AABB
    /// covers the extruded y extent [−16, 0] (golden GREEN value −80).
    /// Currently red: GridRenderer still builds a QuadMesh with no ExtrusionDepth.
    /// </summary>
    [Fact]
    public void GridRenderer_ExtrudedBoxBuild()
    {
        string code = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "GridRenderer.cs"));

        Assert.Contains("BoxMesh", code);
        Assert.Contains("ExtrusionDepth", code);

        Match format = Regex.Match(code, @"\bTransformFormat\b\s*=\s*[\w.]*Transform3D");
        Assert.True(format.Success, "GridRenderer.cs lost 'TransformFormat = ... Transform3D'");

        Match aabb = Regex.Match(code, @"CustomAabb\s*=\s*new Aabb\(\s*new Vector3\(([^)]*)\)");
        Assert.True(aabb.Success, "GridRenderer.cs has no 'CustomAabb = new Aabb(new Vector3(min, size))' construction");
        Match[] nums = Regex.Matches(aabb.Groups[1].Value, @"-?\d+(?:\.\d+)?").Cast<Match>().ToArray();
        Assert.True(nums.Length >= 3, $"CustomAabb min needs 3 components, got '{aabb.Groups[1].Value}'");
        float minY = float.Parse(nums[1].Value, CultureInfo.InvariantCulture);
        Assert.True(minY <= -16f,
            $"CustomAabb min.Y must be ≤ −16 to cover the extruded y extent [−16, 0], got {minY}");
    }

    /// <summary>
    /// AC 4: GridRenderer source pin (SceneBindingTests pattern — text parse, no
    /// Godot instantiation): Node3D base, MultiMeshInstance3D present, _Draw gone.
    /// Currently red: GridRenderer is still `GridRenderer : Node2D` with an
    /// `override void _Draw()`.
    /// </summary>
    [Fact]
    public void GridRenderer_PinsNode3DMultiMesh()
    {
        string code = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "GridRenderer.cs"));

        Match decl = Regex.Match(code, @"\bpartial\s+class\s+GridRenderer\s*:\s*([A-Za-z_][\w.]*)");
        Assert.True(decl.Success, "GridRenderer.cs declares no 'partial class GridRenderer : <Base>'");
        Assert.Equal("Node3D", decl.Groups[1].Value);

        Assert.Contains("MultiMeshInstance3D", code);

        Match draw = Regex.Match(code, @"\boverride\s+void\s+_Draw\b");
        Assert.False(draw.Success, "GridRenderer.cs still overrides _Draw — ground must move to MultiMeshInstance3D");
    }
}