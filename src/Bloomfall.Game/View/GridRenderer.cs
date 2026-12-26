using System;
using System.Collections.Generic;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Pure, headless-testable layout of the golden map's static features
/// (ARCHITECTURE §2 View/GridRenderer.cs). Derived entirely from the loaded
/// <see cref="MapGrid"/> — no hardcoded geometry (AC 1).
/// </summary>
public sealed class GridFeatureLayout
{
    public int Width { get; init; }
    public int Height { get; init; }
    public IReadOnlyList<Vent> Vents { get; init; } = Array.Empty<Vent>();
    public IReadOnlyList<Vec2i> RootNodes { get; init; } = Array.Empty<Vec2i>();
    public Heartwood? Heartwood { get; init; }

    /// <summary>Distinct lane tiles: union of every lane's path tiles.</summary>
    public IReadOnlyList<Vec2i> LaneTiles { get; init; } = Array.Empty<Vec2i>();
}

/// <summary>
/// M3a-003-25d Cycle 3 (AC 4): pure row-major flattening of a
/// <see cref="GridFeatureLayout"/> into one <see cref="GridMeshCell"/> per
/// tile — index = y·Width + x — with feature-kind precedence
/// Heartwood &gt; Vent &gt; RootNode &gt; Lane &gt; Base (the golden map has
/// no overlaps; precedence is defensive). Zero Godot node types (only the
/// Vector3 struct for box geometry) — the MultiMesh ground builder consumes
/// it (ViewMath/GridFeatureLayout pure-core pattern).
/// </summary>
public static class GridMeshLayout
{
    public enum TileFeatureKind { Base, Lane, Vent, RootNode, Heartwood }

    public sealed record GridMeshCell(Vec2i Tile, TileFeatureKind Kind);

    /// <summary>
    /// M3a-007-25d Cycle 3 (AC 2): ground boxes extrude downward from the
    /// top face — the depth is ¼ of the 64 px tile pitch.
    /// </summary>
    public const float ExtrusionDepth = 16f;

    /// <summary>Row-major cell list (index = y·Width + x), precedence applied.</summary>
    public static IReadOnlyList<GridMeshCell> Build(GridFeatureLayout layout)
    {
        HashSet<Vec2i> lanes = new(layout.LaneTiles);
        HashSet<Vec2i> roots = new(layout.RootNodes);
        HashSet<Vec2i> vents = new(layout.Vents.Count);
        foreach (Vent vent in layout.Vents)
            vents.Add(vent.Tile);
        Vec2i? heartwood = layout.Heartwood?.Tile;

        List<GridMeshCell> cells = new(layout.Width * layout.Height);
        for (int y = 0; y < layout.Height; y++)
        {
            for (int x = 0; x < layout.Width; x++)
            {
                Vec2i tile = new(x, y);
                TileFeatureKind kind = TileFeatureKind.Base;
                if (heartwood is Vec2i hw && hw == tile)
                    kind = TileFeatureKind.Heartwood;
                else if (vents.Contains(tile))
                    kind = TileFeatureKind.Vent;
                else if (roots.Contains(tile))
                    kind = TileFeatureKind.RootNode;
                else if (lanes.Contains(tile))
                    kind = TileFeatureKind.Lane;
                cells.Add(new GridMeshCell(tile, kind));
            }
        }
        return cells;
    }

    /// <summary>
    /// World-space center of the extruded ground box for <paramref name="tile"/>:
    /// <see cref="ViewMath.TileCenterWorld"/> with Y = −ExtrusionDepth/2. A
    /// centered BoxMesh placed here spans y ∈ [−ExtrusionDepth, 0] — the top
    /// face lands exactly at y = 0 (M3a-007-25d Cycle 3, AC 2).
    /// </summary>
    public static Vector3 BoxCenterWorld(Vec2i tile)
    {
        Vector3 center = ViewMath.TileCenterWorld(tile);
        center.Y = -ExtrusionDepth / 2f;
        return center;
    }
}

