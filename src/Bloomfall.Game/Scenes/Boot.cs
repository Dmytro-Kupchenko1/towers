using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Bloomfall.Game.Input;
using Bloomfall.Game.Ui;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Godot;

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

    public override void _Ready()
    {
        // AC 5: data root resolution. SyncData copies data/ → res/data, and
        // res:// maps to the project root, so the exported/editor path is
        // res://res/data — NOT res://data. Fall back to the repo-root walk
        // (new Run(seed)) before the first SyncData run.
        // (GodotSharp 4.8 has no Project.GetResourcePath; ProjectSettings.
        // GlobalizePath is the res://→absolute-path equivalent.)
        string resData = ProjectSettings.GlobalizePath("res://res/data");
        _run = File.Exists(Path.Combine(resData, "maps", "heartwood.json"))
            ? new Run(seed: 1234, dataRoot: resData)
            : new Run(seed: 1234);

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

        // M3a-003-25d loop-1 L1-B (BUG-01 part 2): explicit environment —
        // before this, NO WorldEnvironment existed anywhere (project.godot
        // has no environment section, Boot.tscn is a bare Node3D), and the
        // lit Ground_Base albedo rendered pixel-identical to the engine
        // default clear color (QA TC-10: south-row diff 0 < 10). Solid
        // dark-night background (~ (10, 13, 23)) contrasts the soil tones;
        // ambient uses the Color source (there is no sky to sample); the
        // straight-down DirectionalLight below makes the +Y-facing ground
        // quads read at full albedo under the ≤ 1.5× baked
        // AmbientCompensation (GridRenderer). Godot 4.8 API names
        // (BGMode.Color / AmbientSource.Color — nested enums are NOT
        // *Enum-suffixed in GodotSharp 4.8) verified by compiling.
        Godot.Environment environment = new()
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.04f, 0.05f, 0.09f), // dark night ≈ (10, 13, 23)
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightEnergy = 1.0f,
            AmbientLightColor = new Color(0.35f, 0.38f, 0.45f), // cool night fill
            // M3a-007-25d cycle 4 (AC 3): SSAO adds contact shading between
            // the extruded boxes (plan decision record: radius 32, intensity
            // 2.0). GodotSharp 4.8 property names SsaoEnabled/SsaoRadius/
            // SsaoIntensity — compile-verified.
            SsaoEnabled = true,
            SsaoRadius = 32f,
            SsaoIntensity = 2.0f,
        };
        WorldEnvironment worldEnvironment = new()
        {
            Name = "WorldEnvironment",
            Environment = environment,
        };
        AddChild(worldEnvironment);

        // Ambient alone leaves the lane-vs-base albedo delta below the QA
        // threshold; a DirectionalLight pointing straight down (forward
        // (0,0,−1) rotated −90° about X → (0,−1,0)) hits the +Y-facing
        // ground boxes at N·L = 1 (energy 1.25 — tuned up from 1.0 so the
        // lane-vs-base tint delta clears the QA ≥ 8 bar with margin).
        // M3a-007-25d cycle 4 (AC 3): shadows on — orthogonal mode (the
        // straight-down light casts the extruded boxes' side/top shading),
        // max distance 4000 covers the grid's ~2600 view-depth span with
        // margin. GodotSharp 4.8 enum spelling compile-verified:
        // DirectionalLight3D.ShadowMode is a NESTED enum with values
        // Orthogonal/Parallel2Splits/Parallel4Splits (no *Enum suffix).
        DirectionalLight3D nightLight = new()
        {
            Name = "NightLight",
            RotationDegrees = new Vector3(-90f, 0f, 0f),
            LightEnergy = 1.25f,
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 4000f,
        };
        AddChild(nightLight);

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
        }
    }

    public override void _Process(double delta)
    {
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
        else
        {
            _run.Sim.Advance((float)delta);
        }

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
        _viewSync.SyncViews(_run);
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