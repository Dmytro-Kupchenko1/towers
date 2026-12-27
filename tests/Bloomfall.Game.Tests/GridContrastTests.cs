using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-003-25d loop-1 cycle L1-B (BUG-01 MAJOR part 2): base soil renders
/// pixel-identical to the environment clear color and lane-vs-base diff is
/// 6 &lt; 8 (QA TC-10, seed 1234, GUI). QA measured bg (87,60,31) in-run /
/// (83,61,36) capture; Ground_Base albedo == clear color because NO
/// WorldEnvironment exists anywhere (project.godot has no environment
/// section, Boot.tscn is bare Node3D+script, Boot.cs creates none) and the
/// lit StandardMaterial3D albedo is baked kind color × AmbientCompensation(1.5f)
/// — ×1.5 keeps every marker in range but the dark soil tones land exactly on
/// the clear color under the navy rig.
/// VIS-003-environment-repin re-pin (ACs 3–4): the rig is now warm
/// Eternal-Summer (solid warm amber background R &gt; B, warm ambient
/// R &gt; G &gt; B, AgX tone map, angled warm key + straight-down fill); the
/// compensation re-derivation against the new light budget is ≤ 1.0 (the rig
/// supplies the light — 1.0 = no compensation, no double-brightening; top-face
/// budget ≈ 1.76×albedo new vs 2.44 old — worklog decision record).
/// SoilTintView TintAlpha stays ≥ 0.5 (unchanged — 0.5f; step 6b re-measures
/// lane-vs-base ≥ 8/255 from the NEW GUI evidence; the old 12/255 navy-rig
/// measurement is NOT carried forward).
/// Text-pin pattern (SceneBindingTests/ProjectConfigTests): RepoRoot() via
/// BLOOMFALL.sln walk, no Godot instantiation (headless xunit safety).
/// </summary>
public class GridContrastTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string BootCsPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "Scenes", "Boot.cs");

    private static string SoilTintViewPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "SoilTintView.cs");

    private static string GridRendererPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "GridRenderer.cs");

    /// <summary>
    /// BUG-01 part 2 + VIS-003 AC 4: Boot.cs must create a programmatic
    /// WorldEnvironment with an explicit solid background color
    /// (Godot 4.8 Environment.BackgroundColor property), and the background is
    /// the warm Eternal-Summer amber (R &gt; B — GDD Appendix B line 234,
    /// §Maps line 409 "warm amber light"); the navy-rig "dark night contrasting
    /// the soil" wording is superseded — the warm bg is darker than the lit
    /// soil so the grid still reads as the bright focal point.
    /// Whitespace-tolerant around `=`, exact on the key strings.
    /// </summary>
    [Fact]
    public void Boot_SetsWorldEnvironment_ExplicitBackground()
    {
        string text = File.ReadAllText(BootCsPath);

        Assert.Contains("WorldEnvironment", text);

        Regex background = new(@"BackgroundColor\s*=\s*new\s+Color\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Match match = background.Match(text);
        Assert.True(match.Success,
            "Boot.cs missing explicit Environment.BackgroundColor = new Color(r, g, b) assignment " +
            "(WorldEnvironment with solid background required; QA TC-10: south row vs bg diff 0 < 10)");

        float r = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        float b = float.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
        Assert.True(r > b,
            $"BackgroundColor R={r.ToString(CultureInfo.InvariantCulture)} must exceed " +
            $"B={b.ToString(CultureInfo.InvariantCulture)} — warm Eternal-Summer amber " +
            "(VIS-003 AC 1/AC 4), not the night-navy rig");
    }

    /// <summary>
    /// BUG-01 part 2 + VIS-003 AC 4: Boot.cs must add ambient light to the
    /// environment (Godot 4.8 Environment ambient API — AmbientLightEnergy /
    /// AmbientLightSource / AmbientLightColor all contain the substring
    /// `AmbientLight`), and the ambient is the warm amber fill (R &gt; G &gt; B —
    /// GDD Appendix B "warm amber"; replaces the cool night (0.35, 0.38, 0.45)).
    /// </summary>
    [Fact]
    public void Boot_AddsWarmAmbientLight()
    {
        string text = File.ReadAllText(BootCsPath);

        Assert.Contains("AmbientLight", text);

        Regex ambient = new(@"AmbientLightColor\s*=\s*new\s+Color\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Match match = ambient.Match(text);
        Assert.True(match.Success,
            "Boot.cs missing explicit AmbientLightColor = new Color(r, g, b) assignment");

        float r = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        float g = float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        float b = float.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
        Assert.True(r > g && g > b,
            $"AmbientLightColor must be warm amber (R > G > B); got " +
            $"({r.ToString(CultureInfo.InvariantCulture)}, {g.ToString(CultureInfo.InvariantCulture)}, " +
            $"{b.ToString(CultureInfo.InvariantCulture)})");
    }

    /// <summary>
    /// BUG-01 part 2: SoilTintView lane tint must be ≥ 0.5 alpha — QA measured
    /// lane-vs-base diff 6 &lt; 8 with TintAlpha = 0.35f. Unchanged by VIS-003
    /// (stays 0.5f); step 6b re-measures lane-vs-base ≥ 8/255 from the new
    /// warm-rig GUI evidence. Parse the const (`TintAlpha = <num>f`),
    /// whitespace-tolerant.
    /// </summary>
    [Fact]
    public void SoilTint_TintAlpha_AtLeastHalf()
    {
        string text = File.ReadAllText(SoilTintViewPath);

        Regex tintAlpha = new(@"TintAlpha\s*=\s*([\d.]+)f?");
        Match match = tintAlpha.Match(text);
        Assert.True(match.Success, "SoilTintView.cs missing `TintAlpha = <num>f` const");

        float alpha = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.True(alpha >= 0.5f,
            $"SoilTintView TintAlpha = {alpha.ToString(CultureInfo.InvariantCulture)}f < 0.5f " +
            "(QA TC-10: lane vs base diff 6 < 8 at 0.35f)");
    }

    /// <summary>
    /// VIS-003 AC 3 (AmbientCompensation resolved) + AC 4: the compensation is
    /// re-derived against the new warm rig — the new rig budget on top faces is
    /// ≈ ambient (1.0×0.62 G) + key (1.25×0.82×0.80 G ≈ 0.82) + fill
    /// (0.35×0.90 ≈ 0.32) ≈ 1.76×albedo at compensation 1.0, vs the old navy
    /// rig's 1.5×(0.38+1.25) = 2.44×albedo → ≤ 1.0 (no compensation, no
    /// double-brightening; worklog decision record). Marker separation kept:
    /// Vent R 0.22 vs Tile R 0.13 (1.7× — BUG-06 darkening), max albedo
    /// 0.72×1.0 = 0.72 in range.
    /// Parse the const, whitespace-tolerant.
    /// </summary>
    [Fact]
    public void GridRenderer_AmbientCompensation_Retuned()
    {
        string text = File.ReadAllText(GridRendererPath);

        Regex compensation = new(@"AmbientCompensation\s*=\s*([\d.]+)f?");
        Match match = compensation.Match(text);
        Assert.True(match.Success, "GridRenderer.cs missing `AmbientCompensation = <num>f` const");

        float value = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.True(value <= 1.0f,
            $"GridRenderer AmbientCompensation = {value.ToString(CultureInfo.InvariantCulture)}f > 1.0f " +
            "(VIS-003 re-derivation: the warm rig supplies the light budget ≈ 1.76×albedo at " +
            "comp 1.0 vs the old rig's 2.44×albedo at comp 1.5 — no double-brightening)");
    }

    /// <summary>
    /// BUG-02 (QA loop 1, AC 2) + BUG-05 (QA loop 2, TC-07 d): SSAO measured
    /// 0.0 seam darkening because all tile tops are coplanar — fixed with a
    /// geometric SeamGap inset, but loop 2 measured the 4-unit gap (≈ 1.6 px
    /// on screen at this ortho scale) darkening only 1.8 &lt; 2: the seam row
    /// renders (131,88,41) vs top face (133,91,44) — the gap reveals ambient-
    /// lit box sides + warm fog haze, barely darker than the lit top. Fix:
    /// widen SeamGap 4f → 8f (≈ 3.1 px on screen — the 3×3 seam patch is then
    /// mostly void, not mixed top-face pixels) so the crease reads ≥ 2/255 at
    /// both row seams and a column seam, paired with SSAO radius 20/intensity
    /// 3.0 (BUG-06) darkening the gap walls. Pin: a `SeamGap = <num>f` const
    /// ≥ 8f exists and the BoxMesh construction actually consumes it (box
    /// width = TileSizePx − SeamGap), so the seam is geometric, not just an
    /// SSAO parameter claim. Expected on-screen margin: seam delta ≈ 4–10
    /// (gap walls at N·L ≈ 0.57 + SSAO contact darkening vs tile-centre 96.5).
    /// </summary>
    [Fact]
    public void GridRenderer_GroundSeamGap_AtLeastEight()
    {
        string text = File.ReadAllText(GridRendererPath);

        Regex seamGap = new(@"SeamGap\s*=\s*([\d.]+)f?");
        Match match = seamGap.Match(text);
        Assert.True(match.Success, "GridRenderer.cs missing `SeamGap = <num>f` const (BUG-02/BUG-05)");

        float gap = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.True(gap >= 8f,
            $"GridRenderer SeamGap = {gap.ToString(CultureInfo.InvariantCulture)}f < 8f — " +
            "BUG-05: QA TC-07 loop 2 measured seam darkening 1.8 < 2 at the 4-unit gap " +
            "(≈ 1.6 px on screen); the inset must open a ≥ 3-px crease at the 64-px tile scale");

        // The BoxMesh construction must consume the gap (not just declare it).
        Match consumed = Regex.Match(text, @"TileSizePx\s*-\s*SeamGap");
        Assert.True(consumed.Success,
            "GridRenderer.cs BoxMesh construction must use `TileSizePx - SeamGap` " +
            "(BUG-02: the seam must be geometric, not just an SSAO parameter claim)");
    }

    /// <summary>
    /// BUG-04 (QA loop 2, TC-06 d): lane_east fog-on max-channel diff vs the
    /// adjacent soil measured 5.0 &lt; 8 — the lane margin had no slack: the
    /// R-cooled rig alone gives exactly 8.0 fog-off, fog transmittance scales
    /// it to ~7.3, and AgX shoulder compression at the fog-raised luminance
    /// (soil lum 61.4 → 101.7) eats the rest. Lane (0.22,0.20,0.14) is the
    /// dimmest non-soil kind and R-dominant against G-lean soil (0.13,0.16,0.12).
    /// Fix: lift Lane albedo contrast — R−Tile R ≥ 0.20 and G−Tile G ≥ 0.09
    /// (new Lane (0.34,0.26,0.16): R diff 0.21, G diff 0.10), paired with the
    /// thin-fog cut in BootEnvironmentRepinTests.Boot_Environment_FogThin_ForLaneContrast
    /// (FogLightEnergy 2.0 → 1.0, density 5e-5 → 4e-5 keeps the scene out of
    /// the AgX shoulder at lane depth). Expected on-screen margin: fog-on diff
    /// ≈ 9–12/255 (linear lane−soil diff 0.373 R vs the old 0.16, ×0.5 tint,
    /// ×0.91 fog transmittance), fog-off floor ≈ 12–13 ≥ 8.
    /// </summary>
    [Fact]
    public void GridRenderer_LaneContrast_OverTile()
    {
        string text = File.ReadAllText(GridRendererPath);

        Match lane = Regex.Match(text, @"LaneColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(lane.Success, "GridRenderer.cs missing `LaneColor = new(r, g, b)`");
        Match tile = Regex.Match(text, @"TileColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(tile.Success, "GridRenderer.cs missing `TileColor = new(r, g, b)`");

        float laneR = float.Parse(lane.Groups[1].Value, CultureInfo.InvariantCulture);
        float laneG = float.Parse(lane.Groups[2].Value, CultureInfo.InvariantCulture);
        float tileR = float.Parse(tile.Groups[1].Value, CultureInfo.InvariantCulture);
        float tileG = float.Parse(tile.Groups[2].Value, CultureInfo.InvariantCulture);

        Assert.True(laneR - tileR >= 0.20f,
            $"LaneColor R − TileColor R = {(laneR - tileR).ToString(CultureInfo.InvariantCulture)} < 0.20 — " +
            "BUG-04: QA TC-06 measured lane_east fog-on diff 5.0 < 8 vs soil; the lane albedo " +
            "must carry enough R contrast over the G-lean soil to survive fog transmittance + AgX");
        Assert.True(laneG - tileG >= 0.09f,
            $"LaneColor G − TileColor G = {(laneG - tileG).ToString(CultureInfo.InvariantCulture)} < 0.09 — " +
            "BUG-04: same chain as the R pin; the G diff keeps the lane readable in the " +
            "Rec.709 luminance the TC-06 max-channel bar actually measures");
    }

    /// <summary>
    /// BUG-06 (QA loop 2, TC-07 d2): the vent_east base contact ring measured
    /// 62.3/255 BRIGHTER than soil fog-on (161.0 vs 98.7) — the (196,156,107)
    /// band is the ember-glow/warm-fog haze of the bright vent albedo
    /// (0.55,0.25,0.20; linear R 0.976, Rec.709 lum ≈ 0.31), and the fog-off
    /// control was −0.3 (SSAO 16/2.0 = no contact darkening at the lifted
    /// base). Fix: darken VentColor to (0.22,0.12,0.08) — linear R 0.445,
    /// Rec.709 lum ≈ 0.138 ≤ soil's ≈ 0.148, below the glow bloom band — paired
    /// with SSAO radius 20/intensity 3.0 (ViewNodeBindingTests pin) for the
    /// contact crease. The ember accent keeps R-domination: albedo R−G = 0.10 →
    /// lit R−G ≈ 0.235 linear → encoded ≈ +20 ≥ 8 (TC-07 a). Pin: VentColor R ∈
    /// [0.18, 0.26] and R ≥ 1.5× TileColor R (ember accent still distinct from
    /// soil). Expected on-screen margin: ring ≤ soil − 2 fog-on ≈ 88–96 vs
    /// 98.7; fog-off ≈ 66–72 vs 74.8 (−2 floor).
    /// </summary>
    [Fact]
    public void GridRenderer_VentDarkened_ContactRing()
    {
        string text = File.ReadAllText(GridRendererPath);

        Match vent = Regex.Match(text, @"VentColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(vent.Success, "GridRenderer.cs missing `VentColor = new(r, g, b)`");
        Match tile = Regex.Match(text, @"TileColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(tile.Success, "GridRenderer.cs missing `TileColor = new(r, g, b)`");

        float ventR = float.Parse(vent.Groups[1].Value, CultureInfo.InvariantCulture);
        float tileR = float.Parse(tile.Groups[1].Value, CultureInfo.InvariantCulture);

        Assert.InRange(ventR, 0.18f, 0.26f);
        Assert.True(ventR >= 1.5f * tileR,
            $"VentColor R = {ventR.ToString(CultureInfo.InvariantCulture)} must be ≥ 1.5× TileColor R " +
            "({tileR}×1.5 = " + (1.5f * tileR).ToString(CultureInfo.InvariantCulture) +
            ") — BUG-06: the darkened vent must still read as a distinct ember accent");
    }

    /// <summary>
    /// BUG-03 (QA loop 1, AC 3) + BUG-07 (QA loop 2, TC-07 e): the G-dominant
    /// Heartwood/RootNode albedos rendered R-dominant yellow on screen — loop 2
    /// still fails on the shipped frame: heartwood G−R = −2 (fog-on; fog-off
    /// +10) &lt; +6 and root G−R = −21 (fog-on) / −11 (fog-off!) &lt; +3. The loop-1
    /// lift (G/R 2.06 / 1.88) is not enough: the warm fog haze (energy 2.0,
    /// yellow-shifted by AgX) flips heartwood back, and root never wins even
    /// fog-off against the R-biased ambient (R/G 1.29) + key (R/G 1.19) + the
    /// warm band-1 soil tint. Fix: lift G/R to Heartwood ≥ 2.3 (new (0.30,0.72,0.26)
    /// = 2.4) and RootNode ≥ 2.0 (new (0.26,0.55,0.28) = 2.12), paired with the
    /// R-cooled rig (BootEnvironmentRepinTests.Boot_Lights_RCooled_BUG07) and
    /// the thin fog (FogThin_ForLaneContrast). Expected on-screen margins:
    /// heartwood fog-on G−R ≈ +8–9 ≥ +6 (fog-off ≈ +13–14); root fog-on
    /// ≈ +7–9 ≥ +3 (fog-off ≈ +12–16); root lum ≥ soil + 5 kept (linear G
    /// dominance lifts it further).
    /// </summary>
    [Fact]
    public void GridRenderer_MarkerHue_SurvivesAgX()
    {
        string text = File.ReadAllText(GridRendererPath);

        Match heartwood = Regex.Match(text, @"HeartwoodColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(heartwood.Success, "GridRenderer.cs missing `HeartwoodColor = new(r, g, b)`");
        Match root = Regex.Match(text, @"RootNodeColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(root.Success, "GridRenderer.cs missing `RootNodeColor = new(r, g, b)`");

        float hwG = float.Parse(heartwood.Groups[2].Value, CultureInfo.InvariantCulture);
        float hwR = float.Parse(heartwood.Groups[1].Value, CultureInfo.InvariantCulture);
        float rtG = float.Parse(root.Groups[2].Value, CultureInfo.InvariantCulture);
        float rtR = float.Parse(root.Groups[1].Value, CultureInfo.InvariantCulture);

        Assert.True(hwG / hwR >= 2.3f,
            $"HeartwoodColor G/R = {(hwG / hwR).ToString(CultureInfo.InvariantCulture)} < 2.3 — " +
            "BUG-07: QA TC-07 loop 2 measured heartwood G−R = −2 fog-on (fog-off +10) " +
            "< +6: the G/R 2.06 albedo does not survive the warm fog haze + AgX yellow-shift; " +
            "the lit G/R must carry ≥ ~2.3 to keep heartwood G-dominant on the shipped frame");
        Assert.True(rtG / rtR >= 2.0f,
            $"RootNodeColor G/R = {(rtG / rtR).ToString(CultureInfo.InvariantCulture)} < 2.0 — " +
            "BUG-07: QA TC-07 loop 2 measured root G−R = −21 fog-on / −11 fog-off (fails even " +
            "fog-off): the G/R 1.88 albedo never wins against the R-biased rig + warm band-1 tint");
    }

    /// <summary>
    /// BUG-08 (QA loop 3, TC-07 d) + BUG-09 (TC-07 d2): the column seams render
    /// as the fog-dimmed BACKGROUND (+35.1/+35.6/+31.7 vs tile centres ≈ 95) —
    /// at 40° camera elevation the 8f x-slot lets ~59% of view rays leak out the
    /// bottom of the 16-unit extrusion (the yaw-10° x drift over the descent is
    /// only ≈ 3.3 &lt; slot width 8), and with no floor beneath they reveal sky;
    /// the ±X gap walls get zero key (light travels purely in YZ). The vent_east
    /// ring probes (tile (23,8) = LAST column) sit on the grid-edge gap +
    /// off-grid void, which read raw background fog-on (+39.8 over soil 95.7) /
    /// +0.6 fog-off (needs ≤ −2). Fix: one dark BoxMesh slab under the whole
    /// grid (+ VoidMargin past every edge) — every leaking ray (seam slots,
    /// grid-edge gaps, the off-grid ring band) reveals the slab, not sky. Row
    /// seams are untouched by design: every z-slot ray hits the south tile's
    /// key-lit north face within descent ≤ 6.8 &lt; slab depth, so the passing
    /// −2.6/−2.9 stays. Pins: VoidColor Rec.709 luminance ≤ 0.5× TileColor (the
    /// slab is the crease floor — at &gt; 0.5× it reads as a band, not a dark
    /// crease), VoidMargin ∈ [64, 200] (covers the ~20–40-unit off-grid ring
    /// band with headroom; stays clear of the screen-corner bg rays whose ground
    /// footprint ≈ (−351,−260) per QA calibration, keeping bg (5,5) warm), slab
    /// BoxMesh consumes the margin and sits below the extrusion bottoms.
    /// Expected on-screen: column seam patch ≈ 40–70 vs tile centres ≈ 95 →
    /// delta ≈ −25..−55 ≤ −2; vent_east ring ≈ 40–55 vs soil 95.7 → ≤ soil − 2
    /// (93.7) fog-on and ≈ 28–35 vs 86.2 fog-off.
    /// </summary>
    [Fact]
    public void GridRenderer_VoidSlab_DarkUnderGrid()
    {
        string text = File.ReadAllText(GridRendererPath);

        Match voidColor = Regex.Match(text, @"VoidColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(voidColor.Success,
            "GridRenderer.cs missing `VoidColor = new(r, g, b)` (BUG-08/BUG-09: the dark void " +
            "slab under the grid is the crease floor seen through the seam slots and grid-edge gaps)");
        Match tile = Regex.Match(text, @"TileColor\s*=\s*new\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(tile.Success, "GridRenderer.cs missing `TileColor = new(r, g, b)`");

        float voidR = float.Parse(voidColor.Groups[1].Value, CultureInfo.InvariantCulture);
        float voidG = float.Parse(voidColor.Groups[2].Value, CultureInfo.InvariantCulture);
        float voidB = float.Parse(voidColor.Groups[3].Value, CultureInfo.InvariantCulture);
        float tileR = float.Parse(tile.Groups[1].Value, CultureInfo.InvariantCulture);
        float tileG = float.Parse(tile.Groups[2].Value, CultureInfo.InvariantCulture);
        float tileB = float.Parse(tile.Groups[3].Value, CultureInfo.InvariantCulture);

        float voidLum = 0.2126f * voidR + 0.7152f * voidG + 0.0722f * voidB;
        float tileLum = 0.2126f * tileR + 0.7152f * tileG + 0.0722f * tileB;
        Assert.True(voidLum <= 0.5f * tileLum,
            $"VoidColor Rec.709 luminance {voidLum.ToString(CultureInfo.InvariantCulture)} must be " +
            $"≤ 0.5× TileColor ({(0.5f * tileLum).ToString(CultureInfo.InvariantCulture)}) — BUG-08: " +
            "the slab is the crease floor; QA bar is seam patch ≤ tile centre − 2, and at > 0.5× " +
            "the slab luminance the seams read as a band instead of a dark crease");

        Match margin = Regex.Match(text, @"VoidMargin\s*=\s*([\d.]+)f?");
        Assert.True(margin.Success,
            "GridRenderer.cs missing `VoidMargin = <num>f` const (BUG-09: the slab must extend " +
            "past the grid edge — vent_east is tile (23,8), the last column, and its ring probes " +
            "sit on the grid-edge gap + off-grid void)");
        float marginValue = float.Parse(margin.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.InRange(marginValue, 64f, 200f);

        // The slab geometry must consume the margin and sit below the extrusion
        // bottoms (y = −ExtrusionDepth), added to the scene tree.
        Assert.Matches(new Regex(@"gridW\s*\+\s*2f\s*\*\s*VoidMargin"), text);
        Assert.Matches(new Regex(@"AddChild\(\w*[Ss]lab\w*\)"), text);
        Assert.Matches(new Regex(@"Position\s*=\s*new\s+Vector3\([^)]*ExtrusionDepth"), text);
    }

    /// <summary>
    /// VIS-002 cycle 6 (AC 7): kill the ambient-comment drift so the rig's
    /// ambient triple has ONE source of truth. GridRenderer.cs's VIS-003
    /// comment claims Boot supplies warm (0.85,0.62,0.38), but Boot.cs line
    /// ~251 actually sets AmbientLightColor = new Color(0.75f, 0.62f, 0.38f)
    /// (the BUG-03/BUG-07 R-cooling 0.85 → 0.80 → 0.75). Code wins per
    /// AGENTS.md: parse Boot.cs's ambient triple generically, then pin
    /// GridRenderer.cs's VIS-003 ambient comment to the same triple.
    /// </summary>
    [Fact]
    public void GridRenderer_AmbientComment_MatchesBoot()
    {
        string bootText = File.ReadAllText(BootCsPath);

        Match bootAmbient = Regex.Match(
            bootText,
            @"AmbientLightColor\s*=\s*new\s+Color\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(bootAmbient.Success,
            "Boot.cs missing `AmbientLightColor = new Color(r, g, b)` assignment — " +
            "the comment-drift pin has no source of truth");

        string gridText = File.ReadAllText(GridRendererPath);
        Assert.Contains("VIS-003", gridText);

        // The VIS-003 rig comment quotes the ambient as `warm (r,g,b)` —
        // GridRenderer.cs:226 is the only `warm (digits)` occurrence.
        Match comment = Regex.Match(
            gridText,
            @"warm\s*\(\s*([\d.]+)\s*,\s*([\d.]+)\s*,\s*([\d.]+)\s*\)");
        Assert.True(comment.Success,
            "GridRenderer.cs VIS-003 comment missing the ambient triple `warm (r,g,b)` — " +
            "the rig description must quote Boot.cs's AmbientLightColor");

        Assert.Equal(bootAmbient.Groups[1].Value, comment.Groups[1].Value);
        Assert.Equal(bootAmbient.Groups[2].Value, comment.Groups[2].Value);
        Assert.Equal(bootAmbient.Groups[3].Value, comment.Groups[3].Value);
    }
}