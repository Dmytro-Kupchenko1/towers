using System;
using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Tile→world mapping and Alpha interpolation for enemy views
/// (ARCHITECTURE §3.1, §4.1). Pure static math: no RNG, no transcendentals,
/// no allocation. Tile size 64 px is the only presentation constant
/// (impl-plan Cycle 2) — every game number stays in data/.
/// </summary>
public static class ViewMath
{
    /// <summary>Presentation constant: world pixels per tile (not a game number).</summary>
    public const float TileSizePx = 64f;

    /// <summary>World-space center of a tile: (tile + ½) × 64 px.</summary>
    public static Vector2 TileCenter(Vec2i tile) =>
        new((tile.X + 0.5f) * TileSizePx, (tile.Y + 0.5f) * TileSizePx);

    /// <summary>
    /// Inverse of <see cref="TileCenter"/>: world px → tile, floor per axis
    /// (M1-004 Cycle 2 — Boot's click→tile mapping for planting). Presentation
    /// math: floor(px / 64), no game numbers.
    /// </summary>
    public static Vec2i TileFromWorld(Vector2 worldPx) =>
        new((int)MathF.Floor(worldPx.X / TileSizePx), (int)MathF.Floor(worldPx.Y / TileSizePx));

    /// <summary>
    /// Interpolated enemy render position in world px (ARCHITECTURE §3.1):
    /// extrapolate <paramref name="progress"/> by speed × Dt × Alpha toward
    /// <paramref name="nextTile"/>, clamped to [0, 1] tiles. The direction is
    /// the unit orthogonal step `nextTile − tile` — the same read-only query
    /// the sim movement uses, so the view never diverges from sim movement.
    /// </summary>
    public static Vector2 EnemyRenderPosition(
        Vec2i tile, Vec2i nextTile, float progress, float speedTilesPerSec, float alpha)
    {
        float t = Math.Clamp(progress + speedTilesPerSec * TickClock.Dt * alpha, 0f, 1f);
        Vec2i dir = nextTile - tile;
        return TileCenter(tile) + new Vector2(dir.X, dir.Y) * (t * TileSizePx);
    }
}