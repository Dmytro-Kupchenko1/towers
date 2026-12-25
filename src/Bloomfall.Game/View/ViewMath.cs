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
/// = 1 legacy px), ortho fit from the pinned pitch, and exact screen picking
/// (float trig is view projection only — pinned geometry, not rule code).
/// M3a-007 Cycle 1 re-pin: pitch 50° from vertical (elevation 40°), yaw 10°.
/// </summary>
public static class ViewMath
{
    /// <summary>Presentation constant: world pixels per tile (not a game number).</summary>
    public const float TileSizePx = 64f;

    /// <summary>
    /// Camera pitch in degrees from vertical (nadir): 50° → camera elevation
    /// 40° above horizon → Godot `rotation_degrees.X = -40` (M3a-007 re-pin,
    /// pitch 60° → 50°; do not re-derive).
    /// </summary>
    public const float PitchDegreesFromVertical = 50f;

    /// <summary>
    /// Camera yaw in degrees around world Y (M3a-007 re-pin — new constant;
    /// the old pinned geometry was yaw 0).
    /// </summary>
    public const float YawDegrees = 10f;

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

    // Pinned pitch/yaw geometry (do not re-derive): elevation = 90° − pitch =
    // 40°, sin40° ≈ 0.6427876, cos40° ≈ 0.7660444; yaw 10°, sin10° ≈ 0.1736482,
    // cos10° ≈ 0.9848078.
    private const float DegToRad = MathF.PI / 180f;
    private static float SinYaw => MathF.Sin(YawDegrees * DegToRad);
    private static float CosYaw => MathF.Cos(YawDegrees * DegToRad);
    private static float SinElev => MathF.Sin((90f - PitchDegreesFromVertical) * DegToRad);
    private static float CosElev => MathF.Cos((90f - PitchDegreesFromVertical) * DegToRad);

    /// <summary>
    /// Yaw-aware camera basis at pitch 50°/yaw 10° (elevation 40°), per the
    /// M3a-007 recorded decisions: forward f = (−sin yaw·cos elev, −sin elev,
    /// −cos yaw·cos elev) = (−0.133022, −0.642788, −0.754407); right r =
    /// (cos yaw, 0, −sin yaw) = (0.984808, 0, −0.173648); up u = (−sin yaw·
    /// sin elev, cos elev, −cos yaw·sin elev) = (−0.111620, 0.766044,
    /// −0.633022). (Yaw 0 + elev 30° reduces to the old pinned f = (0, −0.5,
    /// −0.866), r = (1,0,0), u = (0, 0.866, −0.5).)
    /// </summary>
    public static Vector3 CameraForward => new(-SinYaw * CosElev, -SinElev, -CosYaw * CosElev);
    public static Vector3 CameraRight => new(CosYaw, 0f, -SinYaw);
    public static Vector3 CameraUp => new(-SinYaw * SinElev, CosElev, -CosYaw * SinElev);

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
    /// Ortho camera fit for the grid (M3a-007 re-pin, pitch 50°/yaw 10°):
    /// `Size` is Godot 4.8 `Camera3D` ortho `size` = FULL viewport height in
    /// world units (BUG-01 loop-1 re-pin — full-height convention kept). Yaw
    /// rotates the grid extents: widthExtent = w·|cos yaw| + h·|sin yaw| =
    /// 1536·cos10° + 1024·sin10° = 1690.480; heightExtent = (w·|sin yaw| +
    /// h·|cos yaw|)·sin(elev) = (1536·sin10° + 1024·cos10°)·sin40° = 819.663.
    /// Width term 1690.480·1.1/(16/9) = 1045.985 beats height term
    /// 819.663·1.1 = 901.629 — width still binds at the golden fit. The
    /// camera sits CameraDistance along the pitched/yawed axis from the grid
    /// center: (w/2 + D·sin yaw·cos elev, D·sin elev, h/2 + D·cos yaw·cos
    /// elev) = (1034.044, 1285.575, 2020.813) at the golden grid.
    /// </summary>
    public static OrthoFit FitCamera(int gridWidthPx, int gridHeightPx, Vector2 viewportPx, float margin = FitMargin)
    {
        float aspect = viewportPx.X / viewportPx.Y;
        float widthExtent = gridWidthPx * MathF.Abs(CosYaw) + gridHeightPx * MathF.Abs(SinYaw);
        float heightExtent = (gridWidthPx * MathF.Abs(SinYaw) + gridHeightPx * MathF.Abs(CosYaw)) * SinElev;
        float size = Math.Max(widthExtent * margin / aspect, heightExtent * margin);
        Vector3 cameraPosition = new(
            gridWidthPx * 0.5f + CameraDistance * SinYaw * CosElev,
            CameraDistance * SinElev,
            gridHeightPx * 0.5f + CameraDistance * CosYaw * CosElev);
        return new OrthoFit(size, cameraPosition, viewportPx);
    }

