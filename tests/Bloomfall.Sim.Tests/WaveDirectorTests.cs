using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-002 (AC 4/5/6): the real WaveDirector — all 12 Heartwood waves run
/// back-to-back on the golden map (waves 5–12 are scripted compositions now;
/// the sap-only gate is inert on Heartwood, story-plan Risk 8). Leak-only
/// playthrough with per-wave SapLevel management: waves 1–4 drain leak-only
/// (93 total → 7), then waves 5–12 arm with SapLevel = wave reward + 10
/// (wave 12: 100) so every scripted completion lands strictly BELOW the old
/// sap-gate threshold (proving the scripted branch fired, not the gate) and
/// above 0 (no defeat). No RNG draws in M3-002 spawns — the dual-run
/// spawn-log equality is deterministic by construction; the test is the
/// regression pin.
/// </summary>
public class WaveDirectorTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    private readonly record struct SpawnRec(long Tick, int Wave, string EnemyId, Vec2i Tile);

    /// <summary>Set SapLevel at wave arm: waves 5–11 arm at reward + 10,
    /// wave 12 at 100 (leak-only survival, story-plan Risk 4). Waves 1–4 are
    /// left to drain naturally (93 total → 7, no defeat).</summary>
    private static void ArmSapLevel(SimType sim)
    {
        int armed = sim.State.Wave;
        if (armed >= 5)
            sim.State.SapLevel = armed == 12 ? 100 : sim.WaveSapRewards[armed] + 10;
    }

    /// <summary>Drive all 12 waves leak-only to Victory. Returns the spawn log
    /// (tick, wave, enemy id, vent tile), per-wave completion SapLevel snapshot
    /// (waves 5+), and the terminal tick.</summary>
    private static (List<SpawnRec> Log, Dictionary<int, int> SapAtCompletion, long Ticks) DriveAll12ToVictory(int seed)
    {
        var run = new Bloomfall.Sim.Run(seed: seed, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        var log = new List<SpawnRec>();
        var seenIds = new HashSet<int>();
        var sapAtCompletion = new Dictionary<int, int>();
        int guard = 0;
        while (sim.State.Phase != RunPhase.Victory && guard < 20000)
        {
            sim.Advance(TickClock.Dt);
            guard++;

            foreach (Enemy e in sim.State.Enemies)
                if (seenIds.Add(e.Id))
                    log.Add(new SpawnRec(sim.Tick, sim.State.Wave, e.TypeId, e.Tile));

            if (sim.State.Phase == RunPhase.Tending)
            {
                // Snapshot the just-parked wave's post-leak SapLevel (waves 5+).
                if (sim.State.Wave >= 5 && !sapAtCompletion.ContainsKey(sim.State.Wave))
                    sapAtCompletion[sim.State.Wave] = sim.State.SapLevel;
                sim.Ready();
                ArmSapLevel(sim);
            }
        }
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        return (log, sapAtCompletion, sim.Tick);
    }

    [Fact]
    public void TwoRuns_IdenticalSpawnLogs1To12()
    {
        // AC 5: two seeded runs, identical inputs → identical spawn logs across
        // the full 12-wave span (no RNG draws in M3-002 spawns; equality is
        // deterministic by construction — this is the regression pin).
        var (logA, sapA, ticksA) = DriveAll12ToVictory(1234);
        var (logB, sapB, ticksB) = DriveAll12ToVictory(1234);

        Assert.Equal(logA, logB);
        Assert.Equal(ticksA, ticksB);
        Assert.Equal(sapA, sapB);

        // Leak arithmetic (evaluator note Cycle 6/4): waves 5–11 each arm at
        // reward + 10 and complete at arm − wave leak damage (cinderling 2,
        // husk 6, corruptor 3, ash_moth 3, burrower 4, spore_thief 2):
        // W5 38 → 60−38=22, W6 60 → 65−60=5, W7 44 → 70−44=26, W8 42 →
        // 75−42=33, W9 72 → 80−72=8, W10 62 → 90−62=28, W11 97 → 100−97=3
        // (waves 5–11 total 415) — all below the old gate, all > 0.
        Assert.Equal(22, sapA[5]);
        Assert.Equal(5, sapA[6]);
        Assert.Equal(26, sapA[7]);
        Assert.Equal(33, sapA[8]);
        Assert.Equal(8, sapA[9]);
        Assert.Equal(28, sapA[10]);
        Assert.Equal(3, sapA[11]);

        // Non-trivial coverage: every wave contributes spawns — 6+10+10+11
        // (waves 1–4) + 14+14+13+15+22+19+25 (waves 5–11) + 17 (wave 12:
        // soloist + 2 × 8 cinderling escorts) = 176.
        Assert.Equal(176, logA.Count);
        var perWave = logA.GroupBy(s => s.Wave).ToDictionary(g => g.Key, g => g.Count());
        for (int w = 1; w <= 12; w++)
            Assert.True(perWave.TryGetValue(w, out int count) && count > 0, $"wave {w} spawned nothing");
        Assert.Contains(logA, s => s.EnemyId == "soloist");   // wave-12 boss
        Assert.Contains(logA, s => s.EnemyId == "ash_moth");  // wave-5 flyers
        Assert.Contains(logA, s => s.EnemyId == "burrower");
        Assert.Contains(logA, s => s.EnemyId == "spore_thief");

        // Director seam (AC 5): Run wires the director from the seeded Rng.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.NotNull(run.Sim.Director);
        Assert.Same(run.Sim.Script, run.Sim.Director!.Script);
        Assert.Equal(run.Sim.State.Wave, run.Sim.Director.CurrentWave);
    }

    [Fact]
    public void All12Waves_ParkReadyProgression()
    {
        // AC 5: waves 1–11 each park Tending → Ready arms wave n+1 (Wave == n
        // at park, Wave == n+1 + Combat + anchor == park tick after Ready);
        // waves 5–11 complete via queue exhaustion + enemy clear (scripted
        // branch) with SapLevel below the old sap-gate threshold (story-plan
        // Risk 8 pin — the sap-only gate is inert on Heartwood).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        int guard = 0;
        for (int wave = 1; wave <= 11; wave++)
        {
            // Drive to this wave's park (leak-only; waves 5+ arm with the
            // reward+10 SapLevel so completions stay below the old gate).
            while (sim.State.Phase == RunPhase.Combat && guard < 20000)
            {
                sim.Advance(TickClock.Dt);
                guard++;
            }
            Assert.True(guard < 20000, $"wave {wave} never parked");

            Assert.Equal(RunPhase.Tending, sim.State.Phase);
            Assert.Equal(wave, sim.State.Wave);           // parked, not advanced
            Assert.Equal(wave, sim.State.LastRewardedWave);
            Assert.True(sim.Script!.HasWave(wave), $"wave {wave} not scripted");
            if (wave >= 5)
            {
                // Risk 8 pin: scripted completion with SapLevel below the old
                // sap-gate threshold (the gate would not have fired).
                Assert.True(sim.State.SapLevel < sim.WaveSapRewards[wave],
                    $"wave {wave} completed at SapLevel {sim.State.SapLevel} >= old gate {sim.WaveSapRewards[wave]}");
                Assert.True(sim.State.SapLevel > 0, $"wave {wave} completed at SapLevel <= 0");
            }

            // Ready arms the next wave.
            long parkTick = sim.Tick;
            sim.Ready();
            ArmSapLevel(sim);
            Assert.Equal(RunPhase.Combat, sim.State.Phase);
            Assert.Equal(wave + 1, sim.State.Wave);
            Assert.Equal(parkTick, sim.State.WaveActiveSinceTick);
        }

        // Wave 12 is scripted too — the terminality moved off wave 4.
        Assert.Equal(12, sim.State.Wave);
        Assert.True(sim.Script.HasWave(12));
        Assert.False(sim.Script.HasWave(13));
    }

    [Fact]
    public void DreamEvents_OnlyAfterWaves2610()
    {
        // AC 4: drive all 12 waves to completion — exactly three dream
        // emissions, AfterWave ∈ {2, 6, 10} (GDD Dreams table), none for any
        // other wave. Wave 12 (no dream, no reward) emits nothing.
        var (log, _, _) = DriveAll12ToVictory(1234);
        Assert.Equal(176, log.Count); // sanity: the harness reached Victory

        var sim = RebuildAndDrive();
        Assert.Equal(new[] { 2, 6, 10 }, sim.DreamEvents.Select(d => d.AfterWave).ToArray());
    }

    private static SimType RebuildAndDrive()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();
        int guard = 0;
        while (sim.State.Phase != RunPhase.Victory && guard < 20000)
        {
            sim.Advance(TickClock.Dt);
            guard++;
            if (sim.State.Phase == RunPhase.Tending)
            {
                sim.Ready();
                ArmSapLevel(sim);
            }
        }
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        return sim;
    }

    [Fact]
    public void Wave12Completion_Victory()
    {
        // AC 6: wave-12 completion lands Victory (no Tending park). Leak-only
        // arithmetic (story-plan Risk 4 / evaluator note): wave 12 drains
        // soloist 25 + 16 cinderlings × 2 = 57; arms at SapLevel 100 → 43 at
        // completion (> 0, no defeat). Waves 1–11 leak-only drain 93 + 415 =
        // 508 — the per-wave arm-time SapLevel set keeps every wave alive.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        int guard = 0;
        while (sim.State.Phase != RunPhase.Victory && guard < 20000)
        {
            sim.Advance(TickClock.Dt);
            guard++;
            if (sim.State.Phase == RunPhase.Tending)
            {
                sim.Ready();
                ArmSapLevel(sim);
            }
        }

        Assert.True(guard < 20000, "run never reached Victory");
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        Assert.Equal(12, sim.State.Wave);
        Assert.Equal(12, sim.State.LastRewardedWave);
        Assert.True(sim.State.SapLevel > 0); // leak-only drain survived (43)
        Assert.False(sim.Script!.HasWave(13)); // table-driven terminality
        Assert.Equal(100 - 57, sim.State.SapLevel); // wave-12 pin: 100 − 57

        // M3-001 gate regression: Ready after Victory rejects PhaseIllegal.
        var ready = sim.ReadyCommand(new GameCommandReady());
        Assert.False(ready.Ok);
        Assert.Equal(ReadyRejection.PhaseIllegal, ready.Rejected);
        Assert.Contains("Victory", ready.Detail);
    }
}