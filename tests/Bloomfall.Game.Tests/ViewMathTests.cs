using Bloomfall.Game.View;
using Bloomfall.Sim.Core;
using Godot;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 2 pins (impl-plan): tile→world mapping at 64 px and the Alpha
/// interpolation formula. Golden geometry per M0-001 knowledge note 3
/// (Heartwood [12,8], vent_north [12,0], vent_east [23,8]).
/// </summary>
public class ViewMathTests
{
    private const float TolerancePx = 0.01f;

    private static void AssertClose(Vector2 expected, Vector2 actual)
    {
        Assert.True(Math.Abs(expected.X - actual.X) <= TolerancePx &&
                    Math.Abs(expected.Y - actual.Y) <= TolerancePx,
            $"expected ({expected.X}, {expected.Y}) px, got ({actual.X}, {actual.Y}) px " +
            $"(tolerance ±{TolerancePx} px)");
    }

    private static void AssertClose3(Vector3 expected, Vector3 actual)
    {
        Assert.True(Math.Abs(expected.X - actual.X) <= TolerancePx &&
                    Math.Abs(expected.Y - actual.Y) <= TolerancePx &&
                    Math.Abs(expected.Z - actual.Z) <= TolerancePx,
            $"expected ({expected.X}, {expected.Y}, {expected.Z}), got ({actual.X}, {actual.Y}, {actual.Z}) " +
            $"(tolerance ±{TolerancePx})");
    }

    [Fact]
    public void TileCenter_IsHalfTileTimesTileSize()
    {
        AssertClose(new Vector2(32, 32), ViewMath.TileCenter(new Vec2i(0, 0)));
        Assert.Equal(64f, ViewMath.TileSizePx);
    }

    [Fact]
    public void GoldenMap_SpotChecks()
    {
        AssertClose(new Vector2(800, 544), ViewMath.TileCenter(new Vec2i(12, 8)));   // Heartwood
        AssertClose(new Vector2(800, 32), ViewMath.TileCenter(new Vec2i(12, 0)));    // vent_north (plan typo: (768,32) is the tile's top-left corner; the pinned formula (x+0.5, y+0.5)×64 gives (800,32))
        AssertClose(new Vector2(1504, 544), ViewMath.TileCenter(new Vec2i(23, 8)));  // vent_east
    }

    [Fact]
    public void EnemyRenderPosition_PinnedExtrapolation()
    {
        // Cinderling at tile [12,1], next step [12,2] (BFS distance 6 vs
        // siblings 8), Progress 0.5, speed 3.0, Alpha 0.5:
        // extrapolation 3.0 × (1/60) × 0.5 = 0.025 → t = clamp(0.525, 0, 1)
        // ≈ 0.525000002 float-exact; dir (0,1) → (12.5, 2.025) tiles
        // = (800, 129.6) px (impl-plan Cycle 2 pin, tolerance ±0.01 px).
        Vector2 pos = ViewMath.EnemyRenderPosition(
            tile: new Vec2i(12, 1),
            nextTile: new Vec2i(12, 2),
            progress: 0.5f,
            speedTilesPerSec: 3.0f,
            alpha: 0.5f);
        AssertClose(new Vector2(800, 129.6f), pos);
    }

    [Fact]
    public void TileFromWorld_IsFloorPxOverTileSize()
    {
        // M1-004 Cycle 2: inverse of TileCenter — click→tile mapping for
        // Boot's planting input. Floor per axis (presentation math, no game
        // numbers): tile = floor(px / 64).
        Assert.Equal(new Vec2i(11, 8), ViewMath.TileFromWorld(new Vector2(11 * 64 + 32, 8 * 64 + 32)));
        Assert.Equal(new Vec2i(0, 0), ViewMath.TileFromWorld(new Vector2(0, 0)));
        Assert.Equal(new Vec2i(0, 0), ViewMath.TileFromWorld(new Vector2(63.9f, 63.9f)));
        Assert.Equal(new Vec2i(1, 0), ViewMath.TileFromWorld(new Vector2(64, 0)));
        Assert.Equal(new Vec2i(-1, -1), ViewMath.TileFromWorld(new Vector2(-32, -32))); // floor, not truncation
    }