    /// <summary>
    /// World → screen px (M3a-007 Cycle 2 yaw-aware form): v = world −
    /// CameraPosition; screenX = W/2 + (v·CameraRight)/halfW·W/2 and
    /// screenY = H/2 − (v·CameraUp)/halfH·H/2, with the ortho half-extents
    /// under full-height `Size`: halfH = Size/2 (vertical) and halfW =
    /// Size·aspect/2 (horizontal) — BUG-01 loop-1. At the golden fit (Size
    /// 1045.985 @ 1152×648) these are halfW 929.764 / halfH 522.992; yaw
    /// 10° makes the per-row x drift nonzero (tile pitch (1,0)−(0,0) =
    /// (39.05, 4.43) px, (0,1)−(0,0) = (−6.88, 25.11) px).
    /// </summary>
    public static Vector2 WorldToScreen(Vector3 world, OrthoFit fit)
    {
        Vector3 v = world - fit.CameraPosition;
        float aspect = fit.ViewportSize.X / fit.ViewportSize.Y;
        float halfW = fit.Size * aspect * 0.5f;
        float halfH = fit.Size * 0.5f;
        float screenX = fit.ViewportSize.X * 0.5f + v.Dot(CameraRight) / halfW * fit.ViewportSize.X * 0.5f;
        float screenY = fit.ViewportSize.Y * 0.5f - v.Dot(CameraUp) / halfH * fit.ViewportSize.Y * 0.5f;
        return new Vector2(screenX, screenY);
    }

    /// <summary>
    /// Screen px → tile (AC 6): ortho unprojection in the yaw-aware basis
    /// (M3a-007 Cycle 2) — ndc from screen px, ray origin on the near plane
    /// (CameraPosition + CameraRight·(ndcX·halfW) + CameraUp·(ndcY·halfH)
    /// with half-extents halfW = Size·aspect/2, halfH = Size/2 under
    /// full-height `Size` — BUG-01 loop-1), direction = <see
    /// cref="CameraForward"/>; delegated to <see cref="TileFromRay"/> for
    /// the y = 0 plane intersection (plane intersection is pitch/yaw-
    /// agnostic — only dir.Y matters).
    /// </summary>
    public static Vec2i TileFromScreen(Vector2 screenPx, OrthoFit fit)
    {
        float aspect = fit.ViewportSize.X / fit.ViewportSize.Y;
        float ndcX = 2f * screenPx.X / fit.ViewportSize.X - 1f;
        float ndcY = 1f - 2f * screenPx.Y / fit.ViewportSize.Y;
        float halfW = fit.Size * aspect * 0.5f;
        float halfH = fit.Size * 0.5f;
        Vector3 origin = fit.CameraPosition
            + CameraRight * (ndcX * halfW)
            + CameraUp * (ndcY * halfH);
        return TileFromRay(origin, CameraForward);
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