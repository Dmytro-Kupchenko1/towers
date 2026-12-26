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
/// Enemy march contract (M0-002, M1-005 re-tune): SpawnQueue due-tick
/// semantics, Ground movement accumulation (5.0 tiles/sec × 1/60 → exactly
/// 12 ticks/tile for the cinderling), leak rule, defeat transition, and data
/// wiring (Cycle 6+). The hand-built cycle-4/5/7 fixtures keep their own
/// 3.0 t/s / interval-30 pins (they pin the movement contract, not the
/// re-tuned data); the data-driven tests carry the M1-005 numbers.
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

        Assert.Single(queue.ReleaseDue(0));           // due 0 → released on tick 1 per pin
        Assert.Empty(queue.ReleaseDue(29));
        Assert.Single(queue.ReleaseDue(30));
        Assert.Empty(queue.ReleaseDue(31));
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

    /// <summary>Golden map + hand-built wave-1 queue (M1-005 re-tune: 6 ×
    /// cinderling, dues 0/240/…/1200, vent_north [12,0]) + inline Cinderling
    /// stats at the re-tuned 5.0 t/s (Cycle 6 replaces them with real data
    /// in the data-driven tests).</summary>
    private static SimType NewMarchSim()
    {
        SimType sim = new(seed: 7, GoldenGrid());
        sim.BeginWave(); // M3-001: Scouting is frozen — arm wave 1 into Combat
        sim.State.Wave = 1; // M2-003 Cycle 6: the script's active wave
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(
                    new Vec2i(12, 0),
                    Enumerable.Range(0, 6).Select(i => new SpawnEntry("cinderling", i * 240))),
            }),
        });
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["cinderling"] = new EnemyStats(Hp: 20, LeakDamage: 2, SpeedTilesPerSec: 5.0f),
        };
        return sim;
    }

    [Fact]
    public void UndefendedMarch_LeaksTwoSapPerCinderling()
    {
        SimType sim = NewMarchSim();
        Assert.Equal(100, sim.State.SapLevel); // initialized from Heartwood Sap Level

        // Tick 240 = second spawn's due tick; #1 leaked at tick 97 (spawn 1 +
        // 8 tiles × 12 ticks/tile at 5.0 t/s). One cinderling marching.
        AdvanceTicks(sim, 240);
        Assert.Equal(240, sim.Tick);
        Assert.Equal(98, sim.State.SapLevel);
        Assert.Single(sim.State.Enemies); // #2 marching; #1 leaked at 97

        // Tick 1296 = last spawn (tick 1200) + 96 → last leak.
        AdvanceTicks(sim, 1056);
        Assert.Equal(1296, sim.Tick);
        Assert.Equal(88, sim.State.SapLevel);     // 100 − 6 × 2
        Assert.Empty(sim.State.Enemies);
    }

    [Fact]
    public void Defeat_AtZeroSapLevel_StopsStepping()
    {
        // Evaluator note 1: low seeded SapLevel — wave 1 max damage (12) < 100.
        SimType sim = NewMarchSim();
        sim.State.SapLevel = 4;

        AdvanceTicks(sim, 97); // leak tick 97: 4 → 2
        Assert.Equal(2, sim.State.SapLevel);
        Assert.Equal(RunPhase.Combat, sim.Phase); // wave 1 still active (last leak at 1296)

        AdvanceTicks(sim, 239); // leak tick 336 (#2): 2 → 0 → Defeat
        Assert.Equal(0, sim.State.SapLevel);
        Assert.Equal(RunPhase.Defeat, sim.Phase);

        // Step returns early: positions frozen, no further leaks.
        var frozen = sim.State.Enemies.Select(e => (e.Id, e.Tile, e.Progress)).ToList();
        AdvanceTicks(sim, 60);
        Assert.Equal(RunPhase.Defeat, sim.Phase);
        Assert.Equal(0, sim.State.SapLevel);
        Assert.Equal(frozen, sim.State.Enemies.Select(e => (e.Id, e.Tile, e.Progress)).ToList());
    }

    // ------------------------------------------------------------- Cycle 6

    [Fact]
    public void Wave1_SpawnsSixCinderlingsOnPinnedSchedule()
    {
        // Run(seed) must wire map + enemies.json + waves/heartwood.json. Wave 1
        // is pre-armed by the ctor; BeginWave flips Scouting → Combat (M3-001).
        var run = new Run(seed: 1234);
        run.Sim.BeginWave();

        AdvanceTicks(run.Sim, 1); // tick 1: due-0 entry releases, first spawn
        Assert.Single(run.Sim.State.Enemies);
        Enemy first = run.Sim.State.Enemies[0];
        Assert.Equal("cinderling", first.TypeId);
        Assert.Equal(20, first.Hp);
        Assert.Equal(2, first.LeakDamage);
        Assert.Equal(5.0f, first.SpeedTilesPerSec); // M1-005 re-tune: 3.0 → 5.0
        Assert.Equal(new Vec2i(12, 0), first.Tile); // vent_north

        // Tick 240: second spawn (due 240, M1-005 interval); #1 leaked at
        // tick 97 (spawn 1 + 8 tiles × 12 ticks/tile).
        AdvanceTicks(run.Sim, 239);
        Assert.Equal(240, run.Sim.Tick);
        Assert.Single(run.Sim.State.Enemies);

        // Tick 1200: sixth spawn (due 1200); #5 leaked at tick 1056.
        AdvanceTicks(run.Sim, 960);
        Assert.Equal(1200, run.Sim.Tick);
        Assert.Single(run.Sim.State.Enemies);

        // Tick 1296: #6 leaks (spawn 1200 + 96) — wave fully consumed.
        AdvanceTicks(run.Sim, 96);
        Assert.Equal(1296, run.Sim.Tick);
        Assert.Empty(run.Sim.State.Enemies);
        Assert.Equal(88, run.Sim.State.SapLevel); // 100 − 6 × 2
    }

    [Fact]
    public void CinderlingStats_AndWave1Data_Shape()
    {
        // AC 8: data traceability — additive fields, top-level keys kept.
        string enemiesPath = Path.Combine(RepoRoot(), "data", "enemies.json");
        string wavesPath = Path.Combine(RepoRoot(), "data", "waves", "heartwood.json");

        using JsonDocument enemies = JsonDocument.Parse(File.ReadAllText(enemiesPath));
        Assert.True(enemies.RootElement.TryGetProperty("enemies", out JsonElement roster));
        JsonElement cinderling = roster.EnumerateArray().First(e =>
            e.GetProperty("id").GetString() == "cinderling");
        Assert.Equal(20, cinderling.GetProperty("hp").GetInt32());
        Assert.Equal(2, cinderling.GetProperty("leak_damage").GetInt32());
        Assert.Equal(5.0, cinderling.GetProperty("speed_tiles_per_sec").GetDouble()); // M1-005
        Assert.Equal("ground", cinderling.GetProperty("movement").GetString());

        using JsonDocument waves = JsonDocument.Parse(File.ReadAllText(wavesPath));
        Assert.True(waves.RootElement.TryGetProperty("waves", out JsonElement waveList));
        JsonElement wave1 = waveList.EnumerateArray().First(w => w.GetProperty("wave").GetInt32() == 1);
        Assert.Equal("vent_north", wave1.GetProperty("vent").GetString());
        Assert.Equal(240, wave1.GetProperty("spawn_interval_ticks").GetInt32()); // M1-005
        JsonElement composition = wave1.GetProperty("composition");
        Assert.Equal(1, composition.GetArrayLength());
        Assert.Equal("cinderling", composition[0].GetProperty("enemy").GetString());
        Assert.Equal(6, composition[0].GetProperty("count").GetInt32());
    }

    // ------------------------------------------------------------- Cycle 7

    [Fact]
    public void SealedColumn_March_BeelinesDownColumnThroughWall()
    {
        // Seal columns 11–13, rows 0–7: vent_north [12,0] sits inside the
        // wall; Heartwood [12,8] is below it. BFS never enters blocked tiles.
        MapGrid grid = GoldenGrid();
        for (int x = 11; x <= 13; x++)
            for (int y = 0; y <= 7; y++)
                grid.Blocked[x, y] = true;

        SimType sim = new(seed: 7, grid);
        sim.BeginWave(); // M3-001: Scouting is frozen — arm wave 1 into Combat
        sim.Field.Recompute(); // manual trigger (plan pin)

        // Vent tile unreachable: sentinel distance, rerouted via beeline.
        Assert.Equal(FlowField.Unreachable, sim.Field.Distance(new Vec2i(12, 0)));
        Assert.False(sim.Field.IsReachable(new Vec2i(12, 0)));

        // Wave 1, vent_north, 6 × cinderling, interval 30 (cycle-5 pins).
        sim.State.Wave = 1; // M2-003 Cycle 6: the script's active wave
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(
                    new Vec2i(12, 0),
                    Enumerable.Range(0, 6).Select(i => new SpawnEntry("cinderling", i * 30))),
            }),
        });
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["cinderling"] = new EnemyStats(Hp: 20, LeakDamage: 2, SpeedTilesPerSec: 3.0f),
        };

        // Beeline straight down column 12: first tile crossing at tick 20,
        // landing on sealed tile [12,1] — the march walks through the wall.
        AdvanceTicks(sim, 20);
        Assert.Equal(new Vec2i(12, 1), sim.State.Enemies[0].Tile);

        // Same leak pins as the open march: 8 tiles × 20 ticks/tile.
        AdvanceTicks(sim, 140); // tick 160: first leak
        Assert.Equal(98, sim.State.SapLevel);
        Assert.Equal(5, sim.State.Enemies.Count);

        AdvanceTicks(sim, 149); // tick 309: last leak
        Assert.Equal(309, sim.Tick);
        Assert.Equal(88, sim.State.SapLevel);
        Assert.Empty(sim.State.Enemies);
    }

    // ------------------------------------------------------------- Cycle 8

    [Fact]
    public void SameSeed_IdenticalMarchState()
    {
        // Determinism contract (ARCHITECTURE §1.3) over a full wave-1 march:
        // same seed + same inputs → identical Tick/Phase/SapLevel and
        // per-enemy state (order-insensitive by Id).
        var a = new Run(seed: 12345);
        var b = new Run(seed: 12345);
        a.Sim.BeginWave(); // M3-001: flip Scouting → Combat so the march runs
        b.Sim.BeginWave();

        for (int i = 0; i < 200; i++)
        {
            a.Sim.Advance(TickClock.Dt);
            b.Sim.Advance(TickClock.Dt);
        }

        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(a.Sim.State.Phase, b.Sim.State.Phase);
        Assert.Equal(a.Sim.State.SapLevel, b.Sim.State.SapLevel);
        Assert.Equal(a.Sim.State.Enemies.Count, b.Sim.State.Enemies.Count);

        var byIdA = a.Sim.State.Enemies.ToDictionary(e => e.Id);
        var byIdB = b.Sim.State.Enemies.ToDictionary(e => e.Id);
        Assert.Equal(byIdA.Keys.OrderBy(k => k), byIdB.Keys.OrderBy(k => k));
        foreach ((int id, Enemy enemy) in byIdA)
        {
            Enemy other = byIdB[id];
            Assert.Equal(enemy.TypeId, other.TypeId);
            Assert.Equal(enemy.Hp, other.Hp);
            Assert.Equal(enemy.LeakDamage, other.LeakDamage);
            Assert.Equal(enemy.SpeedTilesPerSec, other.SpeedTilesPerSec);
            Assert.Equal(enemy.Tile, other.Tile);
            Assert.Equal(enemy.Progress, other.Progress);
        }
    }
}