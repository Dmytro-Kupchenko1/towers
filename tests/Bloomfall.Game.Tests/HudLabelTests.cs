using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 7 (impl-plan): HUD label formatting — values read from sim state at
/// runtime (AC 4). Wave is honest: 1 from run start (M2-003 WaveScript
/// activation; advances on sim-owned completion).
/// </summary>
public class HudLabelTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Float-exact tick driving (impl-plan pinned convention).</summary>
    private static void AdvanceTicks(Run run, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            run.Sim.Advance(TickClock.Dt);
    }

    [Fact]
    public void Labels_InitialRun()
    {
        (string sap, string wave, string tick) = HudLabels.Format(100, 0, 0);
        Assert.Equal("Sap Level: 100", sap);
        Assert.Equal("Wave: 0", wave);
        Assert.Equal("Tick: 0", tick);
    }

    [Fact]
    public void Labels_AfterFirstLeak()
    {
        // M0-002 pins: after 160 ticks the first Cinderling leaked → Sap 98.
        // M2-003 Cycle 6: the director activates wave 1 at tick 0 — the HUD
        // shows Wave: 1 from the first frame.
        Run run = new(1234, GoldenDataDir);
        AdvanceTicks(run, 160);
        Assert.Equal(98, run.Sim.State.SapLevel); // sanity: the pin source
        Assert.Equal(160, run.Sim.Tick);

        (string sap, string wave, string tick) =
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave, (int)run.Sim.Tick);
        Assert.Equal("Sap Level: 98", sap);
        Assert.Equal("Wave: 1", wave);
        Assert.Equal("Tick: 160", tick);
    }

    [Fact]
    public void Wave1_Format_AfterKickoffShape()
    {
        // M1-004 Cycle 9 (D2 Boot-side kickoff): Boot sets Phase=Combat and
        // Wave=1 directly at setup (M1-001 knowledge #2 pattern) — the HUD
        // then formats the wave honestly as 1, not 0.
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        AdvanceTicks(run, 30);

        (string sap, string wave, string tick) =
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave, (int)run.Sim.Tick);
        Assert.Equal("Wave: 1", wave);
        Assert.Equal("Sap Level: 100", sap); // first cinderling spawns at tick 1, no leak yet
        Assert.Equal("Tick: 30", tick);
    }
}