/// <summary>
/// Static 3D grid renderer (ARCHITECTURE §2/§7; M3a-003-25d Cycle 3, AC 4;
/// extrusion added M3a-007-25d Cycle 3, AC 2): built once at setup — one
/// MultiMeshInstance3D per feature kind. Ground kinds (Base/Lane) are
/// extruded <see cref="BoxMesh"/> instances (TileSize × ExtrusionDepth ×
/// TileSize, centered) placed via <see cref="GridMeshLayout.BoxCenterWorld"/>:
/// the box spans y ∈ [−ExtrusionDepth, 0] so the top face lands exactly at
/// ground y = 0 and extrudes downward. Feature markers (Vent/RootNode/
/// Heartwood) stay flat quads lifted above the ground layer and
/// per-instance scaled (replaces the old _Draw circles/rects:
/// vent 0.8-tile square, root-node 0.6-tile disc, Heartwood 0.9-tile disc).
/// Placeholder colors; production sprites are M1-004. No per-frame rebuild:
/// the grid is static for the run.
/// </summary>
public partial class GridRenderer : Node3D
{
    private static readonly Color TileColor = new(0.13f, 0.16f, 0.12f);
    // BUG-04 (QA loop 2, TC-06 d): the old Lane (0.22,0.20,0.14) is the
    // dimmest non-soil kind and R-dominant against G-lean soil — lane_east
    // fog-on diff measured 5.0 < 8 (rig alone: 8.0 fog-off × 0.91 fog
    // transmittance × AgX shoulder compression at the fog-raised luminance).
    // Lifted to (0.34,0.26,0.16): R−Tile R = 0.21, G−Tile G = 0.10 →
    // linear lane−soil diff 0.373 R (vs 0.16 old), ×0.5 tint ×0.91 fog →
    // expected fog-on diff ≈ 9–12/255, fog-off floor ≈ 12–13 ≥ 8.
    private static readonly Color LaneColor = new(0.34f, 0.26f, 0.16f);
    // BUG-06 (QA loop 2, TC-07 d2): the old (0.55,0.25,0.20) vent (linear R
    // 0.976, Rec.709 lum ≈ 0.31) made the base contact ring 62.3/255 BRIGHTER
    // than soil fog-on — the ember-glow/warm-fog haze band (196,156,107).
    // Darkened to (0.22,0.12,0.08): linear R 0.445, Rec.709 lum ≈ 0.138 ≤
    // soil's ≈ 0.148 and below the glow bloom band → the ring lands on a
    // ≤ soil baseline (paired with SSAO 20/3.0 contact darkening, Boot.cs):
    // expected ring ≈ 88–96 vs soil 98.7 fog-on, ≈ 66–72 vs 74.8 fog-off
    // (−2 floor). Ember R-domination kept: albedo R−G = 0.10 → lit R−G ≈
    // 0.235 linear → encoded ≈ +20 ≥ 8 (TC-07 a).
    private static readonly Color VentColor = new(0.22f, 0.12f, 0.08f);
    // BUG-03 (QA loop 1, AC 3) + BUG-07 (QA loop 2, TC-07 e): the G-dominant
    // albedos rendered R-dominant on screen — loop 1's lift (G/R 2.06/1.88)
    // still fails the shipped frame: heartwood G−R = −2 fog-on (fog-off +10)
    // and root G−R = −21 fog-on / −11 fog-off. Causes: the warm fog haze at
    // energy 2.0 (yellow-shifted by AgX) flips heartwood, and root never wins
    // even fog-off against the R-biased rig + the warm band-1 soil tint.
    // Lifted: Heartwood (0.30,0.72,0.26) G/R = 2.4, RootNode (0.26,0.55,0.28)
    // G/R = 2.12 (pins ≥ 2.3/≥ 2.0), paired with the R-cooled rig (ambient R
    // 0.75, key R 0.90 — Boot.cs) and thin fog (energy 1.0/density 4e-5).
    // Rec.709 luminances: heartwood ≈ 0.60 (vs old 0.58), root ≈ 0.44 (vs old
    // 0.39) — root-lum ≥ soil+5 kept (loop-2 delta 21.3, lifts further).
    // Expected on-screen margins: heartwood fog-on G−R ≈ +8–9 ≥ +6, root
    // ≈ +7–9 ≥ +3 (fog-off floors ≈ +13–14 / +12–16).
    private static readonly Color RootNodeColor = new(0.26f, 0.55f, 0.28f);
    private static readonly Color HeartwoodColor = new(0.30f, 0.72f, 0.26f);

    // Plan Risk 8 (z-fighting): explicit monotonic y-offsets — ground box
    // top faces at y = 0 (boxes extrude downward), feature markers lifted
    // above them; SoilTintView (+2) and RotTileView (+3) layer above.
    private const float MarkerLift = 1f;

