using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-002 Cycle 1 (impl-plan, ACs 1/2/9): HudModel pure core — wallets,
/// meter bands, wave/phase passthrough. Zero Godot types (AC 9): the Hud
/// node is a thin projection over these helpers; everything runs headless
/// without a scene tree (M0-003). HudLabels.Format's 4-tuple stays intact.
/// </summary>
public class HudModelTests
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
    public void Wallets_InitialRunPin()
    {
        // AC 1 + M1-001 naming rule: wallet Sap ≠ Heartwood Sap Level — the
        // labels must be distinct ("Sap:" vs "Sap Level:").
        Run run = new(1234, GoldenDataDir);
        RunState state = run.Sim.State;

        // Pin sources: data/fertility.json starting_sap 120 (Run.cs:267),
        // Compost default 0 (RunState.cs:44), SapLevel default 100 (RunState.cs:68).
        Assert.Equal(120, state.Sap.Amount);
        Assert.Equal(0, state.Compost.Amount);
        Assert.Equal(100, state.SapLevel);

        (string sap, string compost, string sapLevel) = HudModel.Wallets(state);
        Assert.Equal("Sap: 120", sap);
        Assert.Equal("Compost: 0", compost);
        Assert.Equal("Sap Level: 100", sapLevel);
        Assert.NotEqual(sap, sapLevel); // distinct labels — two distinct pools
    }

    [Fact]
    public void MeterBand_InitialFertility()
    {
        // AC 1: starting fertility 0.2 (data/fertility.json starting_fertility)
        // resolves via the data-loaded bands to ×1.25 — [min, max)
        // first-match-wins: 0.2 lands in the 0.2–0.4 band. Bands are read
        // from run.Sim.FertilityBands, never hardcoded.
        Run run = new(1234, GoldenDataDir);
        IReadOnlyList<FertilityBand> bands = run.Sim.FertilityBands;
        Assert.Equal(0.2, run.Sim.State.Fertility.Value); // pin source
        Assert.Equal(5, bands.Count); // data/fertility.json fertility_bands

        (int bandIndex, double multiplier) = HudModel.MeterBand(run.Sim.State.Fertility.Value, bands);
        Assert.Equal(1, bandIndex); // second band: [0.2, 0.4)
        Assert.Equal(1.25, multiplier);
    }

    [Fact]
    public void MeterBand_Fallthrough_1_0()
    {
        // AC 1: value exactly 1.0 matches no [min, max) band (1.0 < 1.0 is
        // false for the last band) → falls through to the last band ×2.0.
        // Mirrors FertilityMeter.GrowthMultiplier (src/Bloomfall.Sim/Economy/
        // FertilityMeter.cs:25-34).
        Run run = new(1234, GoldenDataDir);
        IReadOnlyList<FertilityBand> bands = run.Sim.FertilityBands;

        (int bandIndex, double multiplier) = HudModel.MeterBand(1.0, bands);
        Assert.Equal(bands.Count - 1, bandIndex); // last band
        Assert.Equal(2.0, multiplier);
    }

    [Fact]
    public void WavePhase_Passthrough()
    {
        // AC 2: wave/phase strings are honest RunState.Wave / RunState.Phase
        // projections. Run.cs:226 sets Wave = 1 at construction; a fresh run
        // starts in Scouting (M3-001 kickoff convention).
        Run run = new(1234, GoldenDataDir);
        RunState state = run.Sim.State;

        Assert.Equal(1, state.Wave);
        Assert.Equal(RunPhase.Scouting, state.Phase);
        Assert.Equal("Wave: 1", HudModel.WaveLabel(state));
        Assert.Equal("Phase: Scouting", HudModel.PhaseLabel(state));

        run.Sim.BeginWave(); // Scouting → Combat (Boot kickoff)
        Assert.Equal("Phase: Combat", HudModel.PhaseLabel(state));
        Assert.Equal("Wave: 1", HudModel.WaveLabel(state)); // wave unchanged by kickoff
    }
}