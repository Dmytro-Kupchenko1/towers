using System.Collections.Generic;
using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Node2D wrapper around the pure <see cref="ViewSync"/> core (ARCHITECTURE
/// §2 View/ViewSync.cs): on first sync of a view, creates its Node2D once
/// (AddChild); afterwards only sets Node.Position = RenderPosition. The
/// steady-state path allocates nothing (dictionary iteration + position set;
/// Node2D creation happens once per enemy spawn). M1-004 Cycle 9 extends the
/// wrapper to organism / corpse-pile / projectile views.
/// </summary>
public partial class ViewSyncNode : Node2D
{
    private readonly ViewSync _viewSync = new();

    /// <summary>The headless-testable sync core (tests drive this directly).</summary>
    public ViewSync ViewSyncCore => _viewSync;

    /// <summary>Sync views to the sim and apply positions to the scene tree.</summary>
    public void SyncViews(Bloomfall.Sim.Run run)
    {
        _viewSync.Sync(run);

        // Detach nodes of released (leaked/consumed) enemies for reuse.
        foreach (EnemyView released in _viewSync.Released)
        {
            if (released.Node is not null)
            {
                RemoveChild(released.Node);
                released.Node = null;
            }
        }

        foreach (KeyValuePair<int, EnemyView> pair in _viewSync.Views)
        {
            EnemyView view = pair.Value;
            if (view.Node is null)
            {
                EnemyViewNode node = new() { SpriteKey = view.SpriteKey };
                AddChild(node);
                view.Node = node;
            }
            view.Node.Position = view.RenderPosition;
        }

        // M1-004 Cycle 9: organism views — bottom-center anchored at the tile
        // center (96×96 sprite cells, story-plan D4).
        foreach (OrganismView released in _viewSync.ReleasedOrganisms)
        {
            if (released.Node is not null)
            {
                RemoveChild(released.Node);
                released.Node = null;
            }
        }
        foreach (KeyValuePair<Vec2i, OrganismView> pair in _viewSync.Organisms)
        {
            OrganismView view = pair.Value;
            if (view.Node is null)
            {
                OrganismViewNode node = new()
                {
                    FrameId = view.FrameId,
                    GrowthStage = view.GrowthStage,
                    Position = ViewMath.TileCenter(view.Tile),
                };
                AddChild(node);
                view.Node = node;
            }
            view.Node.Position = ViewMath.TileCenter(view.Tile);
        }

        // Corpse piles — placeholder mound scaled by merged member count.
        foreach (CorpsePileView released in _viewSync.ReleasedPiles)
        {
            if (released.Node is not null)
            {
                RemoveChild(released.Node);
                released.Node = null;
            }
        }
        foreach (KeyValuePair<Vec2i, CorpsePileView> pair in _viewSync.CorpsePiles)
        {
            CorpsePileView view = pair.Value;
            if (view.Node is null)
            {
                CorpsePileViewNode node = new() { Position = ViewMath.TileCenter(view.Tile) };
                AddChild(node);
                view.Node = node;
            }
            CorpsePileViewNode pileNode = (CorpsePileViewNode)view.Node;
            pileNode.Members = view.Members;
            view.Node.Position = ViewMath.TileCenter(view.Tile);
        }

        // Projectiles — dot advanced from the origin tile toward the target
        // enemy's interpolated render position by Travelled (tiles).
        foreach (ProjectileView released in _viewSync.ReleasedProjectiles)
        {
            if (released.Node is not null)
            {
                RemoveChild(released.Node);
                released.Node = null;
            }
        }
        foreach (KeyValuePair<int, ProjectileView> pair in _viewSync.Projectiles)
        {
            ProjectileView view = pair.Value;
            if (view.Node is null)
            {
                ProjectileViewNode node = new();
                AddChild(node);
                view.Node = node;
            }
            Vector2 from = ViewMath.TileCenter(view.OriginTile);
            Vector2 to = from;
            if (_viewSync.Views.TryGetValue(view.TargetEnemyId, out EnemyView? target))
                to = target.RenderPosition;
            Vector2 dir = to - from;
            float dist = dir.Length();
            float travelledPx = (float)(view.Travelled * ViewMath.TileSizePx);
            view.Node.Position = dist > 0f
                ? from + dir / dist * System.MathF.Min(travelledPx, dist)
                : from;
        }
    }
}

/// <summary>
/// Visual for a pooled enemy view: the cut Cinderling sprite when present
/// (M1-004 Cycle 7/9), falling back to the M0 ember dot with a dark outline
/// (enemies.json carries no color field yet; guarded load per Risk 5).
/// </summary>
public partial class EnemyViewNode : Node2D
{
    /// <summary>Enemy table id (data/enemies.json) for the texture lookup.</summary>
    public string SpriteKey = "";

    public override void _Draw()
    {
        Texture2D? texture = SpriteTextures.Get("enemy", SpriteKey, 0);
        if (texture is not null)
        {
            // 96×96 cell, bottom-center anchored at the node position.
            DrawTexture(texture, new Vector2(-48f, -96f), Colors.White);
            return;
        }
        DrawRect(new Rect2(-8, -8, 16, 16), new Color(0.85f, 0.35f, 0.2f));
        DrawRect(new Rect2(-8, -8, 16, 16), new Color(0.45f, 0.12f, 0.06f), false, 2f);
    }
}

/// <summary>
/// Visual for a planted organism (M1-004 Cycle 4/9): the frame sprite from
/// SpriteRegistry (e.g. bulb_s0), bottom-center anchored at the tile center;
/// guarded fallback rect when the sprite is missing (Risk 5).
/// </summary>
public partial class OrganismViewNode : Node2D
{
    public string FrameId = "";
    public int GrowthStage;

    public override void _Draw()
    {
        Texture2D? texture = SpriteTextures.Get("frame", FrameId, GrowthStage);
        if (texture is not null)
        {
            DrawTexture(texture, new Vector2(-48f, -96f), Colors.White);
            return;
        }
        DrawRect(new Rect2(-24, -48, 48, 48), new Color(0.35f, 0.6f, 0.3f));
        DrawRect(new Rect2(-24, -48, 48, 48), new Color(0.15f, 0.35f, 0.15f), false, 2f);
    }
}

/// <summary>
/// Visual for a corpse pile (M1-004 Cycle 5/9): placeholder mound scaled by
/// the merged member count (no pile sprite cut in Cycle 7 — frames + enemies
/// only). Bottom-center anchored at the tile center.
/// </summary>
public partial class CorpsePileViewNode : Node2D
{
    public int Members;

    public override void _Draw()
    {
        // Mound grows with the merged count, capped so 6 members stay on-tile.
        float scale = System.MathF.Min(2f, 0.6f + 0.25f * Members);
        float half = 24f * scale;
        DrawRect(new Rect2(-half, -half, half * 2f, half), new Color(0.45f, 0.35f, 0.2f));
        DrawRect(new Rect2(-half, -half, half * 2f, half), new Color(0.25f, 0.18f, 0.1f), false, 2f);
    }
}

/// <summary>
/// Visual for an in-flight projectile (M1-004 Cycle 6/9): a small thorn-green
/// dot; position is advanced by the wrapper from Travelled toward the target.
/// </summary>
public partial class ProjectileViewNode : Node2D
{
    public override void _Draw()
    {
        DrawRect(new Rect2(-4, -4, 8, 8), new Color(0.6f, 0.75f, 0.3f));
        DrawRect(new Rect2(-4, -4, 8, 8), new Color(0.3f, 0.4f, 0.12f), false, 1.5f);
    }
}