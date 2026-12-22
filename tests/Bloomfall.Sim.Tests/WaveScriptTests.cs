using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-003 Cycle 6 (AC 6, Risks 4/5): the WaveScript director — waves 1–4 run
/// back-to-back on the golden map with relative dues, sim-side one-shot wave
/// rewards (+30/+35/+40/+45, data/waves/heartwood.json), and wave-4 terminality
/// (no wave 5 in the script). Leak-only playthroughs (no planting): march
/// durations pinned empirically (float drift: speed 3.0 crosses at
/// spawn+19/39/… every 20 ticks; speed 1.5 crosses at spawn+40/80/… every 40)
/// — north 8 tiles @ 3.0 → leak at spawn+159; east 11 tiles @ 3.0 →
/// spawn+219; north 8 tiles @ 1.5 (husk) → spawn+320; east 11 tiles @ 1.5
/// (corruptor) → spawn+440. A wave activating at tick T releases due 0 at
/// T+1 and due d ≥ 30 at T+d (the spawn block runs before the completion
/// check, so the activation tick itself still belongs to the previous wave).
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

    /// <summary>M3-001 auto-Ready harness sugar: a completed wave parks Tending;
    /// the harness presses Ready the same tick (Wave++ + re-anchor at the park
    /// tick), so the next wave's due-0 releases on park+1 — preserving the
    /// M2-003 spawn pins (the old director armed the next wave at the completion
    /// tick, identical anchor). After wave 4 parks (the terminal tick), Ready
    /// arms sap-only wave 5; its gate (SapLevel ≥ 54) stays unmet in these runs
    /// (leak-only SapLevel 7; planted 52), so wave 5 stays armed and inert
    /// through the run cap — no spawns, no completion, no re-grant.</summary>
    private static void AutoReady(SimType sim)
    {
        if (sim.State.Phase == RunPhase.Tending)
            sim.Ready();
    }

    private readonly record struct Spawn(long Tick, string EnemyId, Vec2i Tile);

    /// <summary>Wave-1..4 leak-only timeline (empirical pins): wave 1 spawns
    /// 1/30/…/150 (north dues 0–150), completes at leak of the last cinderling
    /// (150+159 = 309); wave 2 activates at 309 → N dues 0–210 at
    /// 310/339/…/519 + E pair dues 180/210 at 489/519; completes at the last
    /// east cinderling leak (519+219 = 738); wave 3 activates at 738 → N
    /// cinderlings 739/768/…/888 + N husks 918/948/978/1008; completes at the
    /// last husk leak (1008+320 = 1328); wave 4 activates at 1328 → E
    /// cinderlings 1329/1358/…/1538 + E corruptors 1568/1598/1628; completes at
    /// the last corruptor leak (1628+440 = 2068). Terminal: stays wave 4.</summary>
    private static readonly Spawn[] ExpectedSpawns =
    {
        // Wave 1: 6 × cinderling, vent_north [12,0], dues i×30 → ticks 1–150.
        new(1, "cinderling", new Vec2i(12, 0)),
        new(30, "cinderling", new Vec2i(12, 0)),
        new(60, "cinderling", new Vec2i(12, 0)),
        new(90, "cinderling", new Vec2i(12, 0)),
        new(120, "cinderling", new Vec2i(12, 0)),
        new(150, "cinderling", new Vec2i(12, 0)),
        // Wave 2 (activates at 309): N cinderlings dues 0–210 → 310/339/369/
        // 399/429/459/489/519; E cinderlings dues 180/210 → 489/519 same-tick
        // pairs (N queue first per vent_groups order).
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
        // Wave 3 (activates at 738): N cinderlings dues 0–150 → 739/768/798/
        // 828/858/888; N husks dues 180–270 → 918/948/978/1008.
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
        // Wave 4 (activates at 1328): E cinderlings dues 0–210 → 1329/1358/
        // 1388/1418/1448/1478/1508/1538; E corruptors dues 240/270/300 →
        // 1568/1598/1628.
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
    };

    /// <summary>Wave-1..4 completion ticks: the next wave arms via Ready at the
    /// park tick, so the wave transitions are (309→2, 738→3, 1328→4); wave 4's
    /// park at 2068 arms sap-only wave 5 (2068→5).</summary>
    private static readonly (long Tick, int Wave)[] ExpectedCompletions =
    {
        (309L, 2), (738L, 3), (1328L, 4), (2068L, 5),
    };

    private const int TerminalTick = 2068;
    private const int RunCap = 2080;

    /// <summary>Records every spawn (tick, enemy id, vent tile) across the
    /// driven window.</summary>
    private static List<Spawn> RecordSpawns(SimType sim, int totalTicks)
    {
        var spawns = new List<Spawn>();
        var seenIds = new HashSet<int>();
        for (int t = 1; t <= totalTicks; t++)
        {
            sim.Advance(TickClock.Dt);
            AutoReady(sim);
            foreach (Enemy e in sim.State.Enemies)
                if (seenIds.Add(e.Id))
                    spawns.Add(new Spawn(sim.Tick, e.TypeId, e.Tile));
        }
        return spawns;
    }

    [Fact]
    public void WaveScript_Waves1To4_ExactSpawns()
    {
        // AC 6: every wave's exact spawn set — ticks, enemy ids, vent tiles.
        var run = MakeWaveRun();
        SimType sim = run.Sim;
        Assert.Equal(1, sim.State.Wave);

        List<Spawn> spawns = RecordSpawns(sim, RunCap);

        Assert.Equal(37, spawns.Count); // 6 + 10 + 10 + 11
        Assert.Equal(ExpectedSpawns, spawns);

        // Wave-4 terminal: no wave 5 in the script, no spawns past 1628. Wave 4
        // parks at 2068; auto-Ready arms sap-only wave 5, whose gate (SapLevel 7
        // < 54 after the 93-point leak drain) stays unmet — wave 5 stays armed
        // and inert (no spawns, no completion) through the run cap.
        Assert.Equal(5, sim.State.Wave);
        Assert.Equal(4, sim.State.LastRewardedWave);
    }

    [Fact]
    public void WaveScript_RewardsOnceEach()
    {
        // AC 6: +30/+35/+40/+45 granted exactly once each at the wave-1..4
        // completion ticks (trickle zeroed so wallet equality is exact).
        var run = MakeWaveRun();
        run.Sim.SapTricklePerSecond = 0;
        SimType sim = run.Sim;

        var grants = new List<(long Tick, int Delta)>();
        for (int t = 1; t <= RunCap; t++)
        {
            int before = sim.State.Sap.Amount;
            sim.Advance(TickClock.Dt);
            AutoReady(sim);
            int delta = sim.State.Sap.Amount - before;
            if (delta > 0)
                grants.Add((sim.Tick, delta));
        }

        Assert.Equal(new[] { (309L, 30), (738L, 35), (1328L, 40), (2068L, 45) }, grants);
        Assert.Equal(4, sim.State.LastRewardedWave);
        Assert.Equal(120 + 30 + 35 + 40 + 45, sim.State.Sap.Amount); // 270
    }

    [Fact]
    public void WaveScript_WaveProgression()
    {
        // AC 6 + M3-001: State.Wave 1→2→3→4 at the completion ticks (Ready arms
        // the next wave at the park tick); wave 4's park at 2068 arms sap-only
        // wave 5 (2068→5), whose gate stays unmet — the wave stays 5.
        var run = MakeWaveRun();
        SimType sim = run.Sim;
        Assert.Equal(1, sim.State.Wave);

        var transitions = new List<(long Tick, int Wave)>();
        int lastWave = sim.State.Wave;
        for (int t = 1; t <= RunCap; t++)
        {
            sim.Advance(TickClock.Dt);
            AutoReady(sim);
            if (sim.State.Wave != lastWave)
            {
                transitions.Add((sim.Tick, sim.State.Wave));
                lastWave = sim.State.Wave;
            }
        }

        Assert.Equal(ExpectedCompletions, transitions);
        Assert.Equal(5, sim.State.Wave); // sap-only wave 5 armed, gate unmet
    }

    [Fact]
    public void WaveScript_Wave4Terminal()
    {
        // AC 6 + M3-001: wave 4 is the last SCRIPTED wave — after its completion
        // (2068) no further spawns occur and the +45 reward is not re-granted.
        // Auto-Ready arms sap-only wave 5 at the park tick; its gate (SapLevel 7
        // < 54) stays unmet, so wave 5 stays armed and inert for the full window.
        var run = MakeWaveRun();
        run.Sim.SapTricklePerSecond = 0;
        SimType sim = run.Sim;

        RecordSpawns(sim, TerminalTick); // drive exactly through wave-4 completion
        Assert.Equal(5, sim.State.Wave); // sap-only wave 5 armed at the park tick
        Assert.Equal(4, sim.State.LastRewardedWave);
        int sapAtTerminal = sim.State.Sap.Amount;

        // +120 ticks past terminal: no spawns, no re-grant, no sap-only
        // completion (gate unmet), wave stays 5 (trickle zeroed).
        List<Spawn> extra = RecordSpawns(sim, 120);
        Assert.Empty(extra);
        Assert.Equal(sapAtTerminal, sim.State.Sap.Amount);
        Assert.Equal(5, sim.State.Wave);
        Assert.Equal(4, sim.State.LastRewardedWave);
    }

    [Fact]
    public void Wave4PressureE2E()
    {
        // AC 7: wave-4 end-to-end pressure run — Bulb+Thorn planted on the
        // east lane (WaveOneLoopTests precedent: [11,8] + [13,8]), waves 1–4
        // driven to terminal with trickle zeroed for exact wallet equality.
        // Empirical pins (seed 1234): planting costs 2 × 40 frame Sap
        // (wallet 120 → 40); planted completions land EARLIER than the
        // leak-only timeline (289/717/1307/2047 vs 309/738/1328/2068) because
        // the thorns kill most marchers before they leak. Leak attribution:
        // every tick in this run vanishes exactly one enemy — deaths leave
        // corpse piles (no SapLevel change), leaks deduct LeakDamage
        // (cinderling 2 / husk 6 / corruptor 3, GDD §10) on the same tick.
        var run = MakeWaveRun();
        run.Sim.SapTricklePerSecond = 0;
        SimType sim = run.Sim;

        PlantOutcome bulbA = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" }));
        PlantOutcome bulbB = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(13, 8), "bulb", new[] { "thorn" }));
        Assert.True(bulbA.Ok && bulbB.Ok, $"plant failed: {bulbA.Detail} / {bulbB.Detail}");
        Assert.Equal(40, sim.State.Sap.Amount); // 120 − 2 × 40 Bulb frame cost

        int leakedCinderlings = 0, leakedHusks = 0, leakedCorruptors = 0;
        var wave4Spawns = new List<Spawn>();
        var grants = new List<(long Tick, int Delta)>();
        var transitions = new List<(long Tick, int Wave)>();
        var prev = new Dictionary<int, (string TypeId, Vec2i Tile)>();
        foreach (Enemy e in sim.State.Enemies) prev[e.Id] = (e.TypeId, e.Tile);
        int prevWave = sim.State.Wave;

        for (int t = 1; t <= RunCap; t++)
        {
            int sapLevelBefore = sim.State.SapLevel;
            int sapBefore = sim.State.Sap.Amount;
            sim.Advance(TickClock.Dt);
            AutoReady(sim);

            var cur = new Dictionary<int, (string TypeId, Vec2i Tile)>();
            foreach (Enemy e in sim.State.Enemies) cur[e.Id] = (e.TypeId, e.Tile);

            // Wave 4 activates at tick 1307 (wave-3 completion); its spawns
            // release from tick 1308 onward (spawn block runs pre-advance).
            if (sim.Tick >= 1308)
                foreach (int id in cur.Keys.Except(prev.Keys))
                    wave4Spawns.Add(new Spawn(sim.Tick, cur[id].TypeId, cur[id].Tile));

            int sapDelta = sapLevelBefore - sim.State.SapLevel;
            if (sapDelta > 0)
                foreach (int id in prev.Keys.Except(cur.Keys))
                    switch (prev[id].TypeId)
                    {
                        case "cinderling": leakedCinderlings++; break;
                        case "husk": leakedHusks++; break;
                        case "corruptor": leakedCorruptors++; break;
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

        // Planted completions: 289 / 717 / 1307; wave 4 terminal at 2047, where
        // auto-Ready arms sap-only wave 5 (2047→5) — its gate (SapLevel 52 < 54)
        // stays unmet, so wave 5 stays armed and inert through the run cap.
        Assert.Equal(new[] { (289L, 2), (717L, 3), (1307L, 4), (2047L, 5) }, transitions);

        // Leaks (exact counts from the scripted run): wave 1 id 5; wave 2 ids
        // 9/12/14/15; wave 3 ids 19/20/22 + husks 24/25/26; wave 4 ids
        // 28/30/31/33 + corruptors 36/37.
        Assert.Equal(12, leakedCinderlings);
        Assert.Equal(3, leakedHusks);
        Assert.Equal(2, leakedCorruptors);

        // SapLevel = 100 − 2×12 − 6×3 − 3×2 = 52 (no defeat).
        Assert.Equal(52, sim.State.SapLevel);

        // Wallet: 120 − 80 planting + 30+35+40+45 rewards = 190; each reward
        // granted exactly once (+45 at the wave-4 terminal tick 2047).
        Assert.Equal(new[] { (289L, 30), (717L, 35), (1307L, 40), (2047L, 45) }, grants);
        Assert.Equal(190, sim.State.Sap.Amount);
        Assert.Equal(5, sim.State.Wave);            // sap-only wave 5 armed, gate unmet
        Assert.Equal(4, sim.State.LastRewardedWave);
        Assert.Empty(sim.State.Enemies);            // every enemy dead or leaked
    }
}