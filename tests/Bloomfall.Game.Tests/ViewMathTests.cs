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
}