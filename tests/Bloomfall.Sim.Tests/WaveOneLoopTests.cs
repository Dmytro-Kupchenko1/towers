using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M1-004-wave-one-playable-loop: the wave-1 playable loop pinned end-to-end
/// on the golden map (AC 1/2/9). Zero sim/data changes — this suite pins what
/// M0-002/M1-001/M1-002/M1-003 already deliver when played as wave 1:
/// 6 × cinderling from vent_north [12,0] every 30 ticks, two Bulb+Thorn on
/// the root ring ([11,8] + [13,8]), 5 kills / 1 leak (M2-002 C10: the
/// ×1.25 fertility band DPS kills E4/E6 before they can leak), the corpse
/// pile merge chain, Sap Level drain, wallet, and determinism.
/// M2-003 Cycle 6 update: the WaveScript director completes wave 1 at tick
/// 289 (E6 dies before the last due-date leak), grants +30 once, and
/// activates wave 2 — two more cinderlings spawn at 290/319 and are still
/// marching at the 340-tick window end.
/// M3-001 update: wave-1 completion PARKS Tending at 289; the harness
/// auto-Readys the same tick, re-arming wave 2 with WaveActiveSinceTick = 289
/// — the spawn pins (290/319) and all economy/kill/leak pins are unchanged.
/// </summary>
public class WaveOneLoopTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Wave-1 playthrough run: golden map, Combat phase (BeginWave —
    /// wave 1 is pre-armed by the Run ctor), Bulb+Thorn planted at [11,8] and
    /// [13,8] on tick 0 (before any tick). Wave 1 activates at tick 0
    /// (WaveActiveSinceTick default).</summary>
    private static Bloomfall.Sim.Run MakeWaveOneRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave();
        PlantOutcome a = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" }));
        PlantOutcome b = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(13, 8), "bulb", new[] { "thorn" }));
        Assert.True(a.Ok, a.Detail);
        Assert.True(b.Ok, b.Detail);
        return run;
    }

    /// <summary>M3-001 auto-Ready harness sugar: a completed wave parks
    /// Tending (sim frozen); press Ready the same tick so the next wave arms
    /// immediately — the park tick re-anchors WaveActiveSinceTick to the park
    /// tick, preserving the M2-003 due-date convention (due 0 releases at
    /// anchor+1).</summary>
    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Phase == RunPhase.Tending)
                sim.Ready();
        }
    }

    /// <summary>One observed kill: the tick it resolved and the tile it died
    /// on (the pile entry formed/merged at that tile).</summary>
    private readonly record struct Kill(long Tick, Vec2i Tile);

    [Fact]
    public void WaveOne_FullPlaythrough_Pinned()
    {
        // AC 1/2: wave 1 runs to completion — 6 spawns, kills by the two
        // Bulb+Thorn, leaks, merged corpse pile, Sap Level drain, wallet.
        var run = MakeWaveOneRun();
        SimType sim = run.Sim;
        Vec2i heartwoodTile = sim.Grid.Heartwood!.Tile;
        Assert.Equal(new Vec2i(12, 8), heartwoodTile); // golden map pin

        var spawnTicks = new List<long>();
        var kills = new List<Kill>();
        var leaks = new List<(long Tick, int SapDamage)>();
        bool everSpawned = false;
        long lastSpawnTick = 0;
        int prevPileMembers = 0;
        int prevSapLevel = sim.State.SapLevel;

        const int totalTicks = 340; // wave 1 completes by tick 289 (last removal)
        for (int t = 1; t <= totalTicks; t++)
        {
            var beforeIds = new HashSet<int>(sim.State.Enemies.Select(e => e.Id));
            sim.Advance(TickClock.Dt);
            // M3-001: wave-1 completion parks Tending at tick 289 — auto-Ready
            // re-arms wave 2 the same tick (WaveActiveSinceTick stays 289).
            if (sim.State.Phase == RunPhase.Tending)
                sim.Ready();
            long tick = sim.Tick;

            foreach (Enemy e in sim.State.Enemies)
                if (!beforeIds.Contains(e.Id))
                {
                    spawnTicks.Add(tick);
                    everSpawned = true;
                    lastSpawnTick = tick;
                }

            int pileDelta = sim.State.CorpsePiles.Sum(p => p.Members) - prevPileMembers;
            int sapDelta = prevSapLevel - sim.State.SapLevel;
            int gone = beforeIds.Count - sim.State.Enemies.Count(e => beforeIds.Contains(e.Id));

            // Every removal is a death (adds exactly one pile member) or a
            // leak (cinderling leak_damage = 2, data/enemies.json).
            Assert.Equal(pileDelta + sapDelta / 2, gone);

            if (pileDelta > 0)
            {
                // Fresh formations start at age 0 (M1-003 merge contract: a
                // death joining an already-formed pile keeps the formation
                // clock instead — those deaths are pinned via the final pile
                // members/age + the per-tick gone accounting below).
                List<CorpsePile> formed = sim.State.CorpsePiles.Where(p => p.AgeSeconds == 0).ToList();
                foreach (CorpsePile f in formed)
                    kills.Add(new Kill(tick, f.Tile));
            }
            if (sapDelta > 0)
                leaks.Add((tick, sapDelta));

            prevPileMembers = sim.State.CorpsePiles.Sum(p => p.Members);
            prevSapLevel = sim.State.SapLevel;
        }

        // ---- Spawn pins: 6 × cinderling, dues i×30 (GDD Appendix B / M0-002)
        // + wave 2 activation at tick 289 (wave-1 completion: E6 dies before
        // leaking, queues exhausted) → dues 0/30 release at 290/319. ----
        Assert.Equal(new long[] { 1, 30, 60, 90, 120, 150, 290, 319 }, spawnTicks);

        // ---- Wave-script state (M2-003 Cycle 6 + M3-001 park shape): wave 1
        // rewarded once and parked Tending at 289; auto-Ready armed wave 2 at
        // the same tick (WaveActiveSinceTick = 289); its two cinderlings
        // (290/319) are still marching at tick 340 (north lane leak at
        // spawn+159 = 449/478). ----
        Assert.True(everSpawned);
        Assert.Equal(2, sim.State.Enemies.Count);        // wave-2 cinderlings marching
        Assert.Equal(2, sim.State.Wave);
        Assert.Equal(1, sim.State.LastRewardedWave);
        Assert.Equal(289L, sim.State.WaveActiveSinceTick);
        Assert.True(sim.Tick > lastSpawnTick);           // gate: tick > last due tick

        // ---- Kill pins: E1 (spawn 1) dies at [12,5] tick 100; E2 (30) at
        // [12,6] tick 149; E3 (60) at [12,6] tick 197 (young 3-member merge,
        // timer starts at 0). E4 (90) dies at [12,7] tick 240 and E6 (150)
        // at [12,7] tick 289 — both join the formed pile (Members ≥ 3 clock
        // survives joins, no fresh age-0 formation), pinned via the final
        // 5-member pile + per-tick gone accounting. E5 (120) leaks untouched
        // at tick 279 (the ×1.25 band DPS out-kills its march: 20 HP dies in
        // 2 hits at 15 dmg). ----
        Assert.Equal(
            new[]
            {
                new Kill(100, new Vec2i(12, 5)),
                new Kill(149, new Vec2i(12, 6)),
                new Kill(197, new Vec2i(12, 6)),
            },
            kills);

        // ---- Leak pins: E5 at tick 279 (−2 Sap; the only leak — E4/E6 die
        // at [12,7] just before reaching the heartwood) ----
        Assert.Equal(new[] { (279L, 2) }, leaks);

        // ---- Corpse pile chain (M1-003): E1 solo [12,5] (tick 100) + E2 solo
        // [12,6] (tick 149) stay solo (2 members < 3 merge threshold); E3's
        // death at [12,6] (tick 197) triggers the first merge → [12,6] 3
        // members, timer 0; E4 (tick 240, trigger [12,7]) and E6 (tick 289,
        // trigger [12,7]) join — the ≥3-member formation clock survives the
        // joins (age from tick 197), pile ends at [12,7]. ----
        CorpsePile merged = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(12, 7), merged.Tile);
        Assert.Equal(5, merged.Members);                 // E1 + E2 + E3 + E4 + E6
        Assert.Equal(143.0 / 60.0, merged.AgeSeconds, 3); // formed tick 197 → 143 ticks

        // ---- Economy pins ----
        Assert.Equal(98, sim.State.SapLevel);            // 100 − 1 leak × 2 (no defeat)
        Assert.Equal(70, sim.State.Sap.Amount);          // 120 starting − 2 × 40 Bulb + 30
                                                         // wave-1 reward; trickle (0.125/s ×
                                                         // 5.67 s ≈ 0.708) never crosses 1.0
        Assert.Equal(2, sim.State.Organisms.Count);
        Assert.Empty(sim.State.Projectiles);             // all resolved by tick 340
    }

    [Fact]
    public void SameSeed_DoubleRun_IdenticalState()
    {
        // AC 9 (determinism): two identical wave-1 playthroughs → byte-identical
        // RunState (enemies, projectiles, corpse piles, wallets included).
        var a = MakeWaveOneRun();
        var b = MakeWaveOneRun();
        AdvanceTicks(a.Sim, 340);
        AdvanceTicks(b.Sim, 340);

        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.NotEmpty(a.Sim.State.CorpsePiles); // comparison is meaningful
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }

}
