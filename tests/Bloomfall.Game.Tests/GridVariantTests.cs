using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Linq;
using Bloomfall.Game.View;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-002 Cycle 2 (AC 2, AC 5): pure variant-assignment core —
/// GridMeshLayout.VariantFor(Vec2i tile, int variantCount) is a deterministic
/// pure function (no RNG state, no unseeded System.Random) that maps a tile to
/// one of VariantCount ground-texture variant buckets, so the 384 golden-map
/// tiles don't read as one stamp and the mix never collapses.
///
/// Fixture mirrors GridMeshLayoutTests: golden heartwood map via
/// MapGridLoader.Load(data/maps/heartwood.json) + GridRenderer.BuildLayout →
/// GridFeatureLayout, flattened with GridMeshLayout.Build (index = y·Width + x,
/// golden 24×16 = 384 cells). VariantCount = 4 is pinned test-side (pure const)
/// so the tests compile before the GREEN half adds VariantFor; the method is
/// probed via reflection (GroundTextureTests pattern) so RED is assertion-red,
/// not compile-red, and the rest of the suite stays runnable meanwhile.
/// </summary>
public class GridVariantTests
{
    /// <summary>
    /// Number of ground-texture variant buckets (impl-plan cycle 2: four
    /// variant buckets). Pinned test-side per the cycle pack.
    /// </summary>
    private const int VariantCount = 4;

    // ---- golden-map fixture (GridMeshLayoutTests pattern) ----

    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static MapGrid GoldenGrid() =>
        MapGridLoader.Load(Path.Combine(RepoRoot(), "data", "maps", "heartwood.json"));

    /// <summary>Row-major golden cells: index = y·24 + x, 384 cells (24×16).</summary>
    private static IReadOnlyList<GridMeshLayout.GridMeshCell> GoldenCells() =>
        GridMeshLayout.Build(GridRenderer.BuildLayout(GoldenGrid()));

    /// <summary>
    /// Invokes GridMeshLayout.VariantFor(tile, VariantCount) via reflection so
    /// this file compiles before the GREEN half adds the method. The assert
    /// message names the missing member explicitly (assertion-red, not
    /// compile-red — GroundTextureTests.SpriteRegistry_GroundPaths pattern).
    /// </summary>
    private static int VariantFor(Vec2i tile)
    {
        MethodInfo? variantFor = typeof(GridMeshLayout).GetMethod(
            "VariantFor",
            BindingFlags.Public | BindingFlags.Static,
            binder: null,
            types: new[] { typeof(Vec2i), typeof(int) },
            modifiers: null);
        Assert.True(variantFor is not null,
            "GridMeshLayout.VariantFor(Vec2i tile, int variantCount) is not implemented — GREEN adds it (VIS-002 cycle 2)");

        object? result = variantFor!.Invoke(null, new object[] { tile, VariantCount });
        Assert.NotNull(result);
        return (int)result!;
    }

    /// <summary>
    /// AC 2 / AC 5: same tile → same variant across repeated calls — the
    /// assignment is a pure function with no RNG state (no unseeded
    /// System.Random). Every golden tile is called twice; the full 384-tile
    /// variant sequence is computed twice and must be identical.
    /// </summary>
    [Fact]
    public void VariantFor_Deterministic()
    {
        IReadOnlyList<GridMeshLayout.GridMeshCell> cells = GoldenCells();
        Assert.Equal(384, cells.Count); // 24 × 16 golden pins

        List<int> firstPass = new(cells.Count);
        foreach (GridMeshLayout.GridMeshCell cell in cells)
        {
            int a = VariantFor(cell.Tile);
            int b = VariantFor(cell.Tile);
            Assert.Equal(a, b); // repeated call, same tile → same variant
            firstPass.Add(a);
        }

        // Whole-map determinism: a second independent pass yields the same sequence.
        List<int> secondPass = cells.Select(c => VariantFor(c.Tile)).ToList();
        Assert.Equal(firstPass, secondPass);
    }

    /// <summary>
    /// AC 2 / AC 5: all 384 golden tiles (24×16) yield a variant index in
    /// [0, VariantCount) — no out-of-range bucket from the integer mix.
    /// </summary>
    [Fact]
    public void VariantFor_AllGoldenTilesInRange()
    {
        IReadOnlyList<GridMeshLayout.GridMeshCell> cells = GoldenCells();
        Assert.Equal(384, cells.Count); // 24 × 16 golden pins

        for (int i = 0; i < cells.Count; i++)
        {
            int variant = VariantFor(cells[i].Tile);
            Assert.InRange(variant, 0, VariantCount - 1);
        }
    }

    /// <summary>
    /// AC 5: the golden map exercises every variant bucket — all VariantCount
    /// (4) buckets are used across the 384 tiles, so the ground doesn't read as
    /// one stamp and the mix can't collapse onto a single variant.
    /// </summary>
    [Fact]
    public void VariantFor_UsesAllVariants()
    {
        IReadOnlyList<GridMeshLayout.GridMeshCell> cells = GoldenCells();
        Assert.Equal(384, cells.Count); // 24 × 16 golden pins

        HashSet<int> used = new();
        foreach (GridMeshLayout.GridMeshCell cell in cells)
            used.Add(VariantFor(cell.Tile));

        Assert.Equal(VariantCount, used.Count);
        for (int bucket = 0; bucket < VariantCount; bucket++)
            Assert.Contains(bucket, used);
    }

    /// <summary>
    /// AC 2 / AC 5: corners (0,0), (23,0), (0,15), (23,15) and the full
    /// perimeter edge tiles are covered with in-range variant indices — the
    /// mix is not a centre-only pattern that ignores the map boundary.
    /// </summary>
    [Fact]
    public void VariantFor_EdgeTilesIncluded()
    {
        Vec2i[] corners =
        {
            new Vec2i(0, 0), new Vec2i(23, 0), new Vec2i(0, 15), new Vec2i(23, 15),
        };
        foreach (Vec2i corner in corners)
            Assert.InRange(VariantFor(corner), 0, VariantCount - 1);

        // Full perimeter: top row y=0, bottom row y=15, left column x=0, right
        // column x=23 (golden 24×16) — every edge tile in range.
        for (int x = 0; x < 24; x++)
        {
            Assert.InRange(VariantFor(new Vec2i(x, 0)), 0, VariantCount - 1);
            Assert.InRange(VariantFor(new Vec2i(x, 15)), 0, VariantCount - 1);
        }
        for (int y = 0; y < 16; y++)
        {
            Assert.InRange(VariantFor(new Vec2i(0, y)), 0, VariantCount - 1);
            Assert.InRange(VariantFor(new Vec2i(23, y)), 0, VariantCount - 1);
        }
    }
}