    // BUG-02 (QA loop 1, AC 2) + BUG-05 (QA loop 2, TC-07 d): SSAO measured
    // 0.0 seam darkening because all tile tops were coplanar (uniform BoxMesh
    // extrusion, no gaps) — an interior seam has no crease for SSAO to darken.
    // The ground BoxMesh is inset by this much per axis (TileSizePx − SeamGap
    // per side pair), so adjacent tiles leave a real crease/gap at every seam.
    // BUG-05: loop 2 measured the 4-unit gap (≈ 1.6 px on screen) darkening
    // only 1.8 < 2 — the seam row (131,88,41) is barely darker than the lit
    // top face (133,91,44) because the narrow gap reveals ambient-lit box
    // sides + fog haze. Widened to 8f (≈ 3.1 px — the 3×3 seam patch is then
    // mostly void), paired with SSAO radius 20/intensity 3.0 (Boot.cs, BUG-06)
    // darkening the gap walls: expected seam delta ≈ 4–10 ≥ 2 at row and
    // column seams. The extrusion-depth / BoxCenterWorld / fat-AABB pins are
    // untouched (the inset is X/Z only; top faces stay at y = 0).
    private const float SeamGap = 8f;

    // BUG-08 (QA loop 3, TC-07 d) + BUG-09 (TC-07 d2): dark void slab under the
    // grid. The 8f SeamGap x-slot at 40° camera elevation lets ~59% of view rays
    // leak out the bottom of the 16-unit extrusion (the yaw-10° x drift over the
    // descent is only ≈ 3.3 < slot width 8) — with no floor they rendered the
    // fog-dimmed background through the slot: column seams +35.1/+35.6/+31.7
    // BRIGHTER than tile centres (≈ 95), because the ±X gap walls get zero key
    // (light travels purely in YZ) and the only bright thing left is sky. The
    // vent_east ring probes (tile (23,8) = LAST column) sit on the grid-edge gap
    // + off-grid void, which read raw background fog-on (+39.8 over soil 95.7) /
    // +0.6 fog-off (needs ≤ −2). Fix: one dark BoxMesh slab whose top face sits
    // 0.25 below the extrusion bottoms (y = −(ExtrusionDepth + 0.25)), spanning
    // grid + VoidMargin on every side — seam slots, grid-edge gaps and the
    // off-grid ring band all reveal the slab, not sky. VoidMargin 96: covers the
    // ~20–40-unit off-grid band with headroom while staying clear of the
    // screen-corner bg rays (ground footprint ≈ (−351,−260) per QA calibration —
    // bg (5,5) stays warm). Row seams are untouched by design: every z-slot ray
    // hits the south tile's key-lit north face within descent ≤ 6.8 < slab depth,
    // keeping the passing −2.6/−2.9. Slab Rec.709 luminance ≈ 0.048 ≈ 0.32× Tile
    // (0.151) → expected column seam patch ≈ 40–70 (delta ≈ −25..−55 ≤ −2),
    // vent_east ring ≈ 40–55 fog-on (≤ soil − 2 = 93.7) / ≈ 28–35 fog-off (≤ 86.2).
    private const float VoidMargin = 96f;
    private static readonly Color VoidColor = new(0.045f, 0.05f, 0.04f);

    // Godot 4.8 MultiMeshInstance3D traps found by the cycle-6 GUI run:
    //  - TransformFormat defaults to Transform2D — SetInstanceTransform with a
    //    Transform3D errors until it is switched to Transform3D.
    //  - UseColors can only be toggled while InstanceCount == 0.
    //  - Instance colors (UseColors + SetInstanceColor) are ignored by the
    //    renderer in Transform3D format (readback is correct, draw is uniform).
    //  - An Unshaded MaterialOverride on a MultiMeshInstance3D draws nothing.
    // Workaround: one MultiMesh per feature kind with the kind color baked
    // into a lit StandardMaterial3D albedo. VIS-003-environment-repin cycle 3
    // (AC 3): AmbientCompensation re-derived against the warm Eternal-Summer
    // rig — Boot now supplies ambient (1.0 energy, warm (0.85,0.62,0.38)) +
    // angled KeyLight (energy 1.25, N·L ≈ 0.82 on top faces) + straight-down
    // FillLight (energy 0.35): top-face budget ≈ ambient 0.62G + key ≈ 0.82G +
    // fill ≈ 0.32 ≈ 1.76×albedo at compensation 1.0, vs the old navy rig's
    // 1.5×(0.38+1.25) = 2.44×albedo → 1.0 = no compensation, no
    // double-brightening (worklog decision record). Marker separation kept:
    // Vent R 0.22 vs Tile R 0.13 (1.7×, BUG-06 darkening — the vent reads
    // via R-domination + SSAO contact ring, not brightness); max albedo
    // 0.72×1.0 = 0.72 in range.
    private const float AmbientCompensation = 1.0f;

