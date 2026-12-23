using System.Text.Json;
using Bloomfall.Sim.Combat;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M1-003-projectiles-corpse-piles: thorn combat keys (data-driven, fail-fast),
/// targeting (ground-only, Chebyshev ≤ rng, nearest, tie → lowest Id), pooled
/// straight projectiles with fizzle, DamagePipeline (12 DMG, clamp 0, stub hooks),
/// Bulb+Thorn DPS timing on the golden map, RunState combat serializability,
/// and determinism (no RNG in the combat path). All tests drive the pure sim
/// (net8.0, no Godot). Corpse-pile formation/joining lives in CorpsePileTests.
/// </summary>
public class CombatTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Golden map load (heartwood.json) — same shape as EnemyMarchTests.</summary>
    private static MapGrid GoldenGrid()
    {
        MapGrid grid = MapGridLoader.Load(Path.Combine(GoldenDataDir, "maps", "heartwood.json"));
        return grid;
    }

    /// <summary>Fresh run in Combat (M1-001 knowledge #2: no phase transitions
    /// exist until M3-001, so tests set the phase directly).</summary>
    private static Bloomfall.Sim.Run MakeCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        return run;
    }

    /// <summary>Temp data root seeded with the golden files a Run needs
    /// (M1-002 knowledge #1: catalogs leak into every temp-data-root helper).</summary>
    private static string MakeTempDataRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-combat-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        Directory.CreateDirectory(Path.Combine(root, "waves"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "enemies.json"),
            Path.Combine(root, "enemies.json"));
        File.Copy(Path.Combine(GoldenDataDir, "waves", "heartwood.json"),
            Path.Combine(root, "waves", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "fertility.json"),
            Path.Combine(root, "fertility.json"));
        File.Copy(Path.Combine(GoldenDataDir, "frames.json"),
            Path.Combine(root, "frames.json"));
        File.Copy(Path.Combine(GoldenDataDir, "organs.json"),
            Path.Combine(root, "organs.json"));
        // M2-002 (impl-plan Cycle 1): the tool belt loads last in Run — every
        // temp data root must carry tools.json too (M1-002 knowledge #1).
        File.Copy(Path.Combine(GoldenDataDir, "tools.json"),
            Path.Combine(root, "tools.json"));
        return root;
    }

    // ---------- Cycle 1: additive thorn combat data keys (AC 1) ----------

    [Fact]
    public void ThornJson_LoadsGoldenCombatKeys()
    {
        // AC 1: golden organs.json loads with the M1-003 additive thorn keys.
        // rng = 4 and projectile_speed = 10 are flagged tuning defaults
        // (GDD unpinned; M1-002 knowledge #2 precedent). Dmg/Rate stay the
        // GDD Appendix A baseline (12 DMG / 1.0 RATE).
        OrganCatalog catalog = OrganCatalog.Load(Path.Combine(GoldenDataDir, "organs.json"));

        OrganDef thorn = catalog.Find("thorn")!;
        Assert.Equal("thorn", thorn.Id);
        Assert.Equal("physical_projectile", thorn.Kind);
        Assert.Equal(12, thorn.Dmg);
        Assert.Equal(1.0, thorn.Rate);
        Assert.Equal(4, thorn.Rng);
        Assert.Equal(10.0, thorn.ProjectileSpeed);

        // All 9 base organ ids still load (top-level shape unchanged).
        string[] ids = { "thorn", "lash", "spit", "hum", "leech", "lure", "beacon", "rootlock", "eye" };
        foreach (string id in ids)
            Assert.NotNull(catalog.Find(id));
        Assert.Null(catalog.Find("nope"));

        // Combat keys are optional: every other organ leaves them null.
        foreach (string id in ids)
        {
            if (id == "thorn") continue;
            OrganDef def = catalog.Find(id)!;
            Assert.Null(def.Rng);
            Assert.Null(def.ProjectileSpeed);
        }
    }

    [Fact]
    public void OrganCombatKeys_Invalid_FailFast()
    {
        // AC 1: malformed combat keys fail fast with the M0-001 loader
        // contract "{path}: [{rule_id}] {field} — {detail}".
        string root = MakeTempDataRoot();
        try
        {
            string organsPath = Path.Combine(root, "organs.json");

            // Replace the whole thorn line so each mutation is a clean object
            // (no duplicate-key surgery against the golden combat keys).
            string[] lines = File.ReadAllText(organsPath).Split('\n');
            int thornLine = Array.FindIndex(lines, l => l.Contains("\"thorn\""));
            Assert.True(thornLine >= 0, "golden organs.json must contain thorn");

            // "rng": "four" → organ_rng_invalid.
            lines[thornLine] = "    { \"id\": \"thorn\", \"name\": \"Thorn\", \"kind\": \"physical_projectile\", \"dmg\": 12, \"rate\": 1.0, \"rng\": \"four\" },";
            File.WriteAllText(organsPath, string.Join('\n', lines));
            MapLoadException ex = Assert.Throws<MapLoadException>(() => OrganCatalog.Load(organsPath));
            Assert.Contains("organ_rng_invalid", ex.Message);

            // "projectile_speed": "fast" → organ_projectile_speed_invalid.
            lines[thornLine] = "    { \"id\": \"thorn\", \"name\": \"Thorn\", \"kind\": \"physical_projectile\", \"dmg\": 12, \"rate\": 1.0, \"rng\": 4, \"projectile_speed\": \"fast\" },";
            File.WriteAllText(organsPath, string.Join('\n', lines));
            ex = Assert.Throws<MapLoadException>(() => OrganCatalog.Load(organsPath));
            Assert.Contains("organ_projectile_speed_invalid", ex.Message);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---------- Cycle 2: targeting (AC 2) ----------

    /// <summary>Hand-placed enemy (no spawn queue): stationary by default.</summary>
    private static Enemy MakeEnemy(int id, Vec2i tile, string movement = "ground", int hp = 20, float speed = 0f) =>
        new()
        {
            Id = id,
            TypeId = "cinderling",
            Hp = hp,
            LeakDamage = 2,
            SpeedTilesPerSec = speed,
            Movement = movement,
            Tile = tile,
            Progress = 0f,
        };

    /// <summary>Isolated combat run: no wave spawns, no sap trickle — hand-placed
    /// enemies only, wallet untouched by combat (AC 5 isolation).</summary>
    private static Bloomfall.Sim.Run MakeIsolatedCombatRun() => MakeIsolatedCombatRun(seed: 1234);

    /// <summary>Parameterized-seed isolated combat run (M3-004 Cycle 8: the
    /// no-RNG-in-combat pin compares across different seeds).</summary>
    private static Bloomfall.Sim.Run MakeIsolatedCombatRun(int seed)
    {
        var run = new Bloomfall.Sim.Run(seed: seed, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.Script = null;
        run.Sim.SapTricklePerSecond = 0;
        return run;
    }

    /// <summary>Plant Bulb + one Thorn on a Root Node; returns the organism.</summary>
    private static Organism PlantThornBulb(SimType sim, Vec2i node)
    {
        PlantOutcome outcome = sim.PlantOrganism(new GameCommandPlantOrganism(node, "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok, outcome.Detail);
        return sim.State.Organisms[^1];
    }

    /// <summary>Advance one float-exact tick (EnemyMarchTests pinned convention).</summary>
    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Advance until a projectile is in flight; returns its launch tick or −1.</summary>
    private static long AdvanceUntilProjectile(SimType sim, int maxTicks)
    {
        for (int i = 0; i < maxTicks; i++)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Projectiles.Count > 0)
                return sim.Tick;
        }
        return -1;
    }

    [Fact]
    public void Targeting_FiresAtGroundEnemyInRange()
    {
        // AC 2: Bulb+Thorn at Root Node [12,7]; stationary ground cinderling at
        // [12,3] (Chebyshev 4 = rng) → fires on the first eligible tick
        // (charged cooldown: full period from plant, pinned default 4).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 3)));

        long launch = AdvanceUntilProjectile(sim, maxTicks: 120);
        Assert.True(launch > 0, "thorn must fire at a ground enemy within Chebyshev rng");

        Projectile proj = sim.State.Projectiles[0];
        Assert.Equal(1, proj.TargetEnemyId);
        // M2-002 C10: golden Fertility 0.2 → [0.2, 0.4) band ×1.25 → Dmg
        // 12 × 1.25 = 15 (R-7 live fire-time scaling).
        Assert.Equal(15, proj.Dmg);
        Assert.Equal(new Vec2i(12, 7), proj.OriginTile);
    }

    [Fact]
    public void Targeting_OutOfRange_NoFire()
    {
        // AC 2: enemy at Chebyshev 5 (> rng 4) → no fire; the charged cooldown
        // stays at the full period while no target is eligible.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Organism org = PlantThornBulb(sim, new Vec2i(12, 7));
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 2))); // Chebyshev 5 from [12,7]

        AdvanceTicks(sim, 130); // well past the 48-tick period (0.8 s at ×1.25)
        Assert.Empty(sim.State.Projectiles);
        Assert.Equal(1.0, org.Cooldown); // planted at baseline full period
    }

    [Fact]
    public void Targeting_NearestEnemyChosen()
    {
        // AC 2: two ground enemies in range → the nearer is targeted.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 4))); // Chebyshev 3
        sim.State.Enemies.Add(MakeEnemy(2, new Vec2i(12, 3))); // Chebyshev 4

        Assert.True(AdvanceUntilProjectile(sim, maxTicks: 120) > 0);
        Assert.Equal(1, sim.State.Projectiles[0].TargetEnemyId);
    }

    [Fact]
    public void Targeting_TieBreaksLowestId()
    {
        // AC 2: equidistant enemies (Chebyshev 2 from [12,7]) → lowest Id targeted.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        sim.State.Enemies.Add(MakeEnemy(7, new Vec2i(12, 5))); // Chebyshev 2
        sim.State.Enemies.Add(MakeEnemy(3, new Vec2i(13, 5))); // Chebyshev 2

        Assert.True(AdvanceUntilProjectile(sim, maxTicks: 120) > 0);
        Assert.Equal(3, sim.State.Projectiles[0].TargetEnemyId);
    }

    [Fact]
    public void Targeting_IgnoresFlyingEnemy()
    {
        // AC 2: only enemy is flying → no fire (air eligibility lands M3b).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 3), movement: "flying"));

        AdvanceTicks(sim, 130);
        Assert.Empty(sim.State.Projectiles);
    }

    // ---------- Cycle 3: pooled projectile travel + fizzle (AC 3) ----------

    [Fact]
    public void Projectile_HitsAndDamages()
    {
        // AC 3: fired projectile travels at 10 tiles/s (1/6 tile/tick); arrival
        // when Travelled ≥ current Chebyshev distance to the target tile
        // (re-evaluated each tick). Stationary 20 HP enemy at Chebyshev 4:
        // exactly 15 HP removed (12 × 1.25 fertility band, M2-002 C10),
        // projectile leaves RunState.Projectiles.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        Enemy enemy = MakeEnemy(1, new Vec2i(12, 3), hp: 20);
        sim.State.Enemies.Add(enemy);

        AdvanceTicks(sim, 40); // launch tick 1 + 24 travel ticks + margin

        Assert.Empty(sim.State.Projectiles); // resolved on arrival
        Assert.Equal(5, enemy.Hp); // 20 − 15 exactly (Cycle 4 pins the pipeline via DamagePipeline)
    }

    [Fact]
    public void Projectile_PoolReuseObservable()
    {
        // AC 3: fire → resolve → active list returns to baseline (empty); fire
        // again → the reused instance is pool-identical (same Id; no new
        // allocation observable via id sequence).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        // 24 HP enemy at Chebyshev 3: survives the first hit (24 − 15 = 9 at
        // the ×1.25 fertility band) in every cycle reading, so the second
        // shot always happens.
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 4), hp: 24));

        int episodes = 0; // launch episodes: fire → resolve → recharge → fire again
        bool inFlight = false;
        List<int> observedIds = new();
        for (int i = 0; i < 130; i++)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Projectiles.Count > 0)
            {
                if (!inFlight)
                {
                    episodes++;
                    inFlight = true;
                }
                observedIds.Add(sim.State.Projectiles[0].Id);
            }
            else
            {
                inFlight = false; // resolved: active list back to baseline
            }
        }

        Assert.True(episodes >= 2, "must fire, resolve (list empty), recharge, and fire again");
        Assert.All(observedIds, id => Assert.Equal(1, id)); // pooled reuse: Id never grows
    }

    [Fact]
    public void Projectile_FizzlesOnDeadTarget()
    {
        // AC 3 + pin 6: target killed in flight (HP set to 0 directly + removed
        // — dead/gone on arrival) → the arriving projectile deals no damage and
        // returns to pool. A second living enemy's HP is unchanged.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        Enemy doomed = MakeEnemy(1, new Vec2i(12, 4), hp: 20); // Chebyshev 3 — nearest
        Enemy bystander = MakeEnemy(2, new Vec2i(12, 3), hp: 20); // Chebyshev 4 — farther
        sim.State.Enemies.Add(doomed);
        sim.State.Enemies.Add(bystander);

        long launch = AdvanceUntilProjectile(sim, maxTicks: 10);
        Assert.True(launch > 0, "thorn must fire at the nearest ground enemy");
        Assert.Equal(1, sim.State.Projectiles[0].TargetEnemyId);

        // Kill the target mid-flight: HP 0 + removed from the march list.
        doomed.Hp = 0;
        sim.State.Enemies.Remove(doomed);

        AdvanceTicks(sim, 40); // arrival window well past (would hit ~tick 19)

        Assert.Empty(sim.State.Projectiles); // fizzled and released to the pool
        Assert.Equal(20, bystander.Hp); // fizzle dealt no damage
    }

    // ---------- Cycle 4: DamagePipeline + golden-map DPS timing (AC 4, AC 5) ----------

    [Fact]
    public void DamagePipeline_AppliesExactlyTwelveDamage()
    {
        // AC 4: thorn hit removes exactly 12 HP (20 → 8) via the pipeline.
        Enemy enemy = MakeEnemy(1, new Vec2i(12, 3), hp: 20);
        DamagePipeline.Apply(12, enemy);
        Assert.Equal(8, enemy.Hp);
    }

    [Fact]
    public void DamagePipeline_HpClampsAtZero()
    {
        // AC 4: 20 HP enemy takes 12 → 8; next hit → 0, never −4.
        Enemy enemy = MakeEnemy(1, new Vec2i(12, 3), hp: 20);
        DamagePipeline.Apply(12, enemy);
        DamagePipeline.Apply(12, enemy);
        Assert.Equal(0, enemy.Hp);
    }

    [Fact]
    public void DamagePipeline_ArmorReducesFlat()
    {
        // M3-004 Cycle 2 (AC 2): husk armor is flat damage reduction — each
        // hit deals max(0, dmg − armor). Armor 3 vs thorn's flat 12 → 9/hit
        // (the AC's "12 → 9" raw arithmetic; the ×1.25 fertility band version
        // lands in the band-multiplier tests).
        Enemy armored = MakeEnemy(1, new Vec2i(12, 3), hp: 20);
        armored.Armor = 3;
        DamagePipeline.Apply(12, armored);
        Assert.Equal(11, armored.Hp); // 20 − max(0, 12 − 3) = 11

        // Armor ≥ dmg → 0 damage dealt, HP never negative.
        DamagePipeline.Apply(3, armored); // max(0, 3 − 3) = 0
        Assert.Equal(11, armored.Hp);
        DamagePipeline.Apply(50, armored); // max(0, 50 − 3) = 47
        Assert.Equal(0, armored.Hp); // 11 − 47 → clamped at 0

        // Armor-0 identity: 20 → 8 after one 12 — the M1-003 pins stay valid.
        Enemy unarmored = MakeEnemy(2, new Vec2i(12, 4), hp: 20);
        Assert.Equal(0, unarmored.Armor);
        DamagePipeline.Apply(12, unarmored);
        Assert.Equal(8, unarmored.Hp);
    }

    [Fact]
    public void DamagePipeline_StubHooksAreNoOps()
    {
        // AC 4: M1-003 ships the pipeline with stub hooks only — Spit DoT ×3
        // (M2), Eye crit (M4), Leech sap conversion (M2). (Husk armor landed
        // M3-004 — see DamagePipeline_ArmorReducesFlat; this test's enemy is
        // armor 0.) No status fields exist and combat moves no Sap: a full
        // thorn kill leaves the wallet and fertility untouched.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        int sapAfterPlant = run.Sim.State.Sap.Amount; // 120 − 40 Bulb cost
        Enemy enemy = MakeEnemy(1, new Vec2i(12, 4), hp: 20); // Chebyshev 3 — dies on second hit
        sim.State.Enemies.Add(enemy);

        AdvanceTicks(sim, 130); // launch ~1 + ~50, hits ~19 + ~68 → dead by 130

        Assert.Empty(sim.State.Enemies); // dead enemy removed (deaths resolve in combat)
        Assert.Equal(sapAfterPlant, run.Sim.State.Sap.Amount); // combat moved no Sap
        Assert.Equal(0.2, run.Sim.State.Fertility.Value, precision: 6); // untouched
    }

    [Fact]
    public void BulbThorn_KillsCinderlingWithin150Ticks()
    {
        // AC 4 + AC 5 (golden map, GDD "~2s" thorn scale): wave-1 cinderling
        // (20 HP, 3.0 tiles/s, ground) spawns from vent [12,0] (due tick 0 →
        // released tick 1); Bulb+Thorn planted on Root Node [12,7] (rng 4,
        // dmg 12 × 1.25 fertility band = 15, projectile speed 10 tiles/s).
        // 20 ticks/tile march: enters Chebyshev-4 range at tile [12,3]
        // (~tick 60) → first shot ~tick 61, first hit ~tick 81 (20 → 5),
        // second shot ~tick 110 (recharged, 49-tick interval at ×1.25),
        // second hit ~tick 130 → dead. Death − first shot ≤ 150 ticks.
        var run = MakeCombatRun(); // wave-1 spawns live; trickle stays on (0.125 Sap/s)
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        int sapAfterPlant = run.Sim.State.Sap.Amount; // 120 − 40 Bulb cost

        long fireTick = -1;
        long deathTick = -1;
        bool firstHitLanded = false; // enemy 1 observed at 5 HP (second-hit kill pin)
        bool hpNeverNegative = true;

        for (int i = 0; i < 250 && deathTick < 0; i++)
        {
            sim.Advance(TickClock.Dt);

            Enemy? e1 = sim.State.Enemies.FirstOrDefault(e => e.Id == 1);
            foreach (Enemy e in sim.State.Enemies)
                if (e.Hp < 0)
                    hpNeverNegative = false;

            if (fireTick < 0 && sim.State.Projectiles.Count > 0)
                fireTick = sim.Tick; // first launch episode

            if (e1 is not null)
            {
                if (e1.Hp == 5)
                    firstHitLanded = true;
            }
            else
            {
                deathTick = sim.Tick; // enemy 1 gone — died (deaths resolve before leak)
            }
        }

        Assert.True(fireTick > 0, "thorn must fire at the marching cinderling");
        Assert.True(deathTick > 0, "enemy 1 must die within the 250-tick window");
        Assert.True(firstHitLanded, "first hit must leave the cinderling at 5 HP (second-hit kill)");
        Assert.True(hpNeverNegative, "HP never negative");
        Assert.True(deathTick - fireTick <= 150,
            $"death tick {deathTick} − first shot {fireTick} must be ≤ 150 ticks (GDD ~2s scale)");

        // AC 5: economy untouched by combat — the Bulb plant cost (40 Sap) is
        // the only Sap movement; trickle (0.125 Sap/s) has not crossed 1.0 Sap
        // by the death tick (~127 ticks ≈ 0.26 Sap accrued), and M1-003 combat
        // moves no fertility.
        Assert.Equal(sapAfterPlant, run.Sim.State.Sap.Amount);
        Assert.Equal(0.2, run.Sim.State.Fertility.Value, precision: 6);
    }

    // ---------- Cycle 6: RunState serialization (AC 7) ----------

    [Fact]
    public void RunState_RoundTripsCombatState()
    {
        // AC 7: mid-combat snapshot survives System.Text.Json round-trip
        // (mercy checkpoint/replay contract): in-flight projectile travel
        // state, corpse pile members/age, organism non-full cooldown.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));

        // Staged corpse out of thorn range ([12,12] is Chebyshev 5): the death
        // sweep records a solo pile; no projectile interferes.
        Enemy corpse = MakeEnemy(9, new Vec2i(12, 12), hp: 0);
        sim.State.Enemies.Add(corpse);
        sim.Advance(TickClock.Dt); // tick 1: death sweep records pile at [12,12]
        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        pile.Members = 2; // merged-pile snapshot (merge needs ≥ 3; set directly)
        pile.AgeSeconds = 1.5;

        // In-flight projectile with travel state: fires tick 2 (charged),
        // flight ~18 ticks (distance 3 at 10 tiles/s) — snapshot mid-flight.
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 4), hp: 20));
        long launch = AdvanceUntilProjectile(sim, maxTicks: 120);
        Assert.True(launch >= 1, "thorn must launch");
        AdvanceTicks(sim, 5); // ticks 3–7: Travelled > 0, cooldown counting up

        Assert.Single(sim.State.Projectiles);
        string json = JsonSerializer.Serialize(sim.State);
        var restored = JsonSerializer.Deserialize<RunState>(json);
        Assert.NotNull(restored);

        // Projectile travel state preserved.
        Projectile p = Assert.Single(restored.Projectiles);
        Assert.Equal(1, p.Id);
        Assert.Equal(1, p.TargetEnemyId);
        Assert.Equal(15, p.Dmg); // 12 × 1.25 fertility band (M2-002 C10)
        Assert.Equal(10.0, p.Speed, precision: 6);
        Assert.Equal(new Vec2i(12, 7), p.OriginTile);
        Assert.True(p.Travelled > 0, "in-flight travel state survives");

        // Corpse pile preserved: set age 1.5 after tick 1; aged on ticks 2–7.
        CorpsePile rp = Assert.Single(restored.CorpsePiles);
        Assert.Equal(new Vec2i(12, 12), rp.Tile);
        Assert.Equal(2, rp.Members);
        Assert.True(Math.Abs(rp.AgeSeconds - (1.5 + 6 * TickClock.Dt)) < 1e-5,
            "pile members/age preserved (plus per-tick aging since setup)");

        // Organism with non-full cooldown preserved (fired tick 2, counting up).
        Organism o = Assert.Single(restored.Organisms);
        Assert.Equal("bulb", o.FrameId);
        Assert.Equal(new[] { "thorn" }, o.OrganSlots);
        Assert.True(o.Cooldown > 0, "non-full cooldown survives round-trip");
        Assert.True(o.Cooldown < 1.0);
    }

    [Fact]
    public void RestoredState_PoolEmpty_FreshAllocation()
    {
        // AC 7: after restore the Sim-side pool is empty (it never serialized);
        // the next fire allocates a fresh instance, and pooled identity-reuse
        // resumes normally on the following episodes.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        PlantThornBulb(sim, new Vec2i(12, 7));
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 4), hp: 40)); // survives 3 hits

        // Episode 1: fire tick 1, resolve ~tick 19 → instance back in the pool.
        long launch1 = AdvanceUntilProjectile(sim, maxTicks: 120);
        Assert.True(launch1 >= 1);
        AdvanceTicks(sim, 25); // tick 26: resolved, pool holds the instance
        Assert.Empty(sim.State.Projectiles);

        string json = JsonSerializer.Serialize(sim.State);

        // Restore into a fresh Sim: pool empty, Id counter fresh.
        var run2 = MakeIsolatedCombatRun();
        run2.Sim.State = JsonSerializer.Deserialize<RunState>(json)!;
        SimType sim2 = run2.Sim;

        // First fire after restore: fresh allocation (counter starts at 0 → Id 1).
        long launch2 = AdvanceUntilProjectile(sim2, maxTicks: 120);
        Assert.True(launch2 >= 1);
        Projectile p = Assert.Single(sim2.State.Projectiles);
        Assert.Equal(1, p.Id);

        // Pool identity-reuse resumes: resolve, fire again → reuses Id 1.
        AdvanceTicks(sim2, 25);
        Assert.Empty(sim2.State.Projectiles);
        long launch3 = AdvanceUntilProjectile(sim2, maxTicks: 120);
        Assert.True(launch3 >= 1);
        Projectile p2 = Assert.Single(sim2.State.Projectiles);
        Assert.Equal(1, p2.Id); // reused from the pool, not a fresh Id 2
    }

    // ---------- Cycle 7: Determinism (AC 8) ----------

    /// <summary>Golden-map combat run with a parameterized seed (wave-1 dues
    /// live, Bulb+Thorn planted at [12,7]).</summary>
    private static Bloomfall.Sim.Run MakeDeterminismRun(int seed)
    {
        var run = new Bloomfall.Sim.Run(seed: seed, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        PlantThornBulb(run.Sim, new Vec2i(12, 7));
        return run;
    }

    [Fact]
    public void Determinism_IdenticalStateSameSeed()
    {
        // AC 8: two Runs, same seed, identical tick sequences through
        // fire/hit/death/pile recording → identical enemy list (Id/Hp/Tile/
        // Progress), projectile list, and corpse piles (deep compare — no
        // hidden iteration order anywhere in the combat path).
        var a = MakeDeterminismRun(seed: 1234);
        var b = MakeDeterminismRun(seed: 1234);
        AdvanceTicks(a.Sim, 300); // enemy 1 dies ~tick 127; enemy 2 leaks ~tick 190
        AdvanceTicks(b.Sim, 300);

        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.NotEmpty(a.Sim.State.CorpsePiles); // the comparison is meaningful
        Assert.Equal(a.Sim.State.Enemies.Count, b.Sim.State.Enemies.Count);
        for (int i = 0; i < a.Sim.State.Enemies.Count; i++)
        {
            Assert.Equal(a.Sim.State.Enemies[i].Id, b.Sim.State.Enemies[i].Id);
            Assert.Equal(a.Sim.State.Enemies[i].Hp, b.Sim.State.Enemies[i].Hp);
            Assert.Equal(a.Sim.State.Enemies[i].Tile, b.Sim.State.Enemies[i].Tile);
            Assert.Equal(a.Sim.State.Enemies[i].Progress, b.Sim.State.Enemies[i].Progress);
        }
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State.Projectiles),
            JsonSerializer.Serialize(b.Sim.State.Projectiles));
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State.CorpsePiles),
            JsonSerializer.Serialize(b.Sim.State.CorpsePiles));
        // Strongest pin: the whole RunState is byte-identical.
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }

    [Fact]
    public void CombatPath_DrawsNoRng()
    {
        // AC 8 (M3-004 Cycle 8 rewrite): isolated combat run (no script, no
        // trickle) with a SINGLE cinderling killed exactly once. The first-kill
        // drop guarantee draws nothing, so the sample rack is identical across
        // DIFFERENT seeds — the old wave-1 form diverges once repeat-kill drops
        // draws become seed-dependent. Pins: RunState byte-identical across
        // seeds, main Rng never moves, drops stream stays at its pre-combat
        // position. If this fails, combat drew from a seeded source — fix by
        // construction, not by reseeding.
        var a = MakeIsolatedCombatRun(seed: 1234);
        var b = MakeIsolatedCombatRun(seed: 9999);
        foreach (Bloomfall.Sim.Run run in new[] { a, b })
        {
            PlantThornBulb(run.Sim, new Vec2i(12, 7));
            run.Sim.State.Enemies.Add(new Enemy
            {
                Id = 1,
                TypeId = "cinderling",
                Hp = 20,
                LeakDamage = 2,
                SpeedTilesPerSec = 0f, // stationary at Chebyshev 4 of the thorn at [12,7]
                Movement = "ground",
                Tile = new Vec2i(12, 3),
            });
        }

        var dropsBeforeA = a.Sim.Streams.Get("drops").GetState();
        var dropsBeforeB = b.Sim.Streams.Get("drops").GetState();
        var mainBeforeA = a.Sim.Rng.GetState();
        var mainBeforeB = b.Sim.Rng.GetState();
        AdvanceTicks(a.Sim, 200);
        AdvanceTicks(b.Sim, 200);

        Assert.Empty(a.Sim.State.Enemies); // killed once (two thorn hits, 15 dmg each)
        Assert.Empty(b.Sim.State.Enemies);
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
        Assert.Equal(mainBeforeA, a.Sim.Rng.GetState()); // combat draws no main RNG
        Assert.Equal(mainBeforeB, b.Sim.Rng.GetState());
        Assert.Equal(dropsBeforeA, a.Sim.Streams.Get("drops").GetState()); // first kill = zero draws
        Assert.Equal(dropsBeforeB, b.Sim.Streams.Get("drops").GetState());
    }

    // ---------- Cycle 7: anti-air targeting (M3-004, AC 7) ----------

    [Fact]
    public void Targeting_AirEligibility_DataDriven()
    {
        // M3-004 Cycle 7 (AC 7): golden data pin — hum carries hits_air true;
        // every other golden organ (incl. thorn) leaves it false (golden hum
        // stays stat-less until M4 firing mechanics).
        OrganCatalog catalog = OrganCatalog.Load(Path.Combine(GoldenDataDir, "organs.json"));
        Assert.True(catalog.Find("hum")!.HitsAir);
        foreach (string id in new[] { "thorn", "lash", "spit", "leech", "lure", "beacon", "rootlock", "eye" })
            Assert.False(catalog.Find(id)!.HitsAir);

        // Unit pin: SelectTarget(..., hitsAir: true) returns the flying enemy
        // within range; hitsAir: false → null for a flying-only field;
        // burrower stays ineligible (M4); ground is eligible under both.
        static EnemyStats NoStats(Enemy e) => new EnemyStats(0, 0, 0f);
        Vec2i from = new(12, 7); // range 4 covers every tile below

        Enemy flying = new() { Id = 1, TypeId = "ash_moth", Movement = "flying", Tile = new Vec2i(12, 4) };
        Enemy ground = new() { Id = 2, TypeId = "cinderling", Movement = "ground", Tile = new Vec2i(12, 6) };
        Enemy burrower = new() { Id = 3, TypeId = "burrower", Movement = "burrower", Tile = new Vec2i(12, 5) };

        // Flying-only field: hitsAir true → the moth; false → null.
        Assert.Equal(1, Targeting.SelectTarget(from, 4, new[] { flying }, NoStats, hitsAir: true)!.Id);
        Assert.Null(Targeting.SelectTarget(from, 4, new[] { flying }, NoStats, hitsAir: false));

        // Mixed field: nearest eligible wins — ground (Chebyshev 1) beats the
        // flying moth (3); the burrower (2) is never eligible (M4).
        Assert.Equal(2, Targeting.SelectTarget(from, 4, new[] { flying, ground, burrower }, NoStats, hitsAir: true)!.Id);

        // Out of range: flying beyond Chebyshev 4 → null even with hitsAir.
        Enemy far = new() { Id = 4, TypeId = "ash_moth", Movement = "flying", Tile = new Vec2i(12, 12) };
        Assert.Null(Targeting.SelectTarget(from, 4, new[] { far }, NoStats, hitsAir: true));
    }

    [Fact]
    public void HumKillsAshMoth_Integration()
    {
        // M3-004 Cycle 7 (AC 7): inline organ catalog — real thorn + a hum def
        // carrying dmg 12, rate 1.0, rng 4, projectile_speed 10, hits_air true.
        // Bulb+hum at [12,7] fires at the marching ash_moth (flying, 3.5 t/s,
        // crossings t18/35/52/…): first eligible tick t52 (Chebyshev 4), hit
        // ~t71 (12 × 1.25 band = 15 → Hp 10), second fire t112 → hit ~t118
        // kills (25 HP). First ash_moth kill guarantees the primary hum onto
        // the run-start rack; zero drops draws.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        OrganDef thorn = OrganCatalog.Load(Path.Combine(GoldenDataDir, "organs.json")).Find("thorn")!;
        var hum = new OrganDef("hum", "sonic_pulse_hits_air_stuns",
            Dmg: 12, Rate: 1.0, Rng: 4, ProjectileSpeed: 10.0, HitsAir: true);
        sim.Organs = new OrganCatalog(new Dictionary<string, OrganDef>(StringComparer.Ordinal)
        {
            ["thorn"] = thorn,
            ["hum"] = hum,
        });

        PlantOutcome outcome = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(12, 7), "bulb", new[] { "hum" }));
        Assert.True(outcome.Ok, outcome.Detail);

        sim.State.Enemies.Add(new Enemy
        {
            Id = 1,
            TypeId = "ash_moth",
            Hp = 25,
            LeakDamage = 3,
            SpeedTilesPerSec = 3.5f,
            Movement = "flying",
            Tile = new Vec2i(12, 0),
        });

        var dropsBefore = sim.Streams.Get("drops").GetState();
        AdvanceTicks(sim, 150); // kill ~t118, before the leak tick t138

        Assert.Empty(sim.State.Enemies);
        Assert.NotEmpty(sim.State.CorpsePiles); // the moth died, not leaked
        Assert.Equal(100, sim.State.SapLevel);  // no leak damage — killed in flight range
        Assert.Equal(new[] { "ash_moth" }, sim.State.FirstKilledTypes);
        Assert.Equal(new[] { "thorn", "lure", "hum" }, sim.State.Samples.Items);
        Assert.Equal(dropsBefore, sim.Streams.Get("drops").GetState()); // first kill = zero draws

        // Ground-only half: thorn (hits_air unset → false) never fires at a
        // flying-only field — the moth walks through and leaks (Sap 97).
        var run2 = MakeIsolatedCombatRun();
        SimType sim2 = run2.Sim;
        PlantThornBulb(sim2, new Vec2i(12, 7));
        sim2.State.Enemies.Add(new Enemy
        {
            Id = 1,
            TypeId = "ash_moth",
            Hp = 25,
            LeakDamage = 3,
            SpeedTilesPerSec = 3.5f,
            Movement = "flying",
            Tile = new Vec2i(12, 0),
        });

        for (int i = 0; i < 138; i++)
        {
            sim2.Advance(TickClock.Dt);
            Assert.Empty(sim2.State.Projectiles); // never a shot at the moth
        }
        Assert.Empty(sim2.State.Enemies); // leaked at t138
        Assert.Equal(97, sim2.State.SapLevel);
    }
}