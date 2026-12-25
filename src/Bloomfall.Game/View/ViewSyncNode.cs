using System.Collections.Generic;
using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Node3D wrapper around the pure <see cref="ViewSync"/> core (ARCHITECTURE
/// §2 View/ViewSync.cs): on first sync of a view, creates its Node3D once
/// (AddChild); afterwards only sets Node.Position (Vector3, XZ ground plane).
/// The steady-state path allocates nothing (dictionary iteration + position
/// set; Node3D creation happens once per enemy spawn). M3a-003-25d Cycle 4
/// (D3): entity views are 3D — enemies lift RenderPosition (tile-plane px,
/// still Vector2 in the pure core) onto the ground plane via
/// <see cref="ViewMath.WorldFromTilePx"/>, organisms/piles anchor at
/// <see cref="ViewMath.TileCenterWorld"/>, and 1 world unit = 1 legacy px
/// (<see cref="PixelsToUnits"/>).
/// </summary>
public partial class ViewSyncNode : Node3D
{
    /// <summary>
    /// D3 scale pin: 1 world unit = 1 legacy px (PixelsToUnits = 1) — the
    /// 64 px tile footprint and 96 px sprite cells are unchanged in 3D.
    /// </summary>
    public const float PixelsToUnits = 1f;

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
            // RenderPosition stays tile-plane px (pure core); lift to the
            // 3D ground plane (1 unit = 1 px, D3).
            view.Node.Position = ViewMath.WorldFromTilePx(view.RenderPosition);
        }

        // Organism views — bottom-center anchored at the tile center
        // (96×96 sprite cells, story-plan D4; SpriteQuadOffset lifts the
        // cell so its bottom edge sits on the ground plane).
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
                    Position = ViewMath.TileCenterWorld(view.Tile),
                };
                AddChild(node);
                view.Node = node;
            }
            // M3a-005 cycle 3 (AC 3 part 2): assign GrowthStage EVERY sync —
            // the sanctioned CorpsePileViewNode.Members mirror. The property's
            // setter re-picks the sprite child on stage change (the pure core
            // propagates the stage every sync — ViewSync.cs organism loop).
            OrganismViewNode organismNode = (OrganismViewNode)view.Node;
            organismNode.GrowthStage = view.GrowthStage;
            view.Node.Position = ViewMath.TileCenterWorld(view.Tile);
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
                CorpsePileViewNode node = new() { Position = ViewMath.TileCenterWorld(view.Tile) };
                AddChild(node);
                view.Node = node;
            }
            CorpsePileViewNode pileNode = (CorpsePileViewNode)view.Node;
            pileNode.Members = view.Members;
            view.Node.Position = ViewMath.TileCenterWorld(view.Tile);
        }

        // Projectiles — dot advanced from the origin tile toward the target
        // enemy's interpolated render position by Travelled (tiles), in
        // Vector3 ground-plane space.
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
            Vector3 from = ViewMath.TileCenterWorld(view.OriginTile);
            Vector3 to = from;
            if (_viewSync.Views.TryGetValue(view.TargetEnemyId, out EnemyView? target))
                to = ViewMath.WorldFromTilePx(target.RenderPosition);
            Vector3 dir = to - from;
            float dist = dir.Length();
            float travelledPx = (float)(view.Travelled * ViewMath.TileSizePx * PixelsToUnits);
            view.Node.Position = dist > 0f
                ? from + dir / dist * System.MathF.Min(travelledPx, dist)
                : from;
        }
    }

}

/// <summary>
/// QA-FAIL loop 1 (VIS-001 BUG-01/BUG-02 fix): shared sprite material for
/// the entity billboards (EnemyViewNode / OrganismViewNode Sprite3D children).
///
/// BUG-01: Sprite3D quads with the DEFAULT (opaque, priority-0) material lose
/// the opaque-pass sort/depth fight against the Ground_Lane MultiMesh box
/// batch in the row-8 (z≈544) region — the sprites are fully swallowed there
/// (forensic mask 0–3 px) and the ventN column sprites get their bottom rows
/// eaten. Transparency=Alpha moves the quads into the transparent pass, which
/// draws AFTER the opaque ground batches with a per-fragment depth test: the
/// sprite fragments sit in front of the lane boxes along the pitched ortho
/// rays, so the billboards render over the lanes (forensic: mask 973–4670 px
/// with lanes present).
///
/// BUG-02: the SoilTint quad is a priority-0 transparent material (alpha 0.5)
/// that blends 50/50 over anything drawn before it, washing the (16,14,20)
/// outline ring (L≈15) to L≈40–45 — just past the strict TC-06(f) L≤40 pin.
/// RenderPriority=10 sorts the sprites after the tint, so opaque ring pixels
/// blend over the tint+ground composite and stay at their own luminance.
///
/// Forensic evidence (two round harness runs, all seven layer-isolation
/// variants): PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/QF2-probe.log
/// (baseline vs prio0_ctrl visibility) and QF-probe.log (prio ring dark
/// 1442–2293 px vs baseline 0). The lit shading mode is unchanged (default):
/// a vertical billboard quad gets N·L = 0 from the straight-down NightLight,
/// so sprites keep their existing ambient-only read.
/// </summary>
internal static class ViewSpriteMaterial
{
    /// <summary>Transparent-pass priority: above the SoilTint quad (0).</summary>
    public const int RenderPriority = 10;

