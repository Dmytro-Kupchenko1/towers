using System;
using System.IO;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>M3-005 step-6b throwaway probe (TC-06): drive seed-1234 leak-only
/// to Victory choosing wave-2 option B and waves 6/10 option A, then save the
/// Codex stub to the evidence dir. Untracked; deleted after evidence capture.</summary>
public class M3005CodexProbe
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    [Fact]
    public void Codex_SaveToEvidencePath()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: Path.Combine(RepoRoot(), "data"));
        var sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();
        // wave-1 park
        int guard0 = 0;
        while (sim.State.Phase == RunPhase.Combat && guard0++ < 20000)
            sim.Advance(TickClock.Dt);
        Assert.Equal(RunPhase.Tending, sim.State.Phase);
        sim.Ready();

        int guard = 0;
        while (sim.State.Phase != RunPhase.Victory && guard++ < 20000)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Phase == RunPhase.Tending)
            {
                if (sim.State.PendingDreamId != "")
                {
                    string option = sim.State.Wave == 2 ? "B" : "A"; // B/A/A — matches Codex_EntriesRecordedPerChoice
                    Assert.True(sim.ChooseDream(new GameCommandChooseDream(sim.State.PendingDreamId, option)).Ok);
                }
                sim.Ready();
                if (sim.State.Wave >= 5)
                    sim.State.SapLevel = sim.State.Wave == 12 ? 100 : sim.WaveSapRewards[sim.State.Wave] + 10;
            }
        }
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        Assert.Equal(3, sim.Codex!.Entries.Count);
        string dir = Path.Combine(RepoRoot(), "PROGRESS", "shared",
            "M3-005-dream-framework-three-dreams", "evidence");
        Directory.CreateDirectory(dir);
        sim.Codex.Save(Path.Combine(dir, "TC-06.codex.json"));
        Assert.True(File.Exists(Path.Combine(dir, "TC-06.codex.json")));
    }
}