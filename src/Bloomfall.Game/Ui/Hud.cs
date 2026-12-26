using System;
using System.Collections.Generic;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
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
/// HUD rebuild (M3a-002 Cycle 7, ACs 1–8): wallet labels (Sap / Compost /
/// Sap Level — distinct labels per the M1-001 naming rule), a giant fertility
/// meter with band markers from <c>run.Sim.FertilityBands</c> (never
/// hardcoded), wave + tick + phase labels (<see cref="HudLabels.Format"/>'s
/// 4-tuple stays intact), the wave preview panel (Scouting/Tending only —
/// <see cref="HudModel.PreviewFor"/> nulls the rest), the 7-slot tool belt
/// with cooldown + selection highlight, and the Victory/Defeat overlay panels
/// with one "back" button (Q6: no menu scene exists —
/// <c>GetTree().ReloadCurrentScene()</c>; M7-002 owns the real handoff).
/// AC 8: the cached-last-values pattern extends to ALL displayed fields via
/// <see cref="HudModel.HudSnapshot"/> + <see cref="HudModel.NeedsUpdate"/> —
/// label re-text (and meter/belt/overlay rebuilds) happen only when a
/// displayed value actually changed; no per-frame string allocation.
/// Godot API stays here (eval note 4); the pure projections live in
/// <see cref="HudModel"/>. ShowHint/ClearHint are kept for Boot (AC 9).
/// </summary>
public partial class Hud : CanvasLayer
{
    // Layout constants are presentation-only (Q5: the GDD pins no HUD geometry;
    // 1152×648 is the default Godot window size).
    private const float MeterWidth = 360f;
    private const float MeterHeight = 28f;
    private const float MeterX = 396f; // (1152 − 360) / 2 — top center
    private const float MeterY = 12f;
    private const float BeltSlotWidth = 120f;
    private const float BeltSlotHeight = 52f;
    private const float BeltGap = 8f;
    private const float BeltY = 580f; // bottom of the default window

    // Wallet labels (M1-001: wallet "Sap:" ≠ Heartwood "Sap Level:").
    private readonly Label _sapLabel = new();
    private readonly Label _compostLabel = new();
    private readonly Label _sapLevelLabel = new();

    // Wave / tick / phase labels (HudLabels.Format 4-tuple, AC 2).
    private readonly Label _waveLabel = new();
    private readonly Label _tickLabel = new();
    private readonly Label _phaseLabel = new();

    // AC 9 hint line (Boot's ShowHint/ClearHint).
    private readonly Label _hintLabel = new();

    // Giant fertility meter: fill rect + data-driven band markers + readout.
    private readonly Control _meterRoot = new();
    private readonly ColorRect _meterFill = new();
    private readonly BandMarkers _meterMarkers = new();
    private readonly Label _fertilityLabel = new();

    // Preview panel (Scouting/Tending only; PreviewFor nulls Combat/Victory/Defeat).
    private readonly Label _previewLabel = new();

    // Tool belt: one slot view per data/tools.json entry (array order).
    private readonly List<BeltSlotView> _beltSlots = new();
    private IReadOnlyList<string> _toolOrder = Array.Empty<string>();
    private IReadOnlyDictionary<string, string> _toolNames = new Dictionary<string, string>();

    // Victory/Defeat overlay (AC 7 / Q6): hidden until a terminal phase.
    private readonly Control _overlayRoot = new();
    private readonly Label _overlayTitle = new();
    private readonly Label _overlayBody = new();

    // AC 8: cached last snapshot — the only diff state.
    private HudModel.HudSnapshot? _lastSnapshot;

