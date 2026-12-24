using System.Collections.Generic;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Game.View;

/// <summary>
/// Pure, headless-testable rot-decal layout (M3a-002 Cycle 5, AC 6): one decal
/// per distinct <see cref="RunState.RotTiles"/> tile — deduped, first-occurrence
/// order (one decal per tile, not one per RotTile entity). Zero Godot types
/// (ViewMath/GridRenderer pure-core pattern); read-only projection over sim
/// state, never writes RunState (ARCHITECTURE §9).
/// </summary>
public static class RotDecalLayout
{
    /// <summary>
    /// Project rot tiles to the decal tile set: one entry per distinct
    /// <see cref="RotTile.Tile"/>, first-occurrence order preserved.
    /// </summary>
    public static IReadOnlyList<Vec2i> Projection(IReadOnlyList<RotTile> rotTiles)
    {
        List<Vec2i> decals = new(rotTiles.Count);
        HashSet<Vec2i> seen = new();
        foreach (RotTile rot in rotTiles)
        {
            if (seen.Add(rot.Tile))
                decals.Add(rot.Tile);
        }
        return decals;
    }
}