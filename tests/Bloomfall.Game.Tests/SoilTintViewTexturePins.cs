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
}