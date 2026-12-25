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
    public void PitchAndYaw_RePinned()
    {
        // M3a-007 Cycle 1 re-pin (AC 4): pitch 50° from vertical (nadir) →
        // camera elevation 40° above horizon; yaw 10° is a NEW constant
        // (RED: constant does not exist yet, and pitch is still 60°).
        // CameraDistance and the 64 px tile footprint are unchanged.
        Assert.Equal(50f, ViewMath.PitchDegreesFromVertical);
        Assert.Equal(10f, ViewMath.YawDegrees);
        Assert.Equal(2000f, ViewMath.CameraDistance);
        Assert.Equal(64f, ViewMath.TileSizePx);
    }

    [Fact]
    public void OrthoFit_WidthBinds_At1152x648()
    {
        // Golden 24×16 grid = 1536×1024 px at 64 px/tile, viewport 1152×648.
        // M3a-007 Cycle 1 re-pin: pitch 50° from vertical (elevation 40°),
        // yaw 10°. Rotated extents: widthExtent = 1536·cos10° + 1024·sin10°
        // = 1690.480; width term 1690.480·1.1/(16/9) = 1045.985 beats height
        // term 819.663·1.1 = 901.63 — width binds (full-height convention,
        // BUG-01 loop-1 kept).
        Assert.Equal(2000f, ViewMath.CameraDistance);
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(1152, 648), 1.1f);
        Assert.True(Math.Abs(1045.985f - fit.Size) <= TolerancePx,
            $"expected Size 1045.985 ±{TolerancePx}, got {fit.Size}");
        // Camera = grid center + D·(sin yaw·cos elev, sin elev, cos yaw·cos elev):
        // (768 + 2000·sin10°·cos40°, 2000·sin40°, 512 + 2000·cos10°·cos40°)
        // = (768 + 266.044, 1285.575, 512 + 1508.813) = (1034.044, 1285.575, 2020.813).
        AssertClose3(new Vector3(1034.044f, 1285.575f, 2020.813f), fit.CameraPosition);
        Assert.Equal(new Vector2(1152, 648), fit.ViewportSize);
    }

    [Fact]
    public void OrthoFit_Resize_RecomputesSize()
    {
        // Viewport (800, 600): width term 1690.480·1.1/(4/3) = 1394.646 still
        // binds (full-height semantics, BUG-01 fix); camera position unchanged
        // (viewport-independent); ViewportSize carried on the fit.
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(800, 600), 1.1f);
        Assert.True(Math.Abs(1394.646f - fit.Size) <= TolerancePx,
            $"expected Size 1394.646 ±{TolerancePx}, got {fit.Size}");
        AssertClose3(new Vector3(1034.044f, 1285.575f, 2020.813f), fit.CameraPosition);
        Assert.Equal(new Vector2(800, 600), fit.ViewportSize);
    }

    [Fact]
    public void OrthoFit_FullHeightSemantics_GodotConvention()
    {
        // BUG-01 (QA TC-10, loop-1): Godot 4.8 Camera3D orthographic `size` is
        // the FULL viewport height in world units — full-height semantics kept
        // through the M3a-007 pitch-50°/yaw-10° re-pin. (Tile-pitch and
        // corner/vent on-screen assertions move to Cycle 2's
        // WorldToScreen_YawAware_TilePitchAndCorners with yaw-aware numbers.)
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(1152, 648), 1.1f);

        // Fix invariant: full-height Size at the golden fit (width term
        // 1690.480·1.1/(16/9) = 1045.985 beats height term 819.663·1.1 = 901.63).
        Assert.True(Math.Abs(1045.985f - fit.Size) <= TolerancePx,
            $"expected full-height Size 1045.985 ±{TolerancePx}, got {fit.Size}");

        // Godot render-consistency: px/unit as Godot renders it (viewportH px
        // span Size world units) must equal ViewMath's horizontal px/unit
        // (viewportW px span 2·halfW = Size·aspect) — at the golden fit both
        // are 0.61951 (= 648/1045.985).
        float aspect = fit.ViewportSize.X / fit.ViewportSize.Y;
        float godotPxPerUnit = fit.ViewportSize.Y / fit.Size;
        float viewMathPxPerUnit = fit.ViewportSize.X / (fit.Size * aspect);
        Assert.True(Math.Abs(godotPxPerUnit - viewMathPxPerUnit) <= 0.001f,
            $"Godot px/unit {godotPxPerUnit} != ViewMath px/unit {viewMathPxPerUnit}");
        Assert.True(Math.Abs(0.61951f - godotPxPerUnit) <= 0.001f,
            $"expected px/unit 0.61951 (648/1045.985), got {godotPxPerUnit}");

        // Height-binding discriminator (clean convention split): narrow+tall
        // grid 800×4000 → widthExtent = 800·cos10° + 4000·sin10° = 1482.439,
        // heightExtent = (800·sin10° + 4000·cos10°)·sin40° = 2621.38.
        // Full-height semantics: height term 2621.38·1.1 = 2883.52 binds
        // (width term 1482.439·1.1/(16/9) = 917.26). Old half-height
        // semantics would give 2883.52/2 = 1441.76.
        var tallFit = ViewMath.FitCamera(800, 4000, new Vector2(1152, 648), 1.1f);
        Assert.True(Math.Abs(2883.52f - tallFit.Size) <= TolerancePx,
            $"expected height-binding Size 2883.52 ±{TolerancePx} (full-height), got {tallFit.Size}");
    }

    [Fact]
    public void WorldToScreen_YawAware_TilePitchAndCorners()
    {
        // M3a-007 Cycle 2 (AC 4): yaw-aware WorldToScreen at the golden fit —
        // pitch 50°/yaw 10° (elev 40°), Size 1045.985 @ 1152×648 (halfW
        // 929.764 / halfH 522.992), camera (1034.044, 1285.575, 2020.813).
        // RED until Cycle 2: Cycle 1 kept the old yaw-0 scalar structure, so
        // tile pitch (1,0) has zero y drift ((39.65, 0) vs (39.05, 4.43)),
        // (0,1) has zero x drift ((0, 25.49) vs (−6.88, 25.11)), and corner
        // (0,0) lands off-screen at x ≈ −44.8 instead of (178.6, 84.9).
        // Corner/vent on-screen block moved here from
        // OrthoFit_FullHeightSemantics_GodotConvention (Cycle 1).
        var fit = ViewMath.FitCamera(1536, 1024, new Vector2(1152, 648), 1.1f);
        Vector2 S(int x, int y) => ViewMath.WorldToScreen(ViewMath.TileCenterWorld(new Vec2i(x, y)), fit);

        Vector2 s00 = S(0, 0), s10 = S(1, 0), s01 = S(0, 1), s11 = S(1, 1);

        // Tile pitch on screen ±0.05 px: yaw 10° makes the per-row x drift
        // nonzero (replaces the old "no y drift" assertion).
        Assert.True(Math.Abs(39.05f - (s10.X - s00.X)) <= 0.05f &&
                    Math.Abs(4.43f - (s10.Y - s00.Y)) <= 0.05f,
            $"tile pitch (1,0)−(0,0) expected (39.05, 4.43) ±0.05, got ({s10.X - s00.X}, {s10.Y - s00.Y})");
        Assert.True(Math.Abs(-6.88f - (s01.X - s00.X)) <= 0.05f &&
                    Math.Abs(25.11f - (s01.Y - s00.Y)) <= 0.05f,
            $"tile pitch (0,1)−(0,0) expected (-6.88, 25.11) ±0.05, got ({s01.X - s00.X}, {s01.Y - s00.Y})");
        Assert.True(Math.Abs(32.16f - (s11.X - s00.X)) <= 0.05f &&
                    Math.Abs(29.52f - (s11.Y - s00.Y)) <= 0.05f,
            $"tile pitch diagonal (1,1)−(0,0) expected (32.16, 29.52) ±0.05, got ({s11.X - s00.X}, {s11.Y - s00.Y})");

        // Corner pins ±0.1 px (evaluator-recomputed; plan says "≈").
        AssertCornerPin(s00, 178.6f, 84.9f);
        AssertCornerPin(S(23, 0), 1076.7f, 186.7f);
        AssertCornerPin(S(0, 15), 75.3f, 461.3f);
        AssertCornerPin(S(23, 15), 973.4f, 563.1f);

        // All four corners + vents on-screen inside 1152×648 (old yaw-0 fit
        // puts corner (0,0) at x ≈ −44.8, off-screen).
        Vector2[] onScreen = { s00, S(23, 0), S(0, 15), S(23, 15), S(12, 0), S(23, 8) };
        foreach (Vector2 p in onScreen)
        {
            Assert.True(p.X >= 0f && p.X <= 1152f && p.Y >= 0f && p.Y <= 648f,
                $"screen point ({p.X}, {p.Y}) outside 1152×648 viewport");
        }
    }

    private static void AssertCornerPin(Vector2 actual, float expectedX, float expectedY)
    {
        Assert.True(Math.Abs(expectedX - actual.X) <= 0.1f && Math.Abs(expectedY - actual.Y) <= 0.1f,
            $"expected corner ({expectedX}, {expectedY}) ±0.1, got ({actual.X}, {actual.Y})");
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
    public void TileFromRay_PinnedOblique_FromNewCamera()
    {
        // M3a-007 Cycle 2: oblique ray pins from the NEW camera (1034.044,
        // 1285.575, 2020.813) at pitch 50°/yaw 10°. TileFromRay is
        // camera-agnostic and unchanged, so these pins compute correctly
        // already (float32: oblique 1 hits (768.0001, 0, 512.0002) → tile
        // (12, 8); oblique 2 hits (1503.999, 0, 991.999) → tile (23, 15)).
        Vector3 cam = new(1034.044f, 1285.575f, 2020.813f);

        // Straight-down ray at x=800, z=96 → hits y=0 at (800, 0, 96) →
        // tile (floor(800/64), floor(96/64)) = (12, 1) (kept).
        Assert.Equal(new Vec2i(12, 1), ViewMath.TileFromRay(
            new Vector3(800, 100, 96), new Vector3(0, -1, 0)));

        // Oblique along camera forward f = (−sin10°·cos40°, −sin40°,
        // −cos10°·cos40°) ≈ (−0.133022, −0.642788, −0.754407):
        // t = 1285.575/0.642788 ≈ 2000 → hit ≈ (768, 0, 512) → tile
        // (12, 8) = heartwood.
        Assert.Equal(new Vec2i(12, 8), ViewMath.TileFromRay(
            cam, new Vector3(-0.133022f, -0.642788f, -0.754407f)));

        // Oblique toward the far corner (23, 15): dir (0.274457,
        // −0.750785, −0.600835), t = 1285.575/0.750785 ≈ 1712.31 → hit ≈
        // (1504, 0, 992) → tile (23, 15).
        Assert.Equal(new Vec2i(23, 15), ViewMath.TileFromRay(
            cam, new Vector3(0.274457f, -0.750785f, -0.600835f)));

        // Parallel ray (dir.Y == 0 — camera-right is horizontal) → sentinel.
        Assert.Equal(new Vec2i(-99999, -99999), ViewMath.TileFromRay(
            cam, new Vector3(0.984808f, 0f, -0.173648f)));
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