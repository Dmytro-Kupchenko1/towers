using System.Text.Json;
using Bloomfall.Sim.Combat;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Pathing;
using Bloomfall.Sim.Waves;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// Throwaway QA probe (step 6b, M3a-004-soloist-minimal-boss): scripts the
/// golden wave-12 soloist fight and dumps RunState JSON / spawn logs /
/// stat dumps to PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/
/// (BACKLOG-005 harness not landed — probes are the state-dump tooling per
/// test-plan.md). Pure sim core; delete after step 6b.
/// </summary>
public class QaProbeM3a004
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");
    private static string GoldenPath => Path.Combine(GoldenDataDir, "maps", "heartwood.json");
    private static string EvidenceDir =>
        Path.Combine(RepoRoot(), "PROGRESS", "shared", "M3a-004-soloist-minimal-boss", "evidence");

    private static MapGrid GoldenGrid() => MapGridLoader.Load(GoldenPath);

    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    private static SimType ArmWave12Golden()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.State.Wave = 12;
        sim.State.WaveActiveSinceTick = sim.Tick; // dues are anchor-relative
        sim.BeginWave(); // Scouting → Combat
        return sim;
    }

    private static MapGrid SealedGoldenGrid()
    {
        MapGrid grid = GoldenGrid();
        for (int x = 11; x <= 13; x++)
            for (int y = 0; y <= 7; y++)
                grid.Blocked[x, y] = true;
        return grid;
    }

    private static EnemyStats SoloistStats() =>
        new(300, 25, 1.0f, "boss", false, 0, false, "", "", true, 60, 3);

    // TC-01: wave-12 spawn log + final state dump (AC 7 + AC 1 spawn).
    [Fact]
    public void QaProbe_TC01_Wave12SpawnLogAndStateDump()
    {
        SimType sim = ArmWave12Golden();
        var spawns = new List<(long Tick, string TypeId, Vec2i Tile, int Hp, int Leak, float Speed, string Movement, bool IsBoss)>();
        var seenIds = new HashSet<int>();
        for (int t = 1; t <= 970; t++)
        {
            sim.Advance(TickClock.Dt);
            foreach (Enemy e in sim.State.Enemies)
                if (seenIds.Add(e.Id))
                    spawns.Add((sim.Tick, e.TypeId, e.Tile, e.Hp, e.LeakDamage,
                        e.SpeedTilesPerSec, e.Movement, e.IsBoss));
        }

        Directory.CreateDirectory(EvidenceDir);
        File.WriteAllLines(Path.Combine(EvidenceDir, "TC-01.spawn-log.txt"),
            spawns.ConvertAll(s => $"tick={s.Tick}\ttype={s.TypeId}\ttile=[{s.Tile.X},{s.Tile.Y}]\thp={s.Hp}\tleak={s.Leak}\tspeed={s.Speed}\tmovement={s.Movement}\tisBoss={s.IsBoss}"));
        File.WriteAllText(Path.Combine(EvidenceDir, "TC-01.state.json"),
            JsonSerializer.Serialize(sim.State, new JsonSerializerOptions { WriteIndented = true }));

        Assert.Equal(17, spawns.Count);
    }

    // TC-02: sealed-lane march tick/tile trace (AC 1 movement).
    [Fact]
    public void QaProbe_TC02_SealedLaneMarchTrace()
    {
        MapGrid grid = SealedGoldenGrid();
        SimType sim = new(seed: 7, grid);
        sim.BeginWave();
        sim.Field.Recompute();
        sim.State.Wave = 1;
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(12, 0), new[] { new SpawnEntry("soloist", 0) }),
            }),
        });
        sim.EnemyStats = new Dictionary<string, EnemyStats> { ["soloist"] = SoloistStats() };

        var trace = new List<string>();
        Vec2i lastTile = new(-1, -1);
        for (int t = 1; t <= 481; t++)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Enemies.Count > 0)
            {
                Enemy e = sim.State.Enemies[0];
                trace.Add($"tick={sim.Tick}\ttile=[{e.Tile.X},{e.Tile.Y}]\tprogress={e.Progress:F4}");
            }
            else
            {
                trace.Add($"tick={sim.Tick}\tLEAKED\tsapLevel={sim.State.SapLevel}\tphase={sim.State.Phase}");
            }
        }

        Directory.CreateDirectory(EvidenceDir);
        File.WriteAllLines(Path.Combine(EvidenceDir, "TC-02.trace.txt"), trace);

        Assert.Equal(481, sim.Tick);
        Assert.Empty(sim.State.Enemies);
        Assert.Equal(75, sim.State.SapLevel);
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
    }

    // TC-03: golden data stat dump (AC 2).
    [Fact]
    public void QaProbe_TC03_EnemyStatDump()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234);
        IReadOnlyDictionary<string, EnemyStats> stats = run.Sim.EnemyStats;
        var lines = new List<string>();
        foreach (string id in new[] { "soloist", "cinderling", "husk", "ash_moth", "burrower", "corruptor", "spore_thief" })
        {
            EnemyStats s = stats[id];
            lines.Add($"{id}: hp={s.Hp} leak={s.LeakDamage} speed={s.SpeedTilesPerSec} movement={s.Movement} soilPoison={s.SoilPoison} armor={s.Armor} steals={s.StealsSlottedOrgan} primary={s.PrimarySample} secondary={s.SecondarySample} isBoss={s.IsBoss} deathCompost={s.DeathCompost} corpseMembers={s.CorpseMembers}");
        }
        Directory.CreateDirectory(EvidenceDir);
        File.WriteAllLines(Path.Combine(EvidenceDir, "TC-03.stats.txt"), lines);

        Assert.Equal(SoloistStats(), stats["soloist"]);
        foreach (string id in new[] { "cinderling", "husk", "ash_moth", "burrower", "corruptor", "spore_thief" })
        {
            Assert.False(stats[id].IsBoss);
            Assert.Equal(0, stats[id].DeathCompost);
            Assert.Equal(0, stats[id].CorpseMembers);
        }
    }

    // TC-08: death payout dump — compost before/after + pile list (AC 8).
    [Fact]
    public void QaProbe_TC08_DeathPayoutDump()
    {
        SimType sim = ArmWave12Golden();
        int compostBefore = sim.State.Compost.Amount;
        AdvanceTicks(sim, 1); // tick 1: soloist spawns [12,0] 300 HP
        Enemy boss = Assert.Single(sim.State.Enemies);
        Assert.Equal("soloist", boss.TypeId);
        boss.Hp = 0;
        AdvanceTicks(sim, 1); // tick 2: death sweep

        Directory.CreateDirectory(EvidenceDir);
        var dump = new
        {
            compostBefore,
            compostAfter = sim.State.Compost.Amount,
            compostDelta = sim.State.Compost.Amount - compostBefore,
            enemiesRemaining = sim.State.Enemies.Count,
            corpsePiles = sim.State.CorpsePiles.Select(p => new { tile = new { x = p.Tile.X, y = p.Tile.Y }, members = p.Members, ageSeconds = p.AgeSeconds }),
        };
        File.WriteAllText(Path.Combine(EvidenceDir, "TC-08.state.json"),
            JsonSerializer.Serialize(dump, new JsonSerializerOptions { WriteIndented = true }));

        Assert.Equal(60, sim.State.Compost.Amount - compostBefore);
        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(12, 0), pile.Tile);
        Assert.Equal(3, pile.Members);
        Assert.Equal(0, pile.AgeSeconds);
    }

    // TC-09: full-clear Victory dump (AC 9).
    [Fact]
    public void QaProbe_TC09_VictoryDump()
    {
        SimType sim = ArmWave12Golden();
        sim.SapTricklePerSecond = 0;
        int sapBefore = sim.State.Sap.Amount;
        for (int t = 1; t <= 800; t++)
        {
            sim.Advance(TickClock.Dt);
            foreach (Enemy e in sim.State.Enemies)
                e.Hp = 0;
        }

        Directory.CreateDirectory(EvidenceDir);
        var dump = new
        {
            phase = sim.State.Phase.ToString(),
            wave = sim.State.Wave,
            lastRewardedWave = sim.State.LastRewardedWave,
            sapBefore,
            sapAfter = sim.State.Sap.Amount,
            sapLevel = sim.State.SapLevel,
            enemiesRemaining = sim.State.Enemies.Count,
        };
        File.WriteAllText(Path.Combine(EvidenceDir, "TC-09.state.json"),
            JsonSerializer.Serialize(dump, new JsonSerializerOptions { WriteIndented = true }));

        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        Assert.Equal(12, sim.State.Wave);
        Assert.Equal(12, sim.State.LastRewardedWave);
        Assert.Equal(sapBefore, sim.State.Sap.Amount);
        Assert.Equal(100, sim.State.SapLevel);
    }

    // TC-10: dual-run hash dump (AC 10).
    [Fact]
    public void QaProbe_TC10_DualRunHashDump()
    {
        Bloomfall.Sim.Run MakeRun()
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            run.Sim.State.Wave = 12;
            run.Sim.State.WaveActiveSinceTick = run.Sim.Tick;
            run.Sim.BeginWave();
            run.Sim.SapTricklePerSecond = 0;
            return run;
        }

        var a = MakeRun();
        var b = MakeRun();
        foreach (Bloomfall.Sim.Run run in new[] { a, b })
        {
            SimType sim = run.Sim;
            sim.State.Organisms.Add(new Organism { FrameId = "bulb", Tile = new Vec2i(12, 7), GrowthStage = 2, OrganSlots = new[] { "thorn" } });
            AdvanceTicks(sim, 1); // tick 1: spawn, t0 fires
            Enemy boss = Assert.Single(sim.State.Enemies);
            DamagePipeline.Apply(120, boss); // 300 → 180
            AdvanceTicks(sim, 1); // t1
            DamagePipeline.Apply(120, boss); // 180 → 60
            AdvanceTicks(sim, 1); // t2
            Assert.Equal(3, boss.RewritesFired);
            boss.Hp = 0;
            AdvanceTicks(sim, 1); // death sweep
        }

        string hashA = RunCheckpoint.Hash(RunCheckpoint.CaptureJson(a));
        string hashB = RunCheckpoint.Hash(RunCheckpoint.CaptureJson(b));
        Directory.CreateDirectory(EvidenceDir);
        File.WriteAllLines(Path.Combine(EvidenceDir, "TC-10.hash.txt"), new[]
        {
            $"runA tick={a.Sim.Tick} hash={hashA}",
            $"runB tick={b.Sim.Tick} hash={hashB}",
            $"stateJsonIdentical={JsonSerializer.Serialize(a.Sim.State) == JsonSerializer.Serialize(b.Sim.State)}",
        });

        Assert.Equal(hashA, hashB);
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }
}