using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// One view per corpse pile (M1-004 Cycle 5, GDD §7.1 / M1-003 AC 6).
/// Pure data: pooled and reused by <see cref="ViewSync"/>, never per-frame
/// allocation. Keyed by tile — one pile per tile (merges happen sim-side).
/// The node wrapper scales the pile sprite by <see cref="Members"/>. Node
/// attachment is done by the node wrapper; headless tests keep it null.
/// </summary>
public sealed class CorpsePileView
{
    /// <summary>Tile the pile forms/merges at.</summary>
    public Vec2i Tile;

    /// <summary>Merged members count (passthrough from the sim pile).</summary>
    public int Members;

    /// <summary>Seconds since formation (passthrough from the sim pile).</summary>
    public double AgeSeconds;

    /// <summary>Scene-tree node, created once on first sync; null headless.</summary>
    public Node3D? Node;
}
