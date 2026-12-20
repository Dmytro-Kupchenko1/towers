using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Pathing;
using Bloomfall.Sim.Waves;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// Enemy march contract (M0-002): SpawnQueue due-tick semantics, Ground
/// movement accumulation (3.0 tiles/sec × 1/60 → exactly 20 ticks/tile),
/// leak rule, defeat transition, and data wiring (Cycle 6+).
/// </summary>
public class EnemyMarchTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenPath => Path.Combine(RepoRoot(), "data", "maps", "heartwood.json");

    /// <summary>Float-exact tick driving (impl-plan pinned convention).</summary>
    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    private static MapGrid GoldenGrid() => MapGridLoader.Load(GoldenPath);

    // ------------------------------------------------------------- Cycle 4

    [Fact]
    public void SpawnQueue_ReleasesOnPinnedDueTicks()
    {
        // Pinned convention: dues are 0-indexed (0, 30); ReleaseDue releases
        // entries with DueTick <= tick, each entry exactly once.
        SpawnQueue queue = new(
            new Vec2i(12, 0),
            new[] { new SpawnEntry("cinderling", 0), new SpawnEntry("cinderling", 30) });

        Assert.Equal(1, queue.ReleaseDue(0).Count);   // due 0 → released on tick 1 per pin
        Assert.Equal(0, queue.ReleaseDue(29).Count);
        Assert.Equal(1, queue.ReleaseDue(30).Count);
        Assert.Equal(0, queue.ReleaseDue(31).Count);
        Assert.Equal(new Vec2i(12, 0), queue.VentTile);
    }

    [Fact]
    public void GroundMovement_FollowsGradient_AndAccumulatesTwentyTicksPerTile()
    {
        // Open 13×9 grid, Heartwood [12,8]; enemy starts at vent-like [12,0].
        MapGrid grid = new(13, 9, Array.Empty<RootNode>(), Array.Empty<Vent>(),
            Array.Empty<Lane>(), new Heartwood(new Vec2i(12, 8), 100),
            Array.Empty<BranchLatticeSegment>());
        FlowField field = new(grid);
        field.Recompute();

        var enemy = new Enemy
        {
            Id = 1,
            TypeId = "cinderling",
            Hp = 20,
            LeakDamage = 2,
            SpeedTilesPerSec = 3.0f,
            Tile = new Vec2i(12, 0),
        };
        var movement = new GroundMovement();
        Vec2i goal = new(12, 8);

        void Step()
        {
            enemy.Progress += enemy.SpeedTilesPerSec * TickClock.Dt;
            while (enemy.Progress >= 1.0f)
            {
                enemy.Progress -= 1.0f;
                enemy.Tile = movement.NextTile(enemy, field, goal);
            }
        }

        for (int i = 0; i < 19; i++)
            Step();
        // 19 × 0.050000004 = 0.95 < 1 → tile unchanged.
        Assert.Equal(new Vec2i(12, 0), enemy.Tile);

        Step();
        // 20th tick crosses 1.0 → exactly 1 tile toward the Heartwood (straight down).
        Assert.Equal(new Vec2i(12, 1), enemy.Tile);
        Assert.True(enemy.Progress < 1.0f);
    }

    // ------------------------------------------------------------- Cycle 5

    /// <summary>Golden map + hand-built wave-1 queue (6 × cinderling, dues
    /// 0/30/…/150, vent_north [12,0]) + inline Cinderling stats (Cycle 6
    /// replaces them with real data).</summary>
    private static SimType NewMarchSim()
    {
        SimType sim = new(seed: 7, GoldenGrid());
        sim.Spawns = new SpawnQueue(
            new Vec2i(12, 0),
            Enumerable.Range(0, 6).Select(i => new SpawnEntry("cinderling", i * 30)));
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["cinderling"] = new EnemyStats(Hp: 20, LeakDamage: 2, SpeedTilesPerSec: 3.0f),
        };
        return sim;
    }

    [Fact]
    public void UndefendedMarch_LeaksTwoSapPerCinderling()
    {
        SimType sim = NewMarchSim();
        Assert.Equal(100, sim.State.SapLevel); // initialized from Heartwood Sap Level

        // Tick 160 = first spawn (tick 1) + 8 tiles × 20 ticks/tile → first leak.
        AdvanceTicks(sim, 160);
        Assert.Equal(160, sim.Tick);
        Assert.Equal(98, sim.State.SapLevel);
        Assert.Equal(5, sim.State.Enemies.Count); // 6 spawned by tick 150, 1 consumed

        // Tick 309 = last spawn (tick 150) + 159 → last leak.
        AdvanceTicks(sim, 149);
        Assert.Equal(309, sim.Tick);
        Assert.Equal(88, sim.State.SapLevel);     // 100 − 6 × 2
        Assert.Empty(sim.State.Enemies);
    }

    [Fact]
    public void Defeat_AtZeroSapLevel_StopsStepping()
    {
        // Evaluator note 1: low seeded SapLevel — wave 1 max damage (12) < 100.
        SimType sim = NewMarchSim();
        sim.State.SapLevel = 4;

        AdvanceTicks(sim, 160); // leak tick 160: 4 → 2
        Assert.Equal(2, sim.State.SapLevel);
        Assert.Equal(RunPhase.Scouting, sim.Phase);

        AdvanceTicks(sim, 29);  // leak tick 189: 2 → 0 → Defeat
        Assert.Equal(0, sim.State.SapLevel);
        Assert.Equal(RunPhase.Defeat, sim.Phase);

        // Step returns early: positions frozen, no further leaks.
        var frozen = sim.State.Enemies.Select(e => (e.Id, e.Tile, e.Progress)).ToList();
        AdvanceTicks(sim, 60);
        Assert.Equal(RunPhase.Defeat, sim.Phase);
        Assert.Equal(0, sim.State.SapLevel);
        Assert.Equal(frozen, sim.State.Enemies.Select(e => (e.Id, e.Tile, e.Progress)).ToList());
    }
}