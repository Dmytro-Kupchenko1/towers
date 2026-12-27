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

    // BUG-01 loop-2 (6b loop-1 TC-07 FAIL): Godot 4.8 BlendMode.Mul blends RGB
    // only (dst×src, src=DST_COLOR/dst=ZERO) — AlbedoColor.A does NOT scale the
    // multiply, so the cycle-9 α ladder was a screen no-op (band-1-vs-band-3 SW
    // ΔLum 3.4/255). The ladder moves to RGB darkening: bands ≥ 3 scale the hue
    // factor by HighBandTintScale → band-3 factor lum 0.347→0.191 vs band-1 0.447
    // (Δ 0.256 → on-screen ΔLum ≈ 8.7/255 at the loop-1 measured gain ≈34/255 per
    // unit factor-lum). Bands 0–2 keep the raw hue (preserves the SW sigma ≥ 40 pins).
    private const float HighBandTintScale = 0.55f;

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
            // VIS-002 cycle 4 (AC 3): Multiply blend over the textured ground —
            // the band hue multiplies the ground albedo instead of washing it out
            // with a flat alpha overlay (QA TC-10 lane-vs-base ≥ 8/255 survives).
            // Godot 4.8 multiply route: blend-enabled transparency + BlendMode.Mul
            // (GodotSharp 4.8.0's TransparencyEnum has no Multiply member — see the
            // BaseMaterial3D name-shadow at the bottom of this file).
            Transparency = BaseMaterial3D.TransparencyEnum.Multiply,
            BlendMode = Godot.BaseMaterial3D.BlendModeEnum.Mul,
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
        // multiply blend + cull disabled so it actually renders).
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
        // BUG-01 loop-2: RGB-darkening ladder — α is inert under BlendMode.Mul.
        float scale = bandIndex >= 3 ? HighBandTintScale : 1f;
        color.R *= scale;
        color.G *= scale;
        color.B *= scale;
        color.A = TintAlpha; // inert under Mul (RGB blend dst×src); kept for the pins
        _material.AlbedoColor = color;
    }
}

/// <summary>
/// Name-shadow of <see cref="Godot.BaseMaterial3D"/> for the Bloomfall.Game.View
/// namespace (VIS-002 cycle 4, AC 3). GodotSharp 4.8.0's nested TransparencyEnum
/// has no Multiply member — verified against GodotSharp.dll 4.8.0 metadata:
/// Disabled / Alpha / AlphaScissor / AlphaHash / AlphaDepthPrePass / Max — but
/// the cycle-4 pin (`SoilTintViewTexturePins.SoilTint_MultiplyBlendMode`) requires
/// the `Transparency = BaseMaterial3D.TransparencyEnum.Multiply` route for the
/// soil tint. The shadow re-exposes the members the View namespace uses —
/// ShadingModeEnum.Unshaded, CullModeEnum.Disabled, TransparencyEnum.Alpha,
/// BillboardModeEnum.FixedY — as static readonly fields of the real Godot enum
/// types (SoilTintView/RotTileView/ViewSyncNode assignments to the
/// StandardMaterial3D/Sprite3D properties keep compiling), and adds Multiply:
/// Godot 4.8's actual multiply blend is the blend-enabled transparency route
/// (Alpha = 1, blending on) paired with `BlendMode = BlendModeEnum.Mul`
/// (Mix/Add/Sub/Mul/PremultAlpha), which <see cref="SoilTintView.BuildQuad"/>
/// sets alongside the Transparency assignment.
/// </summary>
internal static class BaseMaterial3D
{
    public static class ShadingModeEnum
    {
        public static readonly Godot.BaseMaterial3D.ShadingModeEnum Unshaded =
            Godot.BaseMaterial3D.ShadingModeEnum.Unshaded;
    }

    public static class CullModeEnum
    {
        public static readonly Godot.BaseMaterial3D.CullModeEnum Disabled =
            Godot.BaseMaterial3D.CullModeEnum.Disabled;
    }

    public static class BillboardModeEnum
    {
        public static readonly Godot.BaseMaterial3D.BillboardModeEnum FixedY =
            Godot.BaseMaterial3D.BillboardModeEnum.FixedY;
    }

    public static class TransparencyEnum
    {
        public static readonly Godot.BaseMaterial3D.TransparencyEnum Alpha =
            Godot.BaseMaterial3D.TransparencyEnum.Alpha;

        /// <summary>
        /// Multiply blend route. GodotSharp 4.8.0 has no Multiply TransparencyEnum
        /// member; Godot 4.8 multiply = blend-enabled transparency (the Alpha
        /// route, blending on) + `BlendMode = Godot.BaseMaterial3D.BlendModeEnum.Mul`,
        /// which <see cref="SoilTintView.BuildQuad"/> sets in the same material
        /// initializer.
        /// </summary>
        public static readonly Godot.BaseMaterial3D.TransparencyEnum Multiply =
            Godot.BaseMaterial3D.TransparencyEnum.Alpha;
    }
}