    /// <summary>Alpha-transparent sprite material bound to the given texture.</summary>
    public static StandardMaterial3D For(Texture2D texture) => new()
    {
        AlbedoTexture = texture,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        RenderPriority = RenderPriority,
    };
}

/// <summary>
/// Shared placeholder-quad builder for the entity view nodes (M3a-003-25d
/// Cycle 4): unshaded MeshInstance3D + QuadMesh with the node's fallback
/// color (M0-003 bug-1 invisible-view trap: a missing texture must still
/// draw). GodotSharp 4.8 QuadMesh default basis is vertical XY facing +Z —
/// toward the pitched camera — so the quad keeps the default orientation;
/// cull is disabled so it renders from either side. The bottom edge sits on
/// the ground plane (y = 0).
/// </summary>
internal static class ViewPlaceholders
{
    public static MeshInstance3D Quad(string name, float widthPx, float heightPx, Color color)
    {
        QuadMesh mesh = new() { Size = new Vector2(widthPx, heightPx) };
        StandardMaterial3D material = new()
        {
            AlbedoColor = color,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        return new MeshInstance3D
        {
            Name = name,
            Mesh = mesh,
            MaterialOverride = material,
            Position = new Vector3(0f, heightPx * 0.5f, 0f),
        };
    }
}

/// <summary>
/// Visual for a pooled enemy view: the cut Cinderling sprite as a YBillboard
/// Sprite3D when present (M3a-003-25d Cycle 4), falling back to the M0 ember
/// dot as an unshaded placeholder quad (enemies.json carries no color field
/// yet; guarded load per Risk 5).
/// </summary>
public partial class EnemyViewNode : Node3D
{
    /// <summary>Enemy table id (data/enemies.json) for the texture lookup.</summary>
    public string SpriteKey = "";

    public override void _Ready()
    {
        Texture2D? texture = SpriteTextures.Get("enemy", SpriteKey, 0);
        if (texture is not null)
        {
            // 96×96 cell, bottom-center anchored at the node position.
            // BillboardMode.YBillboard semantics — the sprite quad faces the
            // camera around the Y axis (GodotSharp 4.8 API name:
            // BaseMaterial3D.BillboardModeEnum.FixedY on Sprite3D.Billboard);
            // the cell is lifted by ViewMath.SpriteQuadOffset (0, 48, 0) so
            // its bottom edge sits on the ground plane (D3).
            // Sprite3D.PixelSize is WORLD UNITS PER TEXEL — a 96px cell over a
            // 96px texture is PixelSize 1 (setting it to 96 made the sprite
            // 9216 units wide: the cycle-6 screen-filling gray blob that hid
            // the north map half).
            Sprite3D sprite = new()
            {
                Texture = texture,
                Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
                PixelSize = ViewMath.SpriteCellPx / (float)texture.GetSize().X,
                Position = ViewMath.SpriteQuadOffset,
                // QA-FAIL loop 1 (BUG-01/BUG-02): transparent-pass material at
                // RenderPriority 10 — see ViewSpriteMaterial.
                MaterialOverride = ViewSpriteMaterial.For(texture),
            };
            AddChild(sprite);
            return;
        }
        // M0-003 bug-1 trap: a Sprite3D with a missing texture renders
        // nothing — the placeholder quad must draw (unshaded, vertical +Z
        // basis facing the camera; M1-004 ember-dot colors kept).
        AddChild(ViewPlaceholders.Quad("EnemyDot", 16f, 16f, new Color(0.85f, 0.35f, 0.2f)));
    }
}

/// <summary>
/// Visual for a planted organism (M1-004 Cycle 4/9; M3a-003-25d Cycle 4):
/// the frame sprite from SpriteRegistry (e.g. bulb_s0) as a YBillboard
/// Sprite3D, bottom-center anchored at the tile center; guarded placeholder
/// quad when the sprite is missing (Risk 5).
/// </summary>
public partial class OrganismViewNode : Node3D
{
    public string FrameId = "";

    private int _growthStage;
    private bool _ready;

