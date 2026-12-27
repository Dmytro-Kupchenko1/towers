using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Bloomfall.Game.Ui;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-002 cycle 4 (AC 3): the five band hues must stay pairwise
/// distinguishable once the tint becomes a Multiply blend over the textured
/// ground (cycle 4 rework), not a flat alpha wash. Pure zero-Godot math
/// (HudModel.SoilHues probed via reflection — the field is private; cycles
/// 1–2 established the reflection-probe pattern).
///
/// ux-spec's biggest readability flag: bands 1/3/4 are the green-leaning
/// cluster (#6e7a30 / #3e6b1f / #1e7a3c). Computed actuals at pin time
/// (2026-12-27, HSV hue from sRGB hex; Rec.709 luminance on sRGB-decoded
/// linear channels):
///   band 0 #b0a18c  hue  35.00°  lum 0.3661
///   band 1 #6e7a30  hue  69.73°  lum 0.1745
///   band 2 #5c4a1e  hue  42.58°  lum 0.0727
///   band 3 #3e6b1f  hue  95.53°  lum 0.1164
///   band 4 #1e7a3c  hue 139.57°  lum 0.1452
/// Cluster adjacent-in-index pairs: 1↔3 hue 25.80° / ΔLum 0.0581;
/// 3↔4 hue 44.04° / ΔLum 0.0288. All-pairs among 1/3/4: 1↔4 hue 69.84° /
/// ΔLum 0.0293. The 3↔4 pair is the tight one (both mid-green, ΔLum 0.0288
/// &lt; the 0.04 floor) — RED now; the plan's same-cycle SoilHues re-pin
/// contingency (impl-plan cycle 4) is the GREEN path if the floor holds.
/// </summary>
public class BandSeparationTests
{
    private const double HueFloorDeg = 12.0;   // adjacent-cluster hue-angle separation floor
    private const double LumFloor = 0.04;      // adjacent-cluster Rec.709 luminance spread floor
    private const double LaneBaseDeltaFloor = 8.0; // QA TC-10 convention: ≥ 8/255 max-channel

    private static string[] SoilHues()
    {
        // Private static field — reflection probe (established cycles 1–2
        // pattern; keeps the suite compiling without a production change).
        FieldInfo? field = typeof(HudModel).GetField("SoilHues", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        string[]? hues = field!.GetValue(null) as string[];
        Assert.NotNull(hues);
        return hues!;
    }

    /// <summary>
    /// SoilTintView.cs source path via the RepoRoot sln-walk text-pin pattern
    /// (SoilTintViewTexturePins / GridContrastTests convention) — cycle 9
    /// reads the per-band α ladder consts from source.
    /// </summary>
    private static string SoilTintViewSourcePath()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        string root = dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
        return Path.Combine(root, "src", "Bloomfall.Game", "View", "SoilTintView.cs");
    }

