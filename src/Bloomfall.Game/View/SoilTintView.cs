using Bloomfall.Game.Ui;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Full-map soil tint (M3a-002 Cycle 4/7, AC 5; M3a-003-25d Cycle 3: Node3D
/// port): one large translucent QuadMesh over the whole map (MeshInstance3D,
/// flat on XZ, unshaded material) whose hue comes from
/// <see cref="HudModel.SoilTintFor"/> (band hues are the only view-layer
/// constants — Q5: the GDD pins no colors, identity/stability only).
/// Re-tints only when the fertility BAND changes (cached band gate — AC 5 of
/// M3a-002 preserved; within-band fertility drift does not trigger a
/// redraw). Thin Node3D view (GridRenderer/RotTileView pattern): read-only
/// projection over RunState, never writes it (ARCHITECTURE §9). Godot API
/// (Color from hex, StandardMaterial3D) stays here; the pure hue/band
/// mapping lives in HudModel. Not instantiated in headless tests (M0-003) —
/// build-verified only.
/// </summary>
public partial class SoilTintView : Node3D
{
    // View tuning constant: the tint overlays the static grid without hiding
    // it (placeholder; production soil sprites are M7-002). M3a-003-25d
    // loop-1 L1-B (BUG-01 part 2): QA TC-10 measured lane-vs-base diff 6 < 8
    // at 0.35f — ≥ 0.5 required for the tint band to read.
    private const float TintAlpha = 0.5f;

    // Plan Risk 8 (z-fighting): explicit y-offset — ground MultiMesh at y = 0
    // with feature markers at +1 (GridRenderer), tint at +2, rot decals at +3.
    private const float TintLift = 2f;

    private Bloomfall.Sim.Run? _run;
    private int _lastBand = int.MinValue; // cached band — redraw gate (AC 5)
    private StandardMaterial3D _material = null!;

    /// <summary>Point at the run this view tints and build the map-wide quad.</summary>
    public void Setup(Bloomfall.Sim.Run run)
    {
        _run = run;
        BuildQuad(run.Sim.Grid.Width, run.Sim.Grid.Height);
        Refresh();
    }

    private void BuildQuad(int widthTiles, int heightTiles)
    {
        float size = ViewMath.TileSizePx;
        QuadMesh mesh = new() { Size = new Vector2(widthTiles * size, heightTiles * size) };
        _material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        MeshInstance3D quad = new()
        {
            Name = "TintQuad",
            Mesh = mesh,
            MaterialOverride = _material,
        };
        // Flat on XZ facing up: −90° about X (local X→world X, local Y→world
        // −Z, local Z→world +Y), centered over the grid, lifted above the
        // ground MultiMesh (M0-003 bug-1 invisible-view trap: unshaded +
        // alpha transparency + cull disabled so it actually renders).
        Basis basis = new(
            new Vector3(1f, 0f, 0f),
            new Vector3(0f, 0f, -1f),
            new Vector3(0f, 1f, 0f));
        quad.Transform = new Transform3D(basis, new Vector3(
            widthTiles * size * 0.5f, TintLift, heightTiles * size * 0.5f));
        AddChild(quad);
    }

    /// <summary>
    /// Redraw request after a sim tick (Boot drives this). Only when the
    /// resolved fertility band changes does the tint recompute — the band is
    /// cached (AC 5 of M3a-002).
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
        _material.AlbedoColor = color;
    }
}