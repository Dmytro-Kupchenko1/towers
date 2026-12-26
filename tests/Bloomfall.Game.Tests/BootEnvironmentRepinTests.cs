using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-003-environment-repin cycle 1 (AC 1): the Warm Eternal-Summer
/// environment re-pin. Boot.cs's programmatic WorldEnvironment must carry a
/// warm amber background (R &gt; B — replaces the night-navy
/// (0.04, 0.05, 0.09) where R &lt; B), a warm amber ambient (R &gt; G &gt; B —
/// replaces the cool night (0.35, 0.38, 0.45)), an explicit AgX tone map with
/// explicit exposure, glow tuned so the ember-orange accents bloom (strength
/// band (0, 0.6] — soil albedos ≤ 0.22 stay below the mid-band, no wash-out),
/// and exponential depth fog (BUG-01 re-derivation: density band
/// [0.00004, 0.00008] — world depths are in the thousands, so 0.0008 fogged
/// 76–99% of everything toward the default cool fog color; the re-pinned
/// density + warm FogLightColor give a subtle warm depth cue, not a wash).
/// GDD traces: Appendix B line 234 (Heartwood = warm amber, Eternal Summer),
/// §Maps line 409 ("warm amber light"), §Art line 250 (ember-orange accent).
/// The GDD pins hue direction only — these are view tuning values recorded in
/// the worklog decision record.
/// Source-text pin pattern (GridContrastTests/ViewNodeBindingTests): RepoRoot()
/// via BLOOMFALL.sln walk, no Godot instantiation (headless xunit safety).
/// </summary>
public class BootEnvironmentRepinTests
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

    private static string ReadBoot() => File.ReadAllText(BootCsPath);

    /// <summary>Brace-matched object-initializer block following an anchor
    /// (ViewNodeBindingTests pattern — the initializers hold no nested
    /// braces, so [^}]* up to the closing brace is safe).</summary>
    private static string InitializerBlock(string code, string anchorRegex)
    {
        Match m = Regex.Match(code, anchorRegex + @"[^}]*\}");
        Assert.True(m.Success, $"Boot.cs has no initializer block matching /{anchorRegex}/");
        return m.Value;
    }

    private static string EnvironmentBlock(string code) =>
        InitializerBlock(code, @"Godot\.Environment\s+\w+\s*=\s*new\s*\(\s*\)");

    /// <summary>Parses `Property = new Color(r, g, b)` floats, whitespace-
    /// tolerant around `=` and the `f` suffix.</summary>
    private static (float R, float G, float B) ParseColor(string block, string property)
    {
        Match m = Regex.Match(block,
            property + @"\s*=\s*new\s+Color\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?");
        Assert.True(m.Success,
            $"Boot.cs has no `{property} = new Color(r, g, b)` assignment");
        return (
            float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
            float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
            float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture));
    }

    /// <summary>Parses `Property = <num>f?` into a double.</summary>
    private static double ParseNumber(string block, string property)
    {
        Match m = Regex.Match(block, property + @"\s*=\s*([\d.]+)f?\b");
        Assert.True(m.Success, $"Boot.cs has no `{property} = <num>` assignment");
        return double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    /// <summary>AC 1: warm amber solid background — R must exceed B (warm,
    /// not the night-navy (0.04, 0.05, 0.09) where R &lt; B). Solid chosen over
    /// gradient/sky (recorded per AC 1): no sky exists to sample,
    /// AmbientSource.Color stays consistent; darker than lit soil so the grid
    /// reads as the bright focal point.</summary>
    [Fact]
    public void Boot_Environment_WarmBackgroundColor()
    {
        string env = EnvironmentBlock(ReadBoot());

        (float r, float g, float b) = ParseColor(env, "BackgroundColor");
        Assert.True(r > b,
            $"BackgroundColor R={r.ToString(CultureInfo.InvariantCulture)} must exceed " +
            $"B={b.ToString(CultureInfo.InvariantCulture)} (warm amber Eternal-Summer " +
            "background required; night navy has R < B)");
    }

    /// <summary>AC 1: warm amber ambient fill — R &gt; G &gt; B (amber). The cool
    /// night ambient (0.35, 0.38, 0.45) is R &lt; G &lt; B → RED against the
    /// pre-repin rig.</summary>
    [Fact]
    public void Boot_Environment_WarmAmbientColor()
    {
        string env = EnvironmentBlock(ReadBoot());

        (float r, float g, float b) = ParseColor(env, "AmbientLightColor");
        Assert.True(r > g && g > b,
            $"AmbientLightColor must be warm amber (R > G > B); got " +
            $"({r.ToString(CultureInfo.InvariantCulture)}, {g.ToString(CultureInfo.InvariantCulture)}, " +
            $"{b.ToString(CultureInfo.InvariantCulture)})");
    }

    /// <summary>AC 1: explicit tone mapping — non-Linear `TonemapMode` (plan
    /// choice: AgX, handles saturated warm HDR gracefully) AND explicit
    /// `TonemapExposure` (neutral baseline 1.0; re-pin only if the GUI shows
    /// mud — Risk 3). Godot 4 has no TonemapEnabled prop: explicit tone map =
    /// non-Linear TonemapMode.</summary>
    [Fact]
    public void Boot_Environment_ExplicitAgXToneMap()
    {
        string env = EnvironmentBlock(ReadBoot());

        Assert.Matches(new Regex(@"TonemapMode\s*=\s*[\w.]*Agx\b"), env);
        double exposure = ParseNumber(env, "TonemapExposure");
        Assert.True(exposure > 0.0, $"TonemapExposure = {exposure} must be explicit and > 0");
    }

    /// <summary>AC 1: glow enabled so the ember-orange accents bloom (GDD
    /// §Art 250). Vent albedo (0.55, 0.25, 0.20) has Rec.709 luminance
    /// ≈ 0.31 (step-4 evaluation correction — the plan's ≈ 0.35 was off;
    /// conclusion unchanged); glow strength 0.35 blooms it while soil albedos
    /// ≤ 0.22 stay below the glow mid-band → no wash-out. Band (0, 0.6] gives
    /// re-tune headroom (Risk 2).</summary>
    [Fact]
    public void Boot_Environment_GlowEnabled()
    {
        string env = EnvironmentBlock(ReadBoot());

        Assert.Matches(new Regex(@"GlowEnabled\s*=\s*true"), env);
        double strength = ParseNumber(env, "GlowStrength");
        Assert.True(strength > 0.0 && strength <= 0.6,
            $"GlowStrength = {strength.ToString(CultureInfo.InvariantCulture)} must be in " +
            "(0, 0.6] — blooms the vent ember accent without washing the soil");
    }

    /// <summary>AC 1: exponential depth fog enabled. BUG-01 re-derivation (QA
    /// loop 1): world depths are in the thousands (camera ~2020 units out, grid
    /// view-depth ~1800 near → ~2600 far, far plane 6000). The old density
    /// 0.0008 gave fog(d) = 1−e^(−0.0008·d) = 76% at the near grid, 88% at the
    /// far grid, 99.2% at the background — a cool-gray wash (QA TC-06: bg
    /// (84,91,101) R−B = −17, far−near delta 1.3 &lt; 2, lane_east diff 2.0
    /// &lt; 8). The band is re-derived against the lane-contrast constraint:
    /// lane_east measures 9.0/255 with fog OFF vs the ≥ 8 threshold, so fog at
    /// lane depth (~1920) must stay ≤ ~10% → density ≤ ~5e-5; at 5e-5 the
    /// near→far fog delta is ~3.5 points (fog(1800) = 8.6%, fog(2600) = 12.1%)
    /// — a real depth cue with the warm FogLightColor, not a wash. Band
    /// [4e-5, 8e-5] (Risk 2 headroom).</summary>
    [Fact]
    public void Boot_Environment_FogEnabled()
    {
        string env = EnvironmentBlock(ReadBoot());

        Assert.Matches(new Regex(@"FogEnabled\s*=\s*true"), env);
        double density = ParseNumber(env, "FogDensity");
        Assert.True(density >= 0.00004 && density <= 0.00008,
            $"FogDensity = {density.ToString(CultureInfo.InvariantCulture)} must be in " +
            "[0.00004, 0.00008] — BUG-01: world depths are in the thousands; 0.0008 " +
            "fogs 76–99% of everything (QA TC-06 wash), and lane_east (9.0/255 fog-off " +
            "vs ≥ 8 threshold) caps fog at lane depth ~10%");
    }

    /// <summary>BUG-01: the fog light color must be warm amber (R &gt; G &gt; B)
    /// with enough energy to read as a bright warm haze. QA TC-06: the shipped
    /// frame used Godot's default COOL FogLightColor (0.518, 0.553, 0.608) —
    /// at 76–99% fog coverage that painted the whole rig cool (bg (84,91,101),
    /// far strip not R&gt;G&gt;B). Warm fog keeps the background warm at any
    /// density and gives the far strip its R&gt;G&gt;B depth tint; the energy
    /// ≥ 1.0 keeps the bright-haze fog luminance well above the dark soil's
    /// (~0.08 scene-linear), which is what makes the far−near luminance delta
    /// ≥ 2 measurable through AgX.</summary>
    [Fact]
    public void Boot_Environment_WarmFogLightColor()
    {
        string env = EnvironmentBlock(ReadBoot());

        (float r, float g, float b) = ParseColor(env, "FogLightColor");
        Assert.True(r > g && g > b,
            $"FogLightColor must be warm amber (R > G > B) — BUG-01: the default cool " +
            $"(0.518, 0.553, 0.608) washed the rig; got " +
            $"({r.ToString(CultureInfo.InvariantCulture)}, {g.ToString(CultureInfo.InvariantCulture)}, " +
            $"{b.ToString(CultureInfo.InvariantCulture)})");

        double energy = ParseNumber(env, "FogLightEnergy");
        Assert.True(energy >= 1.0,
            $"FogLightEnergy = {energy.ToString(CultureInfo.InvariantCulture)} must be ≥ 1.0 — " +
            "bright warm haze so the far−near fog delta reads ≥ 2/255 through AgX " +
            "(fog luminance must exceed the dark soil's ~0.08 scene-linear)");
    }

    /// <summary>BUG-04/BUG-07 (QA loop 2): the fog must be thin enough that
    /// (a) lane_east keeps its ≥ 8/255 contrast (fog transmittance scales the
    /// 8.0 fog-off delta to ~7.3, and the energy-2.0 haze raises scene
    /// luminance 61.4 → 101.7 into AgX's shoulder, compressing the R delta to
    /// 5.0), and (b) the warm fog wash no longer flips the G-dominant markers
    /// (heartwood fog-on G−R = −2 vs fog-off +10) or makes the soil ember-warm
    /// (soil R−G = 43). Pinned exact: FogLightEnergy == 1.0 (half the haze —
    /// the ≥ 1.0 warm-fog pin above still holds) and FogDensity == 0.00004
    /// (the band floor; fog(lane depth ~1963) ≈ 7.6%, still a real near→far
    /// depth cue: fog-off far−near delta 0.6 + fog contribution ≈ 3.5 ≥ 2 for
    /// TC-06 c).</summary>
    [Fact]
    public void Boot_Environment_FogThin_ForLaneContrast()
    {
        string env = EnvironmentBlock(ReadBoot());

        double energy = ParseNumber(env, "FogLightEnergy");
        Assert.Equal(1.0, energy);
        double density = ParseNumber(env, "FogDensity");
        Assert.Equal(0.00004, density);
    }

    // ── VIS-003 cycle 2 (AC 2): angled warm key + straight-down fill ──────
    // The M3a-007 straight-down NightLight (elevation 90°) is replaced by an
    // angled warm KeyLight (elevation 55° ∈ [50, 60] band) + a low straight-down
    // FillLight. KeyLight is declared FIRST in Boot.cs — the light pins anchor
    // on the first DirectionalLight3D initializer block (step-4 evaluation note).

    /// <summary>AC 2: angled warm key light. Anchor the `keyLight` initializer
    /// block (name-specific — RED pre-repin: Boot.cs declares `nightLight`
    /// only). Rotation X parsed from `RotationDegrees = new Vector3(-<num>f?` →
    /// elevation = −X ∈ [50, 60] (forward = (0, −sin55°, −cos55°) → N·L =
    /// sin55° ≈ 0.82 on top faces, box sides get shaping); LightColor warm
    /// amber R &gt; G &gt; B (GDD §Art 250); LightEnergy ≥ 1.0 keeps the M3a-007
    /// tuned direct budget, now angled; shadows on (the single shadow caster —
    /// the fill stays unshadowed to avoid doubled contact shadows).</summary>
    [Fact]
    public void Boot_Light_AngledKey_Warm()
    {
        string code = ReadBoot();
        string key = InitializerBlock(code, @"DirectionalLight3D\s+keyLight\s*=\s*new\s*\(\s*\)");

        Assert.Contains("KeyLight", key);

        Match rot = Regex.Match(key, @"RotationDegrees\s*=\s*new\s+Vector3\(\s*-([\d.]+)f?\s*,");
        Assert.True(rot.Success, "KeyLight has no `RotationDegrees = new Vector3(-<num>f?, …)` X assignment");
        double elevation = double.Parse(rot.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.InRange(elevation, 50.0, 60.0);

        (float r, float g, float b) = ParseColor(key, "LightColor");
        Assert.True(r > g && g > b,
            $"KeyLight LightColor must be warm amber (R > G > B); got " +
            $"({r.ToString(CultureInfo.InvariantCulture)}, {g.ToString(CultureInfo.InvariantCulture)}, " +
            $"{b.ToString(CultureInfo.InvariantCulture)})");

        double energy = ParseNumber(key, "LightEnergy");
        Assert.True(energy >= 1.0,
            $"KeyLight LightEnergy = {energy.ToString(CultureInfo.InvariantCulture)} must be ≥ 1.0 " +
            "(keeps the M3a-007 tuned direct budget, now angled)");

        Assert.Matches(new Regex(@"ShadowEnabled\s*=\s*true"), key);
    }

    /// <summary>AC 2: low straight-down fill light. Anchor the `fillLight`
    /// initializer block (RED pre-repin: no fill light exists). Rotation
    /// exactly (−90, 0, 0) → straight down; LightEnergy ≤ 0.5 = no
    /// double-brightening (Risk 6 budget derivation); shadows off — the angled
    /// key is the single shadow caster.</summary>
    [Fact]
    public void Boot_Light_StraightDownFill()
    {
        string code = ReadBoot();
        string fill = InitializerBlock(code, @"DirectionalLight3D\s+fillLight\s*=\s*new\s*\(\s*\)");

        Assert.Contains("FillLight", fill);

        Assert.Matches(new Regex(
            @"RotationDegrees\s*=\s*new\s+Vector3\(\s*-90(?:\.0)?f?\s*,\s*0(?:\.0)?f?\s*,\s*0(?:\.0)?f?\s*\)"),
            fill);

        double energy = ParseNumber(fill, "LightEnergy");
        Assert.True(energy <= 0.5,
            $"FillLight LightEnergy = {energy.ToString(CultureInfo.InvariantCulture)} must be ≤ 0.5 " +
            "(low fill — no double-brightening against the angled key)");

        Assert.Matches(new Regex(@"ShadowEnabled\s*=\s*false"), fill);
    }

    /// <summary>BUG-07 (QA loop 2, TC-07 e): cool the rig's R bias so the
    /// G-dominant markers survive AgX on the fog-on shipped frame. Loop 2
    /// measurements: heartwood G−R = −2 fog-on (fog-off +10), root G−R = −21
    /// fog-on / −11 fog-off, soil R−G = 43 (ember-warm). The old R-biased rig
    /// (ambient (0.80,0.62,0.38) R/G = 1.29, key (0.95,0.80,0.55) R/G = 1.19)
    /// plus the warm fog haze yellow-shift everything through AgX. Pinned
    /// exact: ambient R 0.80 → 0.75 (R/G = 1.21) and key R 0.95 → 0.90
    /// (R/G = 1.13) — both stay warm R &gt; G &gt; B (the directional pins above
    /// still hold). Combined with the albedo lifts (GridContrastTests.
    /// MarkerHue_SurvivesAgX ≥ 2.3/2.0) and the thin fog, expected on-screen:
    /// heartwood fog-on G−R ≈ +8–9 ≥ +6, root ≈ +7–9 ≥ +3, soil R−G ≈ 4–6
    /// &lt; 8 (with the band-1 hue de-warming, SoilTintTests pin).</summary>
    [Fact]
    public void Boot_Lights_RCooled_BUG07()
    {
        string code = ReadBoot();

        string env = EnvironmentBlock(code);
        (float ar, float ag, float ab) = ParseColor(env, "AmbientLightColor");
        Assert.Equal(0.75f, ar);
        Assert.Equal(0.62f, ag);
        Assert.Equal(0.38f, ab);
        Assert.True(ar > ag && ag > ab, "AmbientLightColor must stay warm amber (R > G > B)");

        string key = InitializerBlock(code, @"DirectionalLight3D\s+keyLight\s*=\s*new\s*\(\s*\)");
        (float kr, float kg, float kb) = ParseColor(key, "LightColor");
        Assert.Equal(0.90f, kr);
        Assert.Equal(0.80f, kg);
        Assert.Equal(0.55f, kb);
        Assert.True(kr > kg && kg > kb, "KeyLight LightColor must stay warm amber (R > G > B)");
    }

    /// <summary>BUG-10 (QA loop 3, TC-07 e): cool the fog's R bias so the soil
    /// stops reading ember-warm fog-on. Soil (581,234) measures R−G = 16.0 ≥ 8
    /// fog-on vs 7.1 fog-off — the warm FogLightColor (0.80,0.58,0.34) (R−G =
    /// 0.22) re-adds ≈ +9 R−G at ~7% fog depth on top of the rig+tint floor
    /// (the loop-2 olive hue only got it from 43 to 16). Fix: cool the fog to
    /// (0.72,0.60,0.38) — R−G = 0.12, still warm R &gt; G &gt; B (the
    /// WarmFogLightColor pin holds), and Rec.709 luminance ≈ 0.609 ≈ unchanged
    /// vs the old 0.610 — so the far−near fog delta (3.6 ≥ 2, TC-06 c) and the
    /// far R&gt;G&gt;B depth tint survive without thinning the fog (density/
    /// energy pins untouched: FogThin_ForLaneContrast keeps 4e-5 / 1.0). Paired
    /// with the G-dominant band-1 hue (SoilTintTests.Band1_Hue_NotEmberWarm_BUG07,
    /// "#7d7a30" → "#6e7a30"). Expected on-screen: soil R−G fog-on ≈ 16.0 − 4.1
    /// (fog bias) − 7.5 (tint) ≈ 4.4 &lt; 8; heartwood G−R ≈ +29 (slack +23),
    /// root ≈ +15 (slack +12), vent R−G ≈ 23.5 ≥ 8, lane diffs ≈ 19/45 ≥ 8
    /// (fog luminance unchanged), bg R−B ≈ 82 ≥ 12.</summary>
    [Fact]
    public void Boot_FogLightColor_RCool_BUG10()
    {
        string env = EnvironmentBlock(ReadBoot());

        (float r, float g, float b) = ParseColor(env, "FogLightColor");
        Assert.Equal(0.72f, r);
        Assert.Equal(0.60f, g);
        Assert.Equal(0.38f, b);
        Assert.True(r > g && g > b,
            "FogLightColor must stay warm amber (R > G > B) — BUG-01: the default " +
            "cool (0.518, 0.553, 0.608) washed the rig");
    }
}