    /// <summary>Build the static ground mesh from a loaded map (once — Setup).</summary>
    public void Setup(MapGrid grid)
    {
        GridFeatureLayout layout = BuildLayout(grid);
        IReadOnlyList<GridMeshLayout.GridMeshCell> cells = GridMeshLayout.Build(layout);

        // M3a-007-25d Cycle 3 (AC 2): two meshes — ground kinds (Base/Lane)
        // render as extruded boxes (BoxMesh is centered: (TileSizePx − SeamGap)
        // × ExtrusionDepth × (TileSizePx − SeamGap), top face at y = 0; the
        // SeamGap inset opens a real crease at every seam — BUG-02); marker
        // kinds keep the flat quad.
        BoxMesh box = new() { Size = new Vector3(ViewMath.TileSizePx - SeamGap, GridMeshLayout.ExtrusionDepth, ViewMath.TileSizePx - SeamGap) };
        QuadMesh quad = new() { Size = new Vector2(ViewMath.TileSizePx, ViewMath.TileSizePx) };

        // Group cells by feature kind — one MultiMeshInstance3D per kind.
        Dictionary<GridMeshLayout.TileFeatureKind, List<GridMeshLayout.GridMeshCell>> byKind = new();
        foreach (GridMeshLayout.GridMeshCell cell in cells)
        {
            if (!byKind.TryGetValue(cell.Kind, out List<GridMeshLayout.GridMeshCell>? kindCells))
                byKind[cell.Kind] = kindCells = new List<GridMeshLayout.GridMeshCell>();
            kindCells.Add(cell);
        }

        foreach ((GridMeshLayout.TileFeatureKind kind, List<GridMeshLayout.GridMeshCell> kindCells) in byKind)
        {
            (Color color, float lift, float scale) = MarkerFor(kind);
            bool markerKind = kind is GridMeshLayout.TileFeatureKind.Vent
                or GridMeshLayout.TileFeatureKind.RootNode
                or GridMeshLayout.TileFeatureKind.Heartwood;
            StandardMaterial3D material = new()
            {
                AlbedoColor = new Color(color.R * AmbientCompensation, color.G * AmbientCompensation, color.B * AmbientCompensation, 1f),
            };
            MultiMesh multimesh = new()
            {
                Mesh = markerKind ? quad : box,
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                InstanceCount = kindCells.Count,
            };
            for (int i = 0; i < kindCells.Count; i++)
                multimesh.SetInstanceTransform(i, markerKind
                    ? GroundTransform(kindCells[i].Tile, lift, scale)
                    : BoxTransform(kindCells[i].Tile));

            MultiMeshInstance3D instance = new()
            {
                Name = $"Ground_{kind}",
                Multimesh = multimesh,
                MaterialOverride = material,
            };
            AddChild(instance);
            // Cycle 6 GUI fix + M3a-007-25d Cycle 3 re-derivation: the flat
            // instance transforms give a degenerate (y-thickness ~0) MultiMesh
            // AABB, which the pitched ortho frustum culls by view-depth
            // mid-map; a fat custom AABB keeps the whole grid in the frustum.
            // Boxes span y ∈ [−ExtrusionDepth, 0]; min.Y = −(ExtrusionDepth +
            // 64) = −80 keeps the old fat margin below the boxes (golden:
            // min (−64, −80, −64), size (1664, 144, 1152)).
            multimesh.CustomAabb = new Aabb(
                new Vector3(-64f, -80f, -64f),
                new Vector3(layout.Width * ViewMath.TileSizePx + 128f, GridMeshLayout.ExtrusionDepth + 128f, layout.Height * ViewMath.TileSizePx + 128f));
        }

        // BUG-08/BUG-09: dark void slab — catches every ray that leaks out the
        // bottom of the extrusion (column seam slots), the grid-edge gaps and
        // the off-grid band around vent_east (tile (23,8) = last column).
        // BoxMesh, not PlaneMesh: a real thickness keeps the pitched ortho
        // frustum from culling a flat AABB (Cycle 6 trap). Top face 0.25 below
        // the box bottoms (y = −16.25) — no z-fighting with the down-facing box
        // bottoms, and SSAO 20/3.0 adds the crease darkening at the slab edges.
        float gridW = layout.Width * ViewMath.TileSizePx;
        float gridH = layout.Height * ViewMath.TileSizePx;
        BoxMesh voidSlab = new()
        {
            Size = new Vector3(gridW + 2f * VoidMargin, GridMeshLayout.ExtrusionDepth, gridH + 2f * VoidMargin),
        };
        StandardMaterial3D voidMaterial = new()
        {
            AlbedoColor = new Color(VoidColor.R * AmbientCompensation, VoidColor.G * AmbientCompensation, VoidColor.B * AmbientCompensation, 1f),
        };
        MeshInstance3D slabNode = new()
        {
            Name = "GroundVoid",
            Mesh = voidSlab,
            MaterialOverride = voidMaterial,
            Position = new Vector3(gridW / 2f, -GridMeshLayout.ExtrusionDepth - 0.25f - GridMeshLayout.ExtrusionDepth / 2f, gridH / 2f),
        };
        AddChild(slabNode);
    }