    [Fact]
    public void EnemyRenderPosition_ClampsAtOneTile()
    {
        // Progress 0.98 + 3.0 × (1/60) × 1.0 ≈ 1.03 ≥ 1 → t == 1 exactly →
        // position == TileCenter([12,2]) == (800, 160) px, exact.
        Vector2 pos = ViewMath.EnemyRenderPosition(
            tile: new Vec2i(12, 1),
            nextTile: new Vec2i(12, 2),
            progress: 0.98f,
            speedTilesPerSec: 3.0f,
            alpha: 1.0f);
        Assert.Equal(800f, pos.X);
        Assert.Equal(160f, pos.Y);
    }

    // ---- Cycle 1 (M3a-003-25d): 3D XZ-plane API, ortho fit, ray picking ----

    [Fact]
    public void TileCenterWorld_IsXzPlaneOneUnitPerPixel()
    {
        // D1/D3: tile footprint stays 64 px; 1 world unit = 1 legacy px on the
        // XZ ground plane (y = 0).
        Assert.Equal(64f, ViewMath.TileSizePx);
        AssertClose3(new Vector3(32, 0, 32), ViewMath.TileCenterWorld(new Vec2i(0, 0)));
        AssertClose3(new Vector3(800, 0, 544), ViewMath.TileCenterWorld(new Vec2i(12, 8)));   // Heartwood
        AssertClose3(new Vector3(1504, 0, 992), ViewMath.TileCenterWorld(new Vec2i(23, 15))); // last tile
    }

    [Fact]
    public void EnemyRenderPositionWorld_Pinned3DExtrapolation()
    {
        // M0-003 interpolation pin re-computed in 3D (worklog gotcha 4: re-pin,
        // do not delete — the 2D pin test above stays). Same formula:
        // t = clamp(0.5 + 3.0·(1/60)·0.5, 0, 1) ≈ 0.525, dir (0,1) from tile
        // [12,1] → [12,2] → x = 800, z = 1.5·64 + 0.525·64 = 96 + 33.6 = 129.6.
        Vector3 pos = ViewMath.EnemyRenderPositionWorld(
            tile: new Vec2i(12, 1),
            nextTile: new Vec2i(12, 2),
            progress: 0.5f,
            speedTilesPerSec: 3.0f,
            alpha: 0.5f);
        AssertClose3(new Vector3(800, 0, 129.6f), pos);
    }

