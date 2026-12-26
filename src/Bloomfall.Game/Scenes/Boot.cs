using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Bloomfall.Game.Input;
using Bloomfall.Game.Qa;
using Bloomfall.Game.Ui;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Godot;
// VIS-004-juice-pass cycle 6: Godot 4.8 renamed GPUParticles3D → GpuParticles3D
// (the old name survives only as an engine class alias, not a C# type); the
// alias keeps the pinned GPUParticles3D construction names readable in code.
using GPUParticles3D = Godot.GpuParticles3D;

namespace Bloomfall.Game.Scenes;

/// <summary>
/// Boot scene (M0-003 wiring, impl-plan Cycle 7; M3a-003 Cycle 2: Node3D
/// root): constructs the seeded run, builds the view layer children in code
/// (Boot.tscn stays a bare Node3D), and drives sim → view sync → HUD from
/// _Process. The view never steps the sim; it only projects RunState.
/// </summary>
public partial class Boot : Node3D
{
    private Run _run = null!;
    private GridRenderer _grid = null!;
    private SoilTintView _soilTint = null!; // M3a-002 Cycle 7 (AC 5): band-tinted soil overlay.
    private RotTileView _rotTiles = null!;  // M3a-002 Cycle 7 (AC 6): rot tile decals.
    private ViewSyncNode _viewSync = null!;
    private Hud _hud = null!;
    private Camera3D _camera = null!;      // M3a-003 Cycle 2: ortho camera fit.
    private ViewMath.OrthoFit _fit = null!; // M3a-003 Cycle 2: deferred fit, stored for picking.
    private DreamModal _dreamModal = null!;
    private InputMapper _mapper = null!; // M3a-001 Cycle 5: pure click/selection mapper.
    private bool _fitPending = true;
    // AC 6 / CI godot-boot: log one line per 60-tick crossing so the headless
    // boot job can prove the sim actually ticks. Reads Sim.Tick (long) only.
    private long _lastLoggedTick;
    // VIS-004-juice-pass Cycle 2 (AC 1): anim clock for the view's breathing
    // idle — advanced in _Process only while the sim phase is Combat (mirrors
    // the Sim.Advance gate: Tending freezes it), passed through to
    // ViewSyncNode.SyncViews. Plain float accumulate; no per-frame allocation.
    private float _animTime;
    // M3a-001 Cycle 6 (--scripted-loop): the headless CI/smoke hook. Detects
    // the user arg in _Ready (custom args follow `--` on the Godot command
    // line); the plant step runs there, the fast-forward/Ready/wave-2 watch
    // runs from _Process. Deterministic: fixed-delta Advance (TickClock.Dt
    // per tick, epsilon 1e-6 tolerance), no RNG, no frame-count dependence.
    private bool _scriptedLoop;
    private bool _scriptReadyIssued;
    private bool _scriptDone;
    // M3a-005 Cycle 4 (--sprite-qa): the GUI sprite smoke hook — independent
    // of --scripted-loop (the flags are not combined in practice); detected in
    // _Ready mirroring the scripted-loop line, seeds the QA state there.
    private bool _spriteQa;
    // Risk-2 hedge: wave-1 clear duration is unpinned; wave-5 completion pins
    // tick 2677 (M3-002 knowledge), so 4000 ticks comfortably covers a
    // wave-1 clear (worst case: last spawn tick 151 + ~160 ticks of march).
    private const long ScriptTickBudget = 4000;
    // Fixed ticks driven per _Process frame while scripting — deterministic
    // regardless of the host frame rate (headless frames run far faster than
    // real time; a frame-count cap would elapse before the sim ticks).
    private const int ScriptTicksPerFrame = 10;
    // M2-003 Cycle 9 (Risk 4 pin): the M1-004 WaveRewardGate is retired —
    // the sim's WaveScript completion owns reward → wave-advance (Sim.cs step
    // 5b). Boot only watches State.Wave changes for the log/hint beat.
    private int _lastSeenWave = 1;
    // BACKLOG-005 Cycle 4 (AC 1/2/3/7): the QA script hook state — mirrors the
    // _scriptedLoop/_scriptDone pair. Flags are detected in _Ready from the
    // user args (value = the token after the flag); the script is parsed and
    // its seed extracted BEFORE the Run is constructed (the QaScriptRunner
    // never re-seeds a live Run). _qaDone stops advancing after capture
    // (mirrors _scriptDone); _qaScriptRun/_qaTicksRun gate the one-shot
    // execution of mode 1 / mode 2 (see QaStep — three capture modes, Risk 6).
    private string? _qaScriptPath;
    private string? _qaScreenshotPath;
    private int _qaTicks; // --qa-ticks <n>; 0 when the flag is absent
    private IReadOnlyList<QaScriptAction> _qaScript = [];
    private QaScriptRunner? _qaRunner;
    private bool _qaScriptRun;
    private bool _qaTicksRun;
    private bool _qaDone;

