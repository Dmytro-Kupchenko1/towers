using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// One view per sim enemy (ARCHITECTURE §2 View/ViewSync.cs). Pure data:
/// pooled and reused, never per-frame allocation. The node attachment is
/// done by <see cref="ViewSyncNode"/>; headless tests keep it null.
/// </summary>
public sealed class EnemyView
{
    /// <summary>Sim enemy id this view is bound to.</summary>
    public int Id;

    /// <summary>
    /// Sprite key for the node wrapper's texture lookup — the enemy table id
    /// (data/enemies.json, e.g. "cinderling"), set on acquire (M1-004 Cycle 3).
    /// </summary>
    public string SpriteKey = "";

    /// <summary>Interpolated world position in px (set every sync).</summary>
    public Vector2 RenderPosition;

    /// <summary>Scene-tree node, created once on first sync; null headless.</summary>
    public Node2D? Node;
}