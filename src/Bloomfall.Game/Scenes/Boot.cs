using System;
using System.IO;
using Bloomfall.Game.Ui;
using Bloomfall.Game.View;
using Bloomfall.Sim;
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
}