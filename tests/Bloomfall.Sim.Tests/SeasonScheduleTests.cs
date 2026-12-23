using Bloomfall.Sim.Core;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-002 (AC 9, ARCHITECTURE §3.10 / GDD §11): the season schedule.
/// Heartwood is `"seasons": "fixed"` (data/maps/heartwood.json) → Eternal
/// Summer with no scheduled turns; the schedule is query-only in M3-002 (no
/// RunState field — season state lands with the season-turn systems).
/// </summary>
public class SeasonScheduleTests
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
    public void Heartwood_ResolvesEternalSummerFixed()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.NotNull(run.Sim.Seasons);
        Assert.Equal("fixed", run.Sim.Seasons.Bias);
        Assert.True(run.Sim.Seasons.IsFixed);
        Assert.False(run.Sim.Seasons.HasTurns);
        Assert.Equal("Eternal Summer", run.Sim.Seasons.CurrentSeason);
    }

    [Fact]
    public void NoSeasonTurnOnWaveCompletion()
    {
        // Drive wave 4 and wave 8 completions (leak-only, trickle zeroed):
        // no season-turn event or state change — the schedule is inert on
        // Heartwood (structure supports other maps' biases per §11, but
        // nothing fires here; no RunState field to mutate).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        var initial = (sim.Seasons.Bias, sim.Seasons.CurrentSeason, sim.Seasons.HasTurns);
        int guard = 0;
        var checkpoints = new List<(int Wave, (string Bias, string Season, bool Turns))>();

        // Park wave 4 (the M2-003 terminal pin), then continue to wave 8.
        while (guard < 20000)
        {
            sim.Advance(TickClock.Dt);
            guard++;
            if (sim.State.Phase == RunPhase.Tending)
            {
                if (sim.State.Wave == 4 || sim.State.Wave == 8)
                    checkpoints.Add((sim.State.Wave,
                        (sim.Seasons.Bias, sim.Seasons.CurrentSeason, sim.Seasons.HasTurns)));
                if (sim.State.Wave == 8)
                    break;
                sim.Ready();
                int armed = sim.State.Wave;
                if (armed >= 5)
                    sim.State.SapLevel = sim.WaveSapRewards[armed] + 10;
            }
        }

        Assert.Equal(2, checkpoints.Count);
        Assert.Equal(4, checkpoints[0].Wave);
        Assert.Equal(8, checkpoints[1].Wave);
        Assert.All(checkpoints, c => Assert.Equal(initial, c.Item2));
        Assert.False(sim.Seasons.HasTurns); // no turn ever scheduled on Heartwood
    }
}