    [Fact]
    public void OrthoFit_WidthBinds_At1152x648()
    {
        // Golden 24×16 grid = 1536×1024 px at 64 px/tile, viewport 1152×648.
        // Pitch convention (step 3 gotcha 1, pinned): 60° from vertical (nadir)
        // → camera 30° above horizon → Godot rotation_degrees.X = −30.
        // BUG-01 fix (loop-1): Godot 4.8 Camera3D ortho `size` = FULL viewport
        // height in world units (not half). Width term 1536·1.1/(16/9) = 950.4
        // beats height term 1024·sin30°·1.1 = 512·1.1 = 563.2 — width binds.
        Assert.Equal(60f, ViewMath.PitchDegreesFromVertical);
        Assert.Equal(2000f, ViewMath.CameraDistance);
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(1152, 648), 1.1f);
        Assert.True(Math.Abs(950.4f - fit.Size) <= TolerancePx,
            $"expected Size 950.4 ±{TolerancePx}, got {fit.Size}");
        // Camera = grid center + CameraDistance·(0, sin30°, cos30°):
        // (768, 1000, 512 + 2000·cos30° ≈ 2244.05) — unchanged by the fix.
        AssertClose3(new Vector3(768, 1000, 2244.05f), fit.CameraPosition);
        Assert.Equal(new Vector2(1152, 648), fit.ViewportSize);
    }

    [Fact]
    public void OrthoFit_Resize_RecomputesSize()
    {
        // Viewport (800, 600): width term 1536·1.1/(4/3) = 1267.2 still binds
        // (full-height semantics, BUG-01 fix); camera position unchanged;
        // ViewportSize carried on the fit.
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(800, 600), 1.1f);
        Assert.True(Math.Abs(1267.2f - fit.Size) <= TolerancePx,
            $"expected Size 1267.2 ±{TolerancePx}, got {fit.Size}");
        AssertClose3(new Vector3(768, 1000, 2244.05f), fit.CameraPosition);
        Assert.Equal(new Vector2(800, 600), fit.ViewportSize);
    }

    [Fact]
    public void OrthoFit_FullHeightSemantics_GodotConvention()
    {
        // BUG-01 (QA TC-10, loop-1): Godot 4.8 Camera3D orthographic `size` is
        // the FULL viewport height in world units. ViewMath treated it as
        // half-height, so Godot rendered at 2× the pick mapping (648/475.2 =
        // 1.3635 px/unit vs the pick's 0.6818), the grid overflowed the
        // viewport, tile (0,0) rendered off-screen at (−461,−23) and both
        // vents were off-screen. Fix: Size = full-height world extent.
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(1152, 648), 1.1f);

        // Fix invariant: full-height Size at the golden fit (width term
        // 1536·1.1/(16/9) = 950.4 beats height term 512·1.1 = 563.2).
        Assert.True(Math.Abs(950.4f - fit.Size) <= TolerancePx,
            $"expected full-height Size 950.4 ±{TolerancePx}, got {fit.Size}");

        // Godot render-consistency: px/unit as Godot renders it (viewportH px
        // span Size world units) must equal ViewMath's horizontal px/unit
        // (viewportW px span 2·halfW = Size·aspect) — at the golden fit both
        // are 0.68182 (= 648/950.4 = 576/844.8).
        float aspect = fit.ViewportSize.X / fit.ViewportSize.Y;
        float godotPxPerUnit = fit.ViewportSize.Y / fit.Size;
        float viewMathPxPerUnit = fit.ViewportSize.X / (fit.Size * aspect);
        Assert.True(Math.Abs(godotPxPerUnit - viewMathPxPerUnit) <= 0.001f,
            $"Godot px/unit {godotPxPerUnit} != ViewMath px/unit {viewMathPxPerUnit}");
        Assert.True(Math.Abs(0.68182f - godotPxPerUnit) <= 0.001f,
            $"expected px/unit 0.68182 (648/950.4), got {godotPxPerUnit}");

        // Tile pitch on screen at the golden fit: x = 64·0.68182 = 43.636 px
        // per tile column; y = 64·sin30°·0.68182 = 21.818 px per tile row.
        Vector2 s00 = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(0, 0)), fit);
        Vector2 s10 = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(1, 0)), fit);
        Vector2 s01 = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(0, 1)), fit);
        Vector2 s11 = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(1, 1)), fit);
        // (1,0)−(0,0) differs only in world X (same y=0, z=32): pure x pitch.
        Assert.True(Math.Abs((s10.X - s00.X) - 43.636f) <= 0.05f &&
                    Math.Abs((s10.Y - s00.Y) - 0f) <= 0.05f,
            $"x pitch (1,0)−(0,0) expected (43.636, 0) ±0.05, got ({s10.X - s00.X}, {s10.Y - s00.Y})");
        // (0,1)−(0,0) differs only in world Z: pure y pitch (yaw 0 → no x drift).
        Assert.True(Math.Abs((s01.X - s00.X) - 0f) <= 0.05f &&
                    Math.Abs((s01.Y - s00.Y) - 21.818f) <= 0.05f,
            $"y pitch (0,1)−(0,0) expected (0, 21.818) ±0.05, got ({s01.X - s00.X}, {s01.Y - s00.Y})");
        // Diagonal carries both pitches (the dispatch's literal (43.636, 21.818)).
        Assert.True(Math.Abs((s11.X - s00.X) - 43.636f) <= 0.05f &&
                    Math.Abs((s11.Y - s00.Y) - 21.818f) <= 0.05f,
            $"diagonal (1,1)−(0,0) expected (43.636, 21.818) ±0.05, got ({s11.X - s00.X}, {s11.Y - s00.Y})");

        // Grid corners on-screen at the golden fit: (0,0) ≈ (74.2, 160.4),
        // (23,15) ≈ (1077.8, 487.6) — both inside 1152×648.
        Vector2 sCornerMax = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(23, 15)), fit);
        Assert.True(s00.X > 0 && s00.X < 1152 && s00.Y > 0 && s00.Y < 648,
            $"corner (0,0) off-screen: {s00}");
        Assert.True(sCornerMax.X > 0 && sCornerMax.X < 1152 && sCornerMax.Y > 0 && sCornerMax.Y < 648,
            $"corner (23,15) off-screen: {sCornerMax}");

        // Both vents on-screen (BUG-01: they rendered off-screen).
        Vector2 sVentNorth = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(12, 0)), fit);
        Vector2 sVentEast = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(23, 8)), fit);
        Assert.True(sVentNorth.X > 0 && sVentNorth.X < 1152 && sVentNorth.Y > 0 && sVentNorth.Y < 648,
            $"vent_north (12,0) off-screen: {sVentNorth}");
        Assert.True(sVentEast.X > 0 && sVentEast.X < 1152 && sVentEast.Y > 0 && sVentEast.Y < 648,
            $"vent_east (23,8) off-screen: {sVentEast}");

        // Height-binding discriminator (clean convention split): narrow+tall
        // grid 800×4000 → projected height 4000·sin30° = 2000. Full-height
        // semantics: height term = 2000·1.1 = 2200 binds (width term
        // 800·1.1/(16/9) = 495). Old half-height semantics would give
        // 2000·1.1/2 = 1100.
        var tallFit = ViewMath.FitCamera(800, 4000, new Vector2(1152, 648), 1.1f);
        Assert.True(Math.Abs(2200f - tallFit.Size) <= TolerancePx,
            $"expected height-binding Size 2200 ±{TolerancePx} (full-height), got {tallFit.Size}");
    }

    [Fact]
    public void TileFromScreen_AllTiles_RoundTrip()
    {
        // AC 6: exact picking for all 384 tiles of the golden 24×16 grid at the
        // (1152, 648) fit.
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(1152, 648), 1.1f);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 24; x++)
            {
                var tile = new Vec2i(x, y);
                Vector2 screen = ViewMath.WorldToScreen(ViewMath.TileCenterWorld(tile), fit);
                Assert.Equal(tile, ViewMath.TileFromScreen(screen, fit));
                // Sub-tile exactness: ±30 px off center is still inside the
                // 64 px tile (half = 32) — projects/unprojects back to the tile.
                foreach (float dx in new[] { -30f, 30f })
                {
                    foreach (float dz in new[] { -30f, 30f })
                    {
                        Vector3 world = ViewMath.TileCenterWorld(tile) + new Vector3(dx, 0, dz);
                        Assert.Equal(tile, ViewMath.TileFromScreen(ViewMath.WorldToScreen(world, fit), fit));
                    }
                }
            }
        }
        // Explicit corner/edge spot checks.
        Assert.Equal(new Vec2i(0, 0), ViewMath.TileFromScreen(ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(0, 0)), fit), fit));
        Assert.Equal(new Vec2i(23, 0), ViewMath.TileFromScreen(ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(23, 0)), fit), fit));
        Assert.Equal(new Vec2i(0, 15), ViewMath.TileFromScreen(ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(0, 15)), fit), fit));
        Assert.Equal(new Vec2i(23, 15), ViewMath.TileFromScreen(ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(23, 15)), fit), fit));
        Assert.Equal(new Vec2i(12, 0), ViewMath.TileFromScreen(ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(12, 0)), fit), fit));   // vent_north
        Assert.Equal(new Vec2i(23, 8), ViewMath.TileFromScreen(ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(23, 8)), fit), fit));    // vent_east
        Assert.Equal(new Vec2i(12, 8), ViewMath.TileFromScreen(ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(12, 8)), fit), fit));    // heartwood
    }

    [Fact]
    public void TileFromRay_PlaneIntersection_AndParallelSentinel()
    {
        // Straight-down ray at x=800, z=96 → hits y=0 plane at (800, 0, 96) →
        // tile (floor(800/64), floor(96/64)) = (12, 1).
        Assert.Equal(new Vec2i(12, 1), ViewMath.TileFromRay(
            new Vector3(800, 100, 96), new Vector3(0, -1, 0)));
        // Oblique ray from the pinned camera position (768, 1000, 2244.05),
        // dir (0, −0.5, −0.866): t = 1000/0.5 = 2000 → hit (768, 0, ≈512.05)
        // → tile (12, 8) = grid center.
        Assert.Equal(new Vec2i(12, 8), ViewMath.TileFromRay(
            new Vector3(768, 1000, 2244.05f), new Vector3(0, -0.5f, -0.866f)));
        // Parallel ray (dir.Y == 0) → sentinel, no intersection.
        Assert.Equal(new Vec2i(-99999, -99999), ViewMath.TileFromRay(
            new Vector3(0, 100, 0), new Vector3(1, 0, 0)));
    }

    [Fact]
    public void SpriteCellConvention_Pinned()
    {
        // D3/M1-004: 96×96 sprite cells, bottom-center anchored at tile center.
        Assert.Equal(96f, ViewMath.SpriteCellPx);
        // Bottom-center anchor offset = half cell up (Sprite3D QuadOffset),
        // exposed as a pure constant the view nodes consume.
        Assert.Equal(new Vector3(0, 48, 0), ViewMath.SpriteQuadOffset);
    }
}