using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-002 (AC 8, GDD Appendix B "no Sap and no organisms, +5 Sap/10s"): the
/// soft-lock guard. Params load from data/waves/heartwood.json
/// `soft_lock_guard` (no C# constants). Harness: real Run on the golden map,
/// trickle zeroed, waves 1–10 driven leak-only to wave 11 arm; wave 11's park
/// is suppressed (LastRewardedWave = 11 — the 5b gate `Wave > LastRewardedWave`
/// skips it), enemies are cleared every tick (tower wipe → no organisms), and
/// the wallet is kept at 0, so the guard's Combat/empty-wallet/no-organisms
/// conditions hold and bursts land at exact sinceArm multiples of 600.
/// </summary>
public class SoftLockGuardTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Drive waves 1–10 leak-only (trickle zeroed, wallet spent to 0
    /// at each park) until wave 11 is armed and in Combat. Returns the Sim.</summary>
    private static SimType DriveToWave11Combat(int seed)
    {
        var run = new Bloomfall.Sim.Run(seed: seed, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();
        int guard = 0;
        while (sim.State.Wave < 11 && guard < 20000)
        {
            sim.Advance(TickClock.Dt);
            guard++;
            if (sim.State.Phase == RunPhase.Tending)
            {
                sim.State.Sap.Spend(sim.State.Sap.Amount); // keep the wallet at 0
                sim.Ready();
                int armed = sim.State.Wave;
                if (armed >= 5)
                    sim.State.SapLevel = armed == 12 ? 100 : sim.WaveSapRewards[armed] + 10;
            }
        }
        Assert.Equal(11, sim.State.Wave);
        Assert.Equal(RunPhase.Combat, sim.State.Phase);
        return sim;
    }

    /// <summary>Advance `ticks` times, clearing enemies (tower wipe) and
    /// spending the wallet to 0 after each tick; collect ticks where the
    /// wallet gained exactly the guard burst.</summary>
    private static List<long> RunGuardWindow(SimType sim, int ticks, int burst)
    {
        var bursts = new List<long>();
        for (int t = 0; t < ticks; t++)
        {
            int walletBefore = sim.State.Sap.Amount;
            sim.Advance(TickClock.Dt);
            if (sim.State.Sap.Amount == walletBefore + burst)
                bursts.Add(sim.Tick);
            sim.State.Enemies.Clear();
            if (sim.State.Sap.Amount > 0)
                sim.State.Sap.Spend(sim.State.Sap.Amount);
        }
        return bursts;
    }

    [Fact]
    public void Guard_Drips5SapEvery600Ticks()
    {
        // Combat, wallet 0, no planted organisms → +5 every 600 ticks since
        // arm. Wave 11 (cap 90): three clean bursts inside the 1801-tick
        // window, at sinceArm 600, 1200, 1800 — exact ticks. (Enemies on the
        // field do NOT block the guard — GDD Appendix B "no organisms" means
        // no *planted* organisms; the wallet is spent to 0 after every tick,
        // so no period is missed.)
        var sim = DriveToWave11Combat(1234);
        long armTick = sim.State.WaveActiveSinceTick;
        sim.State.LastRewardedWave = 11; // suppress the wave-11 park

        var bursts = RunGuardWindow(sim, 1801, 5);

        Assert.Equal(new[] { armTick + 600, armTick + 1200, armTick + 1800 }, bursts);
        Assert.Equal(100, sim.State.SapLevel); // no leaks (enemies wiped) → no drain
    }

    [Fact]
    public void Guard_StopsAtWaveSapReward()
    {
        // Cumulative per-wave drip halts at the armed wave's sap_reward
        // (ARCHITECTURE C.3 cap anchor): wave 11 cap 90 → 18 bursts max
        // (sinceArm 600 … 10800 = 600 × 18); the 19th period (11400) is inert
        // (drip 90 == cap). The cap resets per wave arm — wave 11 gets its
        // full 18 despite waves 1–10 (which dripped nothing: the wallet was
        // refilled by wave rewards at every park and spent only in-loop).
        var sim = DriveToWave11Combat(1234);
        long armTick = sim.State.WaveActiveSinceTick;
        sim.State.LastRewardedWave = 11;

        var bursts = RunGuardWindow(sim, 11401, 5);

        Assert.Equal(18, bursts.Count);            // 90 / 5 = 18 bursts, then halt
        Assert.Equal(armTick + 600, bursts[0]);
        Assert.Equal(armTick + 10800, bursts[17]); // last burst: drip = 90 = cap
        Assert.Equal(0, sim.State.Sap.Amount);     // halted at the cap (spent in-loop)
    }

    [Fact]
    public void Guard_InertConditions()
    {
        // (a) Planted organisms present → no drip: plant one organism, run
        // past two periods → every period tick is blocked, wallet stays 0.
        var simA = DriveToWave11Combat(1234);
        simA.State.LastRewardedWave = 11;
        simA.State.Organisms.Add(new Organism { FrameId = "bulb", Tile = new Vec2i(11, 7) });
        var burstsA = RunGuardWindow(simA, 1201, 5);
        Assert.Empty(burstsA);
        Assert.Equal(0, simA.State.Sap.Amount);

        // (b) Wallet > 0 → no drip: funded wallet just before the sinceArm-1200
        // period → the burst is skipped, wallet unchanged.
        var simB = DriveToWave11Combat(1234);
        simB.State.LastRewardedWave = 11;
        var burstsB = RunGuardWindow(simB, 1199, 5); // sinceArm 600 burst lands (wallet spent in-loop)
        Assert.Equal(new[] { simB.State.WaveActiveSinceTick + 600 }, burstsB);
        simB.State.Sap.Grant(7);       // fund the wallet just before the period tick
        simB.Advance(TickClock.Dt);    // sinceArm 1200: wallet 7 ≠ 0 → inert
        Assert.Equal(7, simB.State.Sap.Amount); // no +5 drip

        // (c) Wave 12 (no sap_reward) → inert: arm wave 12 with the park
        // suppressed (LastRewardedWave = 12), wallet 0, no organisms, run past
        // three periods → no drip (the inertness is the missing sap_reward,
        // not the park).
        var simC = DriveToWave11Combat(1234);
        simC.Ready();                  // arm wave 12 (no sap_reward in the table)
        Assert.Equal(12, simC.State.Wave);
        simC.State.LastRewardedWave = 12; // suppress the wave-12 park
        var burstsC = RunGuardWindow(simC, 1900, 5);
        Assert.Empty(burstsC);         // wave 12 has no sap_reward → guard inert
        Assert.Equal(0, simC.State.Sap.Amount);

        // (d) Non-Combat phase → inert: Tending freezes the whole step (zero
        // tick advancement), so no drip can accrue while parked.
        var simD = DriveToWave11Combat(1234);
        simD.State.Phase = RunPhase.Tending;
        simD.State.Sap.Spend(simD.State.Sap.Amount);
        simD.State.Enemies.Clear();
        long frozenTick = simD.Tick;
        for (int t = 0; t < 700; t++) simD.Advance(TickClock.Dt);
        Assert.Equal(frozenTick, simD.Tick);      // frozen clock
        Assert.Equal(0, simD.State.Sap.Amount);   // no drip while parked
    }

    [Fact]
    public void Guard_ParamsLoadedFromData()
    {
        // Run exposes the guard config loaded from data/waves/heartwood.json
        // `soft_lock_guard` — no C# constants.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.NotNull(run.Sim.SoftLockGuard);
        Assert.Equal(5, run.Sim.SoftLockGuard.SapPerBurst);
        Assert.Equal(600, run.Sim.SoftLockGuard.PeriodTicks);
        Assert.Equal("wave_sap_reward", run.Sim.SoftLockGuard.Cap);
    }
}