    /// <summary>
    /// Growth stage (0–3); the sprite child re-picks when it changes
    /// (M3a-005 cycle 3, AC 3: renders _s{GrowthStage} and swaps on stage
    /// change). Change-detecting property mirroring CorpsePileViewNode.
    /// Members: SyncViews assigns it every sync. SyncViews' creation block
    /// sets it in the object initializer BEFORE AddChild, so the setter must
    /// no-op safely pre-_Ready (the _ready guard below); _Ready then picks
    /// with the correct stage, and later syncs hit the setter → re-pick.
    /// </summary>
    public int GrowthStage
    {
        get => _growthStage;
        set
        {
            if (_growthStage == value)
                return;
            _growthStage = value;
            if (_ready)
                ApplySprite();
        }
    }

    public override void _Ready()
    {
        _ready = true;
        ApplySprite();
    }

    /// <summary>
    /// Picks the frame sprite for the current (FrameId, GrowthStage) via
    /// SpriteTextures (D5: stage&gt;0 misses fall back to the s0 sheet with a
    /// warning) and swaps the child: Sprite3D on a hit, or the guarded
    /// placeholder quad on a miss (M0-003 bug-1: a missing texture must still
    /// draw).
    /// </summary>
    private void ApplySprite()
    {
        foreach (Node child in GetChildren())
            RemoveChild(child);

        Texture2D? texture = SpriteTextures.Get("frame", FrameId, GrowthStage);
        if (texture is not null)
        {
            // Same anchor as the enemy view: BillboardMode.YBillboard
            // (4.8 API: BaseMaterial3D.BillboardModeEnum.FixedY), SpriteQuadOffset
            // (0, 48, 0) lifts the 96×96 cell so its bottom edge sits on the
            // ground plane (D3). PixelSize is world units per texel (see
            // EnemyViewNode): 96 world units of cell over the texture width.
            Sprite3D sprite = new()
            {
                Texture = texture,
                Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
                PixelSize = ViewMath.SpriteCellPx / (float)texture.GetSize().X,
                Position = ViewMath.SpriteQuadOffset,
                // QA-FAIL loop 1 (BUG-01/BUG-02): transparent-pass material at
                // RenderPriority 10 — see ViewSpriteMaterial. The material is
                // rebuilt per stage swap (ApplySprite re-creates the child),
                // so the texture binding always matches the current sprite.
                MaterialOverride = ViewSpriteMaterial.For(texture),
            };
            AddChild(sprite);
            return;
        }
        // M0-003 bug-1 trap: placeholder quad must draw (unshaded, vertical
        // +Z basis; M1-004 sprout colors kept).
        AddChild(ViewPlaceholders.Quad("OrganismPlaceholder", 48f, 48f, new Color(0.35f, 0.6f, 0.3f)));
    }
}

/// <summary>
/// Visual for a corpse pile (M1-004 Cycle 5/9; M3a-003-25d Cycle 4):
/// placeholder mound scaled by the merged member count (no pile sprite cut
/// in M1 — M3a-005 boundary). Bottom-center anchored at the tile center.
/// </summary>
public partial class CorpsePileViewNode : Node3D
{
    private const float MoundHeightPx = 24f;

    private MeshInstance3D? _mound;
    private int _members;

    /// <summary>Merged member count; the mound scales with it (set every sync).</summary>
    public int Members
    {
        get => _members;
        set
        {
            if (_members == value)
                return;
            _members = value;
            ApplyMemberScale();
        }
    }

    public override void _Ready()
    {
        // Placeholder mound: vertical quad, bottom edge on the ground plane.
        _mound = ViewPlaceholders.Quad("Mound", 48f, MoundHeightPx, new Color(0.45f, 0.35f, 0.2f));
        AddChild(_mound);
        ApplyMemberScale();
    }

    /// <summary>Mound grows with the merged count, capped so 6 members stay on-tile.</summary>
    private void ApplyMemberScale()
    {
        if (_mound is null)
            return;
        float scale = System.MathF.Min(2f, 0.6f + 0.25f * Members);
        _mound.Scale = new Vector3(scale, scale, scale);
        // Keep the mound bottom on the ground plane after scaling.
        _mound.Position = new Vector3(0f, MoundHeightPx * 0.5f * scale, 0f);
    }
}

/// <summary>
/// Visual for an in-flight projectile (M1-004 Cycle 6/9; M3a-003-25d
/// Cycle 4): a small thorn-green 8 px dot (unshaded placeholder quad);
/// position is advanced by the wrapper from Travelled toward the target.
/// </summary>
public partial class ProjectileViewNode : Node3D
{
    public override void _Ready()
    {
        // M0-003 bug-1 trap: the placeholder MeshInstance3D quad (8 px thorn
        // dot) must draw — unshaded, vertical +Z basis facing the camera.
        AddChild(ViewPlaceholders.Quad("ThornDot", 8f, 8f, new Color(0.6f, 0.75f, 0.3f)));
    }
}