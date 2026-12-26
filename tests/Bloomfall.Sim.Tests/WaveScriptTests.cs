using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-002 (AC 6): the WaveScript director — all 12 Heartwood waves run
/// back-to-back on the golden map with relative dues, sim-side one-shot wave
/// rewards (30/35/40/45/50/55/60/65/70/80/90 for waves 1–11, data/waves/
/// heartwood.json; wave 12 carries none), dream triggers on waves 2/6/10,
/// and wave-12 terminality landing Victory. Leak-only playthroughs (no
/// planting): march durations pinned empirically (M1-005 re-tune: cinderling
/// speed 3.0 → 5.0 t/s crosses at spawn+11/23/… every 12 ticks — north 8
/// tiles → leak at spawn+96; east 11 tiles → spawn+132; speed 1.5 crosses
/// at spawn+40/80/… every 40) — north 8 tiles @ 1.5 (husk) → spawn+320;
/// east 11 tiles @ 1.5 (corruptor) → spawn+440; burrower east @ 2.0 → +330;
/// ash_moth north @ 3.5 → +137; spore_thief north @ 4.0 → +120. A wave
/// activating at tick T releases due 0 at T+1 and due d ≥ 30 at T+d (the
/// spawn block runs before the completion check, so the activation tick
/// itself still belongs to the previous wave).
///
/// M3-002 leak survival: waves 1–4 drain SapLevel 100 → 7 (93 points); the
/// scripted waves 5–11 drain up to 97 per wave, so the harness heals
/// SapLevel to 100 on every Ready that arms wave ≥ 5 (the guard drip is
/// inert — the wallet never hits 0 with trickle zeroed/rewards banking).
/// </summary>
public class WaveScriptTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Leak-only wave run: golden map, Combat phase, wave 1, no
    /// planting, no trickle pin (callers zero it where wallet equality matters).
    /// Wave 1 activates at tick 0 (WaveActiveSinceTick default).</summary>
    private static Bloomfall.Sim.Run MakeWaveRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        return run;
    }

    /// <summary>M3-002 auto-Ready harness sugar with leak survival: a completed
    /// wave parks Tending (or lands Victory past the table end); the harness
    /// presses Ready the same tick (Wave++ + re-anchor at the park tick), so
    /// the next wave's due-0 releases on park+1. Waves ≥ 5 heal SapLevel to
    /// 100 on arm — the leak-only drain (38–97 per scripted wave) would
    /// otherwise defeat the run at wave 5.</summary>
    private static void AutoReadyHeal(SimType sim)
    {
        if (sim.State.Phase == RunPhase.Tending)
        {
            sim.Ready();
            if (sim.State.Wave >= 5)
                sim.State.SapLevel = 100;
        }
    }

    private readonly record struct Spawn(long Tick, string EnemyId, Vec2i Tile);

    /// <summary>Wave-1..12 leak-only timeline (empirical pins, M1-005
    /// re-tune). Completions: 1296 / 1812 / 2402 / 3142 / 3664 / 4194 /
    /// 4994 / 5734 / 6684 / 7361 / 8521 / 9403 (wave 12 → Victory). Each
    /// wave arms at the previous completion tick via Ready; dues are
    /// anchor-relative (due 0 at +1).</summary>
    private static readonly Spawn[] ExpectedSpawns =
    {
        // Wave 1 (armed at 0): 6 × cinderling, vent_north [12,0], M1-005
        // re-tune: dues i×240 (spawn_interval_ticks 30 → 240).
        new(1, "cinderling", new Vec2i(12, 0)),
        new(240, "cinderling", new Vec2i(12, 0)),
        new(480, "cinderling", new Vec2i(12, 0)),
        new(720, "cinderling", new Vec2i(12, 0)),
        new(960, "cinderling", new Vec2i(12, 0)),
        new(1200, "cinderling", new Vec2i(12, 0)),
        // Wave 2 (armed at 1296): N cinderlings dues 0–420 at the re-tuned
        // interval 60 + E pair dues 180/210 (same-tick pairs, N queue first
        // per vent_groups order).
        new(1297, "cinderling", new Vec2i(12, 0)),
        new(1356, "cinderling", new Vec2i(12, 0)),
        new(1416, "cinderling", new Vec2i(12, 0)),
        new(1476, "cinderling", new Vec2i(12, 0)),
        new(1476, "cinderling", new Vec2i(23, 8)),
        new(1506, "cinderling", new Vec2i(23, 8)),
        new(1536, "cinderling", new Vec2i(12, 0)),
        new(1596, "cinderling", new Vec2i(12, 0)),
        new(1656, "cinderling", new Vec2i(12, 0)),
        new(1716, "cinderling", new Vec2i(12, 0)),
        // Wave 3 (armed at 1812): N cinderlings dues 0–150 + N husks dues 180–270.
        new(1813, "cinderling", new Vec2i(12, 0)),
        new(1842, "cinderling", new Vec2i(12, 0)),
        new(1872, "cinderling", new Vec2i(12, 0)),
        new(1902, "cinderling", new Vec2i(12, 0)),
        new(1932, "cinderling", new Vec2i(12, 0)),
        new(1962, "cinderling", new Vec2i(12, 0)),
        new(1992, "husk", new Vec2i(12, 0)),
        new(2022, "husk", new Vec2i(12, 0)),
        new(2052, "husk", new Vec2i(12, 0)),
        new(2082, "husk", new Vec2i(12, 0)),
        // Wave 4 (armed at 2402): E cinderlings dues 0–210 + E corruptors
        // dues 240/270/300.
        new(2403, "cinderling", new Vec2i(23, 8)),
        new(2432, "cinderling", new Vec2i(23, 8)),
        new(2462, "cinderling", new Vec2i(23, 8)),
        new(2492, "cinderling", new Vec2i(23, 8)),
        new(2522, "cinderling", new Vec2i(23, 8)),
        new(2552, "cinderling", new Vec2i(23, 8)),
        new(2582, "cinderling", new Vec2i(23, 8)),
        new(2612, "cinderling", new Vec2i(23, 8)),
        new(2642, "corruptor", new Vec2i(23, 8)),
        new(2672, "corruptor", new Vec2i(23, 8)),
        new(2702, "corruptor", new Vec2i(23, 8)),
        // Wave 5 (armed at 3142): N ash_moths dues 0–270 + E cinderlings
        // dues 300–390.
        new(3143, "ash_moth", new Vec2i(12, 0)),
        new(3172, "ash_moth", new Vec2i(12, 0)),
        new(3202, "ash_moth", new Vec2i(12, 0)),
        new(3232, "ash_moth", new Vec2i(12, 0)),
        new(3262, "ash_moth", new Vec2i(12, 0)),
        new(3292, "ash_moth", new Vec2i(12, 0)),
        new(3322, "ash_moth", new Vec2i(12, 0)),
        new(3352, "ash_moth", new Vec2i(12, 0)),
        new(3382, "ash_moth", new Vec2i(12, 0)),
        new(3412, "ash_moth", new Vec2i(12, 0)),
        new(3442, "cinderling", new Vec2i(23, 8)),
        new(3472, "cinderling", new Vec2i(23, 8)),
        new(3502, "cinderling", new Vec2i(23, 8)),
        new(3532, "cinderling", new Vec2i(23, 8)),
        // Wave 6 (armed at 3664): N husks dues 0–210 + N cinderlings
        // dues 240–390.
        new(3665, "husk", new Vec2i(12, 0)),
        new(3694, "husk", new Vec2i(12, 0)),
        new(3724, "husk", new Vec2i(12, 0)),
        new(3754, "husk", new Vec2i(12, 0)),
        new(3784, "husk", new Vec2i(12, 0)),
        new(3814, "husk", new Vec2i(12, 0)),
        new(3844, "husk", new Vec2i(12, 0)),
        new(3874, "husk", new Vec2i(12, 0)),
        new(3904, "cinderling", new Vec2i(12, 0)),
        new(3934, "cinderling", new Vec2i(12, 0)),
        new(3964, "cinderling", new Vec2i(12, 0)),
        new(3994, "cinderling", new Vec2i(12, 0)),
        new(4024, "cinderling", new Vec2i(12, 0)),
        new(4054, "cinderling", new Vec2i(12, 0)),
        // Wave 7 (armed at 4194): E burrowers dues 0–120 + E cinderlings
        // dues 150–300 + E husks dues 330/360.
        new(4195, "burrower", new Vec2i(23, 8)),
        new(4224, "burrower", new Vec2i(23, 8)),
        new(4254, "burrower", new Vec2i(23, 8)),
        new(4284, "burrower", new Vec2i(23, 8)),
        new(4314, "burrower", new Vec2i(23, 8)),
        new(4344, "cinderling", new Vec2i(23, 8)),
        new(4374, "cinderling", new Vec2i(23, 8)),
        new(4404, "cinderling", new Vec2i(23, 8)),
        new(4434, "cinderling", new Vec2i(23, 8)),
        new(4464, "cinderling", new Vec2i(23, 8)),
        new(4494, "cinderling", new Vec2i(23, 8)),
        new(4524, "husk", new Vec2i(23, 8)),
        new(4554, "husk", new Vec2i(23, 8)),
        // Wave 8 (armed at 4994): N spore_thieves dues 0–90 + E cinderlings
        // dues 120–330 + N husks dues 360/390/420.
        new(4995, "spore_thief", new Vec2i(12, 0)),
        new(5024, "spore_thief", new Vec2i(12, 0)),
        new(5054, "spore_thief", new Vec2i(12, 0)),
        new(5084, "spore_thief", new Vec2i(12, 0)),
        new(5114, "cinderling", new Vec2i(23, 8)),
        new(5144, "cinderling", new Vec2i(23, 8)),
        new(5174, "cinderling", new Vec2i(23, 8)),
        new(5204, "cinderling", new Vec2i(23, 8)),
        new(5234, "cinderling", new Vec2i(23, 8)),
        new(5264, "cinderling", new Vec2i(23, 8)),
        new(5294, "cinderling", new Vec2i(23, 8)),
        new(5324, "cinderling", new Vec2i(23, 8)),
        new(5354, "husk", new Vec2i(12, 0)),
        new(5384, "husk", new Vec2i(12, 0)),
        new(5414, "husk", new Vec2i(12, 0)),
        // Wave 9 (armed at 5734): N cinderlings dues 0–330 + E husks dues
        // 360–510 + N ash_moths dues 540–630.
        new(5735, "cinderling", new Vec2i(12, 0)),
        new(5764, "cinderling", new Vec2i(12, 0)),
        new(5794, "cinderling", new Vec2i(12, 0)),
        new(5824, "cinderling", new Vec2i(12, 0)),
        new(5854, "cinderling", new Vec2i(12, 0)),
        new(5884, "cinderling", new Vec2i(12, 0)),
        new(5914, "cinderling", new Vec2i(12, 0)),
        new(5944, "cinderling", new Vec2i(12, 0)),
        new(5974, "cinderling", new Vec2i(12, 0)),
        new(6004, "cinderling", new Vec2i(12, 0)),
        new(6034, "cinderling", new Vec2i(12, 0)),
        new(6064, "cinderling", new Vec2i(12, 0)),
        new(6094, "husk", new Vec2i(23, 8)),
        new(6124, "husk", new Vec2i(23, 8)),
        new(6154, "husk", new Vec2i(23, 8)),
        new(6184, "husk", new Vec2i(23, 8)),
        new(6214, "husk", new Vec2i(23, 8)),
        new(6244, "husk", new Vec2i(23, 8)),
        new(6274, "ash_moth", new Vec2i(12, 0)),
        new(6304, "ash_moth", new Vec2i(12, 0)),
        new(6334, "ash_moth", new Vec2i(12, 0)),
        new(6364, "ash_moth", new Vec2i(12, 0)),
        // Wave 10 (armed at 6684): N corruptors dues 0–150 + E burrowers
        // dues 180–300 + N ash_moths dues 330–540.
        new(6685, "corruptor", new Vec2i(12, 0)),
        new(6714, "corruptor", new Vec2i(12, 0)),
        new(6744, "corruptor", new Vec2i(12, 0)),
        new(6774, "corruptor", new Vec2i(12, 0)),
        new(6804, "corruptor", new Vec2i(12, 0)),
        new(6834, "corruptor", new Vec2i(12, 0)),
        new(6864, "burrower", new Vec2i(23, 8)),
        new(6894, "burrower", new Vec2i(23, 8)),
        new(6924, "burrower", new Vec2i(23, 8)),
        new(6954, "burrower", new Vec2i(23, 8)),
        new(6984, "burrower", new Vec2i(23, 8)),
        new(7014, "ash_moth", new Vec2i(12, 0)),
        new(7044, "ash_moth", new Vec2i(12, 0)),
        new(7074, "ash_moth", new Vec2i(12, 0)),
        new(7104, "ash_moth", new Vec2i(12, 0)),
        new(7134, "ash_moth", new Vec2i(12, 0)),
        new(7164, "ash_moth", new Vec2i(12, 0)),
        new(7194, "ash_moth", new Vec2i(12, 0)),
        new(7224, "ash_moth", new Vec2i(12, 0)),
        // Wave 11 (armed at 7361): N husks dues 0–270 + E cinderlings dues
        // 300–510 + N ash_moths dues 540–660 + E corruptors dues 690/720.
        new(7362, "husk", new Vec2i(12, 0)),
        new(7391, "husk", new Vec2i(12, 0)),
        new(7421, "husk", new Vec2i(12, 0)),
        new(7451, "husk", new Vec2i(12, 0)),
        new(7481, "husk", new Vec2i(12, 0)),
        new(7511, "husk", new Vec2i(12, 0)),
        new(7541, "husk", new Vec2i(12, 0)),
        new(7571, "husk", new Vec2i(12, 0)),
        new(7601, "husk", new Vec2i(12, 0)),
        new(7631, "husk", new Vec2i(12, 0)),
        new(7661, "cinderling", new Vec2i(23, 8)),
        new(7691, "cinderling", new Vec2i(23, 8)),
        new(7721, "cinderling", new Vec2i(23, 8)),
        new(7751, "cinderling", new Vec2i(23, 8)),
        new(7781, "cinderling", new Vec2i(23, 8)),
        new(7811, "cinderling", new Vec2i(23, 8)),
        new(7841, "cinderling", new Vec2i(23, 8)),
        new(7871, "cinderling", new Vec2i(23, 8)),
        new(7901, "ash_moth", new Vec2i(12, 0)),
        new(7931, "ash_moth", new Vec2i(12, 0)),
        new(7961, "ash_moth", new Vec2i(12, 0)),
        new(7991, "ash_moth", new Vec2i(12, 0)),
        new(8021, "ash_moth", new Vec2i(12, 0)),
        new(8051, "corruptor", new Vec2i(23, 8)),
        new(8081, "corruptor", new Vec2i(23, 8)),
        // Wave 12 (armed at 8521): N soloist due 0 (boss entrance) + E
        // cinderling escort squads dues 300–510 and 540–750.
        new(8522, "soloist", new Vec2i(12, 0)),
        new(8821, "cinderling", new Vec2i(23, 8)),
        new(8851, "cinderling", new Vec2i(23, 8)),
        new(8881, "cinderling", new Vec2i(23, 8)),
        new(8911, "cinderling", new Vec2i(23, 8)),
        new(8941, "cinderling", new Vec2i(23, 8)),
        new(8971, "cinderling", new Vec2i(23, 8)),
        new(9001, "cinderling", new Vec2i(23, 8)),
        new(9031, "cinderling", new Vec2i(23, 8)),
        new(9061, "cinderling", new Vec2i(23, 8)),
        new(9091, "cinderling", new Vec2i(23, 8)),
        new(9121, "cinderling", new Vec2i(23, 8)),
        new(9151, "cinderling", new Vec2i(23, 8)),
        new(9181, "cinderling", new Vec2i(23, 8)),
        new(9211, "cinderling", new Vec2i(23, 8)),
        new(9241, "cinderling", new Vec2i(23, 8)),
        new(9271, "cinderling", new Vec2i(23, 8)),
    };

    /// <summary>Wave-1..12 completion ticks (M1-005 re-pin): the next wave
    /// arms via Ready at the park tick, so the wave transitions are
    /// (1296→2, 1812→3, 2402→4, 3142→5, 3664→6, 4194→7, 4994→8, 5734→9,
    /// 6684→10, 7361→11, 8521→12). Wave 12's completion at 9403 lands Victory
    /// (no transition entry — the wave stays 12).</summary>
    private static readonly (long Tick, int Wave)[] ExpectedCompletions =
    {
        (1296L, 2), (1812L, 3), (2402L, 4), (3142L, 5), (3664L, 6),
        (4194L, 7), (4994L, 8), (5734L, 9), (6684L, 10), (7361L, 11),
        (8521L, 12),
    };

    /// <summary>Wave-12 completion tick (Victory) and the reward curve.</summary>
    private const int TerminalTick = 9403;
    private const int RunCap = 9411;
    private const int RewardTotal = 30 + 35 + 40 + 45 + 50 + 55 + 60 + 65 + 70 + 80 + 90; // 620

    /// <summary>Records every spawn (tick, enemy id, vent tile) across the
    /// driven window.</summary>
    private static List<Spawn> RecordSpawns(SimType sim, int totalTicks)
    {
        var spawns = new List<Spawn>();
        var seenIds = new HashSet<int>();
        for (int t = 1; t <= totalTicks; t++)
        {
            sim.Advance(TickClock.Dt);
            AutoReadyHeal(sim);
            foreach (Enemy e in sim.State.Enemies)
                if (seenIds.Add(e.Id))
                    spawns.Add(new Spawn(sim.Tick, e.TypeId, e.Tile));
        }
        return spawns;
    }

    [Fact]
    public void WaveScript_Waves1To12_ExactSpawns()
    {
        // AC 6: every wave's exact spawn set — ticks, enemy ids, vent tiles.
        var run = MakeWaveRun();
        SimType sim = run.Sim;
        Assert.Equal(1, sim.State.Wave);

        List<Spawn> spawns = RecordSpawns(sim, RunCap);

        Assert.Equal(176, spawns.Count); // 6+10+10+11+14+14+13+15+22+19+25+17
        Assert.Equal(ExpectedSpawns, spawns);

        // Wave-12 terminal: Victory at 9403, no wave 13, no wave-12 reward.
        // LastRewardedWave lands on 12 (the one-shot completion gate marks the
        // wave even though wave 12 carries no sap_reward — GrantWaveReward is a
        // no-op for a wave absent from WaveSapRewards).
        Assert.Equal(12, sim.State.Wave);
        Assert.Equal(12, sim.State.LastRewardedWave);
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
    }

    [Fact]
    public void WaveScript_RewardsOnceEach()
    {
        // AC 6: 30/35/40/45/50/55/60/65/70/80/90 granted exactly once each at
        // the wave-1..11 completion ticks (trickle zeroed so wallet equality is
        // exact; wave 12 carries no reward — Victory).
        var run = MakeWaveRun();
        run.Sim.SapTricklePerSecond = 0;
        SimType sim = run.Sim;

        var grants = new List<(long Tick, int Delta)>();
        for (int t = 1; t <= RunCap; t++)
        {
            int before = sim.State.Sap.Amount;
            sim.Advance(TickClock.Dt);
            AutoReadyHeal(sim);
            int delta = sim.State.Sap.Amount - before;
            if (delta > 0)
                grants.Add((sim.Tick, delta));
        }

        Assert.Equal(
            new[]
            {
                (1296L, 30), (1812L, 35), (2402L, 40), (3142L, 45), (3664L, 50),
                (4194L, 55), (4994L, 60), (5734L, 65), (6684L, 70), (7361L, 80),
                (8521L, 90),
            },
            grants);
        Assert.Equal(12, sim.State.LastRewardedWave); // wave 12 completion marks the gate (no reward)
        Assert.Equal(120 + RewardTotal, sim.State.Sap.Amount); // 740
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
    }

    [Fact]
    public void WaveScript_WaveProgression()
    {
        // AC 6 + M3-001: State.Wave 1→…→12 at the completion ticks (Ready arms
        // the next wave at the park tick); wave 12's completion at 9403 lands
        // Victory (frozen — the wave stays 12).
        var run = MakeWaveRun();
        SimType sim = run.Sim;
        Assert.Equal(1, sim.State.Wave);

        var transitions = new List<(long Tick, int Wave)>();
        int lastWave = sim.State.Wave;
        for (int t = 1; t <= RunCap; t++)
        {
            sim.Advance(TickClock.Dt);
            AutoReadyHeal(sim);
            if (sim.State.Wave != lastWave)
            {
                transitions.Add((sim.Tick, sim.State.Wave));
                lastWave = sim.State.Wave;
            }
        }

        Assert.Equal(ExpectedCompletions, transitions);
        Assert.Equal(12, sim.State.Wave);
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
    }

    [Fact]
    public void WaveScript_Wave12Terminal_Victory()
    {
        // AC 6 + M3-002: wave 12 is the last SCRIPTED wave — its completion
        // (9403) lands Victory directly (no Tending park, no reward: wave 12
        // carries no sap_reward). Past Victory the sim is frozen: no spawns,
        // no re-grant, no wave change.
        var run = MakeWaveRun();
        run.Sim.SapTricklePerSecond = 0;
        SimType sim = run.Sim;

        RecordSpawns(sim, TerminalTick); // drive exactly through wave-12 completion
        Assert.Equal(12, sim.State.Wave);
        Assert.Equal(12, sim.State.LastRewardedWave); // gate marked; wave 12 reward is a no-op
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        Assert.Equal(43, sim.State.SapLevel); // 100 healed at arm − 57 wave-12 leak
        int sapAtTerminal = sim.State.Sap.Amount;

        // +120 ticks past terminal: Victory freezes the sim — no spawns, no
        // re-grant, wave stays 12.
        List<Spawn> extra = RecordSpawns(sim, 120);
        Assert.Empty(extra);
        Assert.Equal(sapAtTerminal, sim.State.Sap.Amount);
        Assert.Equal(12, sim.State.Wave);
        Assert.Equal(12, sim.State.LastRewardedWave);
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
    }

    [Fact]
    public void Wave4PressureE2E()
    {
        // AC 7: wave-4 end-to-end pressure run — Bulb+Thorn planted on the
        // east lane (WaveOneLoopTests precedent: [11,8] + [13,8]), waves 1–4
        // driven to the wave-4 terminal with trickle zeroed for exact wallet
        // equality; M3-002 extends the window through the scripted wave 5
        // (ash_moths fly — thorns are ground-only, so every ash_moth leaks;
        // the E-vent cinderling escorts face the thorn belt).
        // Empirical pins (seed 1234, M1-005 re-tune): planting costs 2 × 40
        // frame Sap (wallet 120 → 40). Planted completions for waves 1–4
        // match the leak-only timeline (1296/1812/2402/3142 — thorn kills
        // don't delay completion: it is all-spawned + none-alive either way);
        // the planted wave-5 completion (3657) lands 7 ticks earlier than
        // leak-only (3664) because the thorn belt kills the last E-vent
        // escort (spawn 3532) inside the belt instead of letting it leak at
        // 3664. Leak attribution: deaths leave corpse piles (no SapLevel
        // change), leaks deduct LeakDamage (cinderling 2 / husk 6 / corruptor
        // 3 / ash_moth 3, GDD §10) on the same tick.
        // M3-002: planted wave 5 — all 10 ash_moths fly past the ground-only
        // thorns; of the 4 E-vent cinderling escorts, ids 48/51 (spawns
        // 3442/3532) die in the thorn belt and ids 49/50 (spawns 3472/3502)
        // leak at 3604/3634 (= spawn + 132). Planted wave-5 completion =
        // 3657; Ready arms wave 6 there (first husk spawns 3658). The run
        // window ends at 3657 exactly.
        var run = MakeWaveRun();
        run.Sim.SapTricklePerSecond = 0;
        SimType sim = run.Sim;

        PlantOutcome bulbA = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" }));
        PlantOutcome bulbB = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(13, 8), "bulb", new[] { "thorn" }));
        Assert.True(bulbA.Ok && bulbB.Ok, $"plant failed: {bulbA.Detail} / {bulbB.Detail}");
        Assert.Equal(40, sim.State.Sap.Amount); // 120 − 2 × 40 Bulb frame cost

        int leakedCinderlings = 0, leakedHusks = 0, leakedCorruptors = 0, leakedAshMoths = 0;
        var wave4Spawns = new List<Spawn>();
        var wave5Spawns = new List<Spawn>();
        var grants = new List<(long Tick, int Delta)>();
        var transitions = new List<(long Tick, int Wave)>();
        var prev = new Dictionary<int, (string TypeId, Vec2i Tile)>();
        foreach (Enemy e in sim.State.Enemies) prev[e.Id] = (e.TypeId, e.Tile);
        int prevWave = sim.State.Wave;

        for (int t = 1; t <= 3657; t++)
        {
            int sapLevelBefore = sim.State.SapLevel;
            int sapBefore = sim.State.Sap.Amount;
            sim.Advance(TickClock.Dt);
            // No SapLevel heal here: the wave-5 park at 3657 coincides with the
            // wave-6 arm, and a heal would flip the leak-attribution
            // sapDelta negative. Unhealed drain (85) never defeats.
            if (sim.State.Phase == RunPhase.Tending)
                sim.Ready();

            var cur = new Dictionary<int, (string TypeId, Vec2i Tile)>();
            foreach (Enemy e in sim.State.Enemies) cur[e.Id] = (e.TypeId, e.Tile);

            // Wave 4 activates at tick 2402 (planted wave-3 completion); wave 5
            // at 3142 (planted wave-4 completion). Spawns release from the tick
            // after each anchor (spawn block runs pre-advance).
            if (sim.Tick >= 2403 && sim.Tick <= 3142)
                foreach (int id in cur.Keys.Except(prev.Keys))
                    wave4Spawns.Add(new Spawn(sim.Tick, cur[id].TypeId, cur[id].Tile));
            if (sim.Tick >= 3143 && sim.Tick <= 3657)
                foreach (int id in cur.Keys.Except(prev.Keys))
                    wave5Spawns.Add(new Spawn(sim.Tick, cur[id].TypeId, cur[id].Tile));

            int sapDelta = sapLevelBefore - sim.State.SapLevel;
            if (sapDelta > 0)
                foreach (int id in prev.Keys.Except(cur.Keys))
                    switch (prev[id].TypeId)
                    {
                        case "cinderling": leakedCinderlings++; break;
                        case "husk": leakedHusks++; break;
                        case "corruptor": leakedCorruptors++; break;
                        case "ash_moth": leakedAshMoths++; break;
                    }

            int sapReward = sim.State.Sap.Amount - sapBefore;
            if (sapReward > 0)
                grants.Add((sim.Tick, sapReward));
            if (sim.State.Wave != prevWave)
            {
                transitions.Add((sim.Tick, sim.State.Wave));
                prevWave = sim.State.Wave;
            }

            prev = cur;
        }

        // Wave-4 spawn set (AC 7): 8 cinderlings (dues 0–210) + 3 corruptors
        // (dues 240/270/300), all from vent_east [23,8]; activation at 2402.
        Assert.Equal(
            new[]
            {
                new Spawn(2403, "cinderling", new Vec2i(23, 8)),
                new Spawn(2432, "cinderling", new Vec2i(23, 8)),
                new Spawn(2462, "cinderling", new Vec2i(23, 8)),
                new Spawn(2492, "cinderling", new Vec2i(23, 8)),
                new Spawn(2522, "cinderling", new Vec2i(23, 8)),
                new Spawn(2552, "cinderling", new Vec2i(23, 8)),
                new Spawn(2582, "cinderling", new Vec2i(23, 8)),
                new Spawn(2612, "cinderling", new Vec2i(23, 8)),
                new Spawn(2642, "corruptor", new Vec2i(23, 8)),
                new Spawn(2672, "corruptor", new Vec2i(23, 8)),
                new Spawn(2702, "corruptor", new Vec2i(23, 8)),
            },
            wave4Spawns);

        // Wave-5 spawn set (M3-002): 10 ash_moths (dues 0–270) from vent_north
        // + 4 cinderling escorts (dues 300–390) from vent_east; activation at
        // 3142 (planted wave-4 completion).
        Assert.Equal(
            new[]
            {
                new Spawn(3143, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3172, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3202, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3232, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3262, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3292, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3322, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3352, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3382, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3412, "ash_moth", new Vec2i(12, 0)),
                new Spawn(3442, "cinderling", new Vec2i(23, 8)),
                new Spawn(3472, "cinderling", new Vec2i(23, 8)),
                new Spawn(3502, "cinderling", new Vec2i(23, 8)),
                new Spawn(3532, "cinderling", new Vec2i(23, 8)),
            },
            wave5Spawns);

        // Planted completions: 1296 / 1812 / 2402 / 3142 (waves 1–4 match the
        // leak-only timeline); scripted wave 5 completes planted at 3657 (the
        // thorn belt kills the last escort inside the belt), where Ready arms
        // wave 6 (first husk spawns 3658).
        Assert.Equal(
            new[] { (1296L, 2), (1812L, 3), (2402L, 4), (3142L, 5), (3657L, 6) },
            transitions);

        // Leaks (exact counts from the scripted run, P11 attribution): wave 1
        // — 0 leaks (all 6 cinderlings die in the thorn belt); wave 2 — 3
        // cinderlings (ids 11/12 E-vent + id 13 N); wave 3 — 2 cinderlings
        // (ids 18/20, spawns 1842/1902) + all 4 husks (ids 23–26, tanky enough
        // to shrug off the belt); wave 4 — 7 cinderlings (ids 27/29/30/31/32/
        // 33/34; id 28 spawn 2432 dies in the belt) + 1 corruptor (id 37,
        // spawn 2702 leaks at 3142 = spawn + 440 exactly at the wave-4
        // completion tick; the first two corruptors die in the belt); wave 5 —
        // all 10 ash_moths fly past the ground-only thorns + 2 of 4
        // cinderling escorts (ids 49/50, spawns 3472/3502 → leaks 3604/3634).
        Assert.Equal(14, leakedCinderlings); // waves 2–4: 3+2+7; wave 5: 2 escorts
        Assert.Equal(4, leakedHusks);        // wave 3: all 4 husks leak untouched
        Assert.Equal(1, leakedCorruptors);   // wave 4: only the last corruptor leaks
        Assert.Equal(10, leakedAshMoths);    // wave 5: all fly past ground-only thorns

        // SapLevel: 100 − 85 (14 cinderlings × 2 + 4 husks × 6 + 1 corruptor ×
        // 3 + 10 ash_moths × 3) = 15. No heal in this test.
        Assert.Equal(15, sim.State.SapLevel);

        // Wallet: 120 − 80 planting + 30+35+40+45+50 rewards = 240; each reward
        // granted exactly once (+50 at the wave-5 planted completion 3657).
        Assert.Equal(
            new[] { (1296L, 30), (1812L, 35), (2402L, 40), (3142L, 45), (3657L, 50) },
            grants);
        Assert.Equal(240, sim.State.Sap.Amount);
        Assert.Equal(6, sim.State.Wave);             // wave 6 armed at the wave-5 park
        Assert.Equal(5, sim.State.LastRewardedWave);
        Assert.Empty(sim.State.Enemies);             // wave 6's first husk spawns 3658
    }
}