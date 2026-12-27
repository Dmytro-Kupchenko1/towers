using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-002 cycle 4 (AC 3): SoilTintView tint-rework text pins.
///
/// The tint overlay stops being a flat alpha wash (TransparencyEnum.Alpha +
/// AlbedoColor) and becomes a Multiply-blend tint over the textured ground —
/// the hue multiplies the ground albedo instead of washing it out, so the
/// lane-vs-base separation (QA TC-10 convention, ≥ 8/255) survives the
/// textured-ground rework. The TintAlpha = 0.5f const is kept (GridContrastTests.
/// SoilTint_TintAlpha_AtLeastHalf parses it; step 6b re-measures against the
/// new blend), and the M3a-002 AC 5 cached-band redraw gate (_lastBand) must
/// survive the rework untouched.
///
/// Text-pin pattern (GridContrastTests / GridRendererTextureTests):
/// RepoRoot() via BLOOMFALL.sln walk, File.ReadAllText + Regex.Match +
/// Assert.True — NOT the two-arg Assert.Matches overload (cycle-3 worklog:
/// it treats the second arg as the matched value → vacuous-pass trap).
/// No Godot instantiation (headless xunit safety, M0-003).
/// </summary>
public class SoilTintViewTexturePins
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string SoilTintViewPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "SoilTintView.cs");

    /// <summary>
    /// AC 3: the tint material uses Multiply transparency/blend, not a flat
    /// alpha wash. RED now: SoilTintView.cs line 51 sets
    /// `Transparency = BaseMaterial3D.TransparencyEnum.Alpha`. The
    /// TintAlpha = 0.5f const is kept through the rework (GridContrastTests
    /// coupling: its SoilTint_TintAlpha_AtLeastHalf pin parses the const and
    /// requires ≥ 0.5f — unchanged, stays green).
    /// </summary>
    [Fact]
    public void SoilTint_MultiplyBlendMode()
    {
        string src = File.ReadAllText(SoilTintViewPath);

        Match multiply = Regex.Match(src, @"Transparency\s*=\s*BaseMaterial3D\.TransparencyEnum\.Multiply");
        Assert.True(multiply.Success,
            "SoilTintView.cs material must use BaseMaterial3D.TransparencyEnum.Multiply — " +
            "AC 3: the band hue multiplies the textured-ground albedo instead of washing it " +
            "out with a flat alpha overlay, so the lane-vs-base separation (QA TC-10, ≥ 8/255) " +
            "survives the VIS-002 textured-ground rework");

        // The flat-alpha transparency route is gone (Multiply replaces it).
        Assert.False(Regex.IsMatch(src, @"Transparency\s*=\s*BaseMaterial3D\.TransparencyEnum\.Alpha\b"),
            "SoilTintView.cs must not keep the flat-alpha TransparencyEnum.Alpha route — " +
            "AC 3 rework replaces it with Multiply (a leftover Alpha assignment would keep " +
            "the wash behavior the rework exists to remove)");

        // TintAlpha const kept at 0.5f (GridContrastTests pins it ≥ 0.5f;
        // BUG-01 part 2: QA measured lane-vs-base diff 6 < 8 at 0.35f).
        Match tintAlpha = Regex.Match(src, @"TintAlpha\s*=\s*0\.5f");
        Assert.True(tintAlpha.Success,
            "SoilTintView.cs must keep `TintAlpha = 0.5f` — the const is coupled to " +
            "GridContrastTests.SoilTint_TintAlpha_AtLeastHalf (≥ 0.5f) and to the " +
            "lane-vs-base ≥ 8/255 QA convention");
    }

    /// <summary>
    /// M3a-002 AC 5 preserved through the rework: the cached-band redraw gate
    /// (_lastBand) stays — the tint recomputes only when the fertility band
    /// changes; within-band drift does not trigger a redraw. GREEN now (the
    /// gate exists today; the pin guards it against the rework dropping it).
    /// </summary>
    [Fact]
    public void SoilTint_CachedBandGateKept()
    {
        string src = File.ReadAllText(SoilTintViewPath);

        Match field = Regex.Match(src, @"private\s+int\s+_lastBand");
        Assert.True(field.Success,
            "SoilTintView.cs must keep the `_lastBand` cached-band field — " +
            "M3a-002 AC 5: re-tint only when the fertility band changes");

        Match gate = Regex.Match(src, @"bandIndex\s*==\s*_lastBand");
        Assert.True(gate.Success,
            "SoilTintView.Refresh must keep the `bandIndex == _lastBand` early-out gate — " +
            "M3a-002 AC 5 (within-band fertility drift does not trigger a redraw)");

        Match store = Regex.Match(src, @"_lastBand\s*=\s*bandIndex");
        Assert.True(store.Success,
            "SoilTintView.Refresh must keep updating `_lastBand = bandIndex` after a " +
            "band change — M3a-002 AC 5 cache semantics");
    }

    /// <summary>
    /// VIS-002 step-5 loop-2 cycle 10 (BUG-01, step 6b loop-1 TC-07 FAIL):
    /// per-band tint ladder moved from α to RGB darkening. BUG-01 root cause
    /// (verified loop-1 cycle 9, empirical): Godot 4.8 `BlendMode.Mul` blends
    /// RGB only — dst.rgb × src.rgb with blend factors src=DST_COLOR /
    /// dst=ZERO — and `AlbedoColor.A` does NOT scale it. The cycle-9 α ladder
    /// (`color.A = bandIndex >= 3 ? TintAlphaHighBand : TintAlpha`) was a
    /// screen no-op: loop-0↔loop-1 SW-region goldens byte-identical, band-1-vs-
    /// band-3 ΔLum 3.4/255 (target ≥ 8). The ladder now darkens the Mul factor
    /// RGB itself: bands ≥ 3 multiply the band hue RGB by a high-band scale in
    /// [0.45, 0.75] (GREEN value 0.55, e.g. `HighBandTintScale = 0.55f`);
    /// `TintAlpha = 0.5f` is kept as the bands 0–2 factor floor (inert on
    /// screen under Mul — kept for GridContrastTests pin coupling). Math at
    /// scale 0.55: band-3 (#355c1b) factor lum 0.347 → 0.191, Δ vs band-1
    /// (#6e7a30, 0.447) = 0.256 → at the loop-1 measured gain (factor-lum Δ
    /// 0.100 → on-screen ΔLum 3.4, i.e. ≈ 34/255 per unit factor-lum) the SW
    /// band-1-vs-band-3 ΔLum ≈ 8.7/255 ≥ 8 on re-measured goldens.
    /// RED now: no `*TintScale*` const exists and Refresh applies the ladder
    /// through the inert α (`color.A = bandIndex >= 3 ? TintAlphaHighBand :
    /// TintAlpha;`), no RGB scaling.
    ///
    /// Coupling notes (pins that must stay green through the ladder):
    /// - GridContrastTests.SoilTint_TintAlpha_AtLeastHalf takes the FIRST
    ///   match of `TintAlpha\s*=\s*([\d.]+)f?` and requires ≥ 0.5. A high-band
    ///   const named e.g. `HighBandTintScale` does NOT contain the substring
    ///   `TintAlpha` at all (Tint**Scale** ≠ Tint**Alpha**), so the regex can
    ///   never match it; the first match stays `TintAlpha = 0.5f` regardless
    ///   of declaration order. (The old cycle-9 `TintAlphaHighBand` name was
    ///   also safe — after "TintAlpha" comes "H", not `\s*=` — but the
    ///   name-agnostic parse here keys on `TintScale` so the old α-ladder
    ///   const cannot satisfy the pin.)
    /// - SoilTint_MultiplyBlendMode pins the literal `TintAlpha\s*=\s*0\.5f`.
    /// - BandSeparationTests.LaneVsBase_Multiply_DeltaAtLeastEight is re-pinned
    ///   Mul-faithful: factor = hue_lin × (band ≥ 3 ? highScale : 1.0), α inert.
    /// </summary>
    [Fact]
    public void SoilTint_PerBandAlphaLadder()
    {
        string src = File.ReadAllText(SoilTintViewPath);

        // (a) The base floor const stays, literally 0.5f.
        Match baseAlpha = Regex.Match(src, @"TintAlpha\s*=\s*0\.5f");
        Assert.True(baseAlpha.Success,
            "SoilTintView.cs must keep `TintAlpha = 0.5f` as the bands 0–2 factor floor — " +
            "BUG-01 loop-2 keeps the floor (inert on screen under BlendMode.Mul, kept for " +
            "GridContrastTests pin coupling); SoilTint_MultiplyBlendMode pins the literal");

        // (b) A high-band RGB-darkening scale const exists (name-agnostic on
        // `TintScale`: any `<word>TintScale<word> = <num>f?`, e.g. GREEN's
        // `HighBandTintScale = 0.55f`) with value in [0.45, 0.75]. The old
        // cycle-9 α-ladder const (`TintAlphaHighBand = 0.7f`) does NOT match
        // this pattern — no `TintScale` substring — so it cannot satisfy the pin.
        string highName = null!;
        double highValue = 0.0;
        foreach (Match m in Regex.Matches(src, @"(\w*TintScale\w*)\s*=\s*([\d.]+)f?"))
        {
            highName = m.Groups[1].Value;
            highValue = double.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            break;
        }

        Assert.True(highName is not null,
            "SoilTintView.cs must declare a high-band tint RGB scale const " +
            "(e.g. `HighBandTintScale = 0.55f`) — BUG-01: Godot 4.8 BlendMode.Mul blends " +
            "RGB only (dst×src) and AlbedoColor.A does not scale it, so the cycle-9 α ladder " +
            "(`TintAlphaHighBand`) was a screen no-op; bands ≥ 3 must darken the Mul factor " +
            "RGB to open the band-1-vs-band-3 luminance gap on textured ground");
        Assert.True(highValue >= 0.45 && highValue <= 0.75,
            $"High-band tint RGB scale {highValue.ToString(System.Globalization.CultureInfo.InvariantCulture)} " +
            $"({highName}) outside [0.45, 0.75] — scale 0.55 drops the band-3 factor lum to " +
            "0.191 (Δ 0.256 vs band 1), which at the loop-1 measured gain (≈ 34/255 on-screen " +
            "ΔLum per unit factor-lum) gives SW band-1-vs-band-3 ΔLum ≈ 8.7/255 ≥ 8; " +
            "outside the window the gap misses the TC-07 target or crushes the dark greens");

        // (c) The ladder is applied per band in Refresh: a threshold-3
        // selection on bandIndex scales the hue RGB (Mul factor darkening).
        Match threshold = Regex.Match(src, @"bandIndex\s*>=\s*3\b");
        Assert.True(threshold.Success,
            "SoilTintView.Refresh must select the high-band RGB scale for bands ≥ 3 " +
            "(`bandIndex >= 3`, or equivalent) — BUG-01 loop-2 ladder: bands 3–4 darken " +
            "the Mul factor, bands 0–2 keep the full hue");

        Match colorR = Regex.Match(src, @"color\.R\s*\*=");
        Assert.True(colorR.Success,
            "SoilTintView.Refresh must scale the hue RGB (`color.R *= ...`) — under " +
            "BlendMode.Mul only RGB reaches the blend (dst.rgb × src.rgb), so the " +
            "per-band ladder must darken R/G/B, not α");
        Assert.True(Regex.IsMatch(src, @"color\.G\s*\*="),
            "SoilTintView.Refresh must also scale `color.G` (RGB darkening is per-channel)");
        Assert.True(Regex.IsMatch(src, @"color\.B\s*\*="),
            "SoilTintView.Refresh must also scale `color.B` (RGB darkening is per-channel)");

        // Bounded window around the first RGB scaling (240 chars before +
        // 240 after — the GREEN form computes `float scale = bandIndex >= 3
        // ? HighBandTintScale : 1f;` on the line BEFORE `color.R *= scale;`,
        // so the selection sits behind the scaling): the bandIndex selection
        // and the high-band scale const must both appear in this span
        // (ternary/if/helper — any form putting both on the RGB-scaling path).
        int winStart = Math.Max(0, colorR.Index - 240);
        string window = src.Substring(winStart, Math.Min(480, src.Length - winStart));
        Assert.True(window.Contains("bandIndex") && window.Contains(highName),
            $"SoilTintView.Refresh RGB scaling must apply the ladder: bands ≥ 3 use " +
            $"{highName}, bands 0–2 keep the full hue (e.g. " +
            "`float scale = bandIndex >= 3 ? HighBandTintScale : 1f; color.R *= scale;`) — " +
            "an α-only ladder (`color.A = bandIndex >= 3 ? ... : ...;`) is inert under " +
            "BlendMode.Mul and leaves band 1 vs band 3 at ΔLum ≈ 3.4/255 (BUG-01)");
    }
}