    public Hud()
    {
        // Revision loop 1 (6c defect 3, bible §6): every left-column label got
        // an explicit Size — the zero-size default made the hint/preview lines
        // a free-floating glyph stack, and in the modal-open / high-fertility-
        // rot goldens the dark soil-band seam (screen y≈248) cut straight
        // through the preview's vent line ("vent_north: … struck through").
        // The wallet labels keep their 24px row pitch; the hint stays at
        // (16,160) with an explicit box; the preview panel moves to (120,272)
        // so all three preview lines sit clear of the band seam and the
        // diagonal soil stripe (x≈9–101 through y 272–372).
        _sapLabel.Position = new Vector2(16, 16);
        _sapLabel.Size = new Vector2(320, 22);
        _compostLabel.Position = new Vector2(16, 40);
        _compostLabel.Size = new Vector2(320, 22);
        _sapLevelLabel.Position = new Vector2(16, 64);
        _sapLevelLabel.Size = new Vector2(320, 22);
        _waveLabel.Position = new Vector2(16, 88);
        _waveLabel.Size = new Vector2(320, 22);
        _tickLabel.Position = new Vector2(16, 112);
        _tickLabel.Size = new Vector2(320, 22);
        _phaseLabel.Position = new Vector2(16, 136);
        _phaseLabel.Size = new Vector2(320, 22);
        _hintLabel.Position = new Vector2(16, 160);
        _hintLabel.Size = new Vector2(560, 22);
        AddChild(_sapLabel);
        AddChild(_compostLabel);
        AddChild(_sapLevelLabel);
        AddChild(_waveLabel);
        AddChild(_tickLabel);
        AddChild(_phaseLabel);
        AddChild(_hintLabel);

        // Giant fertility meter (top center): fill width tracks the fertility
        // value; band markers come from data/fertility.json bands (never
        // hardcoded). Placeholder colors (Q5: identity/stability only).
        _meterRoot.Position = new Vector2(MeterX, MeterY);
        _meterRoot.Size = new Vector2(MeterWidth, MeterHeight);
        _meterFill.Color = new Color(0.30f, 0.45f, 0.20f, 0.85f);
        _meterFill.Size = new Vector2(0, MeterHeight);
        // BUG-01 fix: Godot Controls do not auto-size from their parent — the
        // marker layer kept the default Size = (0,0), collapsing every boundary
        // tick to a zero-length segment at relative x=0 (invisible markers,
        // step 6b TC-02). Size it explicitly to the meter, like _meterFill.
        _meterMarkers.Size = new Vector2(MeterWidth, MeterHeight);
        _meterRoot.AddChild(_meterFill);
        _meterRoot.AddChild(_meterMarkers);
        AddChild(_meterRoot);
        _fertilityLabel.Position = new Vector2(MeterX, MeterY + MeterHeight + 4);
        AddChild(_fertilityLabel);

        // Preview panel: explicit offset + size (defect 3) — (120,272) puts the
        // three preview lines (Wave / Sap / vent compositions) below the soil-
        // band seam and right of the diagonal stripe, and the box stops them
        // from free-floating as un-sized glyphs.
        _previewLabel.Position = new Vector2(120, 272);
        _previewLabel.Size = new Vector2(560, 100);
        _previewLabel.Visible = false; // shown only when a preview exists
        AddChild(_previewLabel);

        // Overlay: full-screen shade + centered panel + one "back" button.
        _overlayRoot.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _overlayRoot.Visible = false;
        ColorRect shade = new() { Color = new Color(0f, 0f, 0f, 0.6f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _overlayRoot.AddChild(shade);
        PanelContainer panel = new() { Name = "OverlayPanel", Position = new Vector2(376f, 220f) };
        VBoxContainer box = new();
        _overlayTitle.Name = "OverlayTitle";
        _overlayBody.Name = "OverlayBody";
        Button backButton = new() { Name = "BackButton", Text = "Back" };
        // Q6: no menu scene exists — reload the current scene (fresh run);
        // M7-002 owns the real menu handoff. Godot API stays in the Hud (eval note 4).
        backButton.Pressed += () => GetTree().ReloadCurrentScene();
        box.AddChild(_overlayTitle);
        box.AddChild(_overlayBody);
        box.AddChild(backButton);
        panel.AddChild(box);
        _overlayRoot.AddChild(panel);
        AddChild(_overlayRoot);
    }

    /// <summary>
    /// Build the belt slot views — one per data/tools.json entry (array
    /// order; seven in the shipped data, never hardcoded as seven). Call
    /// before the first <see cref="Refresh"/>.
    /// </summary>
    public void Setup(IReadOnlyList<string> toolOrder, IReadOnlyDictionary<string, string> toolNames)
    {
        _toolOrder = toolOrder;
        _toolNames = toolNames;
        float total = toolOrder.Count * (BeltSlotWidth + BeltGap) - BeltGap;
        float startX = (1152f - total) / 2f; // default window width — presentation
        for (int i = 0; i < toolOrder.Count; i++)
        {
            BeltSlotView slot = new()
            {
                Name = $"BeltSlot_{toolOrder[i]}",
                Position = new Vector2(startX + i * (BeltSlotWidth + BeltGap), BeltY),
                Size = new Vector2(BeltSlotWidth, BeltSlotHeight),
            };
            _beltSlots.Add(slot);
            AddChild(slot);
        }
    }

    /// <summary>Show a transient hint (planting rejection detail, wave clear).
    /// Cleared by the next successful action or <see cref="ClearHint"/>.</summary>
    public void ShowHint(string text) => _hintLabel.Text = text;

    /// <summary>Clear the hint line (e.g. on a successful plant).</summary>
    public void ClearHint() => _hintLabel.Text = "";

    /// <summary>
    /// Refresh the HUD from the run (AC 8): build a
    /// <see cref="HudModel.HudSnapshot"/>, diff it against the cached last
    /// snapshot, and only re-text/rebuild when a displayed value changed.
    /// </summary>
    /// <param name="selectedToolId">Current belt selection (InputMapper —
    /// null = none, M1-004); drives the selection highlight.</param>
    public void Refresh(Run run, string? selectedToolId)
    {
        HudModel.HudSnapshot snapshot = SnapshotFor(run, selectedToolId);
        if (_lastSnapshot is not null && !HudModel.NeedsUpdate(_lastSnapshot, snapshot))
            return; // AC 8: nothing displayed changed — no re-text, no allocation churn
        _lastSnapshot = snapshot;
        Apply(run, snapshot);
    }

    /// <summary>Pure snapshot build over the run (read-only projection).</summary>
    private HudModel.HudSnapshot SnapshotFor(Run run, string? selectedToolId)
    {
        RunState state = run.Sim.State;
        (int bandIndex, _) = HudModel.MeterBand(state.Fertility.Value, run.Sim.FertilityBands);
        return new HudModel.HudSnapshot(
            Sap: state.Sap.Amount,
            Compost: state.Compost.Amount,
            SapLevel: state.SapLevel,
            FertilityValue: state.Fertility.Value,
            FertilityBand: bandIndex,
            Wave: state.Wave,
            Tick: run.Sim.Tick, // long — Sim.Tick convention
            Phase: state.Phase,
            Preview: HudModel.PreviewFor(state.Phase, run.Sim.PreviewNextWave()),
            Belt: HudModel.Belt(_toolOrder, _toolNames, state.ToolCooldowns, selectedToolId),
            RotTiles: RotDecalLayout.Projection(state.RotTiles),
            Overlay: HudModel.OverlayFor(state.Phase).Kind);
    }

    /// <summary>Apply a changed snapshot to the view (only called on diff).</summary>
    private void Apply(Run run, HudModel.HudSnapshot snapshot)
    {
        // Wallets (M1-001 naming rule — distinct labels).
        (string sap, string compost, string sapLevel) = HudModel.Wallets(run.Sim.State);
        _sapLabel.Text = sap;
        _compostLabel.Text = compost;
        _sapLevelLabel.Text = sapLevel;

        // Wave / tick / phase via the intact HudLabels.Format 4-tuple (AC 2).
        (_, string wave, string tick, string phase) =
            HudLabels.Format(snapshot.SapLevel, snapshot.Wave, (int)snapshot.Tick, snapshot.Phase);
        _waveLabel.Text = wave;
        _tickLabel.Text = tick;
        _phaseLabel.Text = phase;

        // Giant fertility meter: fill width tracks the value; markers come from
        // the data-loaded bands (never hardcoded).
        double clamped = Math.Clamp(snapshot.FertilityValue, 0.0, 1.0);
        _meterFill.Size = new Vector2((float)clamped * MeterWidth, MeterHeight);
        double multiplier = snapshot.FertilityBand >= 0 && snapshot.FertilityBand < run.Sim.FertilityBands.Count
            ? run.Sim.FertilityBands[snapshot.FertilityBand].GrowthMultiplier
            : 1.0;
        _fertilityLabel.Text =
            $"Fertility: {snapshot.FertilityValue:F2} (band {snapshot.FertilityBand}, ×{multiplier})";
        _meterMarkers.SetBands(run.Sim.FertilityBands);

        // Preview panel (Scouting/Tending only).
        _previewLabel.Visible = snapshot.Preview is not null;
        _previewLabel.Text = snapshot.Preview ?? string.Empty;

        // Belt: cooldown readout + selection highlight. Cooldowns freeze in
        // Tending honestly (M2-002 — RunState.ToolCooldowns read as-is).
        for (int i = 0; i < _beltSlots.Count && i < snapshot.Belt.Count; i++)
            _beltSlots[i].SetSlot(snapshot.Belt[i]);

        // Victory/Defeat overlay (AC 7): one panel, one "back" button.
        HudModel.Overlay overlay = HudModel.OverlayFor(snapshot.Phase);
        bool showOverlay = overlay.Kind != HudModel.OverlayKind.None;
        _overlayRoot.Visible = showOverlay;
        if (showOverlay)
        {
            _overlayTitle.Text = overlay.Title;
            _overlayBody.Text = overlay.Body;
        }
    }

    /// <summary>
    /// Band marker layer for the fertility meter: one vertical tick per band
    /// boundary (band.Max of every band but the last, normalized to the last
    /// band's max — the meter's full scale). Bands come from data/fertility.json.
    /// </summary>
    private sealed partial class BandMarkers : Control
    {
        private IReadOnlyList<FertilityBand> _bands = Array.Empty<FertilityBand>();

        public void SetBands(IReadOnlyList<FertilityBand> bands)
        {
            _bands = bands;
            QueueRedraw();
        }

        public override void _Draw()
        {
            // Tick geometry lives in HudModel.MeterMarkerXs (pure, headless-
            // tested — BandMarkerTests pins the TC-02 screen positions); this
            // is the thin Godot projection (M0-003 pattern). Size is set
            // explicitly in the Hud ctor (BUG-01 fix) — Size.X is the meter
            // width, Size.Y the tick length.
            foreach (float x in HudModel.MeterMarkerXs(_bands, Size.X))
                DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), Colors.White, 1f);
        }
    }

    /// <summary>One tool belt slot: name + cooldown readout + selection tint.</summary>
    private sealed partial class BeltSlotView : Panel
    {
        private readonly Label _nameLabel = new() { Position = new Vector2(6, 4) };
        private readonly Label _cooldownLabel = new() { Position = new Vector2(6, 28) };

        public BeltSlotView()
        {
            AddChild(_nameLabel);
            AddChild(_cooldownLabel);
        }

        public void SetSlot(HudModel.BeltSlot slot)
        {
            _nameLabel.Text = slot.Name;
            _cooldownLabel.Text = slot.CooldownSeconds > 0 ? $"{slot.CooldownSeconds:F1}s" : "Ready";
            // Selection highlight (M1-004: no tool selected by default).
            Modulate = slot.Selected ? new Color(1f, 0.9f, 0.5f) : Colors.White;
        }
    }
}