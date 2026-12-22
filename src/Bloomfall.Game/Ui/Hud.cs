using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.Ui;

/// <summary>
/// Pure label formatting (Cycle 7, headless-testable core): the four minimal
/// HUD strings. Wave is honest <see cref="Bloomfall.Sim.Core.RunState.Wave"/>
/// — 1 from run start (M2-003: the sim's WaveScript activates wave 1 and
/// advances it on completion; no WaveDirector until M3-002). M3-001 Cycle 8:
/// the phase label shows the current <see cref="RunPhase"/> (Scouting →
/// Combat → Tending cycle) so the player can see the frozen/parked state.
/// </summary>
public static class HudLabels
{
    public static (string Sap, string Wave, string Tick, string Phase) Format(
        int sapLevel, int wave, int tick, RunPhase phase) =>
        ($"Sap Level: {sapLevel}", $"Wave: {wave}", $"Tick: {tick}", $"Phase: {phase}");
}

/// <summary>
/// Minimal HUD (ARCHITECTURE §2 Ui/Hud.cs): Sap Level / Wave / Tick / Phase
/// labels. Label text is assigned only when a displayed value changes (cached
/// last values) — no per-frame string allocation (impl-plan Cycle 7).
/// </summary>
public partial class Hud : CanvasLayer
{
    private readonly Label _sapLabel = new();
    private readonly Label _waveLabel = new();
    private readonly Label _tickLabel = new();
    private readonly Label _phaseLabel = new();
    private readonly Label _hintLabel = new();

    private int _lastSap = int.MinValue;
    private int _lastWave = int.MinValue;
    private int _lastTick = int.MinValue;
    private RunPhase? _lastPhase = null;

    public Hud()
    {
        _sapLabel.Position = new Vector2(16, 16);
        _waveLabel.Position = new Vector2(16, 40);
        _tickLabel.Position = new Vector2(16, 64);
        // M3-001 Cycle 8: phase label under the tick line.
        _phaseLabel.Position = new Vector2(16, 88);
        // M1-004 Cycle 9: planting-rejection / wave-clear hint line.
        _hintLabel.Position = new Vector2(16, 112);
        AddChild(_sapLabel);
        AddChild(_waveLabel);
        AddChild(_tickLabel);
        AddChild(_phaseLabel);
        AddChild(_hintLabel);
    }

    /// <summary>Show a transient hint (planting rejection detail, wave clear).
    /// Cleared by the next successful action or <see cref="ClearHint"/>.</summary>
    public void ShowHint(string text) => _hintLabel.Text = text;

    /// <summary>Clear the hint line (e.g. on a successful plant).</summary>
    public void ClearHint() => _hintLabel.Text = "";

    /// <summary>Refresh labels from the run; only changed values re-text.</summary>
    public void Refresh(Run run)
    {
        int sap = run.Sim.State.SapLevel;
        int wave = run.Sim.State.Wave;
        int tick = (int)run.Sim.Tick; // Tick is long; HUD labels are int
        RunPhase phase = run.Sim.State.Phase;

        if (sap != _lastSap)
        {
            _lastSap = sap;
            _sapLabel.Text = HudLabels.Format(sap, wave, tick, phase).Sap;
        }
        if (wave != _lastWave)
        {
            _lastWave = wave;
            _waveLabel.Text = HudLabels.Format(sap, wave, tick, phase).Wave;
        }
        if (tick != _lastTick)
        {
            _lastTick = tick;
            _tickLabel.Text = HudLabels.Format(sap, wave, tick, phase).Tick;
        }
        if (phase != _lastPhase)
        {
            _lastPhase = phase;
            _phaseLabel.Text = HudLabels.Format(sap, wave, tick, phase).Phase;
        }
    }
}