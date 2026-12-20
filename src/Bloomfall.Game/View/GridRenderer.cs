using System;
using System.Collections.Generic;
using System.Linq;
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
/// Static grid renderer (ARCHITECTURE §2/§7): built once at setup — 64 px tile
/// quads with a subtle lane tint and vent/root-node/Heartwood markers.
/// Placeholder colors; production sprites are M1-004. No per-frame rebuild:
/// the grid is static for the run.
/// </summary>
public partial class GridRenderer : Node2D
{
    private static readonly Color TileColor = new(0.13f, 0.16f, 0.12f);
    private static readonly Color LaneColor = new(0.22f, 0.20f, 0.14f);
    private static readonly Color VentColor = new(0.55f, 0.25f, 0.20f);
    private static readonly Color RootNodeColor = new(0.30f, 0.42f, 0.25f);
    private static readonly Color HeartwoodColor = new(0.45f, 0.65f, 0.30f);

    private GridFeatureLayout? _layout;

    /// <summary>Build (or rebuild) the static layout from a loaded map.</summary>
    public void Setup(MapGrid grid) => _layout = BuildLayout(grid);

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

    public override void _Draw()
    {
        GridFeatureLayout? layout = _layout;
        if (layout is null)
            return;

        float size = ViewMath.TileSizePx;

        // Base tiles.
        for (int y = 0; y < layout.Height; y++)
        {
            for (int x = 0; x < layout.Width; x++)
            {
                Rect2 tile = new(x * size, y * size, size, size);
                bool lane = layout.LaneTiles.Contains(new Vec2i(x, y));
                DrawRect(tile, lane ? LaneColor : TileColor);
                DrawRect(tile, Colors.Black, false, 1f); // subtle grid lines (outline; filled ignores width)
            }
        }

        // Feature markers (placeholder quads, M1-004 replaces with sprites).
        foreach (Vec2i root in layout.RootNodes)
            DrawCircle(ViewMath.TileCenter(root), size * 0.30f, RootNodeColor);
        if (layout.Heartwood is not null)
            DrawCircle(ViewMath.TileCenter(layout.Heartwood.Tile), size * 0.45f, HeartwoodColor);
        foreach (Vent vent in layout.Vents)
            DrawRect(new Rect2(ViewMath.TileCenter(vent.Tile) - new Vector2(size * 0.4f, size * 0.4f),
                               new Vector2(size * 0.8f, size * 0.8f)), VentColor);
    }
}