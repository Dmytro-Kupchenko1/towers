using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-004-juice-pass Cycle 2 (AC 1): breathing idle + combat-gated anim
/// clock. Source-text pins against src/Bloomfall.Game/Scenes/Boot.cs and
/// src/Bloomfall.Game/View/ViewSyncNode.cs (ViewNodeBindingTests pattern —
/// read .cs as text, no Godot instantiation; Node3D crashes headless xunit).
/// RED at cycle start: Boot.cs has no _animTime clock and SyncViews takes no
/// anim time; ViewSyncNode.cs applies no JuiceMath breathing yet.
///
/// Cycle 3 (AC 2, AC 5): stage-swap pop tween on OrganismViewNode +
/// Soloist gray-organ overlay placeholder on EnemyViewNode (evaluator AC 5
/// note — explicit source pin; plus step 6b soloist screenshot).
///
/// Cycle 4 (AC 3, AC 7): death→pile morph — released enemies become
/// wrapper-side `_morphGhosts` (shrink/fade via JuiceMath curves toward the
/// tile; pile membership at the released tile → PileGrow, else plain fade as
/// the leak-without-pile fallback) + CorpsePileViewNode mound becomes a
/// >=3-quad stack with a grow-in tween (members-scale formula kept).
///
/// Cycle 5 (AC 4): projectile tracer + hit flash — ProjectileViewNode's child
/// becomes a stretched tracer quad ("Tracer", 8 px wide base, length driven by
/// travel) with a transparent-pass material at ViewSpriteMaterial.RenderPriority
/// (VIS-001 BUG-01/02 sort lesson); the ViewSyncNode projectile loop orients it
/// along the flight direction (JuiceMath TracerYaw) with length clamped to the
/// travelled distance (JuiceMath TracerLength). On projectile resolution the
/// target enemy flashes (JuiceMath.FlashIntensity over FlashDurationSeconds,
/// sprite Modulate white pulse via a cached Color field); if the target is
/// already released (killed by this projectile) the flash rides the morph ghost.
///
/// Cycle 6 (AC 4 particles, AC 6, AC 9): code-built GPUParticles3D — ember
/// emitters at both heartwood vents (tiles (12,0)/(23,8) → world
/// (800, 0, 32)/(1504, 0, 544) via ViewMath.TileCenterWorld, data/maps/
/// heartwood.json read-only) with ember-orange (1.0, 0.55, 0.2) process
/// material + one ambient spore-drift emitter (grid-extent emission box, pale
/// green slow drift); JuiceMath stays zero-Godot (AC 6 regression guard); the
/// --sprite-qa hook logs the pinned juice-QA marker line for step 6b greps
/// (additive to SpriteQaHookTests' sprite-QA pins).
/// </summary>
public class JuiceWiringTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string ReadBoot() => File.ReadAllText(
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "Scenes", "Boot.cs"));

    private static string ReadViewSyncNode() => File.ReadAllText(
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "ViewSyncNode.cs"));

    /// <summary>Brace-matched method body for a signature regex (ViewNodeBindingTests
    /// ClassBody pattern): returns the text from the signature through the
    /// matching closing brace.</summary>
    private static string MethodBody(string code, string signatureRegex, string label)
    {
        Match decl = Regex.Match(code, signatureRegex + @"[^{]*\{");
        Assert.True(decl.Success, $"Boot.cs/ViewSyncNode.cs has no {label} method matching /{signatureRegex}/");
        int i = decl.Index + decl.Length;
        int depth = 1;
        while (i < code.Length && depth > 0)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}') depth--;
            i++;
        }
        return code[decl.Index..i];
    }

    /// <summary>Brace-matched class body for `public partial class <name>`
    /// (ViewNodeBindingTests ClassBody pattern): returns the text from the
    /// class declaration through the matching closing brace — comments inside
    /// the class count, so hand-off comments can be pinned.</summary>
    private static string ClassBody(string code, string className)
    {
        Match decl = Regex.Match(code, @"public\s+partial\s+class\s+" + className + @"[^{]*\{");
        Assert.True(decl.Success, $"ViewSyncNode.cs has no class {className}");
        int i = decl.Index + decl.Length;
        int depth = 1;
        while (i < code.Length && depth > 0)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}') depth--;
            i++;
        }
        return code[decl.Index..i];
    }

    /// <summary>AC 1: Boot.cs owns a `_animTime` field advanced in _Process,
    /// gated on `_run.Sim.Phase == RunPhase.Combat` — mirrors the Sim.Advance
    /// gate (Sim.cs:951–954: Advance returns early unless Phase == Combat), so
    /// Tending freezes idle motion. The increment is a plain float accumulate
    /// (no per-frame allocation).</summary>
    [Fact]
    public void Boot_AnimClock_AdvancesOnlyInCombatPhase()
    {
        string boot = ReadBoot();

        // Field declaration: private float _animTime;
        Assert.Matches(new Regex(@"private\s+(?:readonly\s+)?float\s+_animTime\b"), boot);

        string process = MethodBody(
            boot, @"public\s+override\s+void\s+_Process\s*\(\s*double\s+delta\s*\)", "_Process");

        // The _animTime increment is gated on RunPhase.Combat (ternary guard or
        // equivalent) — Combat advances the clock, Tending freezes it.
        Assert.Matches(new Regex(@"_animTime\s*\+=\s*[^;]*RunPhase\.Combat"), process);
    }

    /// <summary>AC 1: ViewSyncNode.SyncViews applies JuiceMath.BreatheScale to
    /// the sprite children in BOTH the enemy and organism sync loops, with
    /// phase seeds derived from entity identity (enemy Id; organism tile coords
    /// via JuiceMath.PhaseSeed) and the bottom-edge anchor re-pin
    /// Position.Y = SpriteCellPx * 0.5f * breatheScale after scaling — keeps
    /// the 96px cell's bottom edge on the ground plane (SpriteQuadOffset
    /// interaction; PixelSize untouched — M3a-003 loop-1 trap).</summary>
    [Fact]
    public void ViewSyncNode_AppliesBreathingToSpriteChildren_BottomEdgePinned()
    {
        string code = ReadViewSyncNode();

        // Breathing applied in the enemy + organism loops (one BreatheScale
        // call per loop; a shared helper called twice also lands ≥ 2 uses).
        int breatheCalls = Regex.Matches(code, @"JuiceMath\.BreatheScale\s*\(").Count;
        Assert.True(breatheCalls >= 2,
            $"ViewSyncNode.cs uses JuiceMath.BreatheScale {breatheCalls} time(s) — " +
            "the enemy + organism sync loops each need one (AC 1)");

        // Phase seed from entity identity: enemy Id / organism tile coords.
        Assert.Matches(new Regex(@"JuiceMath\.PhaseSeed\(\s*(?:view\.)?Id\s*\)"), code);
        Assert.Matches(new Regex(@"JuiceMath\.PhaseSeed\(\s*(?:view\.)?Tile\.X\s*,\s*(?:view\.)?Tile\.Y\s*\)"), code);

        // The anim time drives the breathing (no hidden/internal clock).
        Assert.Matches(new Regex(@"BreatheScale\(\s*_?animTime"), code);

        // Bottom-edge re-pin: Position.Y = SpriteCellPx * 0.5f * breatheScale
        // after scaling (keeps the bottom edge on the ground plane).
        Assert.Matches(new Regex(@"Position\s*=[^;]*SpriteCellPx\s*\*\s*0\.5f\s*\*\s*[A-Za-z_]\w*"), code);
    }

    /// <summary>Orchestrator decision (cycle 1 worklog): delta-passing
    /// convention = SyncViews(Run run, float animTime) two-param form — a
    /// plain float param (no per-frame allocation), no third param. Boot
    /// passes its _animTime clock through.</summary>
    [Fact]
    public void SyncViews_TakesAnimTime()
    {
        string view = ReadViewSyncNode();

        // Signature pin: SyncViews(Run run, float animTime).
        Match sig = Regex.Match(view,
            @"public\s+void\s+SyncViews\(\s*(?:Bloomfall\.Sim\.)?Run\s+run\s*,\s*float\s+animTime\s*\)");
        Assert.True(sig.Success,
            "ViewSyncNode.cs has no SyncViews(Run run, float animTime) signature " +
            "(two-param anim-time form per the cycle-1 orchestrator decision)");

        // No third param (delta-passing stays two-param unless a later cycle forces it).
        Assert.DoesNotMatch(new Regex(@"SyncViews\([^)]*,[^)]*,[^)]*\)"), view);

        // Boot passes the anim clock: _viewSync.SyncViews(_run, _animTime).
        string boot = ReadBoot();
        Assert.Matches(new Regex(@"_viewSync\.SyncViews\(\s*_run\s*,\s*_animTime\s*\)"), boot);
    }

    /// <summary>AC 2 (stage-swap pop): OrganismViewNode's GrowthStage setter
    /// (change-detect path, M3a-005 cycle-3 mirror) starts a pop timer —
    /// `_popElapsed` field reset to 0 inside the `_ready` guard (pop starts
    /// only post-_Ready; the pre-_Ready no-op guard is kept) — and the sprite
    /// child scale is composed as breathe × JuiceMath.PopScale(popElapsed /
    /// JuiceMath.PopDurationSeconds) at ONE application point (no double-scale
    /// fight with the cycle-2 breathing pin). Delta derives from the anim-time
    /// path (cycle-1 orchestrator decision); the SyncViews loop advances
    /// `_popElapsed` while &lt; PopDurationSeconds.</summary>
    [Fact]
    public void OrganismViewNode_GrowthStageSetter_StartsPopTween()
    {
        string code = ReadViewSyncNode();
        string organism = ClassBody(code, "OrganismViewNode");

        // Pop timer field on OrganismViewNode.
        Assert.Matches(new Regex(@"private\s+(?:readonly\s+)?float\s+_popElapsed\b"), organism);

        // GrowthStage setter: change-detect + _ready guard kept, and the
        // change-detect path starts the pop (timer reset) post-_Ready.
        string setter = MethodBody(organism, @"public\s+int\s+GrowthStage", "GrowthStage");
        Assert.Matches(new Regex(@"if\s*\(\s*_growthStage\s*==\s*value\s*\)\s*return\s*;"), setter);
        Assert.Matches(new Regex(@"_ready"), setter);
        Assert.Matches(new Regex(@"_popElapsed\s*=\s*0(?:f)?\s*;"), setter);

        // The pop duration constant drives the timer.
        Assert.Matches(new Regex(@"JuiceMath\.PopDurationSeconds"), organism);

        // Composition: breathe × PopScale(popElapsed / PopDurationSeconds) —
        // one application point (exactly one PopScale call in the class).
        Assert.Matches(new Regex(
            @"(?:breathe\w*\s*\*\s*JuiceMath\.PopScale\(|JuiceMath\.PopScale\([^)]*\)\s*\*\s*breathe\w*)"),
            organism);
        Assert.Matches(new Regex(
            @"JuiceMath\.PopScale\(\s*\w*[Pp]op\w*\s*/\s*JuiceMath\.PopDurationSeconds\s*\)"),
            organism);
        int popScaleCalls = Regex.Matches(organism, @"JuiceMath\.PopScale\s*\(").Count;
        Assert.True(popScaleCalls == 1,
            $"OrganismViewNode composes JuiceMath.PopScale at {popScaleCalls} points — " +
            "exactly one (breathe × PopScale) is required (no double-scale fight)");
    }

    /// <summary>AC 5 (Soloist gray-organ overlay; evaluator note — explicit
    /// pin): EnemyViewNode's SpriteKey == "soloist" branch adds a gray organ
    /// overlay child named "GrayOrgan" — a ViewPlaceholders-style gray quad
    /// (Color ≈ (0.55, 0.55, 0.58), 24×24, Position (0, 60, 0) on the body),
    /// NOT a missing-texture Sprite3D (M0-003 bug-1 trap: no thorn_s*.png frame
    /// art exists — res/sprites/frames carries bloom/bulb/maw/spire/stalk only,
    /// pinned below). Placeholder identity pinned in source: gray thorn
    /// placeholder until M6-001's sim copy field lands (hand-off comment
    /// required; GDD App B wave 12).</summary>
    [Fact]
    public void EnemyViewNode_Soloist_CarriesGrayOrganOverlay_PlaceholderPinned()
    {
        string code = ReadViewSyncNode();
        string enemy = ClassBody(code, "EnemyViewNode");

        // Soloist branch keyed on SpriteKey == "soloist" (enemy.TypeId).
        Assert.Matches(new Regex(@"(?:SpriteKey\s*==\s*""soloist""|""soloist""\s*==\s*SpriteKey)"), enemy);

        // Gray organ overlay child named "GrayOrgan" with gray tint
        // ≈ (0.55, 0.55, 0.58).
        Assert.Matches(new Regex(@"""GrayOrgan"""), enemy);
        Assert.Matches(new Regex(@"0\.55f"), enemy);
        Assert.Matches(new Regex(@"0\.58f"), enemy);

        // ViewPlaceholders-style quad (MeshInstance3D), not a Sprite3D with a
        // missing texture: 24×24 px, Position (0, 60, 0) on the body.
        Assert.Matches(new Regex(@"ViewPlaceholders\.Quad\(\s*""GrayOrgan"""), enemy);
        Assert.Matches(new Regex(@"24f"), enemy);
        Assert.Matches(new Regex(@"60f"), enemy);

        // Hand-off comment: GRAY THORN PLACEHOLDER until M6-001's sim copy
        // field lands (GDD App B wave 12).
        Assert.Matches(new Regex(@"M6-001"), enemy);
        Assert.Matches(new Regex(@"(?i)gray thorn"), enemy);

        // Premise check (M0-003 bug-1 trap): no thorn frame art exists, so the
        // overlay must be a gray placeholder quad — a Sprite3D bound to a
        // thorn texture would render nothing.
        string framesDir = Path.Combine(
            RepoRoot(), "src", "Bloomfall.Game", "res", "sprites", "frames");
        Assert.True(Directory.Exists(framesDir), $"missing frames dir {framesDir}");
        Assert.Empty(Directory.GetFiles(framesDir, "thorn*"));
    }

    /// <summary>AC 3 (death→pile morph): released enemies no longer take the
    /// plain RemoveChild-only path — a wrapper-side `_morphGhosts` list
    /// (bounded, pooled, transient) shrinks/fades the node toward the tile via
    /// JuiceMath.GhostScale/GhostAlpha(MorphT(t)); the tile is derived with
    /// ViewMath.TileFromWorld(view.RenderPosition); if `_viewSync.CorpsePiles`
    /// contains that tile → pile grow-in (JuiceMath.PileGrow), else plain fade
    /// (leak-without-pile fallback — sim fact: leaks are consumed WITHOUT a
    /// CorpsePile, Sim.cs:1108–1117; deaths form piles, Sim.cs:1420–1423).
    /// RED at cycle-4 start: ViewSyncNode.cs has no `_morphGhosts`, no ghost
    /// curves, no pile-membership branch.</summary>
    [Fact]
    public void ViewSyncNode_ReleasedEnemiesBecomeMorphGhosts_PileTileGrowsIn_LeakFallsBackToFade()
    {
        string code = ReadViewSyncNode();
        string syncViews = MethodBody(code,
            @"public\s+void\s+SyncViews\s*\(\s*(?:Bloomfall\.Sim\.)?Run\s+run\s*,\s*float\s+animTime\s*\)",
            "SyncViews");

        // Wrapper-side ghost list: a bounded, pooled, transient collection on
        // ViewSyncNode (the cycle pack's `_morphGhosts`), touched by SyncViews
        // on the released-enemy path.
        Assert.Matches(new Regex(@"private\s+(?:readonly\s+)?List<[^>]+>\s+_morphGhosts\b"), code);
        Assert.Contains("_morphGhosts", syncViews);

        // Bounded + retired: a cap constant or count-based bound, and expired
        // ghosts are removed (deaths are sparse; no per-frame alloc on the
        // steady path).
        Assert.Matches(new Regex(@"MaxMorphGhosts|GhostCapacity|_morphGhosts\.Count\s*(?:>=|>)\s*\w+"), code);
        Assert.Matches(new Regex(@"_morphGhosts\.Remove(?:At|All)?\("), code);

        // Ghost shrink/fade toward the tile via the JuiceMath morph curves —
        // progress normalized by MorphDurationSeconds (t = elapsed / duration).
        Assert.Matches(new Regex(@"JuiceMath\.GhostScale\("), code);
        Assert.Matches(new Regex(@"JuiceMath\.GhostAlpha\("), code);
        Assert.Matches(new Regex(@"JuiceMath\.MorphT\("), code);
        Assert.Matches(new Regex(@"JuiceMath\.MorphDurationSeconds"), code);

        // Tile derived from the released view's render position (tile-plane px).
        Assert.Matches(new Regex(@"ViewMath\.TileFromWorld\(\s*(?:released|view|enemy)\.RenderPosition\s*\)"), syncViews);

        // Kill-vs-leak branch: pile membership at the released tile → pile
        // grow-in (PileGrow); else plain fade (leak fallback).
        Assert.Matches(new Regex(@"_viewSync\.CorpsePiles\.ContainsKey\(\s*\w+"), syncViews);
        Assert.Matches(new Regex(@"JuiceMath\.PileGrow\("), code);
    }

    /// <summary>AC 3 (pile stack): CorpsePileViewNode's mound is a STACK of
    /// &gt;=3 quads (mesh stack — ARCH §4.1 sanctioned; no new art asset), the
    /// members-scale formula MathF.Min(2f, 0.6f + 0.25f * Members) is KEPT
    /// (ViewNodeBindingTests.CorpsePileViewNode_Node3D_MembersScaledPlaceholder
    /// pin stays green), plus a grow-in tween on first appearance
    /// (`_growElapsed` timer via JuiceMath.PileGrow, setter-driven like
    /// Members — set in the SyncViews creation block). Stack sizes per plan:
    /// bottom ~56×16, mid ~40×14, top ~24×12, bottom edges on the ground
    /// plane. RED at cycle-4 start: the class still builds a single `_mound`
    /// quad and has no grow tween.</summary>
    [Fact]
    public void CorpsePileViewNode_MoundIsStack_NotSingleFlatQuad()
    {
        string code = ReadViewSyncNode();
        string body = ClassBody(code, "CorpsePileViewNode");

        // Members-scale formula KEPT (the existing ViewNodeBindingTests pin).
        Assert.Matches(new Regex(@"MathF\.Min\(\s*2(?:\.0)?f?\s*,\s*0\.6(?:\.0)?f?\s*\+\s*0\.25(?:\.0)?f?\s*\*\s*Members"), body);

        // Stack of >= 3 quads — count syntactic quad creations
        // (ViewPlaceholders.Quad / new QuadMesh) in the class body.
        int quadCreations = Regex.Matches(body, @"ViewPlaceholders\.Quad\(|new\s+QuadMesh").Count;
        Assert.True(quadCreations >= 3,
            $"CorpsePileViewNode builds {quadCreations} quad(s) — the mound must be a " +
            "stack of >= 3 quads (bottom ~56x16, mid ~40x14, top ~24x12; mesh stack, " +
            "no new art asset)");

        // Grow-in tween on first appearance: _growElapsed timer, reset to 0
        // on the first appearance (setter-driven like Members; SyncViews'
        // creation block sets it), scaled via JuiceMath.PileGrow.
        Assert.Matches(new Regex(@"private\s+(?:readonly\s+)?float\s+_growElapsed\b"), body);
        Assert.Matches(new Regex(@"_growElapsed\s*=\s*0(?:\.0)?f?\s*;"), body);
        Assert.Matches(new Regex(@"JuiceMath\.PileGrow\("), body);
    }

    /// <summary>AC 4 (projectile tracer): ProjectileViewNode's child is a
    /// STRETCHED TRACER QUAD named "Tracer" — 8 px wide base, length driven by
    /// travel — not the bare 8×8 ThornDot; transparent-pass material at
    /// ViewSpriteMaterial.RenderPriority (VIS-001 BUG-01/02 sort lesson — the
    /// tracer must beat the ground/tint sort). The ViewSyncNode projectile loop
    /// pins JuiceMath.TracerLength/TracerYaw usage (orientation along flight
    /// direction, length clamped to travelled distance): node rotation around Y
    /// from the tracer yaw, child scale from the tracer length, and the position
    /// advance formula (from + dir/dist * min(travelledPx, dist)) kept
    /// unchanged. RED at cycle-5 start: ProjectileViewNode still builds the bare
    /// 8×8 "ThornDot" quad with no RenderPriority material and no tracer mesh/
    /// scale fields; SyncViews sets position only (no rotation, no tracer math).
    /// </summary>
    [Fact]
    public void ProjectileViewNode_TracerStretchedQuad_NotEightPxDot()
    {
        string code = ReadViewSyncNode();
        string projNode = ClassBody(code, "ProjectileViewNode");
        string syncViews = MethodBody(code,
            @"public\s+void\s+SyncViews\s*\(\s*(?:Bloomfall\.Sim\.)?Run\s+run\s*,\s*float\s+animTime\s*\)",
            "SyncViews");

        // Tracer child named "Tracer" — a stretched quad, not the bare 8×8 dot.
        Assert.Matches(new Regex("\"Tracer\""), projNode);
        Assert.DoesNotMatch(new Regex("\"ThornDot\""), projNode);

        // 8 px wide base.
        Assert.Matches(new Regex("8f"), projNode);

        // Transparent-pass material at ViewSpriteMaterial.RenderPriority
        // (VIS-001 BUG-01/02 sort lesson — tracer beats ground/tint sort).
        Assert.Matches(new Regex(@"RenderPriority"), projNode);

        // Length driven by travel: tracer mesh/scale fields set per sync
        // (the plan names `_tracerMesh`; an ApplyTracer method also lands).
        Assert.Matches(new Regex(@"(?:_tracerMesh|ApplyTracer)"), projNode);

        // ViewSyncNode projectile loop: clamped length via TracerLength (or the
        // combined Tracer) and orientation along flight direction via TracerYaw.
        Assert.Matches(new Regex(@"JuiceMath\.TracerLength\(|JuiceMath\.Tracer\("), syncViews);
        Assert.Matches(new Regex(@"JuiceMath\.TracerYaw\(|JuiceMath\.Tracer\("), syncViews);

        // Node rotation around Y from the tracer yaw (X component 0).
        Assert.Matches(new Regex(@"Rotation(?:Degrees)?\s*=\s*new\s+Vector3\(\s*0(?:\.0)?f?\s*,[^;]*yaw",
            RegexOptions.IgnoreCase), syncViews);

        // Child scale from the tracer length (ApplyTracer call or a Scale
        // assignment driven by the transform's Length).
        Assert.Matches(new Regex(@"ApplyTracer\(|Scale\s*=[^;]*(?:Length|[Tt]racer)"), syncViews);

        // Position advance formula unchanged.
        Assert.Matches(new Regex(
            @"from\s*\+\s*dir\s*/\s*dist\s*\*\s*System\.MathF\.Min\(\s*travelledPx\s*,\s*dist\s*\)"),
            syncViews);
    }

    /// <summary>AC 4 (hit flash): released-projectile loop pins — on resolution,
    /// flash the target enemy node if still alive (JuiceMath.FlashIntensity over
    /// FlashDurationSeconds; sprite Modulate white pulse via a cached Color
    /// field — no per-frame alloc; the flash timer is advanced in SyncViews by
    /// the anim-time-derived delta, the AdvancePop/AdvanceGrow precedent); if the
    /// target is already released (killed by this projectile), the flash rides
    /// the morph ghost (white tint before fade — the `_morphGhosts` path from
    /// cycle 4). Sim fact: projectiles resolve when removed from
    /// RunState.Projectiles on arrival (Sim.cs:1318–1355) → ViewSync releases
    /// the view; a same-tick kill lands the target in `_morphGhosts` BEFORE the
    /// projectile loop runs. RED at cycle-5 start: no flash timer, no Modulate
    /// pulse, no cached Color field; the released-projectile loop only
    /// RemoveChilds (no TargetEnemyId lookup, no ghost ride).</summary>
    [Fact]
    public void ProjectileRelease_FlashesTargetEnemy_OrRidesMorphGhost()
    {
        string code = ReadViewSyncNode();
        string syncViews = MethodBody(code,
            @"public\s+void\s+SyncViews\s*\(\s*(?:Bloomfall\.Sim\.)?Run\s+run\s*,\s*float\s+animTime\s*\)",
            "SyncViews");
        string enemy = ClassBody(code, "EnemyViewNode");

        // Extract the released-projectile loop body (brace-matched from the
        // foreach over _viewSync.ReleasedProjectiles).
        Match projReleaseDecl = Regex.Match(syncViews,
            @"foreach\s*\(\s*ProjectileView\s+released\s+in\s+_viewSync\.ReleasedProjectiles\s*\)\s*\{");
        Assert.True(projReleaseDecl.Success,
            "SyncViews has no released-projectile loop (foreach ProjectileView released in _viewSync.ReleasedProjectiles)");
        int i = projReleaseDecl.Index + projReleaseDecl.Length;
        int depth = 1;
        while (i < syncViews.Length && depth > 0)
        {
            if (syncViews[i] == '{') depth++;
            else if (syncViews[i] == '}') depth--;
            i++;
        }
        string projRelease = syncViews[projReleaseDecl.Index..i];

        // Flash curve: JuiceMath.FlashIntensity over FlashDurationSeconds.
        Assert.Matches(new Regex(@"JuiceMath\.FlashIntensity\("), code);
        Assert.Matches(new Regex(@"JuiceMath\.FlashDurationSeconds"), code);

        // Flash timer on EnemyViewNode (elapsed-seconds field), advanced in
        // SyncViews by the frame delta (AdvanceFlash-style or direct accumulate).
        Assert.Matches(new Regex(@"private\s+(?:readonly\s+)?float\s+_\w*[Ff]lash\w*"), enemy);
        Assert.Matches(new Regex(@"(?:\.Advance\w*Flash\(|_\w*[Ff]lash\w*\s*\+=)"), syncViews);

        // Sprite Modulate white pulse via a cached Color field — no per-frame
        // allocation (the cached field is mutated, not re-created each frame).
        Assert.Matches(new Regex(@"Modulate"), enemy);
        Assert.Matches(new Regex(@"private\s+(?:readonly\s+)?Color\s+_\w*[Ff]lash\w*"), code);

        // Released-projectile loop: resolve the target by Id, flash the
        // still-alive target enemy node (flash kicked: timer reset to 0 /
        // ApplyFlash/StartFlash/FlashIntensity), or ride the morph ghost when
        // the target is already released (killed by this projectile).
        Assert.Contains("TargetEnemyId", projRelease);
        Assert.Contains("_morphGhosts", projRelease);
        Assert.Matches(new Regex(
            @"(?:StartFlash|ApplyFlash|_\w*[Ff]lash\w*\s*=\s*0(?:\.0)?f?\s*;|JuiceMath\.FlashIntensity\()"),
            projRelease);
    }

    /// <summary>AC 4 (vent embers): Boot._Ready code-builds GPUParticles3D ×2
    /// at the heartwood vent world positions — data/maps/heartwood.json vents
    /// (12,0) north and (23,8) east (read-only source), converted via
    /// ViewMath.TileCenterWorld ((tile + 0.5) × 64 px/tile, ViewMath.cs:81–82)
    /// → world (800, 0, 32) and (1504, 0, 544) (1 unit = 1 legacy px). Ember
    /// process material: ParticleProcessMaterial with the pinned ember-orange
    /// (1.0, 0.55, 0.2) (impl-plan cycle 6; GDD §Art 250 ember-orange accent),
    /// small amount, ~3 s lifetime, looping. RED at cycle-6 start: Boot.cs has
    /// no GPUParticles3D / ParticleProcessMaterial at all.</summary>
    [Fact]
    public void Boot_VentEmberParticles_AtBothVents()
    {
        string boot = ReadBoot();

        // Two vent ember emitters: >= 2 GPUParticles3D constructions in Boot.cs
        // (the ambient spore emitter lands on top in the spore pin below).
        int gpuCount = Regex.Matches(boot, @"GPUParticles3D").Count;
        Assert.True(gpuCount >= 2,
            $"Boot.cs builds {gpuCount} GPUParticles3D — cycle 6 needs 2 vent ember " +
            "emitters at the heartwood vents (AC 4)");

        // Vent world positions: TileCenterWorld((12,0)) = (800, 0, 32) and
        // TileCenterWorld((23,8)) = (1504, 0, 544). Pin either the
        // TileCenterWorld calls on the vent tiles or the literal world coords
        // they compute (GREEN may use either form).
        Assert.Matches(new Regex(
            @"ViewMath\.TileCenterWorld\(\s*new\s+Vec2i\(\s*12\s*,\s*0\s*\)\s*\)" +
            @"|800(?:\.0)?f?\s*,\s*0(?:\.0)?f?\s*,\s*32(?:\.0)?f?"), boot);
        Assert.Matches(new Regex(
            @"ViewMath\.TileCenterWorld\(\s*new\s+Vec2i\(\s*23\s*,\s*8\s*\)\s*\)" +
            @"|1504(?:\.0)?f?\s*,\s*0(?:\.0)?f?\s*,\s*544(?:\.0)?f?"), boot);

        // Ember-orange process material: ParticleProcessMaterial carrying the
        // pinned ember-orange (1.0, 0.55, 0.2).
        Assert.Matches(new Regex(@"ParticleProcessMaterial"), boot);
        Assert.Matches(new Regex(@"1(?:\.0)?f?\s*,\s*0\.55f?\s*,\s*0\.2f?"), boot);

        // Small amount + ~3 s lifetime + looping (GPUParticles3D defaults:
        // Emitting on / OneShot off — the plan pins amount + lifetime).
        Assert.Matches(new Regex(@"Amount\s*="), boot);
        Assert.Matches(new Regex(@"Lifetime\s*="), boot);
    }

    /// <summary>AC 4 (spore drift): one ambient GPUParticles3D spore emitter
    /// over the garden — the 24×16-tile grid extent (24×64 = 1536 × 16×64 =
    /// 1024 world px) as the emission box, pale green slow drift (impl-plan
    /// cycle 6). So >= 3 GPUParticles3D total in Boot.cs (2 vent embers + 1
    /// ambient spore). Spore naming is case-sensitive so the sprite-qa hook's
    /// "spore_thief" enemy id does not satisfy the pin. RED at cycle-6 start:
    /// no ambient emitter, no spore-drift naming.</summary>
    [Fact]
    public void Boot_SporeDrift_AmbientParticles()
    {
        string boot = ReadBoot();

        // Ambient spore emitter on top of the two vent embers.
        int gpuCount = Regex.Matches(boot, @"GPUParticles3D").Count;
        Assert.True(gpuCount >= 3,
            $"Boot.cs builds {gpuCount} GPUParticles3D — cycle 6 needs 2 vent ember " +
            "emitters + 1 ambient spore drift emitter (AC 4)");

        // Spore-drift naming (case-sensitive: "spore_thief" must not count).
        Assert.Matches(new Regex(@"SporeDrift|Spore drift|Spores|AmbientSpores"), boot);

        // Grid-extent emission box: box emission on the process material or
        // grid-derived extents (24×16 tiles × 64 px = 1536×1024 world px).
        Assert.Matches(new Regex(
            @"EmissionBoxExtents|EmissionShape|BoxShape|Grid\.(?:Width|Height)\s*\*\s*ViewMath\.TileSizePx|1536|1024"),
            boot);

        // Pale green, slow drift.
        Assert.Matches(new Regex(@"(?i)pale green|palegreen|pale-green"), boot);
        Assert.Matches(new Regex(@"(?i)drift"), boot);
    }

    /// <summary>AC 6 (zero-Godot contract): JuiceMath.cs stays pure view math —
    /// no `using Godot`, no Godot-qualified types. REGRESSION GUARD: cycle 1
    /// delivered zero-Godot JuiceMath, so this pin PASSES immediately at
    /// cycle-6 start (documented, not a RED hook); it exists so any later cycle
    /// that leaks Godot into the juice math goes red.</summary>
    [Fact]
    public void JuiceMath_HasZeroGodotDependencies()
    {
        string juiceMath = File.ReadAllText(
            Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "JuiceMath.cs"));

        // Precondition: the file exists and declares the class.
        Assert.Matches(new Regex(@"public\s+static\s+class\s+JuiceMath\b"), juiceMath);

        // Zero Godot: no `using Godot;`, no Godot-qualified types anywhere.
        Assert.DoesNotMatch(new Regex(@"using\s+Godot\s*;"), juiceMath);
        Assert.DoesNotMatch(new Regex(@"Godot\."), juiceMath);
    }

    /// <summary>AC 9 (juice QA hook markers): the --sprite-qa hook logs pinned
    /// juice-QA marker lines for step 6b's greps — "Bloomfall juice QA — embers
    /// at vents, spores drifting" (impl-plan cycle 6 example; dash variants
    /// flexible, word order embers → spores → drift pinned). No state changes —
    /// the hook already seeds soloist at the vents + bulb fed to s2, exactly
    /// what step 6b needs. Additive to SpriteQaHookTests (detection / 7-enemy
    /// seed / s2 feed / "Bloomfall sprite QA — …" line pins stay green).
    /// RED at cycle-6 start: Boot.cs has no "Bloomfall juice QA" line.</summary>
    [Fact]
    public void SpriteQaHook_LogsJuiceMarkers()
    {
        string boot = ReadBoot();

        // Extract the --sprite-qa hook block (brace-matched from if (_spriteQa)).
        Match qaDecl = Regex.Match(boot, @"if\s*\(\s*_spriteQa\s*\)\s*\{");
        Assert.True(qaDecl.Success, "Boot.cs has no if (_spriteQa) hook block");
        int i = qaDecl.Index + qaDecl.Length;
        int depth = 1;
        while (i < boot.Length && depth > 0)
        {
            if (boot[i] == '{') depth++;
            else if (boot[i] == '}') depth--;
            i++;
        }
        string spriteQa = boot[qaDecl.Index..i];

        // Juice-QA marker log line inside the hook: GD.Print("Bloomfall juice QA
        // — embers at vents, spores drifting") — marker names embers, spores and
        // drift on the line (dash variants flexible; $"" interpolation allowed).
        Assert.Matches(new Regex(
            @"GD\.Print\(\s*\$?""Bloomfall juice QA\s*[—–-]\s*[^""]*embers[^""]*spores[^""]*drifting"),
            spriteQa);
    }
}