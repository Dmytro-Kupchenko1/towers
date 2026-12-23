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
/// planting): march durations pinned empirically (float drift: speed 3.0
/// crosses at spawn+19/39/… every 20 ticks; speed 1.5 crosses at
/// spawn+40/80/… every 40) — north 8 tiles @ 3.0 → leak at spawn+159; east
/// 11 tiles @ 3.0 → spawn+219; north 8 tiles @ 1.5 (husk) → spawn+320; east
/// 11 tiles @ 1.5 (corruptor) → spawn+440; burrower east @ 2.0 → +330;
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

    /// <summary>Wave-1..12 leak-only timeline (empirical pins). Completions:
    /// 309 / 738 / 1328 / 2068 / 2677 / 3226 / 4026 / 4766 / 5716 / 6393 /
    /// 7553 / 8522 (wave 12 → Victory). Each wave arms at the previous
    /// completion tick via Ready; dues are anchor-relative (due 0 at +1).</summary>
    private static readonly Spawn[] ExpectedSpawns =
    {
        // Wave 1 (armed at 0): 6 × cinderling, vent_north [12,0], dues i×30.
        new(1, "cinderling", new Vec2i(12, 0)),
        new(30, "cinderling", new Vec2i(12, 0)),
        new(60, "cinderling", new Vec2i(12, 0)),
        new(90, "cinderling", new Vec2i(12, 0)),
        new(120, "cinderling", new Vec2i(12, 0)),
        new(150, "cinderling", new Vec2i(12, 0)),
        // Wave 2 (armed at 309): N cinderlings dues 0–210 + E pair dues
        // 180/210 (same-tick pairs, N queue first per vent_groups order).
        new(310, "cinderling", new Vec2i(12, 0)),
        new(339, "cinderling", new Vec2i(12, 0)),
        new(369, "cinderling", new Vec2i(12, 0)),
        new(399, "cinderling", new Vec2i(12, 0)),
        new(429, "cinderling", new Vec2i(12, 0)),
        new(459, "cinderling", new Vec2i(12, 0)),
        new(489, "cinderling", new Vec2i(12, 0)),
        new(489, "cinderling", new Vec2i(23, 8)),
        new(519, "cinderling", new Vec2i(12, 0)),
        new(519, "cinderling", new Vec2i(23, 8)),
        // Wave 3 (armed at 738): N cinderlings dues 0–150 + N husks dues 180–270.
        new(739, "cinderling", new Vec2i(12, 0)),
        new(768, "cinderling", new Vec2i(12, 0)),
        new(798, "cinderling", new Vec2i(12, 0)),
        new(828, "cinderling", new Vec2i(12, 0)),
        new(858, "cinderling", new Vec2i(12, 0)),
        new(888, "cinderling", new Vec2i(12, 0)),
        new(918, "husk", new Vec2i(12, 0)),
        new(948, "husk", new Vec2i(12, 0)),
        new(978, "husk", new Vec2i(12, 0)),
        new(1008, "husk", new Vec2i(12, 0)),
        // Wave 4 (armed at 1328): E cinderlings dues 0–210 + E corruptors
        // dues 240/270/300.
        new(1329, "cinderling", new Vec2i(23, 8)),
        new(1358, "cinderling", new Vec2i(23, 8)),
        new(1388, "cinderling", new Vec2i(23, 8)),
        new(1418, "cinderling", new Vec2i(23, 8)),
        new(1448, "cinderling", new Vec2i(23, 8)),
        new(1478, "cinderling", new Vec2i(23, 8)),
        new(1508, "cinderling", new Vec2i(23, 8)),
        new(1538, "cinderling", new Vec2i(23, 8)),
        new(1568, "corruptor", new Vec2i(23, 8)),
        new(1598, "corruptor", new Vec2i(23, 8)),
        new(1628, "corruptor", new Vec2i(23, 8)),
        // Wave 5 (armed at 2068): N ash_moths dues 0–270 + E cinderlings
        // dues 300–390.
        new(2069, "ash_moth", new Vec2i(12, 0)),
        new(2098, "ash_moth", new Vec2i(12, 0)),
        new(2128, "ash_moth", new Vec2i(12, 0)),
        new(2158, "ash_moth", new Vec2i(12, 0)),
        new(2188, "ash_moth", new Vec2i(12, 0)),
        new(2218, "ash_moth", new Vec2i(12, 0)),
        new(2248, "ash_moth", new Vec2i(12, 0)),
        new(2278, "ash_moth", new Vec2i(12, 0)),
        new(2308, "ash_moth", new Vec2i(12, 0)),
        new(2338, "ash_moth", new Vec2i(12, 0)),
        new(2368, "cinderling", new Vec2i(23, 8)),
        new(2398, "cinderling", new Vec2i(23, 8)),
        new(2428, "cinderling", new Vec2i(23, 8)),
        new(2458, "cinderling", new Vec2i(23, 8)),
        // Wave 6 (armed at 2677): N husks dues 0–210 + N cinderlings
        // dues 240–390.
        new(2678, "husk", new Vec2i(12, 0)),
        new(2707, "husk", new Vec2i(12, 0)),
        new(2737, "husk", new Vec2i(12, 0)),
        new(2767, "husk", new Vec2i(12, 0)),
        new(2797, "husk", new Vec2i(12, 0)),
        new(2827, "husk", new Vec2i(12, 0)),
        new(2857, "husk", new Vec2i(12, 0)),
        new(2887, "husk", new Vec2i(12, 0)),
        new(2917, "cinderling", new Vec2i(12, 0)),
        new(2947, "cinderling", new Vec2i(12, 0)),
        new(2977, "cinderling", new Vec2i(12, 0)),
        new(3007, "cinderling", new Vec2i(12, 0)),
        new(3037, "cinderling", new Vec2i(12, 0)),
        new(3067, "cinderling", new Vec2i(12, 0)),
        // Wave 7 (armed at 3226): E burrowers dues 0–120 + E cinderlings
        // dues 150–300 + E husks dues 330/360.
        new(3227, "burrower", new Vec2i(23, 8)),
        new(3256, "burrower", new Vec2i(23, 8)),
        new(3286, "burrower", new Vec2i(23, 8)),
        new(3316, "burrower", new Vec2i(23, 8)),
        new(3346, "burrower", new Vec2i(23, 8)),
        new(3376, "cinderling", new Vec2i(23, 8)),
        new(3406, "cinderling", new Vec2i(23, 8)),
        new(3436, "cinderling", new Vec2i(23, 8)),
        new(3466, "cinderling", new Vec2i(23, 8)),
        new(3496, "cinderling", new Vec2i(23, 8)),
        new(3526, "cinderling", new Vec2i(23, 8)),
        new(3556, "husk", new Vec2i(23, 8)),
        new(3586, "husk", new Vec2i(23, 8)),
        // Wave 8 (armed at 4026): N spore_thieves dues 0–90 + E cinderlings
        // dues 120–330 + N husks dues 360/390/420.
        new(4027, "spore_thief", new Vec2i(12, 0)),
        new(4056, "spore_thief", new Vec2i(12, 0)),
        new(4086, "spore_thief", new Vec2i(12, 0)),
        new(4116, "spore_thief", new Vec2i(12, 0)),
        new(4146, "cinderling", new Vec2i(23, 8)),
        new(4176, "cinderling", new Vec2i(23, 8)),
        new(4206, "cinderling", new Vec2i(23, 8)),
        new(4236, "cinderling", new Vec2i(23, 8)),
        new(4266, "cinderling", new Vec2i(23, 8)),
        new(4296, "cinderling", new Vec2i(23, 8)),
        new(4326, "cinderling", new Vec2i(23, 8)),
        new(4356, "cinderling", new Vec2i(23, 8)),
        new(4386, "husk", new Vec2i(12, 0)),
        new(4416, "husk", new Vec2i(12, 0)),
        new(4446, "husk", new Vec2i(12, 0)),
        // Wave 9 (armed at 4766): N cinderlings dues 0–330 + E husks dues
        // 360–510 + N ash_moths dues 540–630.
        new(4767, "cinderling", new Vec2i(12, 0)),
        new(4796, "cinderling", new Vec2i(12, 0)),
        new(4826, "cinderling", new Vec2i(12, 0)),
        new(4856, "cinderling", new Vec2i(12, 0)),
        new(4886, "cinderling", new Vec2i(12, 0)),
        new(4916, "cinderling", new Vec2i(12, 0)),
        new(4946, "cinderling", new Vec2i(12, 0)),
        new(4976, "cinderling", new Vec2i(12, 0)),
        new(5006, "cinderling", new Vec2i(12, 0)),
        new(5036, "cinderling", new Vec2i(12, 0)),
        new(5066, "cinderling", new Vec2i(12, 0)),
        new(5096, "cinderling", new Vec2i(12, 0)),
        new(5126, "husk", new Vec2i(23, 8)),
        new(5156, "husk", new Vec2i(23, 8)),
        new(5186, "husk", new Vec2i(23, 8)),
        new(5216, "husk", new Vec2i(23, 8)),
        new(5246, "husk", new Vec2i(23, 8)),
        new(5276, "husk", new Vec2i(23, 8)),
        new(5306, "ash_moth", new Vec2i(12, 0)),
        new(5336, "ash_moth", new Vec2i(12, 0)),
        new(5366, "ash_moth", new Vec2i(12, 0)),
        new(5396, "ash_moth", new Vec2i(12, 0)),
        // Wave 10 (armed at 5716): N corruptors dues 0–150 + E burrowers
        // dues 180–300 + N ash_moths dues 330–540.
        new(5717, "corruptor", new Vec2i(12, 0)),
        new(5746, "corruptor", new Vec2i(12, 0)),
        new(5776, "corruptor", new Vec2i(12, 0)),
        new(5806, "corruptor", new Vec2i(12, 0)),
        new(5836, "corruptor", new Vec2i(12, 0)),
        new(5866, "corruptor", new Vec2i(12, 0)),
        new(5896, "burrower", new Vec2i(23, 8)),
        new(5926, "burrower", new Vec2i(23, 8)),
        new(5956, "burrower", new Vec2i(23, 8)),
        new(5986, "burrower", new Vec2i(23, 8)),
        new(6016, "burrower", new Vec2i(23, 8)),
        new(6046, "ash_moth", new Vec2i(12, 0)),
        new(6076, "ash_moth", new Vec2i(12, 0)),
        new(6106, "ash_moth", new Vec2i(12, 0)),
        new(6136, "ash_moth", new Vec2i(12, 0)),
        new(6166, "ash_moth", new Vec2i(12, 0)),
        new(6196, "ash_moth", new Vec2i(12, 0)),
        new(6226, "ash_moth", new Vec2i(12, 0)),
        new(6256, "ash_moth", new Vec2i(12, 0)),
        // Wave 11 (armed at 6393): N husks dues 0–270 + E cinderlings dues
        // 300–510 + N ash_moths dues 540–660 + E corruptors dues 690/720.
        new(6394, "husk", new Vec2i(12, 0)),
        new(6423, "husk", new Vec2i(12, 0)),
        new(6453, "husk", new Vec2i(12, 0)),
        new(6483, "husk", new Vec2i(12, 0)),
        new(6513, "husk", new Vec2i(12, 0)),
        new(6543, "husk", new Vec2i(12, 0)),
        new(6573, "husk", new Vec2i(12, 0)),
        new(6603, "husk", new Vec2i(12, 0)),
        new(6633, "husk", new Vec2i(12, 0)),
        new(6663, "husk", new Vec2i(12, 0)),
        new(6693, "cinderling", new Vec2i(23, 8)),
        new(6723, "cinderling", new Vec2i(23, 8)),
        new(6753, "cinderling", new Vec2i(23, 8)),
        new(6783, "cinderling", new Vec2i(23, 8)),
        new(6813, "cinderling", new Vec2i(23, 8)),
        new(6843, "cinderling", new Vec2i(23, 8)),
        new(6873, "cinderling", new Vec2i(23, 8)),
        new(6903, "cinderling", new Vec2i(23, 8)),
        new(6933, "ash_moth", new Vec2i(12, 0)),
        new(6963, "ash_moth", new Vec2i(12, 0)),
        new(6993, "ash_moth", new Vec2i(12, 0)),
        new(7023, "ash_moth", new Vec2i(12, 0)),
        new(7053, "ash_moth", new Vec2i(12, 0)),
        new(7083, "corruptor", new Vec2i(23, 8)),
        new(7113, "corruptor", new Vec2i(23, 8)),
        // Wave 12 (armed at 7553): N soloist due 0 (boss entrance) + E
        // cinderling escort squads dues 300–510 and 540–750.
        new(7554, "soloist", new Vec2i(12, 0)),
        new(7853, "cinderling", new Vec2i(23, 8)),
        new(7883, "cinderling", new Vec2i(23, 8)),
        new(7913, "cinderling", new Vec2i(23, 8)),
        new(7943, "cinderling", new Vec2i(23, 8)),
        new(7973, "cinderling", new Vec2i(23, 8)),
        new(8003, "cinderling", new Vec2i(23, 8)),
        new(8033, "cinderling", new Vec2i(23, 8)),
        new(8063, "cinderling", new Vec2i(23, 8)),
        new(8093, "cinderling", new Vec2i(23, 8)),
        new(8123, "cinderling", new Vec2i(23, 8)),
        new(8153, "cinderling", new Vec2i(23, 8)),
        new(8183, "cinderling", new Vec2i(23, 8)),
        new(8213, "cinderling", new Vec2i(23, 8)),
        new(8243, "cinderling", new Vec2i(23, 8)),
        new(8273, "cinderling", new Vec2i(23, 8)),
        new(8303, "cinderling", new Vec2i(23, 8)),
    };

    /// <summary>Wave-1..12 completion ticks: the next wave arms via Ready at
    /// the park tick, so the wave transitions are (309→2, 738→3, 1328→4,
    /// 2068→5, 2677→6, 3226→7, 4026→8, 4766→9, 5716→10, 6393→11, 7553→12).
    /// Wave 12's completion at 8522 lands Victory (no transition entry — the
    /// wave stays 12).</summary>
    private static readonly (long Tick, int Wave)[] ExpectedCompletions =
    {
        (309L, 2), (738L, 3), (1328L, 4), (2068L, 5), (2677L, 6),
        (3226L, 7), (4026L, 8), (4766L, 9), (5716L, 10), (6393L, 11),
        (7553L, 12),
    };

    /// <summary>Wave-12 completion tick (Victory) and the reward curve.</summary>
    private const int TerminalTick = 8522;
    private const int RunCap = 8530;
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

        // Wave-12 terminal: Victory at 8522, no wave 13, no wave-12 reward.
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
                (309L, 30), (738L, 35), (1328L, 40), (2068L, 45), (2677L, 50),
                (3226L, 55), (4026L, 60), (4766L, 65), (5716L, 70), (6393L, 80),
                (7553L, 90),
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
        // the next wave at the park tick); wave 12's completion at 8522 lands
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
        // (8522) lands Victory directly (no Tending park, no reward: wave 12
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
        // Empirical pins (seed 1234): planting costs 2 × 40 frame Sap
        // (wallet 120 → 40); planted completions land EARLIER than the
        // leak-only timeline (289/717/1307/2047 vs 309/738/1328/2068) because
        // the thorns kill most marchers before they leak. Leak attribution:
        // every tick in this run vanishes exactly one enemy — deaths leave
        // corpse piles (no SapLevel change), leaks deduct LeakDamage
        // (cinderling 2 / husk 6 / corruptor 3 / ash_moth 3, GDD §10) on the
        // same tick.
        // M3-002: waves 1–4 planted (thorns kill most marchers) + scripted
        // wave 5 (ash_moths fly — thorns are ground-only, so every ash_moth
        // leaks; 3 of the 4 E-vent cinderling escorts die in the thorn belt,
        // the last one leaks at 2656 = spawn 2437 + 219). Planted wave-5
        // completion = 2656; Ready arms wave 6 there (first husk spawns 2657).
        // The run window ends at 2656 exactly.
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

        for (int t = 1; t <= 2656; t++)
        {
            int sapLevelBefore = sim.State.SapLevel;
            int sapBefore = sim.State.Sap.Amount;
            sim.Advance(TickClock.Dt);
            // No SapLevel heal here: the wave-5 park at 2656 coincides with the
            // last escort leak, and a heal would flip the leak-attribution
            // sapDelta negative. Unhealed drain (48 + 32 = 80) never defeats.
            if (sim.State.Phase == RunPhase.Tending)
                sim.Ready();

            var cur = new Dictionary<int, (string TypeId, Vec2i Tile)>();
            foreach (Enemy e in sim.State.Enemies) cur[e.Id] = (e.TypeId, e.Tile);

            // Wave 4 activates at tick 1307 (wave-3 completion); wave 5 at
            // 2047 (planted wave-4 completion). Spawns release from the tick
            // after each anchor (spawn block runs pre-advance).
            if (sim.Tick >= 1308 && sim.Tick <= 2047)
                foreach (int id in cur.Keys.Except(prev.Keys))
                    wave4Spawns.Add(new Spawn(sim.Tick, cur[id].TypeId, cur[id].Tile));
            if (sim.Tick >= 2048 && sim.Tick <= 2656)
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
        // (dues 240/270/300), all from vent_east [23,8]; activation at 1307.
        Assert.Equal(
            new[]
            {
                new Spawn(1308, "cinderling", new Vec2i(23, 8)),
                new Spawn(1337, "cinderling", new Vec2i(23, 8)),
                new Spawn(1367, "cinderling", new Vec2i(23, 8)),
                new Spawn(1397, "cinderling", new Vec2i(23, 8)),
                new Spawn(1427, "cinderling", new Vec2i(23, 8)),
                new Spawn(1457, "cinderling", new Vec2i(23, 8)),
                new Spawn(1487, "cinderling", new Vec2i(23, 8)),
                new Spawn(1517, "cinderling", new Vec2i(23, 8)),
                new Spawn(1547, "corruptor", new Vec2i(23, 8)),
                new Spawn(1577, "corruptor", new Vec2i(23, 8)),
                new Spawn(1607, "corruptor", new Vec2i(23, 8)),
            },
            wave4Spawns);

        // Wave-5 spawn set (M3-002): 10 ash_moths (dues 0–270) from vent_north
        // + 4 cinderling escorts (dues 300–390) from vent_east; activation at
        // 2047 (planted wave-4 completion).
        Assert.Equal(
            new[]
            {
                new Spawn(2048, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2077, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2107, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2137, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2167, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2197, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2227, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2257, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2287, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2317, "ash_moth", new Vec2i(12, 0)),
                new Spawn(2347, "cinderling", new Vec2i(23, 8)),
                new Spawn(2377, "cinderling", new Vec2i(23, 8)),
                new Spawn(2407, "cinderling", new Vec2i(23, 8)),
                new Spawn(2437, "cinderling", new Vec2i(23, 8)),
            },
            wave5Spawns);

        // Planted completions: 289 / 717 / 1307 / 2047; scripted wave 5
        // completes planted at 2656 (last escort leak 2437 + 219), where
        // Ready arms wave 6 (first husk spawns 2657).
        Assert.Equal(
            new[] { (289L, 2), (717L, 3), (1307L, 4), (2047L, 5), (2656L, 6) },
            transitions);

        // Leaks (exact counts from the scripted run): wave 1 id 5; wave 2 ids
        // 9/12/14/15; wave 3 ids 19/20/22 + husks 24/25/26; wave 4 ids
        // 28/30/31/33 + corruptors 36/37; wave 5: all 10 ash_moths fly past
        // the ground-only thorns + 1 of 4 cinderling escorts (id 51, spawned
        // 2437 — the thorn belt at [11,8]/[13,8] kills the first three).
        Assert.Equal(12 + 1, leakedCinderlings); // waves 1–4: 12; wave 5: last escort leaks at 2656
        Assert.Equal(3, leakedHusks);
        Assert.Equal(2, leakedCorruptors);
        Assert.Equal(10, leakedAshMoths);

        // SapLevel: 100 − 48 (planted waves 1–4: 12×2 + 3×6 + 2×3) − 32 (wave 5:
        // 10 ash_moths × 3 + 1 leaked escort × 2) = 20. No heal in this test.
        Assert.Equal(20, sim.State.SapLevel);

        // Wallet: 120 − 80 planting + 30+35+40+45+50 rewards = 240; each reward
        // granted exactly once (+50 at the wave-5 planted completion 2656).
        Assert.Equal(
            new[] { (289L, 30), (717L, 35), (1307L, 40), (2047L, 45), (2656L, 50) },
            grants);
        Assert.Equal(240, sim.State.Sap.Amount);
        Assert.Equal(6, sim.State.Wave);             // wave 6 armed at the wave-5 park
        Assert.Equal(5, sim.State.LastRewardedWave);
        Assert.Empty(sim.State.Enemies);             // wave 6's first husk spawns 2657
    }
}