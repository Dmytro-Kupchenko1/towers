using System.Collections.Generic;
using System.Text.Json;
using Bloomfall.Sim.Boss;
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
/// M3a-004 soloist minimal boss (ACs 1–2): boss movement dispatch (axis-rule
/// beeline, X wins ties, delta-zero current tile, ignores Blocked), due-0
/// spawn marching the sealed north lane to the Heartwood, golden-data boss
/// flags (IsBoss / DeathCompost 60 / CorpseMembers 3 — soloist only), and
/// ground-organ targeting eligibility for `Movement == "boss"`.
/// Cycle 2 (ACs 3–6): copy thresholds (standard {300,180,60} / Enraged
/// {120,90,60,30}, each fires once when Hp ≤ threshold unfired, order-
/// independent burst crossing), highest-DPS organ scan (A.9: raw dmg × rate,
/// ties → scan order), and the copy projectile (pooled shot from the soloist
/// tile at the nearest organism, TargetEnemyId 0 sentinel, fizzle on arrival
/// — no organism HP, GDD C.1). Golden-map fixtures follow the EnemyBehaviorTests
/// sealed-lane pattern (columns 11–13, rows 0–7 sealed; Heartwood [12,8];
/// vent_north [12,0]).
/// Cycle 3 (ACs 8–9): death payout — soloist death pays exactly +60 Compost
/// (death_compost) and seeds a Members-3 giant pile (corpse_members, direct
/// seed — not a Members-1 solo record) at the death tile via the Id-order
/// sweep; non-boss regression pin (cinderling solo pile + no compost); and
/// wave-12 terminality — soloist + all 16 escorts killed → Victory with no
/// sap reward (wave 12 absent from WaveSapRewards), LastRewardedWave 12.
/// Cycle 4 (ACs 7, 10): determinism + serializability — a full soloist fight
/// draws ZERO RNG (main + all five §3.14 stream positions bit-identical; no
/// `soloist-copy` stream exists), two same-seed runs with an identical
/// wave-12 fight script hash identically, a mid-fight checkpoint (boss with
/// CopiedOrganId + RewritesFired ≥ 1 + in-flight copy shot) round-trips
/// bit-identically (boss fields ride RunState.Enemies wholesale — no RunState
/// property added), and the wave-12 escort table is pinned (soloist due 0 +
/// 2×8 cinderlings at dues 300/540 with the cinderling stat block).
/// </summary>
// Risk-3 gate (M3a-004 impl-plan): RunModifiers members are STATIC
// (Waves/RunModifiers.cs) — the Enraged-Soloist tests mutate them, so this
// class shares ONE xunit collection with DreamTests (whose
// RunModifiers_Defaults asserts the D4 defaults) to keep them sequential
// under class-level parallelism. The per-test try/finally reset discipline
// stays as belt-and-suspenders.
[Collection("RunModifiersStatics")]
public class SoloistTests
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

    private static MapGrid GoldenGrid() => MapGridLoader.Load(GoldenPath);

    /// <summary>Float-exact tick driving (impl-plan pinned convention).</summary>
    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Seal columns 11–13, rows 0–7 (EnemyBehaviorTests sealed-lane
    /// pattern): vent_north [12,0] sits inside the wall, Heartwood [12,8]
    /// below it; BFS never enters the wall.</summary>
    private static MapGrid SealedGoldenGrid()
    {
        MapGrid grid = GoldenGrid();
        for (int x = 11; x <= 13; x++)
            for (int y = 0; y <= 7; y++)
                grid.Blocked[x, y] = true;
        return grid;
    }

    /// <summary>The pinned soloist stat block (M3a-004 Cycle 1): 300 HP /
    /// leak 25 / 1.0 t/s, boss movement, IsBoss + death_compost 60 +
    /// corpse_members 3; no soil poison, no armor, no steal, no samples.</summary>
    private static EnemyStats SoloistStats() =>
        new(300, 25, 1.0f, "boss", false, 0, false, "", "", true, 60, 3);

    // ------------------------------------------------------------- AC 1: boss movement

    [Fact]
    public void BossMovement_BeelinesAxisRule_XWinsTies()
    {
        // M3a-004 Cycle 1 (AC 1, pinned decision 1): BossMovement = the
        // FlyingMovement math verbatim — larger |delta| axis first, X wins
        // ties, delta-zero returns the current tile. Integer math only.
        var movement = new BossMovement();
        FlowField field = new(new MapGrid(13, 9, System.Array.Empty<RootNode>(),
            System.Array.Empty<Vent>(), System.Array.Empty<Lane>(),
            new Heartwood(new Vec2i(12, 8), 100), System.Array.Empty<BranchLatticeSegment>()));
        var enemy = new Enemy { Id = 1, TypeId = "soloist", Tile = new Vec2i(0, 0) };

        // X dominant (|Δx| 10 ≥ |Δy| 4) → +X step.
        Assert.Equal(new Vec2i(1, 0), movement.NextTile(enemy, field, new Vec2i(10, 4)));
        // Y dominant: tile (0,5), goal (4,0) → delta (4,−5), |Δy| 5 > |Δx| 4
        // and Δy negative → −Y step toward the goal.
        enemy.Tile = new Vec2i(0, 5);
        Assert.Equal(new Vec2i(0, 4), movement.NextTile(enemy, field, new Vec2i(4, 0)));
        // Delta zero → stay put (no phantom step); tile must equal the goal.
        enemy.Tile = new Vec2i(0, 0);
        Assert.Equal(new Vec2i(0, 0), movement.NextTile(enemy, field, new Vec2i(0, 0)));
        // Exact tie (|dx| == |dy| == 2) → X wins (same pin as FlyingMovement).
        enemy.Tile = new Vec2i(4, 4);
        Assert.Equal(new Vec2i(5, 4), movement.NextTile(enemy, field, new Vec2i(6, 6)));

        // Sealed grid: the beeline tile comes back regardless of Blocked —
        // [12,3] → goal Heartwood [12,8] is a straight +Y step onto the
        // sealed row 4 tile.
        MapGrid grid = SealedGoldenGrid();
        FlowField sealedField = new(grid);
        var sealedEnemy = new Enemy { Id = 2, TypeId = "soloist", Tile = new Vec2i(12, 3) };
        Assert.True(grid.Blocked[12, 4], "fixture: row 4 must be sealed");
        Assert.Equal(new Vec2i(12, 4), movement.NextTile(sealedEnemy, sealedField, new Vec2i(12, 8)));
    }

    [Fact]
    public void Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood()
    {
        // M3a-004 Cycle 1 (AC 1): soloist due 0 spawns at wave-active + 1
        // (tick 1) at vent_north [12,0] — inside the sealed wall (flow-field
        // unreachable) — and marches 8 tiles straight down column 12 at
        // 1.0 t/s to the Heartwood [12,8], leaking for 25 SapLevel. Never
        // frozen, never soft-locked.
        MapGrid grid = SealedGoldenGrid();

        SimType sim = new(seed: 7, grid);
        sim.BeginWave(); // M3-001: Scouting is frozen — arm wave 1 into Combat
        sim.Field.Recompute(); // manual trigger (plan pin)
        Assert.Equal(FlowField.Unreachable, sim.Field.Distance(new Vec2i(12, 0)));

        // Single soloist, due 0 → spawns tick 1 at vent_north [12,0].
        sim.State.Wave = 1;
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(12, 0), new[] { new SpawnEntry("soloist", 0) }),
            }),
        });
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["soloist"] = SoloistStats(),
        };

        // Spawn: wave activates at tick 0, due 0 releases on tick 1.
        AdvanceTicks(sim, 1);
        Assert.Equal(1, sim.Tick);
        Assert.Single(sim.State.Enemies);
        Assert.Equal("soloist", sim.State.Enemies[0].TypeId);
        Assert.Equal(new Vec2i(12, 0), sim.State.Enemies[0].Tile);

        // 1.0 t/s → 1/60 tile per tick. Float accumulation (float(1/60) ≈
        // 0.016666668, 60 sequential additions land ~0.99999994 < 1) puts
        // the crossings at ticks 61, 121, 181, 241, 301, 361, 421, 481 —
        // one tile crossing every 60 ticks. dx = 0 for the whole run →
        // every transition is a straight +Y step through the sealed wall.
        AdvanceTicks(sim, 60); // tick 61: 1st crossing
        Assert.Equal(new Vec2i(12, 1), sim.State.Enemies[0].Tile);

        AdvanceTicks(sim, 120); // tick 181: 3rd crossing — still marching
        Assert.Equal(new Vec2i(12, 3), sim.State.Enemies[0].Tile);

        AdvanceTicks(sim, 240); // tick 421: 7th crossing — never frozen
        Assert.Single(sim.State.Enemies);
        Assert.Equal(new Vec2i(12, 7), sim.State.Enemies[0].Tile);

        // Tick 481: 8th crossing → Heartwood [12,8] → leak (Sap Level
        // 100 − 25 = 75). The inline script's wave 1 is terminal (no wave 2)
        // → Victory park; never soft-locked.
        AdvanceTicks(sim, 60);
        Assert.Equal(481, sim.Tick);
        Assert.Empty(sim.State.Enemies);
        Assert.Equal(75, sim.State.SapLevel);
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
    }

    // ------------------------------------------------------------- AC 2: boss flags

    [Fact]
    public void Soloist_GoldenData_BossFlagsPinned()
    {
        // M3a-004 Cycle 1 (AC 2): golden data/enemies.json soloist carries
        // movement "boss" + boss: true + death_compost 60 + corpse_members 3
        // (M3a-004 tuning pins); every other MVP enemy is a plain non-boss.
        var run = new Bloomfall.Sim.Run(seed: 1234);
        IReadOnlyDictionary<string, EnemyStats> stats = run.Sim.EnemyStats;

        Assert.True(stats.ContainsKey("soloist"), "soloist stats missing");
        Assert.Equal(SoloistStats(), stats["soloist"]);
        Assert.Equal("boss", stats["soloist"].Movement);
        Assert.True(stats["soloist"].IsBoss);
        Assert.Equal(60, stats["soloist"].DeathCompost);
        Assert.Equal(3, stats["soloist"].CorpseMembers);

        // The six MVP enemies stay non-boss with zero corpse/compost payout.
        foreach (string id in new[] { "cinderling", "husk", "ash_moth", "burrower", "corruptor", "spore_thief" })
        {
            Assert.True(stats.ContainsKey(id), $"{id} stats missing");
            Assert.False(stats[id].IsBoss, $"{id} must not be a boss");
            Assert.Equal(0, stats[id].DeathCompost);
            Assert.Equal(0, stats[id].CorpseMembers);
        }
    }

    [Fact]
    public void BossMovement_TargetedByGroundOrgans()
    {
        // M3a-004 Cycle 1 (AC 2, pinned decision 2): `Movement == "boss"` is
        // always eligible — a boss is a ground-walker (ARCHITECTURE Appendix
        // B arena rule). Thorn organism at [12,7] (rng 4, data/organs.json)
        // targets the soloist marching at [12,4] (Chebyshev distance 3 ≤ 4).
        EnemyStats soloistStats = SoloistStats();
        Enemy boss = new()
        {
            Id = 1,
            TypeId = "soloist",
            Movement = "boss",
            Tile = new Vec2i(12, 4),
            Hp = 300,
        };
        Enemy? target = Targeting.SelectTarget(new Vec2i(12, 7), 4, new[] { boss },
            _ => soloistStats, hitsAir: false);
        Assert.NotNull(target);
        Assert.Equal("soloist", target!.TypeId);

        // Pinned decision 2 negatives: burrower stays ineligible (TODO M4);
        // flying still requires hits_air (M3-004 AC 7).
        Enemy burrower = new() { Id = 2, TypeId = "burrower", Movement = "burrower", Tile = new Vec2i(12, 4) };
        Assert.Null(Targeting.SelectTarget(new Vec2i(12, 7), 4, new[] { burrower }, _ => soloistStats));
        Enemy moth = new() { Id = 3, TypeId = "ash_moth", Movement = "flying", Tile = new Vec2i(12, 4) };
        Assert.Null(Targeting.SelectTarget(new Vec2i(12, 7), 4, new[] { moth }, _ => soloistStats));
    }

    // ------------------------------------------------- Cycle 2: ACs 3–6 (soloist copy)

    /// <summary>Isolated combat run on golden data (CombatTests pattern): no
    /// wave script, no sap trickle — hand-placed enemies/organisms only. The
    /// golden organs.json catalog is wired (thorn = 12 dmg / 1.0 rate / rng 4
    /// / projectile_speed 10; lash/spit/hum statless).</summary>
    private static SimType IsolatedGoldenSim()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.State.Phase = RunPhase.Combat;
        sim.Script = null;
        sim.SapTricklePerSecond = 0;
        return sim;
    }

    /// <summary>Wave-1 spawn harness (cycle-1 pattern, golden data): soloist
    /// due 0 spawns at vent_north [12,0] on tick 1 with the golden enemy
    /// stats (300 HP / leak 25 / 1.0 t/s / boss). The spawn step runs before
    /// CombatStep in the same Step — the 100% threshold fires on the spawn
    /// tick (AC 3 pin).</summary>
    private static SimType SpawnSoloistHarness()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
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
        return sim;
    }

    /// <summary>D4 RunModifiers defaults (DreamTests reset idiom): fraction
    /// 0 (standard → full HP), rewrite count 3, Enraged false. Statics leak
    /// in-process — reset before AND after every soloist-modifier test.</summary>
    private static void ResetSoloistModifiers()
    {
        RunModifiers.SoloistStartHpFraction = 0.0;
        RunModifiers.SoloistRewriteCount = 3;
        RunModifiers.EnragedSoloist = false;
    }

    /// <summary>Hand-placed stationary soloist boss (speed 0 → never marches,
    /// never leaks): the threshold-crossing workhorse for the copy tests.</summary>
    private static Enemy PlacedSoloistBoss(SimType sim, Vec2i tile, int hp)
    {
        var boss = new Enemy
        {
            Id = 1,
            TypeId = "soloist",
            Movement = "boss",
            IsBoss = true,
            Hp = hp,
            LeakDamage = 25,
            SpeedTilesPerSec = 0f,
            Tile = tile,
            Progress = 0f,
        };
        sim.State.Enemies.Add(boss);
        return boss;
    }

    /// <summary>Mature thorn organism planted directly on the state list
    /// (CorpseDecayTests pattern — bypasses Root Node validation; Cooldown 0
    /// stays below the fire period for the first ~60 ticks, so no organism
    /// shots interfere with the hand-controlled boss HP).</summary>
    private static Organism PlacedThornOrganism(SimType sim, Vec2i tile, string[] slots)
    {
        var organism = new Organism
        {
            FrameId = "bulb",
            Tile = tile,
            GrowthStage = 2,
            OrganSlots = slots,
        };
        sim.State.Organisms.Add(organism);
        return organism;
    }

    [Fact]
    public void Thresholds_Standard_FireOnceAt300_180_60()
    {
        // M3a-004 Cycle 2 (AC 3, AC 6, pinned decision 6): standard
        // RunModifiers (fraction 0 → full 300 HP per Risk-7 reading, count 3)
        // pin thresholds {maxHp, maxHp*3/5, maxHp/5} = {300, 180, 60} as
        // INTEGER math. Spawn tick: the soloist spawns at 300 HP and the
        // spawn step runs before CombatStep in the same Step → threshold t0
        // (300) fires on the spawn tick (RewritesFired 1, CopiedOrganId set).
        // Damage to ≤ 180 fires t1, ≤ 60 fires t2; further ticks at Hp ≤ 60
        // add no fires (each threshold exactly once); a third burst below 60
        // still caps at 3.
        try
        {
            ResetSoloistModifiers(); // D4 defaults — statics leak in-process

            SimType sim = SpawnSoloistHarness();
            // Thorn at [12,7] (Chebyshev 7 from [12,0] > rng 4 → never fires
            // at the marching soloist within these ticks; the DPS scan reads
            // slots regardless of range — decision 7).
            PlacedThornOrganism(sim, new Vec2i(12, 7), new[] { "thorn" });

            // Pure helpers pin the integer threshold math.
            Assert.Equal(new[] { 300, 180, 60 },
                Soloist.ThresholdHpPoints(300, sim.State.Modifiers));
            Assert.Equal(300, Soloist.StartHp(300, sim.State.Modifiers)); // fraction 0 → full HP

            // Spawn tick 1: 300 HP spawn + t0 (300) fires on the spawn tick.
            AdvanceTicks(sim, 1);
            Assert.Equal(1, sim.Tick);
            Assert.Single(sim.State.Enemies);
            Enemy boss = sim.State.Enemies[0];
            Assert.Equal("soloist", boss.TypeId);
            Assert.True(boss.IsBoss, "spawn hook must copy stats.IsBoss onto the enemy");
            Assert.Equal(300, boss.Hp);
            Assert.Equal(1, boss.RewritesFired);
            Assert.Equal("thorn", boss.CopiedOrganId);

            // Damage to ≤ 180 fires t1 (once).
            DamagePipeline.Apply(120, boss); // 300 → 180
            Assert.Equal(180, boss.Hp);
            AdvanceTicks(sim, 1);
            Assert.Equal(2, boss.RewritesFired);

            // Damage to ≤ 60 fires t2 (once).
            DamagePipeline.Apply(120, boss); // 180 → 60
            Assert.Equal(60, boss.Hp);
            AdvanceTicks(sim, 1);
            Assert.Equal(3, boss.RewritesFired);

            // Further ticks at Hp ≤ 60 add no fires (exactly once each).
            AdvanceTicks(sim, 5);
            Assert.Equal(3, boss.RewritesFired);
            Assert.Equal(60, boss.Hp);

            // A third burst below 60 still caps at 3.
            boss.Hp = 10;
            AdvanceTicks(sim, 1);
            Assert.Equal(3, boss.RewritesFired);
            Assert.Equal(10, boss.Hp);
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    [Fact]
    public void Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce()
    {
        // M3a-004 Cycle 2 (AC 3, pinned decision 6): one damage burst
        // 200 → 50 crosses BOTH 180 and 60 between combat ticks — the fire
        // loop (`i = RewritesFired; while i < count && Hp ≤ thresholds[i]`)
        // fires every crossed threshold exactly once in threshold order, no
        // order dependence: RewritesFired goes 1 → 3 in a single CombatStep.
        try
        {
            ResetSoloistModifiers();

            SimType sim = SpawnSoloistHarness();
            PlacedThornOrganism(sim, new Vec2i(12, 7), new[] { "thorn" });

            // Spawn tick: t0 (300) fires.
            AdvanceTicks(sim, 1);
            Enemy boss = Assert.Single(sim.State.Enemies);
            Assert.Equal(1, boss.RewritesFired);

            // One damage burst 200 → 50 (no tick between the two hits — a
            // single CombatStep pass sees Hp 50 and must fire both 180 and 60).
            DamagePipeline.Apply(100, boss); // 300 → 200
            DamagePipeline.Apply(150, boss); // 200 → 50
            Assert.Equal(50, boss.Hp);

            AdvanceTicks(sim, 1);
            Assert.Equal(3, boss.RewritesFired); // t1 AND t2, each exactly once
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    [Fact]
    public void Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_FourRewrites()
    {
        // M3a-004 Cycle 2 (AC 6, pinned decision 6): Enraged Soloist —
        // SoloistStartHpFraction 0.4, SoloistRewriteCount 4, EnragedSoloist
        // true. Spawn Hp == floor(0.4 × 300) = 120 ((int)(0.4 × 300 + 1e-9));
        // thresholds pin {120, 90, 60, 30} EXACTLY via integer math —
        // startHp = (int)(fraction × maxHp + 1e-9) = 120, step = startHp /
        // count = 120 / 4 = 30 (integer division), thresholds startHp − i×step
        // — catching the 0.3 × 300 = 89.99… float trap (integer 90 must fire).
        // Four rewrites fire at 120 (spawn) / 90 / 60 / 30.
        try
        {
            RunModifiers.SoloistStartHpFraction = 0.4;
            RunModifiers.SoloistRewriteCount = 4;
            RunModifiers.EnragedSoloist = true;

            SimType sim = SpawnSoloistHarness();
            PlacedThornOrganism(sim, new Vec2i(12, 7), new[] { "thorn" });

            // Pure helpers pin the Enraged integer math.
            Assert.Equal(120, Soloist.StartHp(300, sim.State.Modifiers));
            Assert.Equal(new[] { 120, 90, 60, 30 },
                Soloist.ThresholdHpPoints(300, sim.State.Modifiers));

            // Spawn tick: Hp == 120 and t0 (120) fires on the spawn tick.
            AdvanceTicks(sim, 1);
            Enemy boss = Assert.Single(sim.State.Enemies);
            Assert.Equal(120, boss.Hp);
            Assert.Equal(1, boss.RewritesFired);
            Assert.Equal("thorn", boss.CopiedOrganId);

            // 120 → 90 fires t1 — integer 90 (the float trap: a 89 threshold
            // from (int)(0.3 × 300) would NOT fire at exactly Hp 90).
            DamagePipeline.Apply(30, boss); // 120 → 90
            Assert.Equal(90, boss.Hp);
            AdvanceTicks(sim, 1);
            Assert.Equal(2, boss.RewritesFired);

            // 90 → 60 fires t2; 60 → 30 fires t3 — four rewrites total.
            DamagePipeline.Apply(30, boss); // 90 → 60
            AdvanceTicks(sim, 1);
            Assert.Equal(3, boss.RewritesFired);

            DamagePipeline.Apply(30, boss); // 60 → 30
            Assert.Equal(30, boss.Hp);
            AdvanceTicks(sim, 1);
            Assert.Equal(4, boss.RewritesFired);

            // Below the last threshold: no further fires (caps at count 4).
            boss.Hp = 10;
            AdvanceTicks(sim, 1);
            Assert.Equal(4, boss.RewritesFired);
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    [Fact]
    public void HighestDps_ThornWins_StatlessTiesScanOrder()
    {
        // M3a-004 Cycle 2 (AC 4, A.9, pinned decision 7): highest raw DPS
        // copy — DPS = (organ.Dmg ?? 0) × (organ.Rate ?? 0); statless organs
        // (lash/spit/hum in data/organs.json) are DPS 0; strict `>` keeps the
        // FIRST on ties (organism list order, then slot order); no organisms
        // → null.
        OrganCatalog catalog = OrganCatalog.Load(Path.Combine(GoldenDataDir, "organs.json"));

        // Thorn 12 × 1.0 = 12 beats statless lash (0): [thorn, lash] → thorn.
        var thornLash = new Organism { Tile = new Vec2i(12, 6), OrganSlots = new[] { "thorn", "lash" } };
        Assert.Equal("thorn", Soloist.HighestDpsOrganId(new[] { thornLash }, catalog));

        // All statless (spit, hum → DPS 0) → tie → first slot (scan order).
        var statless = new Organism { Tile = new Vec2i(12, 6), OrganSlots = new[] { "spit", "hum" } };
        Assert.Equal("spit", Soloist.HighestDpsOrganId(new[] { statless }, catalog));

        // Cross-organism scan: [lash organism], [thorn organism] in list order
        // — lash opens with DPS 0, thorn's 12 wins (strict >).
        var lashOrganism = new Organism { Tile = new Vec2i(11, 6), OrganSlots = new[] { "lash" } };
        var thornOrganism = new Organism { Tile = new Vec2i(13, 6), OrganSlots = new[] { "thorn" } };
        Assert.Equal("thorn", Soloist.HighestDpsOrganId(new[] { lashOrganism, thornOrganism }, catalog));

        // No organisms → null (copy recorded with no organ; fizzle path).
        Assert.Null(Soloist.HighestDpsOrganId(System.Array.Empty<Organism>(), catalog));
    }

    [Fact]
    public void Rewrite_FiresThornProjectileAtNearestOrganism()
    {
        // M3a-004 Cycle 2 (AC 5, pinned decisions 5/9): a threshold crossing
        // fires ONE pooled copy projectile — raw Thorn stats (Dmg 12, no
        // fertility scaling; Speed = projectile_speed 10), OriginTile = the
        // soloist tile, TargetOrganTile = the nearest organism tile, and the
        // TargetEnemyId == 0 sentinel (enemy Ids start at 1).
        SimType sim = IsolatedGoldenSim();

        // Mature Thorn organism at [12,6]; soloist boss at [12,4] (speed 0 →
        // stationary, never marches/leaks). Hand-placed Hp 200 is already past
        // the 300 threshold → the first CombatStep fires t0 (the
        // damage-past-threshold path — same loop as an in-run burst).
        Enemy boss = PlacedSoloistBoss(sim, new Vec2i(12, 4), hp: 200);
        PlacedThornOrganism(sim, new Vec2i(12, 6), new[] { "thorn" });

        AdvanceTicks(sim, 1); // tick 1: t0 fires, copy projectile spawns
        Assert.Equal(1, boss.RewritesFired);
        Assert.Equal("thorn", boss.CopiedOrganId);

        Projectile proj = Assert.Single(sim.State.Projectiles);
        Assert.Equal(0, proj.TargetEnemyId); // copy-shot sentinel (ids start at 1)
        Assert.Equal(12, proj.Dmg); // Thorn raw dmg — no fertility scaling (decision 9)
        Assert.Equal(10.0, proj.Speed); // Thorn projectile_speed 10
        Assert.Equal(new Vec2i(12, 4), proj.OriginTile); // soloist tile
        Assert.Equal(new Vec2i(12, 6), proj.TargetOrganTile); // nearest organism
    }

    [Fact]
    public void Rewrite_NearestTie_FirstInListOrder()
    {
        // M3a-004 Cycle 2 (AC 5, pinned decision 8): two organisms
        // equidistant (Chebyshev 2) from the soloist — the copy targets the
        // FIRST in State.Organisms list order (min distance, strict `<`).
        SimType sim = IsolatedGoldenSim();

        Enemy boss = PlacedSoloistBoss(sim, new Vec2i(12, 4), hp: 200);
        // Added in order: thorn at [12,6] (Chebyshev |12−12|,|4−6| = 2) then
        // statless spit at [10,4] (Chebyshev |12−10|,|4−4| = 2) — a tie.
        PlacedThornOrganism(sim, new Vec2i(12, 6), new[] { "thorn" });
        PlacedThornOrganism(sim, new Vec2i(10, 4), new[] { "spit" });

        AdvanceTicks(sim, 1); // tick 1: t0 fires (200 past 300)
        Assert.Equal(1, boss.RewritesFired);
        Assert.Equal("thorn", boss.CopiedOrganId); // thorn 12 > spit 0 (decision 7)

        Projectile proj = Assert.Single(sim.State.Projectiles);
        Assert.Equal(new Vec2i(12, 6), proj.TargetOrganTile); // first in list order on the tie
        Assert.Equal(0, proj.TargetEnemyId);
    }

    [Fact]
    public void Rewrite_NoOrganisms_ProjectileFizzlesOnArrival()
    {
        // M3a-004 Cycle 2 (AC 5, pinned decisions 5/7): no organisms → the
        // rewrite still fires (RewritesFired 1, CopiedOrganId null) and a
        // projectile exists with TargetOrganTile == the soloist tile
        // (distance 0); on the NEXT combat tick it arrives (Travelled ≥ 0)
        // and is removed — fizzle: no damage anywhere (organisms have no HP,
        // GDD C.1), no corpse pile, the boss survives untouched.
        SimType sim = IsolatedGoldenSim();

        Enemy boss = PlacedSoloistBoss(sim, new Vec2i(12, 4), hp: 200);
        Assert.Empty(sim.State.Organisms);

        // Tick 1: t0 fires with no organism to copy.
        AdvanceTicks(sim, 1);
        Assert.Equal(1, boss.RewritesFired);
        Assert.Null(boss.CopiedOrganId);

        Projectile proj = Assert.Single(sim.State.Projectiles);
        Assert.Equal(new Vec2i(12, 4), proj.TargetOrganTile); // soloist tile → distance 0
        Assert.Equal(0, proj.TargetEnemyId);

        // Tick 2: the copy arrives (distance 0) and fizzles — removed.
        AdvanceTicks(sim, 1);
        Assert.Empty(sim.State.Projectiles);
        Assert.Equal(1, boss.RewritesFired); // 200 ≤ 180? no → no extra fires
        Assert.Equal(200, boss.Hp); // no damage anywhere
        Assert.Single(sim.State.Enemies); // boss alive, never died
        Assert.Empty(sim.State.CorpsePiles); // no corpse pile
    }

    // --------------------------------------- Cycle 3: ACs 8–9 (death payout, Victory)

    /// <summary>Golden Run (real enemies.json + waves data, seed 1234) armed
    /// at wave 12: Wave 12, anchor at the current tick (BeginWave only flips
    /// the phase — WaveActiveSinceTick must be set to arm dues), Scouting →
    /// Combat. Soloist due 0 releases on tick 1 at vent_north [12,0]; the two
    /// cinderling escort squads release at dues 300–510 and 540–750 (data/
    /// waves/heartwood.json wave 12).</summary>
    private static SimType ArmWave12Golden()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.State.Wave = 12;
        sim.State.WaveActiveSinceTick = sim.Tick; // dues are anchor-relative
        sim.BeginWave(); // Scouting → Combat
        return sim;
    }

    [Fact]
    public void SoloistDeath_Pays60Compost_GiantPileMembers3()
    {
        // M3a-004 Cycle 3 (AC 8, pinned decision 10): the Id-order death sweep
        // looks up EnemyStats per dead enemy — soloist DeathCompost 60 grants
        // EXACTLY +60 Compost (delta pinned, not absolute) and CorpseMembers 3
        // (≥ 3 formation threshold) seeds the pile DIRECTLY at the death tile:
        // Members 3 (corpse_members — not a Members-1 solo via
        // RecordCorpseDeath), AgeSeconds 0 (formed in step (d), after the step
        // (c) aging pass — begins aging the next tick, CorpsePileTests pin).
        // Soloist sample drops unchanged (no samples — sample_rule consumption
        // is M6-001): no sample side effects asserted beyond the empty rack.
        try
        {
            ResetSoloistModifiers(); // D4 defaults — statics leak in-process

            SimType sim = ArmWave12Golden();
            int compostBefore = sim.State.Compost.Amount;

            // Tick 1: soloist due 0 spawns at vent_north [12,0] (300 HP at the
            // D4 default fraction 0 — Soloist.StartHp full-HP reading).
            AdvanceTicks(sim, 1);
            Assert.Equal(1, sim.Tick);
            Enemy boss = Assert.Single(sim.State.Enemies);
            Assert.Equal("soloist", boss.TypeId);
            Assert.Equal(new Vec2i(12, 0), boss.Tile);
            Assert.Equal(300, boss.Hp);

            // Zero its Hp; tick 2's death sweep (step d) resolves it in Id order.
            boss.Hp = 0;
            AdvanceTicks(sim, 1);

            Assert.Empty(sim.State.Enemies);
            Assert.Equal(60, sim.State.Compost.Amount - compostBefore); // exactly +60

            CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
            Assert.Equal(new Vec2i(12, 0), pile.Tile); // death tile
            Assert.Equal(3, pile.Members); // corpse_members 3 — direct giant-pile seed
            Assert.Equal(0, pile.AgeSeconds); // aging starts the NEXT tick
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    [Fact]
    public void NonBossDeath_SoloPileUnchanged_NoCompost()
    {
        // M3a-004 Cycle 3 (AC 8 regression pin, pinned decision 10): a
        // non-boss death keeps the untouched machinery — cinderling
        // (DeathCompost 0 / CorpseMembers 0) records a Members-1 SOLO pile at
        // the death tile via RecordCorpseDeath and pays NO death compost.
        // Zero regression for the other six enemy types (CorpsePileTests /
        // CorpseDecayTests pin the rest of the pile machinery).
        SimType sim = IsolatedGoldenSim();
        int compostBefore = sim.State.Compost.Amount;

        var cinderling = new Enemy
        {
            Id = 1,
            TypeId = "cinderling",
            Movement = "ground",
            Hp = 0,
            LeakDamage = 2,
            SpeedTilesPerSec = 0f, // stationary — never marches or leaks
            Tile = new Vec2i(12, 5),
            Progress = 0f,
        };
        sim.State.Enemies.Add(cinderling);

        AdvanceTicks(sim, 1); // death sweep (step d)

        Assert.Empty(sim.State.Enemies);
        Assert.Equal(compostBefore, sim.State.Compost.Amount); // no death compost

        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(12, 5), pile.Tile);
        Assert.Equal(1, pile.Members); // solo record unchanged (not a giant pile)
        Assert.Equal(0, pile.AgeSeconds);
    }

    [Fact]
    public void Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward()
    {
        // M3a-004 Cycle 3 (AC 9, pinned decision 11): kill the soloist AND all
        // 16 wave-12 escorts (Hp → 0 + the Id-order death sweep) instead of
        // leaking. The queues exhaust after the last due-750 escort (releases
        // tick 750, dies in the tick-751 sweep) and the EXISTING step-5b
        // table-driven terminality lands RunPhase.Victory (no wave 13 in the
        // script table). Wave 12 is absent from WaveSapRewards →
        // GrantWaveReward is a no-op: Sap.Amount unchanged (trickle zeroed for
        // exact wallet equality — WaveScriptTests pattern) and
        // LastRewardedWave marks the one-shot completion gate at 12.
        try
        {
            ResetSoloistModifiers(); // D4 defaults — statics leak in-process

            SimType sim = ArmWave12Golden();
            sim.SapTricklePerSecond = 0; // exact wallet equality (WaveScriptTests pattern)
            int sapBefore = sim.State.Sap.Amount;

            // Drive wave 12 to completion: every tick, zero the Hp of every
            // live enemy — the next tick's death sweep kills it. All 17 wave-12
            // enemies die (no leaks → SapLevel untouched → no defeat); the
            // completion check (step 5b) lands Victory once the last escort
            // dies and the queues are exhausted (~tick 751). 800 ticks is ample
            // margin; past Victory the sim is frozen (no-op Advance).
            for (int t = 1; t <= 800; t++)
            {
                sim.Advance(TickClock.Dt);
                foreach (Enemy e in sim.State.Enemies)
                    e.Hp = 0;
            }

            Assert.Equal(RunPhase.Victory, sim.State.Phase);
            Assert.Equal(12, sim.State.Wave); // terminal — the wave stays 12
            Assert.Equal(12, sim.State.LastRewardedWave); // gate marked; wave-12 reward is a no-op
            Assert.Equal(sapBefore, sim.State.Sap.Amount); // no wave-12 sap reward
            Assert.Empty(sim.State.Enemies);
            Assert.Equal(100, sim.State.SapLevel); // all killed — nothing leaked
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    // ------------------------- Cycle 4: ACs 7/10 (determinism, checkpoint, escort pin)

    /// <summary>Spawn record for the escort pin (WaveScriptTests Spawn pattern,
    /// extended with the spawned enemy's stat block).</summary>
    private readonly record struct SpawnRecord(long Tick, string TypeId, Vec2i Tile,
        int Hp, int LeakDamage, float Speed, string Movement, bool IsBoss);

    [Fact]
    public void SoloistFight_DrawsNoRng_StreamPositionsUnchanged()
    {
        // M3a-004 Cycle 4 (AC 10, pinned decision): a full soloist fight —
        // wave-12 arm → due-0 spawn → 3 threshold rewrites (Thorn organism
        // planted as the copy target) → death → +60 Compost payout — is
        // draw-free: the copy is pure arithmetic + table lookup (threshold
        // order + scan-order ties; NO `soloist-copy` stream exists), and the
        // death sweep's ResolveDrops takes the first-kill path (soloist has no
        // primary sample → zero drops draws). All six RNG positions (main +
        // the five §3.14 streams) are bit-identical before and after.
        try
        {
            ResetSoloistModifiers(); // D4 defaults — statics leak in-process

            SimType sim = ArmWave12Golden();
            // Thorn at [12,7]: Chebyshev 7 from the spawn tile [12,0] > rng 4 →
            // the organism never fires at the soloist within this window; it
            // exists purely as the copy target (decision 7).
            PlacedThornOrganism(sim, new Vec2i(12, 7), new[] { "thorn" });

            // Capture all six positions before the fight (CheckpointTests
            // Restore_MutatesEveryField capture pattern).
            var mainBefore = sim.Rng.GetState();
            var streamsBefore = new Dictionary<string, (ulong, ulong, ulong, ulong)>();
            foreach (string name in RngStreams.StreamNames)
                streamsBefore[name] = sim.Streams.Get(name).GetState();
            int compostBefore = sim.State.Compost.Amount;

            // Tick 1: soloist due 0 spawns at vent_north [12,0] (300 HP at the
            // D4 default fraction 0) and the 100% threshold fires on the spawn
            // tick (spawn-before-CombatStep): RewritesFired 1, CopiedOrganId
            // "thorn" (HighestDpsOrganId scan — thorn 12 × 1.0 beats statless).
            AdvanceTicks(sim, 1);
            Enemy boss = Assert.Single(sim.State.Enemies);
            Assert.Equal("soloist", boss.TypeId);
            Assert.True(boss.IsBoss);
            Assert.Equal(1, boss.RewritesFired);
            Assert.Equal("thorn", boss.CopiedOrganId);

            // Ticks 2–3: damage bursts to ≤ 180 and ≤ 60 fire t1 and t2.
            DamagePipeline.Apply(120, boss); // 300 → 180
            AdvanceTicks(sim, 1);
            Assert.Equal(2, boss.RewritesFired);
            DamagePipeline.Apply(120, boss); // 180 → 60
            AdvanceTicks(sim, 1);
            Assert.Equal(3, boss.RewritesFired);

            // Tick 4: death sweep — +60 Compost (delta pinned), Members-3 giant
            // pile at the death tile, first-kill record (no drops draw: soloist
            // carries no primary sample; repeat-kill draws never engage).
            boss.Hp = 0;
            AdvanceTicks(sim, 1);

            Assert.Empty(sim.State.Enemies);
            Assert.Equal(60, sim.State.Compost.Amount - compostBefore); // exactly +60
            CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
            Assert.Equal(3, pile.Members); // corpse_members giant-pile seed
            Assert.Equal(new Vec2i(12, 0), pile.Tile); // death tile

            // All six positions bit-identical: zero RNG draws across the whole
            // fight (main + drops + wild-graft + rot-feed + nightmare-target +
            // contagion).
            Assert.Equal(mainBefore, sim.Rng.GetState());
            foreach (string name in RngStreams.StreamNames)
                Assert.Equal(streamsBefore[name], sim.Streams.Get(name).GetState());
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    [Fact]
    public void Determinism_TwoSoloistRuns_IdenticalStateHash()
    {
        // M3a-004 Cycle 4 (AC 10): two golden Runs, same seed (1234), identical
        // wave-12 fight script — arm at tick 0 → soloist spawns tick 1 (t0 fires
        // on the spawn tick) → two damage bursts firing t1/t2 → death + payout —
        // must produce identical checkpoint state hashes (DeterminismTests
        // pattern: RunCheckpoint.Hash(RunCheckpoint.CaptureJson(run))) and
        // byte-identical RunState JSON. Same seed + same inputs → identical
        // state, boss thresholds included (the b2 slot is pure integer math).
        try
        {
            ResetSoloistModifiers();

            Bloomfall.Sim.Run MakeRun()
            {
                var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
                run.Sim.State.Wave = 12;
                run.Sim.State.WaveActiveSinceTick = run.Sim.Tick; // anchor 0 — dues anchor-relative
                run.Sim.BeginWave();
                run.Sim.SapTricklePerSecond = 0; // isolate the fight from trickle
                return run;
            }

            var a = MakeRun();
            var b = MakeRun();

            // Identical fight script on both runs (same kills/ticks).
            foreach (Bloomfall.Sim.Run run in new[] { a, b })
            {
                SimType sim = run.Sim;
                PlacedThornOrganism(sim, new Vec2i(12, 7), new[] { "thorn" });

                AdvanceTicks(sim, 1); // tick 1: soloist spawns, t0 fires on spawn
                Enemy boss = Assert.Single(sim.State.Enemies);
                Assert.Equal("soloist", boss.TypeId);

                DamagePipeline.Apply(120, boss); // 300 → 180
                AdvanceTicks(sim, 1); // tick 2: t1 fires
                DamagePipeline.Apply(120, boss); // 180 → 60
                AdvanceTicks(sim, 1); // tick 3: t2 fires
                Assert.Equal(3, boss.RewritesFired);

                boss.Hp = 0;
                AdvanceTicks(sim, 1); // tick 4: death sweep — +60 Compost, Members-3 pile
            }

            Assert.Equal(4, a.Sim.Tick);
            Assert.Equal(a.Sim.Tick, b.Sim.Tick);
            Assert.Equal(RunCheckpoint.Hash(RunCheckpoint.CaptureJson(a)),
                RunCheckpoint.Hash(RunCheckpoint.CaptureJson(b)));
            Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    [Fact]
    public void MidFightCheckpoint_BossState_RoundTripsBitIdentical()
    {
        // M3a-004 Cycle 4 (AC 10): mid-fight capture — soloist alive with
        // CopiedOrganId set + RewritesFired 1 AND an in-flight organ-shot copy
        // projectile — round-trips through RunCheckpoint bit-identically
        // (CheckpointTests.MidCombatRestore_ProjectilesInFlight_DualRunIdentical
        // pattern): Serialize(State) byte equality at the capture point, the
        // boss fields riding RunState.Enemies wholesale (no RunState property
        // added — the 19-property envelope pin stays untouched), and the
        // dual-run continuation identical past the shot's arrival/fizzle.
        try
        {
            ResetSoloistModifiers();

            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            SimType sim = run.Sim;
            sim.State.Phase = RunPhase.Combat;
            // The golden wave script stays armed and the trickle stays at the
            // economy default: Restore rehydrates BOTH from data (fresh Run
            // ctor), so nulling/zeroing either here would diverge the
            // continuation (CheckpointTests.MakeCombatRun convention).
            sim.State.Wave = 12;
            sim.State.WaveActiveSinceTick = sim.Tick; // anchor 0 — dues anchor-relative

            // Mature thorn at [12,6]: the due-0 soloist spawns at vent_north
            // [12,0] on tick 1 (300 HP at the D4 default fraction 0) and t0
            // (300) fires on the spawn tick — the copy shot flies [12,0] →
            // [12,6] (Chebyshev 6, speed 10 → ~36 ticks in flight; the thorn's
            // rng 4 never engages while the boss marches 6 tiles away).
            PlacedThornOrganism(sim, new Vec2i(12, 6), new[] { "thorn" });

            AdvanceTicks(sim, 1); // tick 1: soloist spawns, t0 fires, copy shot launched
            Enemy boss = Assert.Single(sim.State.Enemies);
            Assert.Equal("soloist", boss.TypeId);
            Assert.True(boss.IsBoss);
            Assert.Equal(1, boss.RewritesFired);
            Assert.Equal("thorn", boss.CopiedOrganId);
            Projectile proj = Assert.Single(sim.State.Projectiles);
            Assert.Equal(0, proj.TargetEnemyId); // copy-shot sentinel (ids start at 1)
            Assert.Equal(new Vec2i(12, 6), proj.TargetOrganTile);
            Assert.True(proj.Travelled < Vec2i.ChebyshevDistance(proj.OriginTile, proj.TargetOrganTile),
                "copy shot must be in flight at capture");

            string json = RunCheckpoint.CaptureJson(run);
            var restored = RunCheckpoint.Restore(json);
            SimType restoredSim = restored.Sim;

            // Capture point: full RunState byte-identical; boss fields ride
            // RunState.Enemies wholesale (no RunState property churn).
            Assert.Equal(JsonSerializer.Serialize(sim.State), JsonSerializer.Serialize(restoredSim.State));
            Enemy restoredBoss = Assert.Single(restoredSim.State.Enemies);
            Assert.Equal("soloist", restoredBoss.TypeId);
            Assert.True(restoredBoss.IsBoss);
            Assert.Equal("thorn", restoredBoss.CopiedOrganId);
            Assert.Equal(1, restoredBoss.RewritesFired);
            Assert.Equal(300, restoredBoss.Hp); // full-HP spawn (fraction 0)
            Projectile restoredProj = Assert.Single(restoredSim.State.Projectiles);
            Assert.Equal(0, restoredProj.TargetEnemyId);
            Assert.Equal(new Vec2i(12, 6), restoredProj.TargetOrganTile);

            // Dual-run continuation: both runs advance past the copy shot's
            // arrival/fizzle (~tick 37) — full RunState + hashes identical
            // (trickle accrues identically; TrickleAccum rides the envelope).
            AdvanceTicks(sim, 40);
            AdvanceTicks(restoredSim, 40);
            Assert.Equal(sim.Tick, restoredSim.Tick);
            Assert.Equal(JsonSerializer.Serialize(sim.State), JsonSerializer.Serialize(restoredSim.State));
            Assert.Equal(RunCheckpoint.Hash(RunCheckpoint.CaptureJson(run)),
                RunCheckpoint.Hash(RunCheckpoint.CaptureJson(restored)));
        }
        finally
        {
            ResetSoloistModifiers();
        }
    }

    [Fact]
    public void Wave12_EscortSquads_DuesCountsAndStatsPin()
    {
        // M3a-004 Cycle 4 (AC 7): golden wave-12 harness armed at tick T (= 0,
        // WaveActiveSinceTick = T): the soloist spawns tick T+1 (due 0,
        // movement "boss", 300 HP / leak 25 / 1.0 t/s) and EXACTLY 16
        // cinderlings release in two squads of 8 at dues 300 and 540 relative
        // to T — spawn ticks T+300…T+510 and T+540…T+750 (WaveScriptTests
        // convention: armed at 7553 → squads 7853–8063 / 8093–8303; due d ≥ 30
        // releases at T+d, due 0 at T+1). Every escort carries the cinderling
        // stat block (20 HP, leak 2, 5.0 t/s M1-005, ground). Table data
        // unchanged — pin only (WaveDataTests pins the table shape itself).
        SimType sim = ArmWave12Golden();

        // Spawn-log collection (WaveScriptTests RecordSpawns pattern: seen ids
        // across the driven window). The last escort (due 750) spawns tick 750
        // and leaks at 750 + 132 = 882 (M1-005: 5.0 t/s → 12 ticks/tile × 11
        // tiles east lane) → wave-12 completion lands Victory; 970 ticks is
        // ample.
        var spawns = new List<SpawnRecord>();
        var seenIds = new HashSet<int>();
        for (int t = 1; t <= 970; t++)
        {
            sim.Advance(TickClock.Dt);
            foreach (Enemy e in sim.State.Enemies)
                if (seenIds.Add(e.Id))
                    spawns.Add(new SpawnRecord(sim.Tick, e.TypeId, e.Tile, e.Hp,
                        e.LeakDamage, e.SpeedTilesPerSec, e.Movement, e.IsBoss));
        }

        Assert.Equal(17, spawns.Count); // soloist + 16 escorts — exactly, no extras

        // Soloist: due 0 → tick T+1 = 1 at vent_north [12,0], boss block.
        SpawnRecord soloist = spawns[0];
        Assert.Equal(1, soloist.Tick);
        Assert.Equal("soloist", soloist.TypeId);
        Assert.Equal(new Vec2i(12, 0), soloist.Tile);
        Assert.Equal(300, soloist.Hp);
        Assert.Equal(25, soloist.LeakDamage);
        Assert.Equal(1.0f, soloist.Speed);
        Assert.Equal("boss", soloist.Movement);
        Assert.True(soloist.IsBoss);

        // Two squads of 8 cinderlings at vent_east [23,8]: dues 300–510 spawn
        // at ticks 300, 330, …, 510; dues 540–750 at ticks 540, 570, …, 750.
        List<SpawnRecord> cinderlings = spawns.Skip(1).ToList();
        Assert.Equal(16, cinderlings.Count);
        for (int i = 0; i < 16; i++)
        {
            long expectedTick = i < 8 ? 300 + i * 30 : 540 + (i - 8) * 30;
            Assert.Equal(expectedTick, cinderlings[i].Tick);
            Assert.Equal("cinderling", cinderlings[i].TypeId);
            Assert.Equal(new Vec2i(23, 8), cinderlings[i].Tile);
            Assert.Equal(20, cinderlings[i].Hp);         // cinderling stats
            Assert.Equal(2, cinderlings[i].LeakDamage);  // leak 2
            Assert.Equal(5.0f, cinderlings[i].Speed);    // 5.0 t/s (M1-005)
            Assert.Equal("ground", cinderlings[i].Movement);
            Assert.False(cinderlings[i].IsBoss);
        }

        // Harness sanity (WaveScriptTests wave-12 convention): all 17 leak —
        // soloist −25 at tick 481 + 16 × 2 escort leaks → SapLevel 100 − 57 =
        // 43; wave-12 completion lands Victory (no wave 13, no sap reward,
        // LastRewardedWave gates at 12).
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        Assert.Equal(12, sim.State.Wave);
        Assert.Equal(12, sim.State.LastRewardedWave);
        Assert.Equal(43, sim.State.SapLevel);
    }
}