    private static double SrgbToLinear(double channel255)
    {
        double c = channel255 / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static double LinearToSrgb255(double linear)
    {
        double c = Math.Clamp(linear, 0.0, 1.0);
        double s = c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
        return s * 255.0;
    }

    private static (int R, int G, int B) ParseHex(string hex)
    {
        Assert.Matches(new System.Text.RegularExpressions.Regex(@"^#[0-9a-fA-F]{6}$"), hex);
        return (
            Convert.ToInt32(hex.Substring(1, 2), 16),
            Convert.ToInt32(hex.Substring(3, 2), 16),
            Convert.ToInt32(hex.Substring(5, 2), 16));
    }

    /// <summary>HSV hue angle (degrees) of an sRGB hex — standard max/min convention.</summary>
    private static double HueAngleDeg(string hex)
    {
        (int r, int g, int b) = ParseHex(hex);
        int max = Math.Max(r, Math.Max(g, b));
        int min = Math.Min(r, Math.Min(g, b));
        int delta = max - min;
        if (delta == 0)
            return 0.0;
        double hue = max == r
            ? 60.0 * (((g - b) / (double)delta) % 6.0)
            : max == g
                ? 60.0 * (((b - r) / (double)delta) + 2.0)
                : 60.0 * (((r - g) / (double)delta) + 4.0);
        return (hue + 360.0) % 360.0;
    }

    private static double HueAngleDistanceDeg(double a, double b)
    {
        double d = Math.Abs(a - b) % 360.0;
        return Math.Min(d, 360.0 - d);
    }

    /// <summary>Rec.709 luminance on sRGB-decoded linear channels (0.2126/0.7152/0.0722).</summary>
    private static double Rec709Luminance(string hex)
    {
        (int r, int g, int b) = ParseHex(hex);
        return 0.2126 * SrgbToLinear(r) + 0.7152 * SrgbToLinear(g) + 0.0722 * SrgbToLinear(b);
    }

    /// <summary>
    /// The five band hues stay pairwise distinguishable under
    /// multiply-on-textured-ground for the green-leaning cluster bands
    /// 1/3/4 (ux-spec's biggest readability flag). Floors pinned: adjacent
    /// cluster pairs in index order — (1,3) and (3,4) — need hue-angle
    /// distance ≥ 12° AND Rec.709 luminance spread ≥ 0.04. RED now on the
    /// 3↔4 pair (ΔLum 0.0288 &lt; 0.04 — both mid-green); GREEN path is the
    /// plan's same-cycle SoilHues re-pin contingency. Existing pins stay
    /// consistent: BUG-07/BUG-10 pin band-1 sRGB R−G ≤ 0 (#6e7a30 → R−G = −12,
    /// any re-pin keeps that), Tint_Hues_DistinctPerBand needs 5 distinct
    /// hues, and the BUG-07 ladder identity (lum band 0 &gt; band 1 &gt; band 2)
    /// is untouched by touching only bands 3/4.
    /// </summary>
    [Fact]
    public void BandHues_MultiplySeparable()
    {
        string[] hues = SoilHues();
        Assert.Equal(5, hues.Length); // five bands, one hue each (SoilTintTests)

        // Cluster bands 1/3/4 (#6e7a30 / #3e6b1f / #1e7a3c), adjacent in
        // index order: pairs (1,3) and (3,4).
        (int A, int B)[] adjacentClusterPairs = { (1, 3), (3, 4) };

        foreach ((int a, int b) in adjacentClusterPairs)
        {
            double hueA = HueAngleDeg(hues[a]);
            double hueB = HueAngleDeg(hues[b]);
            double hueDist = HueAngleDistanceDeg(hueA, hueB);
            double lumA = Rec709Luminance(hues[a]);
            double lumB = Rec709Luminance(hues[b]);
            double lumSpread = Math.Abs(lumA - lumB);

            Assert.True(hueDist >= HueFloorDeg,
                $"Bands {a}/{b} ({hues[a]}/{hues[b]}) hue-angle distance {hueDist:F2}° < " +
                $"{HueFloorDeg:F0}° — under multiply-on-textured-ground the cluster bands must " +
                "stay hue-separable (ux-spec readability flag: bands 1/3/4 green-leaning cluster)");

            Assert.True(lumSpread >= LumFloor,
                $"Bands {a}/{b} ({hues[a]}/{hues[b]}) Rec.709 luminance spread {lumSpread:F4} < " +
                $"{LumFloor:F2} (lum {lumA:F4} vs {lumB:F4}) — adjacent cluster bands too close in " +
                "luminance read as the same tint under a Multiply blend; re-pin the hue(s) " +
                "(impl-plan cycle 4 contingency) keeping BUG-07/BUG-10 band-1 R−G ≤ 0 and the " +
                "lum band 0 > band 1 > band 2 ladder identity");
        }
    }

    /// <summary>
    /// QA TC-10 convention survives the Multiply rework: lane anchor vs tile
    /// anchor through a band-hue multiply keeps a max-channel Δ ≥ 8/255.
    /// Pinned convention — Mul-faithful model (loop-2 cycle 10, BUG-01): the
    /// old lerp-with-α model (`result = lerp(albedo, albedo×hue_lin, α)`) is
    /// WRONG for Godot 4.8 `BlendMode.Mul`, which blends RGB only
    /// (dst.rgb × src.rgb, factors src=DST_COLOR / dst=ZERO) and ignores
    /// `AlbedoColor.A` entirely — measured on screen: the cycle-9 α ladder was
    /// a no-op (loop-0↔loop-1 SW goldens byte-identical, band-1-vs-band-3
    /// ΔLum 3.4/255). The faithful model:
    ///   factor_band = hue_lin × (band ≥ 3 ? highScale : 1.0)
    ///   result = albedo_lin × factor   (per channel, linear)
    /// then LinearToSrgb255 and take the max per-channel lane-vs-tile Δ.
    /// `TintAlpha` is parsed (first `TintAlpha\s*=\s*([\d.]+)f?` match — stays
    /// 0.5) but is INERT on screen under Mul; it is kept only for the
    /// GridContrastTests.SoilTint_TintAlpha_AtLeastHalf pin coupling (≥ 0.5).
    ///
    /// The high-band scale comes from SoilTintView.cs source — name-agnostic
    /// `(\w*TintScale\w*)\s*=\s*([\d.]+)f?` (pinned in [0.45, 0.75] by
    /// SoilTintViewTexturePins.SoilTint_PerBandAlphaLadder; the cycle-9
    /// `TintAlphaHighBand = 0.7f` α-ladder const does NOT match this pattern).
    /// Fallback while the RED half is in the tree (no `*TintScale*` const yet):
    /// 0.55 — the suggested GREEN value, inside the ladder pin's window.
    /// Computed actuals at fallback 0.55 (max per-channel Δ/255): band 0 →
    /// 40.0 (#b0a18c, R), band 1 → 26.1 (#6e7a30, R), band 2 → 22.3
    /// (#5c4a1e, R), band 3 → 10.9 (#355c1b, R), band 4 → 11.1 (#1e7a3c, G) —
    /// all ≥ 8 with margin (band 3 is the tight one at scale 0.55: factor lum
    /// 0.347→0.191, Δ 0.256 vs band 1 → on-screen ΔLum ≈ 8.7/255 at the
    /// loop-1 measured gain ≈ 34/255 per unit factor-lum). Stays green through
    /// the re-pin (fallback == GREEN value) and guards the convention after.
    /// </summary>
    [Fact]
    public void LaneVsBase_Multiply_DeltaAtLeastEight()
    {
        double[] lane = { 0.34, 0.26, 0.16 };  // lane anchor, linear albedo
        double[] tile = { 0.13, 0.16, 0.12 };  // tile/base anchor, linear albedo

        // Per-band ladder consts from SoilTintView.cs source (text-pin pattern:
        // RepoRoot sln walk + Regex). Base TintAlpha first (GridContrastTests
        // convention: first `TintAlpha\s*=\s*([\d.]+)f?` match — stays 0.5;
        // inert on screen under BlendMode.Mul, parsed only for the pin
        // coupling). High-band RGB scale = any `<word>TintScale<word> =
        // <num>f?`, falling back to 0.55 (see doc comment: suggested GREEN
        // value, inside the ladder pin's [0.45, 0.75] window).
        string src = File.ReadAllText(SoilTintViewSourcePath());
        Match baseAlphaMatch = Regex.Match(src, @"TintAlpha\s*=\s*([\d.]+)f?");
        Assert.True(baseAlphaMatch.Success,
            "SoilTintView.cs missing `TintAlpha = <num>f` base const");
        double baseAlpha = double.Parse(baseAlphaMatch.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.True(baseAlpha >= 0.5,
            $"SoilTintView.cs `TintAlpha = {baseAlpha.ToString(CultureInfo.InvariantCulture)}` < 0.5f — " +
            "GridContrastTests.SoilTint_TintAlpha_AtLeastHalf coupling (BUG-01 part 2: QA measured " +
            "lane-vs-base diff 6 < 8 at 0.35)");

        double highScale = 0.55; // fallback until the cycle-10 GREEN adds the `*TintScale*` const
        foreach (Match m in Regex.Matches(src, @"(\w*TintScale\w*)\s*=\s*([\d.]+)f?"))
        {
            highScale = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            break;
        }

        string[] hues = SoilHues();
        Assert.Equal(5, hues.Length);

        for (int band = 0; band < hues.Length; band++)
        {
            // Ladder convention (BUG-01 loop-2): bands 0–2 multiply the full
            // hue; bands 3–4 (dark greens) darken the Mul factor RGB by the
            // high-band scale. TintAlpha α is inert under BlendMode.Mul — no
            // lerp with it; the screen effect is factor = hue_lin × scale.
            double scale = band >= 3 ? highScale : 1.0;

            (int r, int g, int b) = ParseHex(hues[band]);
            double[] hueLin = { SrgbToLinear(r), SrgbToLinear(g), SrgbToLinear(b) };

            double maxDelta = 0.0;
            for (int ch = 0; ch < 3; ch++)
            {
                double factor = hueLin[ch] * scale;
                double laneResult = lane[ch] * factor;
                double tileResult = tile[ch] * factor;
                double delta = Math.Abs(LinearToSrgb255(laneResult) - LinearToSrgb255(tileResult));
                maxDelta = Math.Max(maxDelta, delta);
            }

            Assert.True(maxDelta >= LaneBaseDeltaFloor,
                $"Band {band} ({hues[band]}): lane-vs-base max-channel Δ = {maxDelta:F2}/255 at " +
                $"Mul factor scale {scale.ToString(CultureInfo.InvariantCulture)} < " +
                $"{LaneBaseDeltaFloor:F0}/255 through the multiply blend — QA TC-10 convention " +
                "(BUG-01 part 2: lane-vs-base diff 6 < 8 at TintAlpha 0.35) must survive the " +
                "Multiply rework under the Mul-faithful model (α inert, RGB factor darkening)");
        }
    }
}