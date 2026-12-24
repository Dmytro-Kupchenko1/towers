using System;
using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Tile→world mapping, Alpha interpolation, ortho camera fit, and screen↔tile
/// ray picking for enemy views (ARCHITECTURE §3.1, §4.1). Pure static math:
/// no RNG, no allocation, no scene tree. Tile size 64 px is the only
/// presentation constant (impl-plan Cycle 2) — every game number stays in
/// data/. M3a-003-25d Cycle 1: 3D XZ-plane API (ground at y = 0, 1 world unit
/// = 1 legacy px), ortho fit from the pinned 60°-from-vertical pitch, and
/// exact screen picking (float trig is view projection only — pinned 60°/30°
/// geometry, not rule code).
/// </summary>
public static class ViewMath
{
    /// <summary>Presentation constant: world pixels per tile (not a game number).</summary>
    public const float TileSizePx = 64f;

    /// <summary>
    /// Camera pitch in degrees from vertical (nadir): 60° → camera elevation
    /// 30° above horizon → Godot `rotation_degrees.X = -30` (pinned convention,
    /// step 3 gotcha 1 — do not re-derive).
    /// </summary>
    public const float PitchDegreesFromVertical = 60f;

    /// <summary>Camera distance from the grid center along the pitch axis.</summary>
    public const float CameraDistance = 2000f;

    /// <summary>Square sprite cell size in world units (D3/M1-004).</summary>
    public const float SpriteCellPx = 96f;

    /// <summary>Viewport margin factor for <see cref="FitCamera"/> (impl-plan pin).</summary>
    public const float FitMargin = 1.1f;

    /// <summary>
    /// Orthographic camera fit: FULL viewport height in world units (Godot 4.8
    /// `Camera3D.size` convention — BUG-01 loop-1 re-pin), camera position, and
    /// the viewport it was fitted for.
    /// </summary>
    public sealed record OrthoFit(float Size, Vector3 CameraPosition, Vector2 ViewportSize);

    // Pinned pitch geometry (do not re-derive): elevation = 90° − pitch = 30°,
    // sin30° = 0.5, cos30° = √3/2 ≈ 0.8660254.
    private const float DegToRad = MathF.PI / 180f;
    private static float ElevSin => MathF.Sin((90f - PitchDegreesFromVertical) * DegToRad);
    private static float ElevCos => MathF.Cos((90f - PitchDegreesFromVertical) * DegToRad);

    /// <summary>World-space center of a tile: (tile + ½) × 64 px.</summary>
    public static Vector2 TileCenter(Vec2i tile) =>
        new((tile.X + 0.5f) * TileSizePx, (tile.Y + 0.5f) * TileSizePx);

    /// <summary>
    /// 3D tile center on the XZ ground plane (y = 0): 1 world unit = 1 legacy
    /// px (D1/D3), so the tile footprint stays 64 px.
    /// </summary>
    public static Vector3 TileCenterWorld(Vec2i tile) =>
        new((tile.X + 0.5f) * TileSizePx, 0f, (tile.Y + 0.5f) * TileSizePx);

    /// <summary>Lift a 2D tile-plane px position onto the 3D ground plane (y = 0).</summary>
    public static Vector3 WorldFromTilePx(Vector2 tilePx) => new(tilePx.X, 0f, tilePx.Y);

    /// <summary>
    /// Bottom-center sprite anchor offset: half a <see cref="SpriteCellPx"/> cell
    /// up from the tile center (Sprite3D QuadOffset), consumed by view nodes.
    /// </summary>
    public static Vector3 SpriteQuadOffset => new(0f, SpriteCellPx * 0.5f, 0f);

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

    /// <summary>
    /// 3D enemy render position: the same <see cref="EnemyRenderPosition"/>
    /// Vector2 formula (tile center + dir × clamp(Progress + speed·Dt·Alpha, 0, 1)),
    /// lifted onto the XZ ground plane.
    /// </summary>
    public static Vector3 EnemyRenderPositionWorld(
        Vec2i tile, Vec2i nextTile, float progress, float speedTilesPerSec, float alpha) =>
        WorldFromTilePx(EnemyRenderPosition(tile, nextTile, progress, speedTilesPerSec, alpha));

