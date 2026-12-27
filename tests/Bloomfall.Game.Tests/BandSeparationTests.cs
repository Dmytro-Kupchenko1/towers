using System;
using System.Reflection;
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
    /// Pinned convention (pure simulation, documented here): anchors are
    /// LINEAR albedos — lane (0.34, 0.26, 0.16), tile/base (0.13, 0.16, 0.12)
    /// (the GridRenderer albedo anchors); band hue hex → sRGB → linear; the
    /// multiply blend at alpha 0.5 is
    ///     result = lerp(albedo, albedo × hue_linear, 0.5)
    /// (half-strength multiply — the TintAlpha 0.5 contribution), then
    /// sRGB-encode and take the max per-channel Δ. Computed actuals at pin
    /// time: band 0 → 49.3, band 1 → 45.1, band 2 → 44.3, band 3 → 43.3,
    /// band 4 → 42.7 (all five bands pass ≥ 8 with wide margin under this
    /// formula — GREEN now; the pin guards the convention through the blend
    /// rework, and the plan's re-pin path if a re-pinned hue collapses a band).
    /// </summary>
    [Fact]
    public void LaneVsBase_Multiply_DeltaAtLeastEight()
    {
        double[] lane = { 0.34, 0.26, 0.16 };  // lane anchor, linear albedo
        double[] tile = { 0.13, 0.16, 0.12 };  // tile/base anchor, linear albedo
        const double alpha = 0.5;              // TintAlpha contribution

        string[] hues = SoilHues();
        Assert.Equal(5, hues.Length);

        for (int band = 0; band < hues.Length; band++)
        {
            (int r, int g, int b) = ParseHex(hues[band]);
            double[] hueLin = { SrgbToLinear(r), SrgbToLinear(g), SrgbToLinear(b) };

            double maxDelta = 0.0;
            for (int ch = 0; ch < 3; ch++)
            {
                double laneResult = lane[ch] * (1.0 - alpha) + lane[ch] * hueLin[ch] * alpha;
                double tileResult = tile[ch] * (1.0 - alpha) + tile[ch] * hueLin[ch] * alpha;
                double delta = Math.Abs(LinearToSrgb255(laneResult) - LinearToSrgb255(tileResult));
                maxDelta = Math.Max(maxDelta, delta);
            }

            Assert.True(maxDelta >= LaneBaseDeltaFloor,
                $"Band {band} ({hues[band]}): lane-vs-base max-channel Δ = {maxDelta:F2}/255 < " +
                $"{LaneBaseDeltaFloor:F0}/255 through the multiply blend — QA TC-10 convention " +
                "(BUG-01 part 2: lane-vs-base diff 6 < 8 at TintAlpha 0.35) must survive the " +
                "Multiply rework");
        }
    }
}