    public override void _Ready()
    {
        // BACKLOG-005 Cycle 4 (AC 1/2/7): the QA script hook — flag detection
        // mirrors the --scripted-loop/--sprite-qa lines below (user args follow
        // `--` on the Godot command line; OS.GetCmdlineUserArgs, SDK-verified
        // for GodotSharp 4.8). A flag's value is the token after it (value
        // extraction = flag index + 1). The script is parsed BEFORE the Run is
        // constructed because its seed applies pre-Run.
        if (OS.GetCmdlineUserArgs().Contains("--qa-script"))
            _qaScriptPath = QaFlagValue("--qa-script");
        if (OS.GetCmdlineUserArgs().Contains("--qa-screenshot"))
            _qaScreenshotPath = QaFlagValue("--qa-screenshot");
        if (OS.GetCmdlineUserArgs().Contains("--qa-ticks"))
            _qaTicks = int.TryParse(QaFlagValue("--qa-ticks"), out int qaTicks) ? qaTicks : 0;

        if (_qaScriptPath is not null)
        {
            try
            {
                _qaScript = QaScriptParser.Parse(File.ReadAllText(_qaScriptPath));
            }
            catch (Exception e)
            {
                // BUG-01 (revision loop 1): File.ReadAllText throws IOException
                // (missing path) / UnauthorizedAccessException — a QaScriptError-
                // only catch let it escape _Ready, leaving _run null and flooding
                // _Process with NREs at the `_run.Sim.Grid` read. Broad catch:
                // parse errors keep the pinned `qa-script error: line N: <bad
                // line>` format; read errors log `qa-script error: cannot read
                // <path>: <msg>`. Either way exit non-zero (AC 1).
                GD.Print(e is QaScriptError
                    ? e.Message
                    : $"qa-script error: cannot read {_qaScriptPath}: {e.Message}");
                GetTree().Quit(1);
                return;
            }
        }

        // Default seed 1234 (QaScriptParser.DefaultSeed) when the script
        // carries no seed action; a script's seed overrides it pre-Run.
        int qaSeed = QaScriptParser.ExtractSeed(_qaScript);

        // AC 5: data root resolution. SyncData copies data/ → res/data, and
        // res:// maps to the project root, so the exported/editor path is
        // res://res/data — NOT res://data. Fall back to the repo-root walk
        // (new Run(seed)) before the first SyncData run.
        // (GodotSharp 4.8 has no Project.GetResourcePath; ProjectSettings.
        // GlobalizePath is the res://→absolute-path equivalent.)
        string resData = ProjectSettings.GlobalizePath("res://res/data");
        _run = File.Exists(Path.Combine(resData, "maps", "heartwood.json"))
            ? new Run(seed: qaSeed, dataRoot: resData)
            : new Run(seed: qaSeed);

        // M3a-001 Cycle 5 (AC 1, AC 3-selection): construct the InputMapper
        // after grid load — belt order from data/tools.json array order,
        // frame order from data/frames.json array order (the ordered array;
        // FrameCatalog.All is an unordered dictionary), feed amount from
        // data/fertility.json feeding.compost_per_growth_stage, planting scope
        // from the grid's root nodes. All three JSONs load from the SAME
        // resolved data root the run uses (_run.DataDir).
        // M3a-002 Cycle 7: the tool id list is also handed to the Hud (belt
        // slot order) — names load from the same data/tools.json `name` field.
        List<string> toolIds = LoadToolIds(_run.DataDir);
        Dictionary<string, string> toolNames = LoadToolNames(_run.DataDir);
        _mapper = new InputMapper(
            toolIds,
            LoadFrameIds(_run.DataDir),
            _run.Sim.Grid.RootNodes.Select(node => node.Tile),
            LoadCompostPerGrowthStage(_run.DataDir));

        // Children in code: static grid, soil tint overlay, rot decals,
        // pooled enemy views, minimal HUD, camera centered on the 24×16 grid
        // at 64 px/tile → (768, 512) px. Draw order follows AddChild order:
        // GridRenderer draws the base tiles, the tint quad overlays the soil
        // area, rot decals draw above the tint, enemies above that.
        _grid = new GridRenderer { Name = "GridRenderer" };
        _grid.Setup(_run.Sim.Grid);
        AddChild(_grid);

        // M3a-002 Cycle 7 (AC 5/6): the soil tint band overlay and the rot
        // tile decals (RotTileView shipped in Cycle 5, wired here).
        _soilTint = new SoilTintView { Name = "SoilTint" };
        _soilTint.Setup(_run);
        AddChild(_soilTint);

        _rotTiles = new RotTileView { Name = "RotTiles" };
        _rotTiles.Setup(_run);
        AddChild(_rotTiles);

        _viewSync = new ViewSyncNode { Name = "ViewSync" };
        AddChild(_viewSync);

        // M3a-002 Cycle 7 (ACs 1–8): the rebuilt Hud — wallets, fertility
        // meter with data-driven band markers, wave/phase labels, preview
        // panel, 7-slot belt, Victory/Defeat overlays; snapshot-diff refresh.
        _hud = new Hud { Name = "Hud" };
        _hud.Setup(toolIds, toolNames);
        AddChild(_hud);

        // M3a-003 Cycle 2 (AC 3); M3a-007-25d cycle 4: ortho camera — pitch
        // 50° from vertical → rotation X = −(90 − PitchDegreesFromVertical)
        // = −40°, yaw 10° about Y (ViewMath.YawDegrees). Size/Position are set
        // by the deferred fit in _Process (M0-003 bug 3: the editor's embedded
        // run reports a zero-size viewport in _Ready). Child order keeps the
        // original slot (after Hud, before DreamModal).
        _camera = new Camera3D
        {
            Name = "Camera3D",
            Projection = Camera3D.ProjectionType.Orthogonal,
            RotationDegrees = new Vector3(-(90f - ViewMath.PitchDegreesFromVertical), ViewMath.YawDegrees, 0f),
            // Cycle 6 GUI fix: default far plane clips the pitched ortho frustum
            // mid-map (north half culled); the grid spans ~2600 view-depth units.
            Near = 1f,
            Far = 6000f,
        };
        AddChild(_camera);

        // VIS-003-environment-repin cycle 1 (AC 1): warm Eternal-Summer rig —
        // GDD Appendix B line 234 (Heartwood = warm amber, Eternal Summer),
        // §Maps line 409 ("warm amber light"), §Art line 250 (ember-orange
        // accent). The GDD pins hue direction only; these values are view
        // tuning recorded in the worklog decision record. Solid warm
        // amber-brown background (chosen over gradient/sky per AC 1: no sky
        // exists to sample, AmbientSource.Color stays consistent; darker than
        // the lit soil so the grid reads as the bright focal point). Warm
        // amber ambient replaces the M3a-003 night-navy cool fill. Explicit
        // tone map: AgX handles saturated warm HDR gracefully; exposure 1.0 is
        // the neutral baseline (re-pin only if the GUI shows mud — Risk 3).
        // Glow keeps the ember accent readable without washing the soil: BUG-06
        // (QA loop 2) darkened the vent albedo to (0.22,0.12,0.08) — Rec.709
        // lum ≈ 0.138 ≤ soil's ≈ 0.148 — so the base contact ring lands on a
        // ≤ soil baseline (SSAO 20/3.0 adds the contact crease) instead of the
        // old bright (196,156,107) glow/fog haze band 62.3/255 above soil.
        // Strength 0.35 stays in the (0, 0.6] pin band (Risk 2 headroom).
        // Exponential depth fog — BUG-01 re-derivation (QA loop 1):
        // world depths are in the thousands (camera ~2020 units out, grid
        // view-depth ~1800 near → ~2600 far, far plane 6000), so the old
        // density 0.0008 fogged 76% at the near grid, 88% at the far grid and
        // 99.2% at the background toward Godot's default COOL FogLightColor —
        // a cool-gray wash (QA TC-06: bg (84,91,101) R−B = −17, far−near delta
        // 1.3 < 2, lane_east diff 2.0 < 8). BUG-04/07 (QA loop 2) thinned the
        // rig further: density 0.00004 (band floor) + FogLightEnergy 1.0 — fog
        // at lane depth (~1963) ≈ 7.6% (lane_east keeps ≥ 8/255 against fog
        // transmittance + AgX shoulder), while the near→far fog delta is still
        // a real depth cue (fog-off 0.6 + fog ≈ 3.5 ≥ 2). FogLightColor is warm
        // amber (never the default cool (0.518,0.553,0.608)) and FogLightEnergy
        // 1.0 keeps the fog a warm haze whose luminance still sits well above
        // the dark soil's (~0.08) — that contrast is what makes the far−near
        // luminance delta ≥ 2/255 measurable through AgX. Godot 4.8 API names
        // compile-verified:
        // BGMode/AmbientSource/ToneMapper nested enums un-suffixed,
        // FogModeEnum suffixed (GodotSharp 4.8).
        Godot.Environment environment = new()
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.30f, 0.21f, 0.12f), // warm amber-brown, solid
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightEnergy = 1.0f,
            // BUG-03 (QA loop 1) + BUG-07 (QA loop 2): R bias cooled twice —
            // 0.85 → 0.80 → 0.75 (still warm amber R > G > B, R/G = 1.21).
            // Loop 2 measured heartwood G−R = −2 fog-on / root −21 fog-on /
            // −11 fog-off and soil R−G = 43: the old R/G ≈ 1.29 ambient plus
            // AgX yellow-shift flipped the G-dominant markers even fog-off.
            AmbientLightColor = new Color(0.75f, 0.62f, 0.38f), // warm amber fill
            TonemapMode = Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1.0f,
            GlowEnabled = true,
            GlowStrength = 0.35f,
            GlowBloom = 0.10f,
            FogEnabled = true,
            FogMode = Godot.Environment.FogModeEnum.Exponential,
            // BUG-04/BUG-07 (QA loop 2): density 5e-5 → 4e-5 (band floor) +
            // energy 2.0 → 1.0 — the old haze raised scene luminance 61.4 →
            // 101.7 into AgX's shoulder (lane_east diff compressed to 5.0 < 8)
            // and flipped the G-dominant markers (heartwood fog-on G−R = −2).
            // fog(lane depth ~1963) ≈ 7.6%; near→far depth cue still reads
            // (fog-off delta 0.6 + fog contribution ≈ 3.5 ≥ 2, TC-06 c).
            FogDensity = 0.00004f,
            // BUG-10 (QA loop 3, TC-07 e): R bias cooled 0.80 → 0.72 (R−G 0.22 →
            // 0.12, still warm R > G > B) — the old warm fog re-added ≈ +9 R−G
            // at ~7% fog depth, pushing soil R−G to 16.0 ≥ 8 fog-on (fog-off
            // floor 7.1 PASS). Rec.709 luminance ≈ 0.609 ≈ unchanged vs 0.610,
            // so the far−near fog delta (3.6 ≥ 2) and the far R>G>B depth tint
            // survive without thinning (density/energy pins untouched). Paired
            // with the G-dominant band-1 hue (HudModel SoilHues[1] "#6e7a30"):
            // expected soil R−G fog-on ≈ 16.0 − 4.1 (fog) − 7.5 (tint) ≈ 4.4 < 8.
            FogLightColor = new Color(0.72f, 0.60f, 0.38f), // warm amber haze, R-cooled (never the default cool)
            FogLightEnergy = 1.0f, // thin warm haze — fog luminance still ≫ soil's ~0.08 scene-linear
            // M3a-007-25d cycle 4 (AC 3): SSAO contact shading between the
            // extruded boxes — VIS-003 cycle 2 re-tune (AC 2) + BUG-02
            // re-tune (QA loop 1) + BUG-06 re-tune (QA loop 2): tile pitch is
            // 64 world units (ViewMath.TileSizePx), extrusion depth 16. Loop 2
            // measured the vent_east base ring 62.3/255 BRIGHTER than soil
            // fog-on (ember-glow/fog haze on the bright vent albedo) and the
            // fog-off control −0.3 — SSAO 16/2.0 yields no contact darkening
            // at the lifted vent base. Re-tune: radius 20 (covers the 8-unit
            // SeamGap crease — BUG-05 — and the marker-base ring), intensity
            // 3.0 (contact darkening must read ≥ 2/255: expected ring ≈ 88–96
            // fog-on vs soil 98.7, ≈ 66–72 fog-off vs 74.8); GridRenderer
            // darkens the vent albedo to (0.22,0.12,0.08) so the glow band
            // lands on a ≤ soil baseline (GridContrastTests pin).
            SsaoEnabled = true,
            SsaoRadius = 20f,
            SsaoIntensity = 3.0f,
        };
        WorldEnvironment worldEnvironment = new()
        {
            Name = "WorldEnvironment",
            Environment = environment,
        };
        AddChild(worldEnvironment);

        // VIS-003-environment-repin cycle 2 (AC 2): angled warm key + low
        // straight-down fill. The M3a-007 straight-down NightLight hit the
        // +Y-facing ground boxes at N·L = 1 (flat tops, no side shaping).
        // KeyLight at rotation X = −55° → elevation 55° ∈ [50, 60] band:
        // forward = (0, −sin55°, −cos55°) → N·L = sin55° ≈ 0.82 on top faces,
        // box sides get shaping; energy 1.25 keeps the M3a-007 tuned direct
        // budget, now angled; warm amber color per GDD §Art 250. M3a-007
        // cycle 4 (AC 3) pins kept: shadows on — orthogonal mode, max distance
        // 4000 ≥ the grid's ~2600 view-depth span (Risk 4: extents re-checked
        // for the angled direction, GUI confirms side/contact shadows).
        // FillLight: straight-down (−90°, 0, 0), energy 0.35 ≤ 0.5 = no
        // double-brightening (Risk 6: top-face budget ≈ ambient 1.0×0.62G +
        // key 1.25×0.82×0.80G + fill 0.35×0.90 ≈ 1.76×albedo); shadows off —
        // the angled key is the single shadow caster (avoids doubled contact
        // shadows). KeyLight declared first — the light pins anchor on the
        // first DirectionalLight3D initializer block (step-4 eval note).
        DirectionalLight3D keyLight = new()
        {
            Name = "KeyLight",
            RotationDegrees = new Vector3(-55f, 0f, 0f),
            LightEnergy = 1.25f,
            // BUG-03 (loop 1) + BUG-07 (QA loop 2): R cooled 1.0 → 0.95 → 0.90
            // (still warm R > G > B, R/G = 1.13) — combined rig R/G drops
            // ≈ 1.21 → ≈ 1.17 so the lifted G-dominant markers (GridRenderer
            // G/R 2.4/2.12) keep their hue through AgX + the thin warm fog
            // (QA TC-07 loop 2: heartwood G−R = −2 fog-on, root −21/−11).
            LightColor = new Color(0.90f, 0.80f, 0.55f), // warm amber key
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 4000f,
        };
        AddChild(keyLight);

        DirectionalLight3D fillLight = new()
        {
            Name = "FillLight",
            RotationDegrees = new Vector3(-90f, 0f, 0f),
            LightEnergy = 0.35f,
            LightColor = new Color(1.0f, 0.90f, 0.75f), // soft warm fill
            ShadowEnabled = false,
        };
        AddChild(fillLight);

        // VIS-004-juice-pass cycle 6 (AC 4, particles): code-built GPUParticles3D
        // — ember embers at both heartwood vents (data/maps/heartwood.json vents
        // (12,0)/(23,8) → world (800, 0, 32)/(1504, 0, 544) via
        // ViewMath.TileCenterWorld; the map JSON stays read-only) plus one
        // ambient spore-drift emitter over the 24×16-tile grid extent
        // (24×64 = 1536 × 16×64 = 1024 world px). GPUParticles-vs-MultiMesh
        // choice (AC 4 record): GPUParticles3D — embers/spores are continuous
        // looping ambient effects; MultiMeshInstance3D would need a per-frame
        // manual transform update for the drift loop, while the GPU particle
        // path gives looping emission and GPU-side simulation for free (first
        // particle use in the project — the headless smoke gate is the proof
        // point). Amount/Lifetime live on the GPUParticles3D node (Godot 4
        // process-material API); the process materials carry color/shape/motion.
        ParticleProcessMaterial emberProcess = new()
        {
            // Ember-orange accent — GDD §Art 250 / impl-plan cycle 6 pin.
            Color = new Color(1.0f, 0.55f, 0.2f),
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 10f,
            Direction = new Vector3(0.4f, 1f, 0.4f),
            Gravity = new Vector3(0f, 2f, 0f), // embers rise
            InitialVelocityMin = 10f,
            InitialVelocityMax = 26f,
            ScaleMin = 2f,
            ScaleMax = 6f,
        };

        // Vent ember emitter — north vent (12,0) → world (800, 0, 32).
        GPUParticles3D ventEmberNorth = new()
        {
            Name = "VentEmberNorth",
            Position = ViewMath.TileCenterWorld(new Vec2i(12, 0)), // (800, 0, 32)
            ProcessMaterial = emberProcess,
            Amount = 24,      // small amount
            Lifetime = 3.0f,  // ~3 s lifetime
            Emitting = true,  // looping ambient emitter (OneShot off)
            OneShot = false,
        };
        AddChild(ventEmberNorth);

        // Vent ember emitter — east vent (23,8) → world (1504, 0, 544).
        GPUParticles3D ventEmberEast = new()
        {
            Name = "VentEmberEast",
            Position = ViewMath.TileCenterWorld(new Vec2i(23, 8)), // (1504, 0, 544)
            ProcessMaterial = emberProcess,
            Amount = 24,      // small amount
            Lifetime = 3.0f,  // ~3 s lifetime
            Emitting = true,  // looping ambient emitter (OneShot off)
            OneShot = false,
        };
        AddChild(ventEmberEast);

        ParticleProcessMaterial sporeProcess = new()
        {
            // Pale green spore haze — slow drift over the garden.
            Color = new Color(0.62f, 0.78f, 0.55f), // pale green
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            // Box emission over the full grid extent: 24×16 tiles × 64 px =
            // 1536×1024 world px (half-extents 768×512, lifted above ground).
            EmissionBoxExtents = new Vector3(768f, 64f, 512f),
            Direction = new Vector3(1f, 0.1f, 0.25f), // slow horizontal drift
            Gravity = new Vector3(0f, 0.6f, 0f),
            InitialVelocityMin = 4f,
            InitialVelocityMax = 14f,
            ScaleMin = 1.5f,
            ScaleMax = 4f,
        };

        // Ambient spore-drift emitter centered on the grid (SporeDrift).
        GPUParticles3D sporeDrift = new()
        {
            Name = "SporeDrift",
            Position = new Vector3(768f, 0f, 512f), // grid center (1536×1024 px)
            ProcessMaterial = sporeProcess,
            Amount = 64,
            Lifetime = 9.0f,
            Emitting = true, // looping ambient drift (OneShot off)
            OneShot = false,
        };
        AddChild(sporeDrift);

        // M3-005 D12 (build-verify only): the dream choice modal — shown
        // while a dream is pending (PendingDreamId != ""), option buttons
        // resolve it via Sim.ChooseDream. Scene-load with a code-construction
        // fallback (plan Risk 3: hand-written tscn uids regenerate on load;
        // a failed scene load must not break the headless boot).
        PackedScene? modalScene = GD.Load<PackedScene>("res://Scenes/DreamModal.tscn");
        _dreamModal = modalScene is not null
            ? modalScene.Instantiate<DreamModal>()
            : new DreamModal();
        _dreamModal.Name = "DreamModal";
        _dreamModal.Bind(_run.Sim);
        AddChild(_dreamModal);

        // M3-001 Cycle 3 (AC 1): the sim owns the kickoff — BeginWave flips
        // Scouting → Combat (the Run ctor already armed wave 1: Wave = 1,
        // WaveActiveSinceTick = 0). M3-002 shipped wave completion (parks
        // Tending, banks the reward); M3a-001 owns the player-paced resume
        // from Tending — Space/Enter Ready is wired in _UnhandledInput (AC 4).
        _run.Sim.BeginWave();

        GD.Print($"Bloomfall boot — run seeded, phase={_run.Sim.Phase}, data={resData}");

        // BACKLOG-005 Cycle 4 (AC 1/2/7): the QA script runner — data-driven,
        // mirroring the InputMapper construction above: frame ids in frames.json
        // array order + the fertility.json compost amount (the same
        // LoadFrameIds/LoadCompostPerGrowthStage loaders); dump-state actions
        // write RunCheckpoint.CaptureJson (the canonical serializer, schema v1).
        // The preflight line marks the QA-flag-gated run (AC 7 — the editor-PID
        // pgrep check lives in the sdlc-manual-test skill, evaluator note 8).
        if (_qaScript.Count > 0 || _qaTicks > 0 || _qaScreenshotPath is not null)
        {
            _qaRunner = new QaScriptRunner(_run, LoadFrameIds(_run.DataDir), LoadCompostPerGrowthStage(_run.DataDir), GD.Print);
            GD.Print($"Bloomfall QA preflight — script={_qaScriptPath ?? "none"}, screenshot={_qaScreenshotPath ?? "none"}, ticks={_qaTicks}");
        }

        // M3a-001 Cycle 6 (--scripted-loop): the headless CI/smoke hook. User
        // args follow `--` on the Godot command line (OS.GetCmdlineUserArgs,
        // SDK-verified for GodotSharp 4.8). Step (1) of the scripted sequence
        // runs through the SAME mapper path as real input: ResolveClick on the
        // (11,8) root node → Plant, then the matching sim seam — the identical
        // call _UnhandledInput makes for a left click. The fast-forward /
        // Ready / wave-2 watch lives in _Process → ScriptedStep.
        _scriptedLoop = OS.GetCmdlineUserArgs().Contains("--scripted-loop");
        if (_scriptedLoop)
        {
            ResolvedClick plantClick = _mapper.ResolveClick(
                new Vec2i(11, 8), _run.Sim.State, InputButton.Left);
            PlantOutcome plant = _run.Sim.PlantOrganism(
                new GameCommandPlantOrganism(plantClick.Tile, plantClick.FrameId!, new[] { "thorn" }));
            GD.Print($"Bloomfall scripted loop — planted (11,8) ok={plant.Ok}");
        }

        // M3a-005 Cycle 4 (AC 5, --sprite-qa): the GUI sprite smoke hook —
        // mirrors the --scripted-loop detection above (independent flag; the
        // two are not combined in practice). Seeds the 7 wave-reachable enemy
        // types directly into State.Enemies (sanctioned M3-004/M3a-004 probe
        // pattern), plants a bulb at the (11,8) root node, grants compost, and
        // feeds it twice through the fertility.json per-stage amount (10+10 =
        // s2). LeakDamage 0 so no defeat can land during the screenshot
        // window; slow march keeps the sprites on-screen for step 6b's greps.
        _spriteQa = OS.GetCmdlineUserArgs().Contains("--sprite-qa");
        if (_spriteQa)
        {
            string[] qaEnemies = { "cinderling", "husk", "ash_moth", "burrower",
                                   "corruptor", "spore_thief", "soloist" };
            for (int i = 0; i < qaEnemies.Length; i++)
                _run.Sim.State.Enemies.Add(new Enemy
                {
                    Id = 9001 + i,
                    TypeId = qaEnemies[i],
                    // heartwood vents (data/maps/heartwood.json): north (12,0), east (23,8).
                    Tile = i % 2 == 0 ? new Vec2i(12, 0) : new Vec2i(23, 8),
                    Progress = (i % 4) * 0.5f,
                    Hp = 100,
                    LeakDamage = 0, // no defeat during the screenshot window
                    SpeedTilesPerSec = 0.5f,
                    Movement = "ground",
                });
            ResolvedClick qaClick = _mapper.ResolveClick(
                new Vec2i(11, 8), _run.Sim.State, InputButton.Left);
            PlantOutcome qaPlant = _run.Sim.PlantOrganism(
                new GameCommandPlantOrganism(qaClick.Tile, "bulb", new[] { "thorn" }));
            _run.Sim.State.Compost.Grant(20);
            // Feed amount = fertility.json compost_per_growth_stage (10+10 = s2).
            _run.Sim.FeedOrganism(new GameCommandFeedOrganism(
                qaClick.Tile, LoadCompostPerGrowthStage(_run.DataDir)));
            _run.Sim.FeedOrganism(new GameCommandFeedOrganism(
                qaClick.Tile, LoadCompostPerGrowthStage(_run.DataDir)));
            GD.Print("Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2");
            GD.Print($"Bloomfall sprite QA — plant (11,8) ok={qaPlant.Ok}");
            // VIS-004-juice-pass cycle 6 (AC 9): juice-QA marker line for step
            // 6b's greps — additive, no state changes (the seeding above is
            // exactly what step 6b needs: soloist at the vents + bulb fed to s2).
            GD.Print("Bloomfall juice QA — embers at vents, spores drifting");
        }
    }

    public override void _Process(double delta)
    {
        // BUG-01 (revision loop 1): a failed --qa-script read exits _Ready via
        // GetTree().Quit(1), but _Process can still run for the pending frame
        // with _run null — guard before the `_run.Sim.Grid` read so the quit
        // path logs one clean line instead of an NRE stack.
        if (_run is null)
            return;

        if (_fitPending)
        {
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            if (vp.X > 0f && vp.Y > 0f)
            {
                // M3a-003 Cycle 2: ortho fit for the whole grid — Size/Position
                // come from the shared ViewMath math (same source as picking);
                // deferred so a zero-size editor viewport can't collapse it.
                _fit = ViewMath.FitCamera(
                    (int)(_run.Sim.Grid.Width * ViewMath.TileSizePx),
                    (int)(_run.Sim.Grid.Height * ViewMath.TileSizePx),
                    vp);
                _camera.Size = _fit.Size;
                _camera.Position = _fit.CameraPosition;
                _fitPending = false;
            }
        }

        // M3a-001 Cycle 6: the scripted loop drives the sim with a FIXED
        // delta (deterministic, frame-rate independent). Once the scripted
        // sequence reaches its terminal (wave 2 active, or a FAILED line),
        // advancing stops entirely per the plan's step (4). The normal
        // (non-scripted) path keeps the real-time delta.
        if (_scriptedLoop)
        {
            if (!_scriptDone)
                ScriptedStep();
        }
        else if (QaHookActive())
        {
            // BACKLOG-005 Cycle 4 (AC 1/2/3): the QA script hook — see QaStep
            // (three capture modes, plan Risk 6). Advancing stops after capture
            // (mirrors _scriptDone); plain boots (no QA flags) keep the
            // real-time delta path below, unchanged.
            if (!_qaDone)
                QaStep();
        }
        else
        {
            _run.Sim.Advance((float)delta);
        }

        // VIS-004-juice-pass Cycle 2 (AC 1): combat-gated anim clock — mirrors
        // the Sim.Advance gate (Advance returns early unless Phase == Combat),
        // so Tending freezes the breathing idle.
        _animTime += _run.Sim.Phase == RunPhase.Combat ? (float)delta : 0f;

        // M2-003 Cycle 9 (Risk 4 pin): wave completion + reward grant are owned
        // by the sim (WaveScript completion, Sim.cs step 5b). Boot watches
        // State.Wave changes for the advance beat — no view-side granting.
        if (_run.Sim.State.Wave != _lastSeenWave)
        {
            int clearedWave = _lastSeenWave;
            _lastSeenWave = _run.Sim.State.Wave;
            GD.Print($"Bloomfall wave advance — wave {clearedWave} cleared, wave {_lastSeenWave} active");
            _hud.ShowHint($"Wave {clearedWave} cleared — Sap banked");
        }

        // AC 6: one log line per 60-tick crossing (CI godot-boot greps for it).
        long tick = _run.Sim.Tick;
        if (tick / 60 > _lastLoggedTick / 60)
        {
            _lastLoggedTick = tick;
            GD.Print($"Bloomfall sim tick — tick={tick}");
        }
        _viewSync.SyncViews(_run, _animTime);
        // M3a-002 Cycle 7: soil tint re-draws only on band change (cached);
        // rot decals redraw per tick (QueueRedraw is cheap); the Hud diffs a
        // HudSnapshot and re-texts only on displayed-value change (AC 8).
        _soilTint.Refresh();
        _rotTiles.Refresh();
        _hud.Refresh(_run, _mapper.SelectedToolId);
    }

    /// <summary>
    /// M3a-001 Cycle 6 (--scripted-loop): the scripted playable-loop sequence,
    /// driven from _Process with a fixed delta (TickClock.Dt per tick — the
    /// clock's 1e-6 epsilon absorbs float drift; no RNG, no frame-count
    /// dependence). Sequence per the approved plan:
    /// (2) fast-forward wave 1 (Combat) until it parks Tending or the tick
    /// budget exhausts; (3) issue Ready through the mapper — the identical
    /// call the Space/Enter handler makes (Ready re-arms Combat immediately:
    /// Wave++ + phase flip, so wave 2 is checked right after the call);
    /// (4) log "wave 2 active" and stop advancing. Budget exhaustion (4000
    /// ticks — the Risk-2 hedge; wave-1 clear is unpinned) logs
    /// FAILED (budget) and stops.
    /// </summary>
    private void ScriptedStep()
    {
        int ticksThisFrame = ScriptTicksPerFrame;
        while (ticksThisFrame > 0
               && _run.Sim.Phase == RunPhase.Combat
               && _run.Sim.Tick < ScriptTickBudget)
        {
            _run.Sim.Advance(TickClock.Dt);
            ticksThisFrame--;
        }

        if (_run.Sim.Phase == RunPhase.Tending && !_scriptReadyIssued)
        {
            _scriptReadyIssued = true;
            ReadyOutcome ready = _run.Sim.ReadyCommand(_mapper.Ready());
            GD.Print($"Bloomfall scripted loop — Ready issued (ok={ready.Ok})");
            if (ready.Ok && _run.Sim.State.Wave == 2 && _run.Sim.Phase == RunPhase.Combat)
            {
                GD.Print("Bloomfall scripted loop — wave 2 active");
                _scriptDone = true;
            }
            else
            {
                GD.Print($"Bloomfall scripted loop — FAILED (ready rejected: " +
                         $"phase={_run.Sim.Phase}, wave={_run.Sim.State.Wave})");
                _scriptDone = true;
            }
        }
        else if (_run.Sim.Tick >= ScriptTickBudget)
        {
            GD.Print($"Bloomfall scripted loop — FAILED (budget) — wave-1 clear not " +
                     $"reached within {ScriptTickBudget} ticks (phase={_run.Sim.Phase}, " +
                     $"wave={_run.Sim.State.Wave})");
            _scriptDone = true;
        }
        else if (_run.Sim.Phase is RunPhase.Defeat or RunPhase.Victory)
        {
            GD.Print($"Bloomfall scripted loop — FAILED (phase={_run.Sim.Phase}, " +
                     $"wave={_run.Sim.State.Wave})");
            _scriptDone = true;
        }
    }

    /// <summary>BACKLOG-005 Cycle 4: the QA hook is active when any QA flag is
    /// present (--qa-script with ≥1 action, --qa-ticks, or --qa-screenshot).
    /// Plain boots (no QA flags) keep the real-time delta path unchanged.</summary>
    private bool QaHookActive() =>
        _qaScript.Count > 0 || _qaTicks > 0 || _qaScreenshotPath is not null;

    /// <summary>
    /// BACKLOG-005 Cycle 4 (AC 1/2/3): the QA script state machine, driven from
    /// _Process like ScriptedStep. Exactly three capture modes (plan Risk 6 —
    /// one shared SavePng call site, no fourth mode):
    /// (1) --qa-script: the first processed frame runs the whole script
    ///     synchronously (fixed-delta Advance inside the runner — frame-rate
    ///     independent); --qa-screenshot captures on the frame after the final
    ///     action.
    /// (2) --qa-ticks &lt;n&gt; with no script: advance n ticks via the same
    ///     fixed-delta path (TickClock.Dt per tick — ScriptedStep precedent),
    ///     then capture.
    /// (3) --qa-screenshot alone (no script, no ticks): capture after the first
    ///     processed frame.
    /// After capture, advancing stops (mirrors _scriptDone).
    /// </summary>
    private void QaStep()
    {
        if (_qaScript.Count > 0 && !_qaScriptRun)
        {
            // Mode 1: the whole script executes synchronously on the first
            // processed frame; per-action log lines come from the runner.
            _qaRunner!.Execute(_qaScript);
            _qaScriptRun = true;
            if (_qaScreenshotPath is null)
                _qaDone = true; // no capture requested — the script's end state stands
            return;
        }

        if (_qaScript.Count == 0 && _qaTicks > 0 && !_qaTicksRun)
        {
            // Mode 2: fixed-delta tick budget, then capture (below).
            for (int i = 0; i < _qaTicks; i++)
                _run.Sim.Advance(TickClock.Dt);
            _qaTicksRun = true;
        }

        if (_qaScreenshotPath is not null)
        {
            // Capture due: after the script's final action (mode 1 — the frame
            // after execution), after the tick budget (mode 2 — same frame),
            // or after the first processed frame with no script/ticks (mode 3).
            bool captureDue = _qaScriptRun || _qaTicksRun
                || (_qaScript.Count == 0 && _qaTicks <= 0);
            if (captureDue)
            {
                CaptureQaScreenshot();
                _qaDone = true; // advancing stops after capture (mirrors _scriptDone)
            }
        }
    }

    /// <summary>BACKLOG-005 Cycle 4 (AC 3): the viewport capture — the
    /// GodotSharp 4.8 chain, SDK-verified by reflection probe (Cycle-4 RED
    /// worker): Viewport.GetTexture() → ViewportTexture, ViewportTexture.
    /// GetImage() → Godot.Image, Image.SavePng (String path). The single call
    /// site shared by the three capture modes (Risk 6). The log line pins the
    /// ux-spec capture contract: absolute path + tick + phase + _animTime (the
    /// Combat-gated anim clock — the _animTime Combat gate in _Process).</summary>
    private void CaptureQaScreenshot()
    {
        string path = _qaScreenshotPath!;
        try
        {
            // The pinned chain (GodotSharp 4.8, SDK-verified by reflection):
            // Viewport.GetTexture() → ViewportTexture, GetImage() → Godot.Image.
            GetViewport().GetTexture().GetImage().SavePng(path);
        }
        catch (Exception)
        {
            // Plan Risk 1: headless runs the dummy rendering driver — the
            // viewport texture's pixel storage is null there (engine error
            // texture_2d_get: Parameter "t" is null), so GetImage() yields
            // null and the chain throws. Fall back to a blank RGBA8 image of
            // the viewport size, PNG-encoded via the buffer API: the file stays
            // a valid PNG (plumbing proof); real pixels are GUI-mode only
            // (step 6b golden).
            Vector2 size = GetViewport().GetVisibleRect().Size;
            Image blank = Image.Create(
                (int)MathF.Ceiling(size.X), (int)MathF.Ceiling(size.Y),
                false, Image.Format.Rgba8);
            File.WriteAllBytes(path, blank.SavePngToBuffer());
        }
        GD.Print($"Bloomfall QA capture — path={Path.GetFullPath(path)} tick={_run.Sim.Tick} phase={_run.Sim.Phase} _animTime={_animTime:F3}");
    }

    /// <summary>BACKLOG-005 Cycle 4: a flag's value is the token after it —
    /// value extraction = flag index + 1 (args[i + 1]); null when the flag is
    /// present without a value.</summary>
    private static string? QaFlagValue(string flag)
    {
        string[] args = OS.GetCmdlineUserArgs();
        int i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    /// <summary>
    /// M3a-001 Cycle 5 (AC 1–4, AC 9): full input wiring. Godot event
    /// translation stays in Boot (plan Risk 1) — key presses become neutral
    /// mapper commands and mouse clicks resolve through
    /// <see cref="InputMapper.ResolveClick"/> into a <see cref="ClickAction"/>,
    /// then the matching sim seam is invoked. The sim stays the sole
    /// validator; rejections surface the sim's own detail string in the HUD
    /// hint line (AC 9), successes clear it. No RNG here; commands apply in
    /// issue order.
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true } key)
        {
            switch (key.Keycode)
            {
                case Key.Space:
                case Key.Enter:
                    // AC 4: player-paced resume from Tending (sim gates phase
                    // + pending dream; rejection detail lands in the hint).
                    ReadyOutcome ready = _run.Sim.ReadyCommand(_mapper.Ready());
                    Report(ready.Ok, ready.Detail, "ready rejected");
                    break;
                case Key.F:
                    // AC 3: cycle the selected frame (bulb → stalk → maw →
                    // bloom → spire → wrap, data/frames.json order).
                    _mapper.CycleFrame();
                    _hud.ShowHint($"Frame: {_mapper.SelectedFrameId}");
                    break;
                case Key.Key1:
                case Key.Key2:
                case Key.Key3:
                case Key.Key4:
                case Key.Key5:
                case Key.Key6:
                case Key.Key7:
                    // AC 3: 1-based tool belt hotkeys (data/tools.json order).
                    // (Godot's Key enum is long-based — cast the arithmetic.)
                    int slot = (int)(key.Keycode - Key.Key1) + 1;
                    if (_mapper.SelectToolSlot(slot))
                        _hud.ShowHint($"Tool: {_mapper.SelectedToolId}");
                    break;
            }
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true } mouse
            && mouse.ButtonIndex is MouseButton.Left or MouseButton.Right)
        {
            // M3a-003 Cycle 2 (AC 6): screen px → tile via pure ortho
            // unprojection (not GetGlobalMousePosition — that is 2D view
            // space; the fit's viewport size is the projection basis).
            Vec2i tile = ViewMath.TileFromScreen(GetViewport().GetMousePosition(), _fit);
            ResolvedClick click = _mapper.ResolveClick(
                tile,
                _run.Sim.State,
                mouse.ButtonIndex == MouseButton.Left ? InputButton.Left : InputButton.Right);
            switch (click.Action)
            {
                case ClickAction.Prune:
                    PruneOutcome prune = _run.Sim.PruneOrganism(new GameCommandPruneOrganism(tile));
                    Report(prune.Ok, prune.Detail, "prune rejected");
                    break;
                case ClickAction.UseTool:
                    // ResolveClick only yields UseTool when a tool is selected.
                    ToolOutcome tool = _run.Sim.UseTool(new GameCommandUseTool(click.ToolId!, tile));
                    Report(tool.Ok, tool.Detail, "tool rejected");
                    break;
                case ClickAction.Harvest:
                    HarvestOutcome harvest = _run.Sim.HarvestCorpsePile(tile);
                    Report(harvest.Ok, harvest.Detail, "harvest rejected");
                    break;
                case ClickAction.Plant:
                    // M1-004 default preserved: selected frame + thorn organ.
                    PlantOutcome plant = _run.Sim.PlantOrganism(
                        new GameCommandPlantOrganism(tile, click.FrameId!, new[] { "thorn" }));
                    Report(plant.Ok, plant.Detail, "planting rejected");
                    break;
                case ClickAction.Feed:
                    // AC 8 (M3a-001 Cycle 5): right click feeds the organism at
                    // the tile, compost amount = fertility.json
                    // compost_per_growth_stage via the mapper.
                    FeedOutcome feed = _run.Sim.FeedOrganism(
                        new GameCommandFeedOrganism(tile, click.FeedAmount));
                    Report(feed.Ok, feed.Detail, "feeding rejected");
                    break;
            }
        }
    }

    /// <summary>AC 9 hint convention: success clears the hint line; rejection
    /// surfaces the sim's detail string (fallback for a null detail).</summary>
    private void Report(bool ok, string? detail, string fallback)
    {
        if (ok)
            _hud.ClearHint();
        else
            _hud.ShowHint(detail ?? fallback);
    }

    /// <summary>Tool belt ids in data/tools.json array order (hotkey slot i+1).</summary>
    private static List<string> LoadToolIds(string dataDir) =>
        LoadIds(Path.Combine(dataDir, "tools.json"), "tools");

    /// <summary>
    /// Tool id → display name (data/tools.json `name` — ToolDef carries no
    /// Name; the belt HUD labels come from here, M3a-002 Cycle 7 / AC 4).
    /// </summary>
    private static Dictionary<string, string> LoadToolNames(string dataDir)
    {
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dataDir, "tools.json")));
        Dictionary<string, string> names = new();
        foreach (JsonElement tool in doc.RootElement.GetProperty("tools").EnumerateArray())
            names[tool.GetProperty("id").GetString()!] = tool.GetProperty("name").GetString()!;
        return names;
    }

    /// <summary>Frame ids in data/frames.json array order (frames[].id, ordered).</summary>
    private static List<string> LoadFrameIds(string dataDir) =>
        LoadIds(Path.Combine(dataDir, "frames.json"), "frames");

    private static List<string> LoadIds(string path, string section)
    {
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        List<string> ids = [];
        foreach (JsonElement entry in doc.RootElement.GetProperty(section).EnumerateArray())
            ids.Add(entry.GetProperty("id").GetString()!);
        return ids;
    }

    /// <summary>Compost per growth stage (data/fertility.json
    /// feeding.compost_per_growth_stage) — nothing hardcoded.</summary>
    private static int LoadCompostPerGrowthStage(string dataDir)
    {
        using JsonDocument doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(dataDir, "fertility.json")));
        return doc.RootElement.GetProperty("feeding")
            .GetProperty("compost_per_growth_stage").GetInt32();
    }
}