    /// <summary>
    /// Ortho camera fit for the grid: `Size` is Godot 4.8 `Camera3D` ortho
    /// `size` = FULL viewport height in world units (BUG-01 loop-1 re-pin —
    /// the old code computed it as half-height, rendering at 2× the pick
    /// mapping). Width binds when gridWidthPx·margin/aspect exceeds the
    /// foreshortened grid height gridHeightPx·sin(elevation) = 1024·sin30° = 512
    /// (golden: width term 1536·1.1/(16/9) = 950.4 beats height term
    /// 512·1.1 = 563.2); the camera sits CameraDistance along the pitch axis
    /// from the grid center — unchanged by the re-pin.
    /// </summary>
    public static OrthoFit FitCamera(int gridWidthPx, int gridHeightPx, Vector2 viewportPx, float margin = FitMargin)
    {
        float aspect = viewportPx.X / viewportPx.Y;
        float projectedHeight = gridHeightPx * ElevSin;   // pitch foreshortens the Z extent
        float size = Math.Max(gridWidthPx * margin / aspect, projectedHeight * margin);
        Vector3 cameraPosition = new(
            gridWidthPx * 0.5f,
            CameraDistance * ElevSin,
            gridHeightPx * 0.5f + CameraDistance * ElevCos);
        return new OrthoFit(size, cameraPosition, viewportPx);
    }

    /// <summary>
    /// World → screen px for a yaw-0 camera at elevation `90° − pitch`:
    /// right = (1,0,0), up = (0, cos elev, −sin elev), forward = (0, −sin elev,
    /// −cos elev); v = world − CameraPosition; ndc from screen px (y down),
    /// ortho half-extents under full-height `Size`: halfH = Size/2 (vertical)
    /// and halfW = Size·aspect/2 (horizontal) — BUG-01 loop-1. At the golden
    /// fit these equal the old half-height numbers (halfW 844.8 = old
    /// 475.2·16/9, halfH 475.2 = old Size), so screen mapping is unchanged.
    /// </summary>
    public static Vector2 WorldToScreen(Vector3 world, OrthoFit fit)
    {
        Vector3 v = world - fit.CameraPosition;
        float upDot = v.Y * ElevCos - v.Z * ElevSin;      // v·up (right·v = v.X)
        float aspect = fit.ViewportSize.X / fit.ViewportSize.Y;
        float halfW = fit.Size * aspect * 0.5f;
        float halfH = fit.Size * 0.5f;
        float screenX = fit.ViewportSize.X * 0.5f + v.X / halfW * fit.ViewportSize.X * 0.5f;
        float screenY = fit.ViewportSize.Y * 0.5f - upDot / halfH * fit.ViewportSize.Y * 0.5f;
        return new Vector2(screenX, screenY);
    }

    /// <summary>
    /// Screen px → tile (AC 6): ortho unprojection — ndc from screen px, ray
    /// origin on the near plane (CameraPosition + right·(ndcX·halfW) +
    /// up·(ndcY·halfH) with half-extents halfW = Size·aspect/2,
    /// halfH = Size/2 under full-height `Size` — BUG-01 loop-1, numbers
    /// unchanged), direction = camera forward; delegated to
    /// <see cref="TileFromRay"/> for the y = 0 plane intersection.
    /// </summary>
    public static Vec2i TileFromScreen(Vector2 screenPx, OrthoFit fit)
    {
        float aspect = fit.ViewportSize.X / fit.ViewportSize.Y;
        float ndcX = 2f * screenPx.X / fit.ViewportSize.X - 1f;
        float ndcY = 1f - 2f * screenPx.Y / fit.ViewportSize.Y;
        float halfW = fit.Size * aspect * 0.5f;
        float halfH = fit.Size * 0.5f;
        Vector3 origin = fit.CameraPosition
            + new Vector3(ndcX * halfW, 0f, 0f)
            + new Vector3(0f, ndcY * halfH * ElevCos, -ndcY * halfH * ElevSin);
        return TileFromRay(origin, new Vector3(0f, -ElevSin, -ElevCos));
    }

    /// <summary>
    /// Ray → tile on the y = 0 ground plane: t = −origin.Y / dir.Y;
    /// hit = origin + t·dir; tile = (floor(hit.X / 64), floor(hit.Z / 64)).
    /// A ray parallel to the plane (|dir.Y| &lt; 1e-6) never intersects →
    /// sentinel <c>Vec2i(-99999, -99999)</c>.
    /// </summary>
    public static Vec2i TileFromRay(Vector3 origin, Vector3 dir)
    {
        if (MathF.Abs(dir.Y) < 1e-6f)
            return new Vec2i(-99999, -99999);
        float t = -origin.Y / dir.Y;
        Vector3 hit = origin + dir * t;
        return new Vec2i((int)MathF.Floor(hit.X / TileSizePx), (int)MathF.Floor(hit.Z / TileSizePx));
    }
}