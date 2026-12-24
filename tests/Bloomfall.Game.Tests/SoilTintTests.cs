using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-002 Cycle 4 (impl-plan, AC 5): soil tint mapping — band → tint.
/// Pure zero-Godot mapping (AC 9): band identity/multiplier come from the
/// data-loaded bands (run.Sim.FertilityBands ← data/fertility.json
/// `fertility_bands`, never hardcoded); hues are view-layer tuning constants
/// (Q5 ruling: GDD pins no colors — identity/stability only, no numeric pin).
/// </summary>
public class SoilTintTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    [Fact]
    public void BoundaryPins_AllNine()
    {
        // AC 5 boundary pins (evaluation note 3: pins, not band middles):
        // 0.0/0.19 → ×1.0, 0.2/0.39 → ×1.25, 0.4/0.59 → ×1.5, 0.6/0.79 → ×2.0,
        // 0.8/1.0 → ×2.0. Bands read from data, never hardcoded.
        Run run = new(1234, GoldenDataDir);
        IReadOnlyList<FertilityBand> bands = run.Sim.FertilityBands;
        Assert.Equal(5, bands.Count); // data/fertility.json fertility_bands

        (double Value, double ExpectedMultiplier)[] pins =
        {
            (0.0, 1.0), (0.19, 1.0),
            (0.2, 1.25), (0.39, 1.25),
            (0.4, 1.5), (0.59, 1.5),
            (0.6, 2.0), (0.79, 2.0),
            (0.8, 2.0), (1.0, 2.0), // 1.0 = last-band fallthrough (no [min,max) match)
        };
        foreach ((double value, double expected) in pins)
        {
            HudModel.SoilTint tint = HudModel.SoilTintFor(value, bands);
            Assert.Equal(expected, tint.Multiplier);
        }
    }

    [Fact]
    public void Tint_MatchesSimMultiplier()
    {
        // Evaluation note 2: HUD tint and sim multiplier can never disagree —
        // mirror FertilityMeter.GrowthMultiplier (src/Bloomfall.Sim/Economy/
        // FertilityMeter.cs:25-34) first-match-wins + last-band fallthrough.
        // Sweep 0.0, 0.05, …, 1.0 (integer loop — no float drift).
        Run run = new(1234, GoldenDataDir);
        IReadOnlyList<FertilityBand> bands = run.Sim.FertilityBands;

        for (int i = 0; i <= 20; i++)
        {
            double value = i / 20.0;
            FertilityMeter meter = new() { Value = value };
            HudModel.SoilTint tint = HudModel.SoilTintFor(value, bands);
            Assert.Equal(meter.GrowthMultiplier(bands), tint.Multiplier);
        }
    }

    [Fact]
    public void Tint_Hues_DistinctPerBand()
    {
        // Q5 ruling: GDD pins no colors — hues are tuning constants with
        // identity/stability only: each of the 5 bands maps to a distinct hue,
        // and the same band maps to the same hue across calls. No numeric pin.
        Run run = new(1234, GoldenDataDir);
        IReadOnlyList<FertilityBand> bands = run.Sim.FertilityBands;
        Assert.Equal(5, bands.Count);

        List<string> hues = new();
        for (int i = 0; i < bands.Count; i++)
        {
            double middle = (bands[i].Min + bands[i].Max) / 2.0; // band interior, unambiguous
            HudModel.SoilTint tint = HudModel.SoilTintFor(middle, bands);
            Assert.Equal(i, tint.BandIndex);
            Assert.False(string.IsNullOrWhiteSpace(tint.Hue));
            // Stability: same value → same hue across calls.
            Assert.Equal(tint.Hue, HudModel.SoilTintFor(middle, bands).Hue);
            hues.Add(tint.Hue);
        }

        Assert.Equal(bands.Count, hues.Distinct().Count()); // 5 distinct hues, one per band
    }
}