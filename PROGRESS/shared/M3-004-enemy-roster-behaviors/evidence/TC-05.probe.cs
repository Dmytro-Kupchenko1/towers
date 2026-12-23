using System.Linq;
using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-004 step-6b throwaway QA probe (TC-03…TC-06). Deterministic wave drives
/// on the golden map, seed 1234: wave-5 flying moths across a sealed corridor
/// (AC 3), wave-7 burrower latch/surface (AC 4), wave-8 thief steal/flee/leak
/// (AC 5), wave-8 drops determinism + rack cap overflow + checkpoint carry
/// restore (AC 6). Fixture patterns: DeterminismTests harness (leak-only drive
/// + auto-Ready + heal ≥ wave 5), EnemyBehaviorTests PlantBulb, DropTests
/// direct ResolveDrops.
/// </summary>
public class M3004WaveProbe
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    private static Bloomfall.Sim.Run MakeRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave(); // arm Combat (wave 1 pre-armed by ctor)
        run.Sim.SapTricklePerSecond = 0;
        return run;
    }

    /// <summary>Leak-only drive with auto-Ready + heal on wave ≥ 5 arms
    /// (DeterminismTests harness pattern). Returns T0 = WaveActiveSinceTick
    /// at the target wave's arm.</summary>
    private static long DriveToWave(Bloomfall.Sim.Run run, int targetWave, int maxTicks)
    {
        for (int t = 1; t <= maxTicks; t++)
        {
            run.Sim.Advance(TickClock.Dt);
            if (run.Sim.State.Phase == RunPhase.Tending)
            {
                run.Sim.Ready();
                if (run.Sim.State.Wave >= 5) run.Sim.State.SapLevel = 100;
            }
            if (run.Sim.State.Wave == targetWave && run.Sim.State.Phase == RunPhase.Combat)
                return run.Sim.State.WaveActiveSinceTick; // T0
        }
        throw new InvalidOperationException($"wave {targetWave} not armed within {maxTicks} ticks");
    }

    private static void PlantBulb(SimType sim, Vec2i node, string[] organs, int growthStage)
    {
        PlantOutcome outcome = sim.PlantOrganism(new GameCommandPlantOrganism(node, "bulb", organs));
        Assert.True(outcome.Ok, outcome.Detail);
        sim.State.Organisms[^1].GrowthStage = growthStage;
    }

    // ------------------------------------------------- TC-03 (AC 3): flying

    [Fact]
    public void Wave5_FlyingMothsCrossSealedCorridor()
    {
        var run = MakeRun();
        // Seal columns 11–13, rows 0–7 (EnemyBehaviorTests sealed-lane pattern):
        // vent_north [12,0] inside the wall, Heartwood [12,8] below it.
        for (int x = 11; x <= 13; x++)
            for (int y = 0; y <= 7; y++)
                run.Sim.Grid.Blocked[x, y] = true;
        run.Sim.Field.Recompute();

        long t0 = DriveToWave(run, 5, 12000);

        for (int t = 1; t <= 650; t++)
        {
            run.Sim.Advance(TickClock.Dt);
            long dt = run.Sim.Tick - t0;
            if (dt == 18)
            {
                // Moth 1 spawns T0+1 (due 0); 3.5 t/s → first crossing tick 18.
                Assert.Equal("ash_moth", run.Sim.State.Enemies[0].TypeId);
                Assert.Equal(new Vec2i(12, 1), run.Sim.State.Enemies[0].Tile);
                Assert.True(run.Sim.Grid.Blocked[12, 1], "fixture: row 1 must be sealed");
            }
            if (dt == 138)
            {
                // 8th transition leaks moth 1 at Heartwood: Sap 100 − 3.
                Assert.Equal(97, run.Sim.State.SapLevel);
            }
            if (dt == 450)
            {
                // Moth 10 (spawn T0+271) leaks by T0+408 — none remain.
                Assert.DoesNotContain(run.Sim.State.Enemies, e => e.TypeId == "ash_moth");
            }
        }

        // Wave-5 park: all 10 moths (30) + 4 cinderlings (8) leaked = drain 38.
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(5, run.Sim.State.Wave);
        Assert.Equal(62, run.Sim.State.SapLevel);
        Assert.Equal(5, run.Sim.State.LastRewardedWave);
    }

    // ---------------------------------------------- TC-04 (AC 4): burrower

    [Fact]
    public void Wave7_BurrowerLatchesAndSurfaces()
    {
        var run = MakeRun();
        long t0 = DriveToWave(run, 7, 12000);

        // Bare Bulb (no organs) on root node [13,8] — the first organism line.
        PlantBulb(run.Sim, new Vec2i(13, 8), System.Array.Empty<string>(), growthStage: 0);

        for (int t = 1; t <= 850; t++)
        {
            run.Sim.Advance(TickClock.Dt);
            long dt = run.Sim.Tick - t0;
            if (dt == 301)
            {
                // Burrower 1: spawn T0+1 (due 0), vent_east [23,8], 2.0 t/s →
                // 30 ticks/tile; unlatched beeline X-dominant 10 tiles west →
                // [13,8] at T0+301, latches on the bare-Bulb organism tile.
                Assert.Equal("burrower", run.Sim.State.Enemies[0].TypeId);
                Assert.Equal(new Vec2i(13, 8), run.Sim.State.Enemies[0].Tile);
                Assert.True(run.Sim.State.Enemies[0].PassedFirstLine);
            }
            if (dt == 331)
            {
                // Burrower 1 surfaced → gradient step to Heartwood [12,8] →
                // leaks (Sap 100 − 4). Burrower 2 (spawn T0+31) latches [13,8].
                Assert.Equal(96, run.Sim.State.SapLevel);
                Assert.Contains(run.Sim.State.Enemies,
                    e => e.TypeId == "burrower" && e.Tile == new Vec2i(13, 8) && e.PassedFirstLine);
            }
        }

        // Wave-7 park: burrowers 20 + cinderlings 12 + husks 12 = drain 44.
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(7, run.Sim.State.Wave);
        Assert.Equal(56, run.Sim.State.SapLevel);
        Assert.Equal(7, run.Sim.State.LastRewardedWave);
    }

    // ------------------------------------------------ TC-05 (AC 5): thief

    [Fact]
    public void Wave8_ThiefStealFleeLeak()
    {
        var run = MakeRun();
        long t0 = DriveToWave(run, 8, 12000);

        // Mature Bulb ["lure"] on root node [12,7] — thief steal target.
        // (Lure is not a projectile organ → the bulb never fires → zero kills.)
        PlantBulb(run.Sim, new Vec2i(12, 7), new[] { "lure" }, growthStage: 2);

        for (int t = 1; t <= 850; t++)
        {
            run.Sim.Advance(TickClock.Dt);
            long dt = run.Sim.Tick - t0;
            if (dt == 106)
            {
                // Thief 1: spawn T0+1, vent_north [12,0], 4.0 t/s (15 ticks/
                // tile) → [12,7] at T0+106: steals slot 0 ("lure"), starts
                // fleeing from the steal tile. (Enemy Ids are cumulative
                // across waves — pin by spawn order, not Id == 1.)
                var thief = run.Sim.State.Enemies.First(e => e.TypeId == "spore_thief");
                Assert.Equal("spore_thief", thief.TypeId);
                Assert.Equal(new Vec2i(12, 7), thief.Tile);
                Assert.Equal("lure", thief.CarriedSample);
                Assert.True(thief.Fleeing);
                Assert.Equal(new Vec2i(12, 7), thief.FleeFromTile);
                var organism = run.Sim.State.Organisms.First(o => o.Tile == new Vec2i(12, 7));
                Assert.Empty(organism.OrganSlots);
            }
            if (dt == 121)
            {
                // Flee step [12,7] → [13,7] (three-way d2 tie → +X first);
                // distance 2 > steal-tile distance 1 → flee clears.
                var thief = run.Sim.State.Enemies.First(e => e.TypeId == "spore_thief");
                Assert.Equal(new Vec2i(13, 7), thief.Tile);
                Assert.False(thief.Fleeing);
            }
            if (dt == 151)
            {
                // Thieves 1+2 leaked (thief 1: march back [12,7] T0+136 →
                // [12,8] T0+151; thief 2: spawn T0+31, empty slots, leak T0+151).
                Assert.Equal(96, run.Sim.State.SapLevel);
            }
            if (dt == 211)
            {
                // All four thieves leaked (thieves 3/4 leak T0+181/T0+211).
                Assert.Equal(92, run.Sim.State.SapLevel);
            }
        }

        // Wave-8 park: thieves 8 + cinderlings 16 + husks 18 = drain 42.
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(8, run.Sim.State.Wave);
        Assert.Equal(8, run.Sim.State.LastRewardedWave);
        Assert.Equal(58, run.Sim.State.SapLevel);
        // Negative: leak-only → nothing reaches the rack, no first kills,
        // leaked carries are lost.
        Assert.Equal(new[] { "thorn", "lure" }, run.Sim.State.Samples.Items);
        Assert.Empty(run.Sim.State.FirstKilledTypes);
    }

    // -------------------------------------------------- TC-06 (AC 6): drops

    /// <summary>Drive a fresh wave-8 run to its park tick, planting a Mature
    /// ["thorn"] Bulb on root node [13,8] at the wave-8 arm (thorn rng 4
    /// Chebyshev covers row 8 x∈[9,17] and column 12 y∈[4,12]).</summary>
    private static (Bloomfall.Sim.Run run, long t0, long parkTick) Wave8WithThornBulb()
    {
        var run = MakeRun();
        long t0 = DriveToWave(run, 8, 12000);
        PlantBulb(run.Sim, new Vec2i(13, 8), new[] { "thorn" }, growthStage: 2);
        long parkTick = -1;
        for (int t = 1; t <= 3000; t++)
        {
            run.Sim.Advance(TickClock.Dt);
            if (run.Sim.State.Phase == RunPhase.Tending)
            {
                parkTick = run.Sim.Tick;
                break;
            }
        }
        Assert.True(parkTick > 0, "wave 8 never parked");
        return (run, t0, parkTick);
    }

    [Fact]
    public void Wave8_DropsKillDeterminism()
    {
        var (a, t0a, parkA) = Wave8WithThornBulb();

        // Thorn (rng 4 Chebyshev) covers row 8 x∈[9,17] AND column 12 y∈[4,12]:
        // thief 1 (descends column 12; no bulb on its path → no steal) is
        // killed first at T0+114 → first-kill primary "lure" lands; the first
        // cinderling kill (T0+334) then guarantees "thorn". Rack: run-start
        // [thorn, lure] + thief "lure" + cinderling "thorn". Repeat cinderling
        // kills may append "lash" (25% drops stream).
        Assert.Contains("spore_thief", a.Sim.State.FirstKilledTypes);
        Assert.Contains("cinderling", a.Sim.State.FirstKilledTypes);
        Assert.Equal(new[] { "thorn", "lure", "lure", "thorn" }, a.Sim.State.Samples.Items.Take(4));
        Assert.All(a.Sim.State.Samples.Items, item =>
            Assert.Contains(item, new[] { "thorn", "lure", "lash" }));
        Assert.True(a.Sim.State.Samples.Items.Count <= 6, "rack cap 6");
        // Husks always leak (armor 3 → 9/thorn hit, ~4 hits < 90 HP): thief 1
        // dies (saves 2), cinderling kills save 2 each → drain 42 − 2 − 2·k.
        Assert.InRange(a.Sim.State.SapLevel, 58, 74);

        // Identical seed, identical drive → byte-identical state at park
        // (AC 6 determinism + drops-stream discipline end-to-end).
        var (b, t0b, parkB) = Wave8WithThornBulb();
        Assert.Equal(t0a, t0b);
        Assert.Equal(parkA, parkB);
        string jsonA = JsonSerializer.Serialize(a.Sim.State);
        string jsonB = JsonSerializer.Serialize(b.Sim.State);
        Assert.Equal(jsonA, jsonB);
    }

    [Fact]
    public void RackCapOverflow_DirectResolveDrops()
    {
        var run = MakeRun();
        Assert.Equal(new[] { "thorn", "lure" }, run.Sim.State.Samples.Items);

        // First kill of each of the 6 MVP types → guaranteed primary, no draws.
        string[] types = { "cinderling", "husk", "ash_moth", "burrower", "corruptor", "spore_thief" };
        for (int i = 0; i < types.Length; i++)
            run.Sim.ResolveDrops(new Enemy { Id = i + 1, TypeId = types[i] });

        // Rack: run-start 2 + 6 guaranteed primaries = 8 acquisitions → cap 6
        // holds the first 6, 2 overflow × 5 compost.
        Assert.Equal(6, run.Sim.State.Samples.Items.Count);
        Assert.Equal(10, run.Sim.State.Compost.Amount);
        Assert.Equal(6, run.Sim.State.FirstKilledTypes.Count);
    }

    [Fact]
    public void Wave8_CheckpointCarryRestore()
    {
        var run = MakeRun();
        long t0 = DriveToWave(run, 8, 12000);
        // Mature ["lure"] bulb on the thief path ([12,7]) + Mature ["thorn"]
        // kill engine on root node [13,8] (matches TC-06a).
        PlantBulb(run.Sim, new Vec2i(12, 7), new[] { "lure" }, growthStage: 2);
        PlantBulb(run.Sim, new Vec2i(13, 8), new[] { "thorn" }, growthStage: 2);

        for (int t = 1; t <= 106; t++)
            run.Sim.Advance(TickClock.Dt);

        // Thief 1 stole "lure" at T0+106 and is carrying it (Ids are
        // cumulative across waves — pin by carry, not Id).
        var thief = run.Sim.State.Enemies.First(e => e.CarriedSample == "lure");
        Assert.Equal("spore_thief", thief.TypeId);

        string json = RunCheckpoint.CaptureJson(run);
        string hashBefore = RunCheckpoint.Hash(json);
        var preRack = run.Sim.State.Samples.Items.ToArray();
        var preFirstKilled = run.Sim.State.FirstKilledTypes.ToArray();
        string preCarry = thief.CarriedSample!;

        var restored = RunCheckpoint.Restore(json, GoldenDataDir);
        // Re-capture of the restored run hashes identically (19-prop v1
        // envelope incl. Samples/FirstKilledTypes + enemy carry state).
        Assert.Equal(hashBefore, RunCheckpoint.Hash(RunCheckpoint.CaptureJson(restored)));
        Assert.Equal(preRack, restored.Sim.State.Samples.Items.ToArray());
        Assert.Equal(preFirstKilled, restored.Sim.State.FirstKilledTypes.ToArray());
        var restoredThief = restored.Sim.State.Enemies.First(e => e.CarriedSample == "lure");
        Assert.Equal(preCarry, restoredThief.CarriedSample);
        Assert.Equal(new Vec2i(12, 7), restoredThief.FleeFromTile);
    }
}