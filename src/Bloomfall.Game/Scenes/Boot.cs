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
using Godot;

namespace Bloomfall.Game.Scenes;

/// <summary>
/// Boot scene (M0-003 wiring, impl-plan Cycle 7): constructs the seeded run,
/// builds the view layer children in code (Boot.tscn stays a bare Node2D),
/// and drives sim → view sync → HUD from _Process. The view never steps the
/// sim; it only projects RunState.
/// </summary>
public partial class Boot : Node2D
{
    private Run _run = null!;
    private GridRenderer _grid = null!;
    private SoilTintView _soilTint = null!; // M3a-002 Cycle 7 (AC 5): band-tinted soil overlay.
    private RotTileView _rotTiles = null!;  // M3a-002 Cycle 7 (AC 6): rot tile decals.
    private ViewSyncNode _viewSync = null!;
    private Hud _hud = null!;
    private Camera2D _camera = null!;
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

        _camera = new Camera2D { Name = "Camera2D", Position = new Vector2(768, 512) };
        // Fit the whole grid into the viewport so vents (map edges) are not
        // cropped. Deferred to the first frame with a laid-out viewport: the
        // editor's embedded run reports a zero-size viewport in _Ready, which
        // would collapse the camera zoom to 0 (grey screen).
        AddChild(_camera);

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
    }

    public override void _Process(double delta)
    {
        if (_fitPending)
        {
            Vector2 vp = GetViewport().GetVisibleRect().Size;
            if (vp.X > 0f && vp.Y > 0f)
            {
                float zoom = MathF.Min(vp.X / (_run.Sim.Grid.Width * ViewMath.TileSizePx),
                                       vp.Y / (_run.Sim.Grid.Height * ViewMath.TileSizePx));
                _camera.Zoom = new Vector2(zoom, zoom);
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
            Vec2i tile = ViewMath.TileFromWorld(GetGlobalMousePosition());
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