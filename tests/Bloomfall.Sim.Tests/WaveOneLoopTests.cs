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
/// 6 × cinderling from vent_north [12,0], two Bulb+Thorn on the root ring
/// ([11,8] + [13,8]), the corpse pile merge chain, Sap Level drain, wallet,
/// and determinism.
/// M1-005 re-tune update: cinderling speed 3.0 → 5.0 t/s and the wave-1
/// spawn interval 30 → 240 ticks. The ×1.25 fertility band thorn DPS now
/// out-kills the entire re-tuned march: 6 kills / 0 leaks (M2-002 C10's
/// "5 kills / 1 leak" shape is gone), wave 1 completes (parks Tending) at
/// tick 1296, grants +30 once, and auto-Ready arms wave 2 at the park tick
/// — its first cinderling spawns at 1297 (N due 0 at the re-tuned interval
/// 60) and is still marching at the 1347-tick window end (park + 51).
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

        const int totalTicks = 1347; // wave 1 completes (parks) at tick 1296; window = park + 51
        for (int t = 1; t <= totalTicks; t++)
        {
            var beforeIds = new HashSet<int>(sim.State.Enemies.Select(e => e.Id));
            sim.Advance(TickClock.Dt);
            // M3-001: wave-1 completion parks Tending at tick 1296 — auto-Ready
            // re-arms wave 2 the same tick (WaveActiveSinceTick stays 1296).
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

        // ---- Spawn pins: 6 × cinderling, dues i×240 (M1-005 re-tune:
        // spawn_interval_ticks 30 → 240) + wave 2 activation at tick 1296
        // (wave-1 completion: all 6 die in the thorn belt, queues exhausted)
        // → N due 0 releases at 1297. ----
        Assert.Equal(new long[] { 1, 240, 480, 720, 960, 1200, 1297 }, spawnTicks);

        // ---- Wave-script state (M2-003 Cycle 6 + M3-001 park shape): wave 1
        // rewarded once and parked Tending at 1296; auto-Ready armed wave 2 at
        // the same tick (WaveActiveSinceTick = 1296); its first cinderling
        // (1297) is still marching at tick 1347 (north lane leak at
        // spawn+96 = 1393; the second N spawn releases at 1356). ----
        Assert.True(everSpawned);
        Assert.Equal(1, sim.State.Enemies.Count);        // wave-2 cinderling marching
        Assert.Equal(2, sim.State.Wave);
        Assert.Equal(1, sim.State.LastRewardedWave);
        Assert.Equal(1296L, sim.State.WaveActiveSinceTick);
        Assert.True(sim.Tick > lastSpawnTick);           // gate: tick > last due tick

        // ---- Kill pins (M1-005 re-tune: 6 kills / 0 leaks — the ×1.25 band
        // thorn DPS out-kills the whole re-tuned march; 20 HP cinderlings die
        // in 2 hits at 15 dmg): E1 (spawn 1) dies at [12,5] tick 66; E2 (240)
        // at [12,7] tick 324; E3 (480) at [12,8] tick 576; E4 (720) dies at
        // [12,8] tick 816, triggering the merge with the adjacent [12,7] pile
        // (cluster 3 → fresh [12,8] 3-member formation); E5 (960) at tick 1056
        // and E6 (1200) at tick 1296 join the [12,8] pile (formation clock
        // survives joins), pinned via the final 5-member pile + per-tick gone
        // accounting. ----
        Assert.Equal(
            new[]
            {
                new Kill(66, new Vec2i(12, 5)),
                new Kill(324, new Vec2i(12, 7)),
                new Kill(576, new Vec2i(12, 8)),
                new Kill(816, new Vec2i(12, 8)),
            },
            kills);

        // ---- Leak pins: NONE (M1-005 re-tune — every cinderling dies in the
        // thorn belt before reaching the heartwood; SapLevel stays 100) ----
        Assert.Empty(leaks);

        // ---- Corpse pile chain (M1-003): E1 solo [12,5] (tick 66) stays solo
        // (1 member < 3 merge threshold); E2 solo [12,7] (tick 324) + E3 solo
        // [12,8] (tick 576) stay solo; E4's death at [12,8] (tick 816) joins
        // the [12,8] pile (2 members) and triggers the merge with the adjacent
        // [12,7] pile → fresh [12,8] 3-member formation (clock from 816); E5
        // (tick 1056) and E6 (tick 1296) join — the ≥3-member formation clock
        // survives the joins, pile ends at [12,8] 5 members. ----
        Assert.Equal(2, sim.State.CorpsePiles.Count);
        CorpsePile solo = sim.State.CorpsePiles.Single(p => p.Tile == new Vec2i(12, 5));
        Assert.Equal(1, solo.Members);
        Assert.Equal(1281.0 / 60.0, solo.AgeSeconds, 3); // formed tick 66 → 1281 ticks
        CorpsePile merged = sim.State.CorpsePiles.Single(p => p.Tile == new Vec2i(12, 8));
        Assert.Equal(5, merged.Members);                 // E2 + E3 + E4 + E5 + E6
        Assert.Equal(531.0 / 60.0, merged.AgeSeconds, 3); // formed tick 816 → 531 ticks

        // ---- Economy pins ----
        Assert.Equal(100, sim.State.SapLevel);           // 0 leaks (no drain)
        Assert.Equal(72, sim.State.Sap.Amount);          // 120 starting − 2 × 40 Bulb + 30
                                                         // wave-1 reward + 2 whole trickle
                                                         // emits (0.125/s × 22.45 s ≈ 2.806;
                                                         // emits at ticks 480/960)
        Assert.Equal(2, sim.State.Organisms.Count);
        Assert.Empty(sim.State.Projectiles);             // all resolved by tick 1347
    }

    [Fact]
    public void SameSeed_DoubleRun_IdenticalState()
    {
        // AC 9 (determinism): two identical wave-1 playthroughs → byte-identical
        // RunState (enemies, projectiles, corpse piles, wallets included).
        var a = MakeWaveOneRun();
        var b = MakeWaveOneRun();
        AdvanceTicks(a.Sim, 1347);
        AdvanceTicks(b.Sim, 1347);

        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.NotEmpty(a.Sim.State.CorpsePiles); // comparison is meaningful
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }

}
