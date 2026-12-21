using System;
using System.IO;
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
    private ViewSyncNode _viewSync = null!;
    private Hud _hud = null!;
    private Camera2D _camera = null!;
    private bool _fitPending = true;
    // AC 6 / CI godot-boot: log one line per 60-tick crossing so the headless
    // boot job can prove the sim actually ticks. Reads Sim.Tick (long) only.
    private long _lastLoggedTick;
    // M1-004 Cycle 9 (D3): Boot-side one-shot wave reward. SpawnQueue has no
    // pending query, so the last due tick is derived from data/waves/
    // heartwood.json and everSpawned is tracked by observing State.Enemies.
    private long _wave1LastDueTick = 150; // wave-1 pin fallback: (6−1)×30
    private bool _wave1EverSpawned;
    private bool _wave1RewardGranted;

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

        // Children in code: static grid, pooled enemy views, minimal HUD,
        // camera centered on the 24×16 grid at 64 px/tile → (768, 512) px.
        _grid = new GridRenderer { Name = "GridRenderer" };
        _grid.Setup(_run.Sim.Grid);
        AddChild(_grid);

        _viewSync = new ViewSyncNode { Name = "ViewSync" };
        AddChild(_viewSync);

        _hud = new Hud { Name = "Hud" };
        AddChild(_hud);

        _camera = new Camera2D { Name = "Camera2D", Position = new Vector2(768, 512) };
        // Fit the whole grid into the viewport so vents (map edges) are not
        // cropped. Deferred to the first frame with a laid-out viewport: the
        // editor's embedded run reports a zero-size viewport in _Ready, which
        // would collapse the camera zoom to 0 (grey screen).
        AddChild(_camera);

        // M1-004 Cycle 9 (D2, Risk 3 deviation — M1-001 knowledge #2 precedent):
        // Boot-side kickoff. No WaveDirector until M3-002, so Boot sets the
        // phase/wave directly and the sim's existing Combat-phase machinery
        // (spawn releases, sap trickle, planting gate) runs as-is.
        _run.Sim.State.Phase = RunPhase.Combat;
        _run.Sim.State.Wave = 1;

        // D3 reward-gate inputs: derive the wave-1 last due tick from the
        // shipped wave table (res://res/data after SyncData, repo data otherwise).
        string wavesPath = Path.Combine(resData, "waves", "heartwood.json");
        if (!File.Exists(wavesPath))
        {
            DirectoryInfo? dir = new(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
                dir = dir.Parent;
            if (dir is not null)
                wavesPath = Path.Combine(dir.FullName, "data", "waves", "heartwood.json");
        }
        if (File.Exists(wavesPath))
        {
            WaveRewardGate.Wave1Schedule schedule = WaveRewardGate.ParseWave1Schedule(wavesPath);
            _wave1LastDueTick = schedule.LastDueTick;
        }

        GD.Print($"Bloomfall boot — run seeded, phase={_run.Sim.Phase}, data={resData}");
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

        _run.Sim.Advance((float)delta);

        // M1-004 Cycle 9 (D3): one-shot wave-1 reward. everSpawned is tracked
        // by the lane becoming non-empty (SpawnQueue exposes no pending query).
        if (_run.Sim.State.Enemies.Count > 0)
            _wave1EverSpawned = true;
        if (!_wave1RewardGranted
            && WaveRewardGate.IsComplete(_run.Sim.State.Enemies.Count, _run.Sim.Tick,
                _wave1LastDueTick, _wave1EverSpawned))
        {
            _wave1RewardGranted = true;
            _run.Sim.GrantWaveReward(1); // +30 Sap into the wallet (one-shot)
            _hud.ShowHint("Wave 1 cleared — +30 Sap");
        }

        // AC 6: one log line per 60-tick crossing (CI godot-boot greps for it).
        long tick = _run.Sim.Tick;
        if (tick / 60 > _lastLoggedTick / 60)
        {
            _lastLoggedTick = tick;
            GD.Print($"Bloomfall sim tick — tick={tick}");
        }
        _viewSync.SyncViews(_run);
        _hud.Refresh(_run);
    }

    /// <summary>
    /// M1-004 Cycle 9 (AC 1): click-to-plant. Left click maps the global mouse
    /// position to a tile (ViewMath.TileFromWorld, Cycle 2) and plants a Bulb
    /// with the Thorn organ via the sim's deterministic validation chain;
    /// rejections surface the sim's own detail string in the HUD hint line.
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            Vec2i tile = ViewMath.TileFromWorld(GetGlobalMousePosition());
            PlantOutcome outcome = _run.Sim.PlantOrganism(
                new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
            if (outcome.Ok)
                _hud.ClearHint();
            else
                _hud.ShowHint(outcome.Detail ?? "planting rejected");
        }
    }
}