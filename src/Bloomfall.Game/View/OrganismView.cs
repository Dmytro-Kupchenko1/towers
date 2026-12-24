using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// One view per planted organism (M1-004 Cycle 4, ARCHITECTURE §2 View/).
/// Pure data: pooled and reused by <see cref="ViewSync"/>, never per-frame
/// allocation. Keyed by tile — one organism per tile (planting replaces the
/// tile's occupant). Node attachment is done by the node wrapper; headless
/// tests keep it null.
/// </summary>
public sealed class OrganismView
{
    /// <summary>Tile the organism is planted on.</summary>
    public Vec2i Tile;

    /// <summary>Frame id from data/frames.json (e.g. "bulb").</summary>
    public string FrameId = "";

    /// <summary>Growth stage from the sim organism (0 = Sprout in M1).</summary>
    public int GrowthStage;

    /// <summary>
    /// Sprite key for the node wrapper's texture lookup — the frame id plus
    /// stage suffix (e.g. "bulb_s0"), set on acquire/sync.
    /// </summary>
    public string SpriteKey = "";

    /// <summary>Scene-tree node, created once on first sync; null headless.</summary>
    public Node3D? Node;
}
