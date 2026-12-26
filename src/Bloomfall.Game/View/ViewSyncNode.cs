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

    // VIS-004-juice-pass Cycle 2 (AC 1): anim time handed in by Boot each
    // frame (combat-gated there); drives the JuiceMath breathing idle on the
    // sprite children. Plain float — no per-frame allocation in the sync loop.
    private float _animTime;

    // VIS-004-juice-pass Cycle 3 (AC 2): previous anim-time sample, used to
    // derive the per-frame delta that advances the organism stage-swap pop
    // timers (cycle-1 orchestrator decision: SyncViews stays two-param —
    // the delta derives from the anim-time path, no third param). The anim
    // clock is combat-gated in Boot, so the pop freezes in Tending like the
    // sim. Plain floats — no per-frame allocation.
    private float _lastAnimTime;

    // VIS-004-juice-pass Cycle 4 (AC 3 + AC 7): wrapper-side death→pile morph
    // ghosts. Released enemies become transient ghosts (detached nodes —
    // ghosts NEVER touch any ViewPool, so TotalCreated stays flat) that
    // shrink/fade toward their last tile via the JuiceMath morph curves over
    // JuiceMath.MorphDurationSeconds. Kill-vs-leak is decided at release time
    // from _viewSync.CorpsePiles: deaths form corpse piles (Sim.cs:1420–1423)
    // → the ghost morphs into the pile (shrink toward the tile center while
    // the pile grows in); leaks are consumed WITHOUT a pile (Sim.cs:1108–1117)
    // → plain fade. Bounded (MaxMorphGhosts); deaths are sparse, so the
    // steady path (no ghosts) allocates nothing.
    private const int MaxMorphGhosts = 16;
    private readonly List<MorphGhost> _morphGhosts = new();

    /// <summary>The headless-testable sync core (tests drive this directly).</summary>
    public ViewSync ViewSyncCore => _viewSync;

    /// <summary>
    /// VIS-004-juice-pass Cycle 4 (AC 3): one transient death→pile morph
    /// ghost — a detached view node shrinking/fading toward its last tile.
    /// Wrapper-side only: ghosts are plain records holding the released
    /// enemy's node; they never enter any ViewPool (AC 7).
    /// </summary>
    private sealed class MorphGhost
    {
        /// <summary>The detached enemy view node (RemoveChild'd from this wrapper).</summary>
        public Node3D Node = null!;

        /// <summary>
        /// VIS-004-juice-pass Cycle 5 (AC 4): the released enemy's sim id —
        /// the released-projectile loop matches it to ride the ghost flash
        /// when the projectile's kill landed the target in this list.
        /// </summary>
        public int EnemyId;

        /// <summary>The released enemy's last tile (from its RenderPosition).</summary>
        public Vec2i Tile;

        /// <summary>Tile-center world position the pile-bound ghost shrinks toward.</summary>
        public Vector3 Target;

        /// <summary>True when a corpse pile exists at the tile (kill); false = leak.</summary>
        public bool FormedPile;

        /// <summary>Morph elapsed seconds; retires at JuiceMath.MorphDurationSeconds.</summary>
        public float Elapsed;
    }

    /// <summary>Sync views to the sim and apply positions to the scene tree.</summary>
    public void SyncViews(Bloomfall.Sim.Run run, float animTime)
    {
        // VIS-004-juice-pass Cycle 3 (AC 2): frame delta derived from the
        // combat-gated anim-time clock (cycle-1 orchestrator decision — the
        // two-param SyncViews(Run, float animTime) form stays). Clamped at 0
        // so a backwards/first sample can't run the pop timer negative.
        float popDelta = animTime - _lastAnimTime;
        if (popDelta < 0f)
            popDelta = 0f;
        _lastAnimTime = animTime;

        _animTime = animTime;
        _viewSync.Sync(run);

        // VIS-004-juice-pass Cycle 4 (AC 3): released enemies become morph
        // ghosts instead of vanishing — the detached node shrinks/fades toward
        // its last tile. Kill-vs-leak at release time: a corpse pile at the
        // released tile (deaths form piles, Sim.cs:1420–1423) marks the ghost
        // pile-bound; leaks are consumed WITHOUT a pile (Sim.cs:1108–1117) →
        // plain fade. The pure core releases the view record to the pool as
        // before — ghosts never touch any ViewPool (AC 7).
        foreach (EnemyView released in _viewSync.Released)
        {
            if (released.Node is not null)
            {
                Vec2i tile = ViewMath.TileFromWorld(released.RenderPosition);
                Node3D ghostNode = released.Node;
                RemoveChild(ghostNode);
                released.Node = null;
                // Bounded: cap the list and drop the oldest ghost (deaths are
                // sparse; this only fires in pathological bursts).
                if (_morphGhosts.Count >= MaxMorphGhosts)
                    _morphGhosts.RemoveAt(0);
                _morphGhosts.Add(new MorphGhost
                {
                    Node = ghostNode,
                    EnemyId = released.Id,
                    Tile = tile,
                    Target = ViewMath.TileCenterWorld(tile),
                    FormedPile = _viewSync.CorpsePiles.ContainsKey(tile),
                    Elapsed = 0f,
                });
            }
        }

        // VIS-004-juice-pass Cycle 4 (AC 3): advance the morph ghosts by the
        // same anim-time-derived delta as the pop timers (the anim clock is
        // combat-gated in Boot — Tending freezes the morph too). Expired
        // ghosts are freed and retired; pile-bound ghosts shrink toward the
        // tile center (GhostScale/MorphT) while fading, leak ghosts plain-fade
        // (GhostAlpha only). No ghosts on the steady path → no per-frame alloc.
        for (int i = _morphGhosts.Count - 1; i >= 0; i--)
        {
            MorphGhost ghost = _morphGhosts[i];
            ghost.Elapsed += popDelta;
            float t = ghost.Elapsed / JuiceMath.MorphDurationSeconds;
            if (t >= 1f)
            {
                ghost.Node.QueueFree();
                _morphGhosts.RemoveAt(i);
                continue;
            }
            float eased = JuiceMath.MorphT(t);
            float alpha = JuiceMath.GhostAlpha(t);
            // VIS-004-juice-pass Cycle 5 (AC 4): advance the hit-flash timer
            // on the ghost's enemy node — a projectile kill kicked it in the
            // released-projectile loop below, so the white pulse rides the
            // ghost before the fade (same anim-time-derived delta).
            ((EnemyViewNode)ghost.Node).AdvanceFlash(popDelta);
            if (ghost.FormedPile)
            {
                float scale = JuiceMath.GhostScale(t);
                Vector3 pos = ghost.Node.Position;
                ghost.Node.Position = pos + (ghost.Target - pos) * eased;
                ghost.Node.Scale = new Vector3(scale, scale, scale);
            }
            ApplyGhostFade(ghost.Node, alpha);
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
            // VIS-004-juice-pass Cycle 2 (AC 1): breathing idle — phase seed
            // from the enemy id (distinct seeds, no unison pulsing); the node
            // re-pins the sprite child's bottom edge on the ground plane
            // (placeholder-quad path scales the node instead).
            ((EnemyViewNode)view.Node).ApplyBreathing(
                JuiceMath.BreatheScale(_animTime, JuiceMath.PhaseSeed(view.Id)));
            // VIS-004-juice-pass Cycle 5 (AC 4): advance the hit-flash timer
            // by the anim-time-derived delta (the AdvancePop/AdvanceGrow
            // precedent — combat-gated in Boot, so the flash freezes in
            // Tending like the sim).
            ((EnemyViewNode)view.Node).AdvanceFlash(popDelta);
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
            // VIS-004-juice-pass Cycle 3 (AC 2): advance the stage-swap pop
            // timer (the GrowthStage setter resets it to 0 on a post-_Ready
            // stage change); ApplyBreathing composes breathe × PopScale at
            // the single application point.
            organismNode.AdvancePop(popDelta);
            // VIS-004-juice-pass Cycle 2 (AC 1): breathing idle — phase seed
            // from the tile coords (distinct per tile).
            organismNode.ApplyBreathing(
                JuiceMath.BreatheScale(_animTime, JuiceMath.PhaseSeed(view.Tile.X, view.Tile.Y)));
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
            // VIS-004-juice-pass Cycle 4 (AC 3): advance the first-appearance
            // grow-in tween (anim-time-derived delta, combat-gated in Boot);
            // the Members setter resets the timer when a pile forms/merges.
            pileNode.AdvanceGrow(popDelta);
            pileNode.Members = view.Members;
            view.Node.Position = ViewMath.TileCenterWorld(view.Tile);
        }

        // Projectiles — dot advanced from the origin tile toward the target
        // enemy's interpolated render position by Travelled (tiles), in
        // Vector3 ground-plane space.
        foreach (ProjectileView released in _viewSync.ReleasedProjectiles)
        {
            // VIS-004-juice-pass Cycle 5 (AC 4): on resolution, kick the hit
            // flash on the target enemy. Soloist copy shots fizzle with
            // TargetEnemyId == 0 → no flash. Alive target → flash its node;
            // already-released target (killed by this projectile): the enemy
            // release loop ran before this one, so the same-tick kill is
            // already in _morphGhosts — ride the ghost flash (white tint
            // before fade).
            if (released.TargetEnemyId != 0)
            {
                if (_viewSync.Views.TryGetValue(released.TargetEnemyId, out EnemyView? target)
                    && target.Node is not null)
                {
                    ((EnemyViewNode)target.Node).StartFlash();
                }
                else
                {
                    foreach (MorphGhost ghost in _morphGhosts)
                    {
                        if (ghost.EnemyId == released.TargetEnemyId)
                        {
                            ((EnemyViewNode)ghost.Node).StartFlash();
                            break;
                        }
                    }
                }
            }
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
            // VIS-004-juice-pass Cycle 5 (AC 4): tracer orientation + length.
            // Flight is on the XZ ground plane, so the yaw is atan2(dz, dx)
            // over the from→to direction; Godot Y-rotation is counter-clockwise
            // seen from +Y, so the node yaw is −TracerYaw to align the tracer
            // quad's local +X (its stretched width) with the flight direction.
            // Length is clamped to the travelled distance (TracerLength).
            JuiceMath.TracerTransform tracer = JuiceMath.Tracer(
                travelledPx, dist, from.X, from.Z, to.X, to.Z);
            view.Node.Rotation = new Vector3(0f, -tracer.YawRadians, 0f);
            ((ProjectileViewNode)view.Node).ApplyTracer(tracer.Length);
        }
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 4 (AC 3): fade a ghost node's children by
    /// modulating their material alpha — each sprite/placeholder owns its own
    /// ViewSpriteMaterial / unshaded material instance (rebuilt per child
    /// creation), so the mutation is per-node, not shared. Sprite3D billboards
    /// and MeshInstance3D placeholder quads fade the same way.
    /// </summary>
    private static void ApplyGhostFade(Node3D node, float alpha)
    {
        foreach (Node child in node.GetChildren())
        {
            StandardMaterial3D? material = child switch
            {
                Sprite3D sprite => sprite.MaterialOverride as StandardMaterial3D,
                MeshInstance3D mesh => mesh.MaterialOverride as StandardMaterial3D,
                _ => null,
            };
            if (material is null)
                continue;
            Color color = material.AlbedoColor;
            material.AlbedoColor = new Color(color.R, color.G, color.B, alpha);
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

    // VIS-004-juice-pass Cycle 2 (AC 1): the Sprite3D child when a texture
    // loaded (null on the placeholder-quad path — breathing then scales the
    // node itself).
    private Sprite3D? _sprite;

    // VIS-004-juice-pass Cycle 5 (AC 4): hit flash — elapsed-seconds timer,
    // defaulting to FlashDurationSeconds so FlashIntensity is neutral (0)
    // until kicked (the AdvancePop/AdvanceGrow precedent). Advanced in
    // SyncViews by the anim-time-derived delta.
    private float _flashElapsed = JuiceMath.FlashDurationSeconds;

    // VIS-004-juice-pass Cycle 5 (AC 4): cached modulate Color for the sprite
    // white pulse — mutated in place per frame (no per-frame allocation).
    private Color _flashColor = new(1f, 1f, 1f, 1f);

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
            _sprite = sprite;
            // VIS-004-juice-pass Cycle 3 (AC 5): the texture path returns
            // early (soloist.png EXISTS in res/sprites/enemies/), so the
            // soloist gray-organ overlay attaches before the return —
            // otherwise it would be skipped for every textured enemy.
            AddSoloistGrayOrgan();
            return;
        }
        AddSoloistGrayOrgan();
        // M0-003 bug-1 trap: a Sprite3D with a missing texture renders
        // nothing — the placeholder quad must draw (unshaded, vertical +Z
        // basis facing the camera; M1-004 ember-dot colors kept).
        AddChild(ViewPlaceholders.Quad("EnemyDot", 16f, 16f, new Color(0.85f, 0.35f, 0.2f)));
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 3 (AC 5, evaluator note): the Soloist carries
    /// a gray organ overlay. GRAY THORN PLACEHOLDER — swap for the real
    /// copied organ when M6-001 exposes the sim copy field (GDD App B wave 12).
    /// No thorn_s*.png frame art exists (M0-003 bug-1 trap: a Sprite3D bound
    /// to a missing texture renders nothing), so this is a ViewPlaceholders
    /// gray quad on the body at (0, 60, 0) — unshaded, vertical +Z basis.
    /// </summary>
    private void AddSoloistGrayOrgan()
    {
        if (SpriteKey == "soloist")
        {
            MeshInstance3D grayOrgan = ViewPlaceholders.Quad(
                "GrayOrgan", 24f, 24f, new Color(0.55f, 0.55f, 0.58f));
            grayOrgan.Position = new Vector3(0f, 60f, 0f);
            AddChild(grayOrgan);
        }
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 2 (AC 1): breathing idle scale. With a
    /// Sprite3D child: scale it and re-pin Position.Y = SpriteCellPx * 0.5f *
    /// breatheScale so the 96px cell's bottom edge stays on the ground plane
    /// (the child sits at SpriteQuadOffset = (0, SpriteCellPx/2, 0); scaling
    /// about the child origin would sink the bottom edge otherwise — the
    /// CorpsePileViewNode mound re-pin precedent). PixelSize is untouched:
    /// world units per texel (M3a-003 loop-1 trap). Placeholder-quad path:
    /// scale the node itself — the quad's bottom edge sits at the node
    /// origin, so uniform scaling keeps it on the ground plane.
    /// </summary>
    public void ApplyBreathing(float breatheScale)
    {
        if (_sprite is not null)
        {
            _sprite.Scale = new Vector3(breatheScale, breatheScale, breatheScale);
            _sprite.Position = new Vector3(0f, ViewMath.SpriteCellPx * 0.5f * breatheScale, 0f);
        }
        else
        {
            Scale = new Vector3(breatheScale, breatheScale, breatheScale);
        }
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 5 (AC 4): kick the hit flash — timer reset to
    /// 0 so FlashIntensity starts at 1 (full white pulse) and decays over
    /// JuiceMath.FlashDurationSeconds. The released-projectile loop calls this
    /// on target resolution (alive target node or morph ghost); soloist fizzle
    /// shots (TargetEnemyId == 0) never do.
    /// </summary>
    public void StartFlash()
    {
        _flashElapsed = 0f;
        ApplyFlash();
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 5 (AC 4): advance the hit-flash timer by the
    /// frame delta derived from Boot's combat-gated anim-time clock (the
    /// AdvancePop precedent — Tending freezes the flash like the sim). Stops
    /// at JuiceMath.FlashDurationSeconds — the flash is done and the modulate
    /// settles neutral. Plain float accumulate, no per-frame allocation.
    /// </summary>
    public void AdvanceFlash(float deltaSeconds)
    {
        if (_flashElapsed >= JuiceMath.FlashDurationSeconds)
            return;
        _flashElapsed += deltaSeconds;
        ApplyFlash();
    }

    /// <summary>
    /// Sprite Modulate white pulse via the cached Color field (mutated in
    /// place — no per-frame alloc): intensity 1 → 0 over FlashDurationSeconds;
    /// modulate values above 1 blow the sprite out toward white, decaying to
    /// neutral (1,1,1) as the flash ends. Placeholder-quad path (no Sprite3D
    /// child) has nothing to modulate — the flash is a no-op there.
    /// </summary>
    private void ApplyFlash()
    {
        if (_sprite is null)
            return;
        float intensity = JuiceMath.FlashIntensity(_flashElapsed);
        _flashColor.R = 1f + intensity;
        _flashColor.G = 1f + intensity;
        _flashColor.B = 1f + intensity;
        _sprite.Modulate = _flashColor;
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

    // VIS-004-juice-pass Cycle 2 (AC 1): the Sprite3D child when a frame
    // texture loaded (null on the placeholder-quad path — breathing then
    // scales the node itself). Re-picked by ApplySprite on stage swap.
    private Sprite3D? _sprite;

    // VIS-004-juice-pass Cycle 3 (AC 2): stage-swap pop timer in seconds —
    // reset to 0 by the GrowthStage setter's change-detect path (post-_Ready
    // only) and advanced by SyncViews via AdvancePop while below
    // JuiceMath.PopDurationSeconds. Defaults to the pop duration so no pop
    // plays before the first stage change (PopScale(1) = 1 → scale neutral).
    private float _popElapsed = JuiceMath.PopDurationSeconds;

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
            {
                // VIS-004-juice-pass Cycle 3 (AC 2): start the stage-swap pop
                // tween — timer reset only post-_Ready (the pre-_Ready no-op
                // guard above is kept; SyncViews' creation block assigns the
                // stage before AddChild, so pre-_Ready changes must not pop).
                _popElapsed = 0f;
                ApplySprite();
            }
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
            _sprite = sprite;
            return;
        }
        // M0-003 bug-1 trap: placeholder quad must draw (unshaded, vertical
        // +Z basis; M1-004 sprout colors kept).
        _sprite = null;
        AddChild(ViewPlaceholders.Quad("OrganismPlaceholder", 48f, 48f, new Color(0.35f, 0.6f, 0.3f)));
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 2 (AC 1) + Cycle 3 (AC 2): breathing idle
    /// scale composed with the stage-swap pop — breathe × PopScale at the
    /// ONE application point (no double-scale fight with the cycle-2
    /// breathing). With a Sprite3D child: scale it and re-pin
    /// Position.Y = SpriteCellPx * 0.5f * scale so the 96px cell's bottom
    /// edge stays on the ground plane (child sits at SpriteQuadOffset =
    /// (0, SpriteCellPx/2, 0); scaling about the child origin would sink
    /// the bottom edge otherwise). PixelSize is untouched: world units per
    /// texel (M3a-003 loop-1 trap). Placeholder-quad path: scale the node
    /// itself — the quad's bottom edge sits at the node origin.
    /// </summary>
    public void ApplyBreathing(float breatheScale)
    {
        // Cycle 3 (AC 2): pop is neutral (1) outside the tween window —
        // _popElapsed defaults to PopDurationSeconds until the GrowthStage
        // setter resets it on a stage change.
        float scale = breatheScale * JuiceMath.PopScale(_popElapsed / JuiceMath.PopDurationSeconds);
        if (_sprite is not null)
        {
            _sprite.Scale = new Vector3(scale, scale, scale);
            _sprite.Position = new Vector3(0f, ViewMath.SpriteCellPx * 0.5f * scale, 0f);
        }
        else
        {
            Scale = new Vector3(scale, scale, scale);
        }
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 3 (AC 2): advance the stage-swap pop timer
    /// by the frame delta derived from Boot's combat-gated anim-time clock
    /// (SyncViews passes it; Tending freezes it). Stops at
    /// JuiceMath.PopDurationSeconds — the pop is done and PopScale settles
    /// at 1. Plain float accumulate, no per-frame allocation.
    /// </summary>
    public void AdvancePop(float deltaSeconds)
    {
        if (_popElapsed < JuiceMath.PopDurationSeconds)
            _popElapsed += deltaSeconds;
    }
}

/// <summary>
/// Visual for a corpse pile (M1-004 Cycle 5/9; M3a-003-25d Cycle 4):
/// placeholder mound scaled by the merged member count (no pile sprite cut
/// in M1 — M3a-005 boundary). Bottom-center anchored at the tile center.
///
/// VIS-004-juice-pass Cycle 4 (AC 3): the mound is a STACK of three
/// placeholder quads (mesh stack — ARCH §4.1 sanctioned, no new art asset):
/// bottom ~56×16, mid ~40×14, top ~24×12, stacked bottom-up (the bottom
/// quad's bottom edge on the ground plane). The members-scale formula
/// MathF.Min(2f, 0.6f + 0.25f * Members) is KEPT per quad (the
/// ViewNodeBindingTests pin), composed with a grow-in tween on first
/// appearance: _growElapsed advances via SyncViews (anim-time delta) and is
/// scaled through JuiceMath.PileGrow; the Members setter (change-detect, the
/// sanctioned pattern) resets the timer when a pile forms or merges.
/// </summary>
public partial class CorpsePileViewNode : Node3D
{
    // Stack sizes per impl-plan Cycle 4: bottom ~56×16, mid ~40×14, top ~24×12.
    private const float BottomWidthPx = 56f;
    private const float BottomHeightPx = 16f;
    private const float MidWidthPx = 40f;
    private const float MidHeightPx = 14f;
    private const float TopWidthPx = 24f;
    private const float TopHeightPx = 12f;

    private MeshInstance3D? _bottom;
    private MeshInstance3D? _mid;
    private MeshInstance3D? _top;
    private int _members;

    // VIS-004-juice-pass Cycle 4 (AC 3): grow-in timer in seconds. Defaults to
    // the morph duration so no grow plays before the first appearance
    // (PileGrow(1) = 1 → scale neutral); the Members setter resets it to 0
    // when a pile forms/merges (setter-driven like Members itself).
    private float _growElapsed = JuiceMath.MorphDurationSeconds;

    /// <summary>Merged member count; the mound stack scales with it (set every sync).</summary>
    public int Members
    {
        get => _members;
        set
        {
            if (_members == value)
                return;
            _members = value;
            // First appearance (or a merge): start the grow-in tween.
            _growElapsed = 0f;
            ApplyMemberScale();
        }
    }

    public override void _Ready()
    {
        // Placeholder mound: a stack of three unshaded quads (ViewPlaceholders
        // default — vertical XY facing +Z toward the pitched camera, cull
        // disabled). Built as three EXPLICIT quads (bottom/mid/top), stacked
        // bottom-up by ApplyMemberScale; the bottom quad's bottom edge sits on
        // the ground plane.
        _bottom = ViewPlaceholders.Quad("MoundBottom", BottomWidthPx, BottomHeightPx, new Color(0.45f, 0.35f, 0.2f));
        _mid = ViewPlaceholders.Quad("MoundMid", MidWidthPx, MidHeightPx, new Color(0.42f, 0.32f, 0.18f));
        _top = ViewPlaceholders.Quad("MoundTop", TopWidthPx, TopHeightPx, new Color(0.38f, 0.29f, 0.16f));
        AddChild(_bottom);
        AddChild(_mid);
        AddChild(_top);
        ApplyMemberScale();
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 4 (AC 3): advance the grow-in timer by the
    /// frame delta (derived from Boot's combat-gated anim clock; SyncViews
    /// passes it — Tending freezes the grow like the sim) and re-apply the
    /// composed scale while the tween runs. Stops at
    /// JuiceMath.MorphDurationSeconds — PileGrow settles at 1. Plain float
    /// accumulate, no per-frame allocation.
    /// </summary>
    public void AdvanceGrow(float deltaSeconds)
    {
        if (_growElapsed >= JuiceMath.MorphDurationSeconds)
            return;
        _growElapsed += deltaSeconds;
        ApplyMemberScale();
    }

    /// <summary>
    /// Mound grows with the merged count, capped so 6 members stay on-tile —
    /// the members-scale formula is KEPT per quad (ViewNodeBindingTests pin)
    /// and composed with the first-appearance grow-in (JuiceMath.PileGrow).
    /// The three quads are stacked bottom-up: each quad's bottom edge sits on
    /// the quad below it (the bottom quad's edge on the ground plane).
    /// </summary>
    private void ApplyMemberScale()
    {
        if (_bottom is null || _mid is null || _top is null)
            return;
        float memberScale = System.MathF.Min(2f, 0.6f + 0.25f * Members);
        float grow = JuiceMath.PileGrow(_growElapsed / JuiceMath.MorphDurationSeconds);
        float scale = memberScale * grow;
        // Per-quad uniform scale about the quad center; the Position keeps the
        // stack bottom-up (ViewPlaceholders.Quad lifts each quad by half its
        // height, so the raw bottom edge is at the node origin before scaling).
        _bottom.Scale = new Vector3(scale, scale, scale);
        _bottom.Position = new Vector3(0f, BottomHeightPx * 0.5f * scale, 0f);
        _mid.Scale = new Vector3(scale, scale, scale);
        _mid.Position = new Vector3(0f, (BottomHeightPx + MidHeightPx * 0.5f) * scale, 0f);
        _top.Scale = new Vector3(scale, scale, scale);
        _top.Position = new Vector3(0f, (BottomHeightPx + MidHeightPx + TopHeightPx * 0.5f) * scale, 0f);
    }
}

/// <summary>
/// Visual for an in-flight projectile (M1-004 Cycle 6/9; M3a-003-25d
/// Cycle 4; VIS-004-juice-pass Cycle 5 AC 4): a stretched TRACER quad —
/// 8 px wide base, length driven by travel (ApplyTracer stretches it along
/// the flight direction; the wrapper's SyncViews loop sets the node's Y
/// rotation from JuiceMath.TracerYaw) — replacing the bare 8×8 thorn dot.
/// Transparent-pass material at ViewSpriteMaterial.RenderPriority (VIS-001
/// BUG-01/02 sort lesson — the tracer must beat the ground/tint sort).
/// </summary>
public partial class ProjectileViewNode : Node3D
{
    /// <summary>Tracer quad base width in px (8 px per the cycle pack).</summary>
    private const float TracerWidthPx = 8f;

    // VIS-004-juice-pass Cycle 5 (AC 4): the stretched tracer child; its X
    // scale is driven by the clamped travelled length (ApplyTracer).
    private MeshInstance3D? _tracerMesh;

    public override void _Ready()
    {
        // Stretched tracer quad: vertical +Z basis (ViewPlaceholders default —
        // facing the pitched camera), unshaded thorn-green, transparent pass
        // at RenderPriority 10 so it beats the ground/tint sort (VIS-001
        // BUG-01/02). The quad stretches along local X — the wrapper rotates
        // the node around Y so local +X follows the flight direction.
        QuadMesh mesh = new() { Size = new Vector2(TracerWidthPx, TracerWidthPx) };
        StandardMaterial3D material = new()
        {
            AlbedoColor = new Color(0.6f, 0.75f, 0.3f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            RenderPriority = ViewSpriteMaterial.RenderPriority,
        };
        _tracerMesh = new MeshInstance3D
        {
            Name = "Tracer",
            Mesh = mesh,
            MaterialOverride = material,
        };
        AddChild(_tracerMesh);
    }

    /// <summary>
    /// VIS-004-juice-pass Cycle 5 (AC 4): stretch the tracer along its local
    /// X by the clamped travelled length (JuiceMath.TracerLength output); the
    /// 8 px base width is the scale denominator. Length 0 → the bare 8 px dot.
    /// </summary>
    public void ApplyTracer(float lengthPx)
    {
        if (_tracerMesh is null)
            return;
        float stretch = System.MathF.Max(1f, lengthPx / TracerWidthPx);
        _tracerMesh.Scale = new Vector3(stretch, 1f, 1f);
    }
}