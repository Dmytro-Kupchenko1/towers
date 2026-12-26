using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 7 (impl-plan) + M3-001 Cycle 8: HUD label formatting — values read
/// from sim state at runtime (AC 4). Wave is honest: 1 from run start
/// (M2-003 WaveScript activation; advances on sim-owned completion). M3-001:
/// Format is a 4-tuple including the phase label.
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
        // M3-001 AC 1: a fresh run starts in Scouting (frozen).
        (string sap, string wave, string tick, string phase) =
            HudLabels.Format(100, 0, 0, RunPhase.Scouting);
        Assert.Equal("Sap Level: 100", sap);
        Assert.Equal("Wave: 0", wave);
        Assert.Equal("Tick: 0", tick);
        Assert.Equal("Phase: Scouting", phase);
    }

    [Fact]
    public void Labels_AfterFirstLeak()
    {
        // M0-002 pins: after 160 ticks the first Cinderling leaked → Sap 98.
        // M2-003 Cycle 6: wave 1 is armed from run start; M3-001 Cycle 3: the
        // kickoff now runs through BeginWave (Scouting → Combat).
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave();
        AdvanceTicks(run, 160);
        Assert.Equal(98, run.Sim.State.SapLevel); // sanity: the pin source
        Assert.Equal(160, run.Sim.Tick);

        (string sap, string wave, string tick, string phase) =
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave,
                (int)run.Sim.Tick, run.Sim.State.Phase);
        Assert.Equal("Sap Level: 98", sap);
        Assert.Equal("Wave: 1", wave);
        Assert.Equal("Tick: 160", tick);
        Assert.Equal("Phase: Combat", phase); // wave 1 parks Tending at tick 309
    }

    [Fact]
    public void Wave1_Format_AfterKickoffShape()
    {
        // M3-001 Cycle 3: Boot's kickoff is Sim.BeginWave() — the phase flips
        // Scouting → Combat and the HUD then formats wave honestly as 1.
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave();
        AdvanceTicks(run, 30);

        (string sap, string wave, string tick, string phase) =
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave,
                (int)run.Sim.Tick, run.Sim.State.Phase);
        Assert.Equal("Wave: 1", wave);
        Assert.Equal("Sap Level: 100", sap); // first cinderling spawns at tick 1, no leak yet
        Assert.Equal("Tick: 30", tick);
        Assert.Equal("Phase: Combat", phase);
    }

    [Fact]
    public void HudLabels_Format_IncludesPhase()
    {
        // M3-001 Cycle 8 (AC 4): Format is a 4-tuple — the phase label is one
        // of the four HUD strings, rendered as "Phase: <RunPhase>".
        (string sap, string wave, string tick, string phase) =
            HudLabels.Format(52, 3, 1328, RunPhase.Tending);
        Assert.Equal("Sap Level: 52", sap);
        Assert.Equal("Wave: 3", wave);
        Assert.Equal("Tick: 1328", tick);
        Assert.Equal("Phase: Tending", phase);

        Assert.Equal("Phase: Scouting", HudLabels.Format(0, 0, 0, RunPhase.Scouting).Phase);
        Assert.Equal("Phase: Combat", HudLabels.Format(0, 1, 1, RunPhase.Combat).Phase);
        Assert.Equal("Phase: Victory", HudLabels.Format(0, 4, 2068, RunPhase.Victory).Phase);
    }

    [Fact]
    public void Hud_PhaseLabelUpdatesOnTransition()
    {
        // M3-001 Cycle 8 (ACs 4/11): the phase label tracks the state machine
        // across its transitions — Scouting → (BeginWave) Combat → (wave-1
        // park) Tending → (Ready) Combat. Pure formatting over sim state; no
        // scene tree needed (Hud node itself just re-labels from these).
        Run run = new(1234, GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);
        Assert.Equal("Phase: Scouting",
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave,
                (int)run.Sim.Tick, run.Sim.State.Phase).Phase);

        run.Sim.BeginWave(); // Boot kickoff: Scouting → Combat
        Assert.Equal("Phase: Combat",
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave,
                (int)run.Sim.Tick, run.Sim.State.Phase).Phase);

        // Drive wave 1 to its leak-only park (tick 1296 — M1-005 interval-240
        // retune; pinned in Sim tests).
        long park = 0;
        while (run.Sim.State.Phase != RunPhase.Tending)
        {
            run.Sim.Advance(TickClock.Dt);
            park = run.Sim.Tick;
        }
        Assert.Equal(1296, park);
        Assert.Equal("Phase: Tending",
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave,
                (int)run.Sim.Tick, run.Sim.State.Phase).Phase);

        run.Sim.Ready(); // player-paced resume: Tending → Combat, wave 2 armed
        Assert.Equal("Phase: Combat",
            HudLabels.Format(run.Sim.State.SapLevel, run.Sim.State.Wave,
                (int)run.Sim.Tick, run.Sim.State.Phase).Phase);
        Assert.Equal(2, run.Sim.State.Wave);
    }
}