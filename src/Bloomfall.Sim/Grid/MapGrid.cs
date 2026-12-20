using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// Integer tile grid loaded from map JSON (ARCHITECTURE §3.2).
/// MVP Heartwood: flat, one ring of 8 Root Nodes, two lanes, 2 vents.
/// Designed for an optional z-axis (The Crown) — implemented flat for MVP.
/// </summary>
public sealed class MapGrid
{
    public int Width { get; }
    public int Height { get; }

    /// <summary>Wall set: branch segments grown/pruned + Maw tiles.</summary>
    public bool[,] Blocked { get; }

    public MapGrid(int width = 24, int height = 16)
    {
        Width = width;
        Height = height;
        Blocked = new bool[width, height];
    }

    public bool IsInside(Vec2i tile) =>
        tile.X >= 0 && tile.X < Width && tile.Y >= 0 && tile.Y < Height;
}