    /// <summary>Pure layout extraction — the tested part (Cycle 6).</summary>
    public static GridFeatureLayout BuildLayout(MapGrid grid)
    {
        HashSet<Vec2i> laneTiles = new();
        foreach (Lane lane in grid.Lanes)
            foreach (Vec2i tile in lane.Path)
                laneTiles.Add(tile);

        List<Vec2i> rootNodes = new(grid.RootNodes.Count);
        foreach (RootNode node in grid.RootNodes)
            rootNodes.Add(node.Tile);

        return new GridFeatureLayout
        {
            Width = grid.Width,
            Height = grid.Height,
            Vents = grid.Vents,
            RootNodes = rootNodes,
            Heartwood = grid.Heartwood,
            LaneTiles = new List<Vec2i>(laneTiles),
        };
    }

    /// <summary>Per-kind marker color/lift/scale (old _Draw constants kept:
    /// vent 0.8-tile square, root-node 0.6-tile disc, Heartwood 0.9-tile
    /// disc; feature kinds lift above the base ground layer).</summary>
    private static (Color Color, float Lift, float Scale) MarkerFor(GridMeshLayout.TileFeatureKind kind) => kind switch
    {
        GridMeshLayout.TileFeatureKind.Lane => (LaneColor, 0f, 1f),
        GridMeshLayout.TileFeatureKind.Vent => (VentColor, MarkerLift, 0.8f),
        GridMeshLayout.TileFeatureKind.RootNode => (RootNodeColor, MarkerLift, 0.6f),
        GridMeshLayout.TileFeatureKind.Heartwood => (HeartwoodColor, MarkerLift, 0.9f),
        _ => (TileColor, 0f, 1f),
    };

    /// <summary>
    /// Tile transform for an extruded ground box (M3a-007-25d Cycle 3):
    /// BoxMesh axes align with world (no rotation), so identity basis —
    /// BoxMesh is already TileSize × ExtrusionDepth × TileSize — with origin
    /// at <see cref="GridMeshLayout.BoxCenterWorld"/> (tile center, Y =
    /// −ExtrusionDepth/2): the box spans y ∈ [−ExtrusionDepth, 0], top face
    /// exactly at y = 0.
    /// </summary>
    private static Transform3D BoxTransform(Vec2i tile) =>
        new Transform3D(Basis.Identity, GridMeshLayout.BoxCenterWorld(tile));

    /// <summary>
    /// Tile transform for a flat marker quad (Vent/RootNode/Heartwood —
    /// markers keep the flat-quad build in M3a-007-25d Cycle 3): quad
    /// rotated −90° about X so it lies flat on XZ facing up (local X→world
    /// X, local Y→world −Z, local Z→world +Y), centered at the tile center,
    /// lifted by <paramref name="lift"/> and uniformly scaled.
    /// </summary>
    private static Transform3D GroundTransform(Vec2i tile, float lift, float scale)
    {
        Vector3 origin = ViewMath.TileCenterWorld(tile);
        origin.Y = lift;
        Basis basis = new(
            new Vector3(scale, 0f, 0f),
            new Vector3(0f, 0f, -scale),
            new Vector3(0f, scale, 0f));
        return new Transform3D(basis, origin);
    }
}