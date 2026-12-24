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
/// no overlaps; precedence is defensive). Zero Godot types — the MultiMesh
/// ground builder consumes it (ViewMath/GridFeatureLayout pure-core pattern).
/// </summary>
public static class GridMeshLayout
{
    public enum TileFeatureKind { Base, Lane, Vent, RootNode, Heartwood }

    public sealed record GridMeshCell(Vec2i Tile, TileFeatureKind Kind);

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
}

/// <summary>
/// Static 3D grid renderer (ARCHITECTURE §2/§7; M3a-003-25d Cycle 3, AC 4):
/// built once at setup as a single MultiMeshInstance3D — one quad instance
/// per tile at <see cref="ViewMath.TileCenterWorld"/> (ground y = 0),
/// per-instance color from the Tile/Lane/Vent/RootNode/Heartwood constants;
/// feature markers (Vent/RootNode/Heartwood) are lifted above the ground
/// layer and per-instance scaled (replaces the old _Draw circles/rects:
/// vent 0.8-tile square, root-node 0.6-tile disc, Heartwood 0.9-tile disc).
/// Placeholder colors; production sprites are M1-004. No per-frame rebuild:
/// the grid is static for the run.
/// </summary>
public partial class GridRenderer : Node3D
{
    private static readonly Color TileColor = new(0.13f, 0.16f, 0.12f);
    private static readonly Color LaneColor = new(0.22f, 0.20f, 0.14f);
    private static readonly Color VentColor = new(0.55f, 0.25f, 0.20f);
    private static readonly Color RootNodeColor = new(0.30f, 0.42f, 0.25f);
    private static readonly Color HeartwoodColor = new(0.45f, 0.65f, 0.30f);

    // Plan Risk 8 (z-fighting): explicit monotonic y-offsets — ground tiles
    // at y = 0, feature markers lifted above them; SoilTintView (+2) and
    // RotTileView (+3) layer above.
    private const float MarkerLift = 1f;

    // Godot 4.8 MultiMeshInstance3D traps found by the cycle-6 GUI run:
    //  - TransformFormat defaults to Transform2D — SetInstanceTransform with a
    //    Transform3D errors until it is switched to Transform3D.
    //  - UseColors can only be toggled while InstanceCount == 0.
    //  - Instance colors (UseColors + SetInstanceColor) are ignored by the
    //    renderer in Transform3D format (readback is correct, draw is uniform).
    //  - An Unshaded MaterialOverride on a MultiMeshInstance3D draws nothing.
    // Workaround: one MultiMesh per feature kind with the kind color baked
    // into a lit StandardMaterial3D albedo. M3a-003-25d loop-1 L1-B
    // (BUG-01 part 2): Boot now builds an explicit WorldEnvironment —
    // solid dark-night background + ambient light + a straight-down
    // DirectionalLight (energy 1.25 — tuned up from 1.0 for QA margin) — so
    // the +Y-facing ground quads read at (ambient + direct) × albedo; the
    // old ×3 compensation clamped Vent/Heartwood/RootNode at full brightness
    // and landed Ground_Base exactly on the engine-default clear color.
    // ≤ 1.5 keeps every marker color in range (0.65·1.5 = 0.975 max) and
    // restores soil↔lane contrast (view tuning;
    // the GDD pins no colors — identity/stability only).
    private const float AmbientCompensation = 1.5f;

    /// <summary>Build the static ground mesh from a loaded map (once — Setup).</summary>
    public void Setup(MapGrid grid)
    {
        GridFeatureLayout layout = BuildLayout(grid);
        IReadOnlyList<GridMeshLayout.GridMeshCell> cells = GridMeshLayout.Build(layout);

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
            StandardMaterial3D material = new()
            {
                AlbedoColor = new Color(color.R * AmbientCompensation, color.G * AmbientCompensation, color.B * AmbientCompensation, 1f),
            };
            MultiMesh multimesh = new()
            {
                Mesh = quad,
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                InstanceCount = kindCells.Count,
            };
            for (int i = 0; i < kindCells.Count; i++)
                multimesh.SetInstanceTransform(i, GroundTransform(kindCells[i].Tile, lift, scale));

            MultiMeshInstance3D instance = new()
            {
                Name = $"Ground_{kind}",
                Multimesh = multimesh,
                MaterialOverride = material,
            };
            AddChild(instance);
            // Cycle 6 GUI fix: the flat instance transforms give a degenerate
            // (y-thickness ~0) MultiMesh AABB, which the pitched ortho frustum
            // culls by view-depth mid-map; a fat custom AABB keeps the whole
            // grid in the frustum.
            multimesh.CustomAabb = new Aabb(
                new Vector3(-64f, -64f, -64f),
                new Vector3(layout.Width * ViewMath.TileSizePx + 128f, 128f, layout.Height * ViewMath.TileSizePx + 128f));
        }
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
    /// Tile transform for the ground plane: quad rotated −90° about X so it
    /// lies flat on XZ facing up (local X→world X, local Y→world −Z,
    /// local Z→world +Y), centered at the tile center, lifted by
    /// <paramref name="lift"/> and uniformly scaled.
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