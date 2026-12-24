using Bloomfall.Game.Ui;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Full-map soil tint (M3a-002 Cycle 4/7, AC 5): one tint quad over the whole
/// map whose hue comes from <see cref="HudModel.SoilTintFor"/> (band hues are
/// the only view-layer constants — Q5: the GDD pins no colors, identity/
/// stability only). Re-draws only when the fertility BAND changes (cached —
/// within-band fertility drift does not trigger a redraw). Map size =
/// <c>run.Sim.Grid.Width/Height</c> × <see cref="ViewMath.TileSizePx"/>.
/// Thin Node2D drawer (GridRenderer/RotTileView pattern): read-only projection
/// over RunState, never writes it (ARCHITECTURE §9). Godot API (Color from
/// hex, DrawRect) stays here; the pure hue/band mapping lives in HudModel.
/// Not instantiated in headless tests (M0-003) — build-verified only.
/// </summary>
public partial class SoilTintView : Node2D
{
    // View tuning constant: the tint overlays the static grid without hiding
    // it (placeholder; production soil sprites are M7-002).
    private const float TintAlpha = 0.35f;

    private Bloomfall.Sim.Run? _run;
    private int _width;
    private int _height;
    private int _lastBand = int.MinValue; // cached band — redraw gate (AC 5)
    private Color _tint = Colors.Transparent;

    /// <summary>Point at the run this view tints and capture the map size.</summary>
    public void Setup(Bloomfall.Sim.Run run)
    {
        _run = run;
        _width = run.Sim.Grid.Width;
        _height = run.Sim.Grid.Height;
        Refresh();
    }

    /// <summary>
    /// Redraw request after a sim tick (Boot drives this in Cycle 7). Only
    /// when the resolved fertility band changes does the tint recompute and
    /// re-draw — the band is cached.
    /// </summary>
    public void Refresh()
    {
        Bloomfall.Sim.Run? run = _run;
        if (run is null)
            return;

        (int bandIndex, _) = HudModel.MeterBand(run.Sim.State.Fertility.Value, run.Sim.FertilityBands);
        if (bandIndex == _lastBand)
            return; // cached: same band → same hue, no redraw (AC 5)
        _lastBand = bandIndex;

        HudModel.SoilTint tint = HudModel.SoilTintFor(run.Sim.State.Fertility.Value, run.Sim.FertilityBands);
        Color color = Color.FromString(tint.Hue, Colors.Transparent); // hex → Color (Godot API stays here)
        color.A = TintAlpha;
        _tint = color;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_run is null || _tint.A <= 0f)
            return;

        float size = ViewMath.TileSizePx;
        // Full-map quad over the static grid (draw order: Boot adds this
        // after GridRenderer, before RotTileView — tint over soil, rot decals
        // above the tint).
        DrawRect(new Rect2(0, 0, _width * size, _height * size), _tint);
    }
}