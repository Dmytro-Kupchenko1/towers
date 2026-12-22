using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-001 corpse-decay-fertility: the corpse pile lifecycle (GDD §7.1 /
/// ARCHITECTURE §3.4 three-state machine Fresh → Decaying → RotTile).
/// Pinned arithmetic (impl-plan): 45 s = 2700 ticks, 90 s = 5400, 10 s = 600
/// at 60 Hz. Aging is CombatStep (c) `+= Dt`; piles placed directly into
/// state start at the seeded AgeSeconds, so threshold crossings seed
/// AgeSeconds = 44.9 / 89.9 and advance ~12 ticks (never assert exact tick
/// counts — Risk #1 float drift). Decay grant is one-shot (state transition
/// is the latch); no RNG is drawn anywhere in this story (§3.14).
/// </summary>
public class CorpseDecayTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Isolated combat run: no wave spawns, no sap trickle — hand-placed
    /// enemies and piles only (same shape as CorpsePileTests).</summary>
    private static Bloomfall.Sim.Run MakeIsolatedCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.Spawns = null;
        run.Sim.SapTricklePerSecond = 0;
        return run;
    }

    /// <summary>Stationary hand-placed enemy (speed 0 — never marches or leaks).</summary>
    private static Enemy MakeEnemy(int id, Vec2i tile, int hp = 0) =>
        new()
        {
            Id = id,
            TypeId = "cinderling",
            Hp = hp,
            LeakDamage = 2,
            SpeedTilesPerSec = 0f,
            Movement = "ground",
            Tile = tile,
            Progress = 0f,
        };

    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Kill an enemy and run the combat-step death sweep (one tick).</summary>
    private static void KillAndSweep(SimType sim, Enemy enemy)
    {
        enemy.Hp = 0;
        sim.Advance(TickClock.Dt);
    }

    // ---------- M2-001 Cycle 3: one-shot decay grant at 45 s (AC 1) ----------

    [Fact]
    public void DecayGrant_Crosses45s_OneShot_8Compost_4Pct()
    {
        // AC 1: a Fresh pile crossing 45 s pays decay_banks_compost (8) +
        // decay_fertility_gain (+0.04 → 0.2 + 0.04 = 0.24) EXACTLY ONCE;
        // the state transition Fresh → Decaying is the one-shot latch and the
        // pile persists (three-state machine — ARCHITECTURE §3.4).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = 44.9, // seeded just under the threshold (Risk #1)
        });

        AdvanceTicks(sim, 12); // 0.2 s → age ≈ 45.1, crosses 45 within the window

        Assert.Equal(8, sim.State.Compost.Amount);
        Assert.Equal(0.24, sim.State.Fertility.Value, precision: 5);

        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(CorpsePileState.Decaying, pile.State); // latch set; pile persists

        // One-shot: 30 more ticks (age ≈ 45.6, still < 90) grant nothing again.
        AdvanceTicks(sim, 30);
        Assert.Equal(8, sim.State.Compost.Amount);
        Assert.Equal(0.24, sim.State.Fertility.Value, precision: 5);
        Assert.Equal(CorpsePileState.Decaying, sim.State.CorpsePiles[0].State);
    }

    [Fact]
    public void DecayGrant_TwoPilesSameTick_ResolvesInListOrder()
    {
        // AC 1 (determinism pin): two piles crossing on the same tick resolve
        // in State.CorpsePiles list order — additive grants, no RNG, no
        // reordering. Both pay 8 Compost + 0.04 Fertility.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = 44.9,
        });
        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 6), // Chebyshev 1 from the first (no merge — direct placement)
            Members = 3,
            AgeSeconds = 44.9,
        });

        AdvanceTicks(sim, 12);

        Assert.Equal(16, sim.State.Compost.Amount); // 2 × 8
        Assert.Equal(0.28, sim.State.Fertility.Value, precision: 5); // 0.2 + 2 × 0.04
        Assert.Equal(2, sim.State.CorpsePiles.Count);
        Assert.All(sim.State.CorpsePiles, p => Assert.Equal(CorpsePileState.Decaying, p.State));
    }

    // ---------- M2-001 Cycle 4: rot conversion at 90 s (AC 2) ----------

    [Fact]
    public void RotConversion_At90s_PileRemoved_RotTilePlaced()
    {
        // AC 2: a pile crossing 90 s is removed from State.CorpsePiles and
        // leaves exactly one RotTile at its tile. The 45 s decay grant fired
        // on the way (one-shot latch) — lifecycle: +8 Compost, +0.04
        // Fertility (0.2 → 0.24), Fresh → Decaying → rot tile.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = 89.9, // seeded just under the rot threshold (Risk #1)
        });

        AdvanceTicks(sim, 12); // 0.2 s → age ≈ 90.1, crosses 90 within the window

        Assert.Empty(sim.State.CorpsePiles); // pile consumed by conversion
        RotTile rot = Assert.Single(sim.State.RotTiles);
        Assert.Equal(new Vec2i(12, 5), rot.Tile);

        // Decay grant already paid on the way past 45 s (same tick window).
        Assert.Equal(8, sim.State.Compost.Amount);
        Assert.Equal(0.24, sim.State.Fertility.Value, precision: 5);
    }

    [Fact]
    public void RotConversion_OccupiedTile_NoDuplicate()
    {
        // AC 2 (idempotence pin): a RotTile already exists at the pile's tile —
        // conversion past 90 s removes the pile but adds NO second rot tile;
        // the existing rot tile keeps aging (never replaced/reset).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = 89.9,
        });
        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5), AgeSeconds = 3 });

        AdvanceTicks(sim, 12);

        Assert.Empty(sim.State.CorpsePiles);
        Assert.Single(sim.State.RotTiles); // no duplicate on the occupied tile
        Assert.Equal(3 + 12 * TickClock.Dt, sim.State.RotTiles[0].AgeSeconds, precision: 5);
        Assert.Equal(8, sim.State.Compost.Amount); // decay grant still paid once
    }

    // ---------- M2-001 Cycle 5: rot poison — 10 s C.1 trigger (AC 3) ----------

    [Fact]
    public void Poison_StandingOnRot_10sFiresTrigger()
    {
        // AC 3 / GDD C.1 (line 482): 10 CONSECUTIVE seconds standing on a rot
        // tile latches ToxicSoilTriggered. Direct state manipulation —
        // organisms are static Sprouts (risk #9). 590 ticks ≈ 9.83 s → not yet;
        // +11 ticks (601 ≈ 10.02 s) → fired. No mutation, no HP damage
        // (organisms have no HP — risk #3; mutation is M5-001).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5) });
        sim.State.Organisms.Add(new Organism { Tile = new Vec2i(12, 5) });

        AdvanceTicks(sim, 590); // ≈ 9.83 s

        Organism organism = Assert.Single(sim.State.Organisms);
        Assert.False(organism.ToxicSoilTriggered);
        Assert.True(organism.RotStandingSeconds > 9.7, $"counter should be ≈9.83 s, got {organism.RotStandingSeconds}");

        AdvanceTicks(sim, 11); // total 601 ticks ≈ 10.02 s ≥ 10

        Assert.True(organism.ToxicSoilTriggered); // latch (exposure for M5-001)
    }

    [Fact]
    public void Poison_OffTile_ResetsCounter()
    {
        // AC 3 (C.1 step-off rule): stepping off a rot tile resets the
        // consecutive counter to 0; re-standing restarts the count from 0.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5) });
        sim.State.Organisms.Add(new Organism { Tile = new Vec2i(12, 5) });

        AdvanceTicks(sim, 300); // 5 s — counter partway, not triggered
        Organism organism = Assert.Single(sim.State.Organisms);
        Assert.True(organism.RotStandingSeconds > 4.9);
        Assert.False(organism.ToxicSoilTriggered);

        // Step off: remove the rot tile, tick once → counter resets to 0.
        sim.State.RotTiles.Clear();
        AdvanceTicks(sim, 1);
        Assert.Equal(0, organism.RotStandingSeconds);

        // Re-standing restarts the count from 0 (one tick → exactly one Dt).
        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5) });
        AdvanceTicks(sim, 1);
        Assert.Equal(TickClock.Dt, organism.RotStandingSeconds, precision: 5);
        Assert.False(organism.ToxicSoilTriggered);
    }

    // ---------- M2-001 Cycle 6: sickle harvest seam (AC 4) ----------

    [Theory]
    [InlineData(0, 0.2)]          // age 0 → prorated fertility +0
    [InlineData(15, 0.21333)]     // (15/45)×0.04 ≈ 0.01333 — C3 tutorial beat (~+1%)
    [InlineData(44, 0.23911)]     // (44/45)×0.04 ≈ 0.03911
    public void Harvest_FreshPile_ProratedFertility_Age0_15_44(double ageSeconds, double expectedFertility)
    {
        // AC 4 / C4: a Fresh pile harvests for sickle_banks_compost (12)
        // Compost + age-prorated Fertility (sickle_fertility_prorated_by_age),
        // capped at sickle_fertility_cap (0.04). Pile cleared from state.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = ageSeconds,
        });

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok);
        Assert.Equal(HarvestRejection.None, outcome.Rejected);
        Assert.Equal(12, sim.State.Compost.Amount);
        Assert.Equal(expectedFertility, sim.State.Fertility.Value, precision: 5);
        Assert.Empty(sim.State.CorpsePiles); // pile cleared
    }

    [Theory]
    [InlineData(45)]  // (45/45)×0.04 = 0.04 — exactly the cap
    [InlineData(90)]  // (90/45)×0.04 = 0.08 clamped by sickle_fertility_cap
    public void Harvest_DecayingPile_CappedAt4Pct_Age45_90(double ageSeconds)
    {
        // AC 4: a Decaying pile (decay grant already paid) harvests +12
        // Compost + min(prorated, 0.04 cap) Fertility. Pile cleared.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = ageSeconds,
            State = CorpsePileState.Decaying,
        });

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok);
        Assert.Equal(12, sim.State.Compost.Amount);
        Assert.Equal(0.24, sim.State.Fertility.Value, precision: 5); // 0.2 + 0.04 cap
        Assert.Empty(sim.State.CorpsePiles);
    }

    [Fact]
    public void Harvest_RotTile_12Compost_NoFertility()
    {
        // AC 4 / §7.1 line 149 (risk #2 pin): the sickle clears a rot tile for
        // 12 Compost and +0 Fertility — no proration (rot has no pile age).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5), AgeSeconds = 30 });

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok);
        Assert.Equal(12, sim.State.Compost.Amount);
        Assert.Equal(0.2, sim.State.Fertility.Value, precision: 5); // unchanged
        Assert.Empty(sim.State.RotTiles); // rot cleared
    }

    [Fact]
    public void Harvest_EmptyTile_Rejected()
    {
        // AC 4: no pile/rot at the tile → NothingToHarvest; wallets untouched.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.False(outcome.Ok);
        Assert.Equal(HarvestRejection.NothingToHarvest, outcome.Rejected);
        Assert.Equal(0, sim.State.Compost.Amount);
        Assert.Equal(0.2, sim.State.Fertility.Value, precision: 5);
    }

    [Theory]
    [InlineData(RunPhase.Scouting)]
    [InlineData(RunPhase.Victory)]
    [InlineData(RunPhase.Defeat)]
    public void Harvest_PhaseGate_ScoutingAndVictoryDefeatRejected(RunPhase phase)
    {
        // AC 4 (evaluator note 2): mirror PlantOrganism's gate exactly —
        // Combat and Tending only. The phase gate is checked FIRST, so a pile
        // sitting on the tile does not save an illegal phase (first-failure
        // order pinned: phase → target).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.Phase = phase;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = 10,
        });

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.False(outcome.Ok);
        Assert.Equal(HarvestRejection.PhaseIllegal, outcome.Rejected);
        Assert.Single(sim.State.CorpsePiles); // pile untouched
        Assert.Equal(0, sim.State.Compost.Amount);
    }

    [Fact]
    public void Harvest_TendingPhase_Succeeds()
    {
        // AC 4: commands apply immediately in Tending (ARCHITECTURE §3.1) —
        // no tick advance needed, harvest resolves on call.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.Phase = RunPhase.Tending;

        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(12, 5),
            Members = 3,
            AgeSeconds = 10,
        });

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok);
        Assert.Equal(12, sim.State.Compost.Amount);
        Assert.Equal(0.2 + (10.0 / 45.0) * 0.04, sim.State.Fertility.Value, precision: 5);
    }

    [Fact]
    public void DecayThenHarvest_DoubleDip_20Compost_8Pct()
    {
        // AC 4 / evaluator note 1 pin: kill → decay at 45 s (+8 Compost,
        // +0.04 Fertility, one-shot latch) → harvest at ≈60 s (+12 Compost,
        // +0.04 cap) = +20 Compost, Fertility 0.2 → 0.28 (+8%). If the decay
        // grant fired twice (no latch), this test catches it (risk #2).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        Enemy enemy = MakeEnemy(1, new Vec2i(12, 5));
        sim.State.Enemies.Add(enemy);
        KillAndSweep(sim, enemy); // death sweep records a solo pile (Members 1, age 0)

        AdvanceTicks(sim, 2712); // ≈45.2 s → decay grant crossed 45 s (+8, +0.04)
        Assert.Equal(8, sim.State.Compost.Amount);
        Assert.Equal(0.24, sim.State.Fertility.Value, precision: 5);

        AdvanceTicks(sim, 900); // ≈60.2 s total — still < 90 s (no rot yet)
        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok);
        Assert.Equal(20, sim.State.Compost.Amount);              // 8 decay + 12 sickle
        Assert.Equal(0.28, sim.State.Fertility.Value, precision: 5); // +4% decay +4% cap
        Assert.Empty(sim.State.CorpsePiles);
    }

    // ---------- M2-001 Cycle 7: Maw eating stub (AC 7) ----------

    [Fact]
    public void MawEat_InRadius_PilesAndRot_12Compost_NoFertility()
    {
        // AC 7: the Maw eats terrain — corpse piles AND rot tiles — within
        // Chebyshev eat_radius_tiles (1), paying decay_banks_compost ×
        // eat_decay_rate_multiplier = 8 × 1.5 = 12 Compost per target
        // (computed from data, not a literal) + eat_fertility_gain = +0
        // Fertility. Organisms are NOT eaten (terrain only).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        int payout = (int)(sim.CorpsePile.DecayBanksCompost * sim.Maw.EatDecayRateMultiplier);
        Assert.Equal(12, payout); // data pin: 8 × 1.5

        Vec2i mawTile = new Vec2i(12, 5);
        sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(12, 6), Members = 3, AgeSeconds = 10 }); // Chebyshev 1
        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(13, 5), AgeSeconds = 5 }); // Chebyshev 1 (diagonal)
        sim.State.Organisms.Add(new Organism { Tile = mawTile }); // on the Maw tile — untouched

        int eaten = sim.MawEat(mawTile);

        Assert.Equal(2, eaten); // pile + rot; the organism doesn't count
        Assert.Equal(2 * payout, sim.State.Compost.Amount); // 24
        Assert.Equal(0.2, sim.State.Fertility.Value, precision: 5); // +eat_fertility_gain = +0
        Assert.Empty(sim.State.CorpsePiles);
        Assert.Empty(sim.State.RotTiles);
        Assert.Single(sim.State.Organisms); // Maw eats terrain, not organisms
    }

    [Fact]
    public void MawEat_OutOfRadius_Untouched()
    {
        // AC 7: Chebyshev 2 from the Maw position (radius 1) → untouched.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(14, 5), Members = 3, AgeSeconds = 10 }); // Chebyshev 2
        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 7), AgeSeconds = 5 }); // Chebyshev 2

        int eaten = sim.MawEat(new Vec2i(12, 5));

        Assert.Equal(0, eaten);
        Assert.Single(sim.State.CorpsePiles);
        Assert.Single(sim.State.RotTiles);
        Assert.Equal(0, sim.State.Compost.Amount);
        Assert.Equal(0.2, sim.State.Fertility.Value, precision: 5);
    }

    // ---------- M2-001 Cycle 9: determinism twin-run (AC 9/10) ----------

    /// <summary>Golden-map combat run with a fixed seed (same shape as
    /// CorpsePileTests/CombatTests determinism runs).</summary>
    private static Bloomfall.Sim.Run MakeTwinRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.Spawns = null;
        run.Sim.SapTricklePerSecond = 0;
        return run;
    }

    [Fact]
    public void TwinRuns_SameSeed_ScriptedEvents_IdenticalRunState()
    {
        // AC 9/10: two Runs, same seed, identical scripted event sequence
        // (kill → decay grant → rot conversion → rot poison → sickle harvest →
        // Maw eat) → byte-identical RunState (strongest pin: the WHOLE state,
        // not just the corpse path). M2-001 draws no RNG anywhere, so the
        // identical-seed twin also proves the scripted path never consumes the
        // shared stream; list order (piles/rot/organisms) is pinned too.
        var a = MakeTwinRun();
        var b = MakeTwinRun();

        foreach (Bloomfall.Sim.Run run in new[] { a, b })
        {
            SimType sim = run.Sim;

            Enemy e1 = MakeEnemy(1, new Vec2i(12, 5));
            sim.State.Enemies.Add(e1);
            KillAndSweep(sim, e1); // solo pile at (12,5)

            AdvanceTicks(sim, 5412); // ≈90.2 s → decay grant (+8/+0.04), then rot conversion at (12,5)
            Assert.Single(sim.State.RotTiles);

            sim.State.Organisms.Add(new Organism { Tile = new Vec2i(12, 5) });
            AdvanceTicks(sim, 601); // ≈10.02 s standing on rot → ToxicSoilTriggered latch

            HarvestOutcome harvest = sim.HarvestCorpsePile(new Vec2i(12, 5)); // rot → +12 Compost, +0 Fertility
            Assert.True(harvest.Ok);

            Enemy e2 = MakeEnemy(2, new Vec2i(12, 6));
            sim.State.Enemies.Add(e2);
            KillAndSweep(sim, e2); // solo pile at (12,6)

            int eaten = sim.MawEat(new Vec2i(12, 5)); // Chebyshev 1 → eats the pile at (12,6)
            Assert.Equal(1, eaten);
        }

        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }
}