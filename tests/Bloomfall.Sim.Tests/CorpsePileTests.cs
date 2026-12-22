using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M1-003-projectiles-corpse-piles Cycle 5 (AC 6, GDD §7.1): corpse-pile
/// formation and joining. Pinned rule: a death records a solo entry
/// (Members = 1, AgeSeconds = 0) at the death tile; adjacent entries
/// (Chebyshev ≤ 1 — the single pinned metric) merge into ONE pile at the
/// triggering death's tile when the members-inclusive count reaches ≥ 3,
/// members summed and age = max of the formed piles' ages (0 for young
/// merges; never reset by joins — the formation clock survives).
/// Same-tick deaths resolve in Id order. Piles are inert in M1-003 — decay →
/// Compost/Fertility harvest lands M2-001. All tests drive the pure sim
/// (net8.0, no Godot); kills are set via Hp = 0 and caught by the combat-step
/// death sweep the tick after.
/// </summary>
public class CorpsePileTests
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
    /// enemies and piles only (same shape as CombatTests).</summary>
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

    [Fact]
    public void SoloDeath_RecordsSingleMemberEntry()
    {
        // AC 6: one death → exactly one pile entry at the death tile,
        // Members = 1, AgeSeconds = 0 (age counts from the tick after
        // formation). Inert: no Compost, no fertility change (M2-001).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy enemy = MakeEnemy(1, new Vec2i(12, 5));
        sim.State.Enemies.Add(enemy);

        KillAndSweep(sim, enemy); // death tick: pile forms at Age 0

        Assert.Empty(sim.State.Enemies); // death resolved (removed from march list)
        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(12, 5), pile.Tile);
        Assert.Equal(1, pile.Members);
        Assert.Equal(0, pile.AgeSeconds);

        // Inert in M1-003: aging runs, but nothing is harvested.
        AdvanceTicks(sim, 30);
        Assert.Single(sim.State.CorpsePiles);
        Assert.True(sim.State.CorpsePiles[0].AgeSeconds > 0.4, "piles age per combat tick");
        Assert.Equal(0, run.Sim.State.Compost.Amount);
        Assert.Equal(0.2, run.Sim.State.Fertility.Value, precision: 6);
    }

    [Fact]
    public void ThirdDeath_MergesAdjacentEntries()
    {
        // AC 6 (pinned merge rule): two solo entries within Chebyshev 1 stay
        // separate (members-inclusive count 2 < 3); the third death adjacent to
        // both triggers ONE merged pile at the triggering death's tile,
        // Members = 3, age timer starts (formation age = max of the formed
        // piles' ages; 0 for young merges).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy a = MakeEnemy(1, new Vec2i(12, 5), hp: 20);
        Enemy b = MakeEnemy(2, new Vec2i(12, 6), hp: 20); // Chebyshev 1 from a
        Enemy c = MakeEnemy(3, new Vec2i(13, 5), hp: 20); // Chebyshev 1 from both
        sim.State.Enemies.AddRange(new[] { a, b, c });

        KillAndSweep(sim, a); // solo at [12,5]
        KillAndSweep(sim, b); // adjacent to a, count 2 < 3 → separate solo at [12,6]
        Assert.Equal(2, sim.State.CorpsePiles.Count);

        KillAndSweep(sim, c); // adjacent to both → merge at trigger tile [13,5]

        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(13, 5), pile.Tile); // triggering death's tile
        Assert.Equal(3, pile.Members);
        Assert.Equal(0, pile.AgeSeconds); // formation age = max of formed ages; 0 here (all piles young)
    }

    [Fact]
    public void DiagonalDeath_Joins()
    {
        // AC 6 (pinned metric): Chebyshev-1 diagonal counts as adjacency.
        // Form a pile, let it age, then kill diagonally adjacent → joins the
        // merged pile at the trigger tile; age is NOT reset (only the per-tick
        // aging applies).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy a = MakeEnemy(1, new Vec2i(12, 5), hp: 20);
        Enemy b = MakeEnemy(2, new Vec2i(12, 6), hp: 20);
        Enemy c = MakeEnemy(3, new Vec2i(13, 5), hp: 20);
        sim.State.Enemies.AddRange(new[] { a, b, c });

        KillAndSweep(sim, a);
        KillAndSweep(sim, b);
        KillAndSweep(sim, c); // merged pile at [13,5], Members 3
        AdvanceTicks(sim, 30); // pile ages ~0.5 s

        double ageBefore = sim.State.CorpsePiles[0].AgeSeconds;
        Assert.Equal(3, sim.State.CorpsePiles[0].Members);

        Enemy d = MakeEnemy(4, new Vec2i(14, 6), hp: 20); // diagonal (Chebyshev 1) from [13,5]
        sim.State.Enemies.Add(d);
        KillAndSweep(sim, d); // join: Members 4, age = ageBefore + Dt (never reset)

        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(14, 6), pile.Tile); // merged at the trigger tile
        Assert.Equal(4, pile.Members);
        Assert.True(Math.Abs(pile.AgeSeconds - (ageBefore + TickClock.Dt)) < 1e-6,
            "join never resets age — only per-tick aging applies");
    }

    [Fact]
    public void DeathTwoTilesAway_DoesNotJoin()
    {
        // AC 6: Chebyshev 2 → not adjacent → separate entries.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy a = MakeEnemy(1, new Vec2i(12, 5), hp: 20);
        Enemy b = MakeEnemy(2, new Vec2i(12, 7), hp: 20); // Chebyshev 2 from a
        sim.State.Enemies.AddRange(new[] { a, b });

        KillAndSweep(sim, a);
        KillAndSweep(sim, b);

        Assert.Equal(2, sim.State.CorpsePiles.Count);
        Assert.Contains(sim.State.CorpsePiles, p => p.Tile == new Vec2i(12, 5) && p.Members == 1);
        Assert.Contains(sim.State.CorpsePiles, p => p.Tile == new Vec2i(12, 7) && p.Members == 1);
    }

    [Fact]
    public void LaterDeath_JoinsFormedPile_AgeUnchanged()
    {
        // AC 6: death adjacent to a FORMED pile (≥ 3 members) joins it —
        // Members++, age continues from formation (never reset by the join).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy a = MakeEnemy(1, new Vec2i(12, 5), hp: 20);
        Enemy b = MakeEnemy(2, new Vec2i(12, 6), hp: 20);
        Enemy c = MakeEnemy(3, new Vec2i(13, 6), hp: 20);
        sim.State.Enemies.AddRange(new[] { a, b, c });

        KillAndSweep(sim, a);
        KillAndSweep(sim, b);
        KillAndSweep(sim, c); // formed pile at trigger tile [13,6], Members 3
        CorpsePile formed = sim.State.CorpsePiles[0];
        Assert.Equal(new Vec2i(13, 6), formed.Tile);
        AdvanceTicks(sim, 60); // formed pile ages 1.0 s

        double ageBefore = formed.AgeSeconds;
        Assert.Equal(3, formed.Members);

        Enemy d = MakeEnemy(4, new Vec2i(13, 7), hp: 20); // orthogonally adjacent
        sim.State.Enemies.Add(d);
        KillAndSweep(sim, d);

        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(13, 7), pile.Tile); // merged at the trigger tile
        Assert.Equal(4, pile.Members); // Members++
        Assert.True(Math.Abs(pile.AgeSeconds - (ageBefore + TickClock.Dt)) < 1e-6,
            "age unchanged by the join (only per-tick aging applies)");
    }

    [Fact]
    public void FormedJoin_MultipleFormedPiles_TakesMaxAge()
    {
        // AC 8 (M2-001 doc-fix pin, evaluator note 4): joining MULTIPLE formed
        // piles takes the MAX of the formed ages (the docs previously said
        // "min" — the code rule was already correct). Two formed piles (3
        // members each) + one new death = 7 members; age = max(8, 5) plus the
        // death tick's own aging (step (c) ages piles before step (d) records
        // the merge — precision tolerance, not exact equality).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;

        // Cluster 1: three deaths form pile F1 (Members 3) at [13,5].
        Enemy p1 = MakeEnemy(1, new Vec2i(14, 5), hp: 20);
        Enemy p2 = MakeEnemy(2, new Vec2i(14, 6), hp: 20);
        Enemy p3 = MakeEnemy(3, new Vec2i(13, 5), hp: 20);
        sim.State.Enemies.AddRange(new[] { p1, p2, p3 });
        KillAndSweep(sim, p1);
        KillAndSweep(sim, p2);
        KillAndSweep(sim, p3); // formed pile Members 3 at [13,5]

        // Cluster 2: three deaths form pile F2 (Members 3) at [11,4] —
        // Chebyshev 2 from [13,5], so cluster 1's pile isn't swept in.
        Enemy r1 = MakeEnemy(4, new Vec2i(10, 3), hp: 20);
        Enemy r2 = MakeEnemy(5, new Vec2i(10, 4), hp: 20);
        Enemy r3 = MakeEnemy(6, new Vec2i(11, 4), hp: 20);
        sim.State.Enemies.AddRange(new[] { r1, r2, r3 });
        KillAndSweep(sim, r1);
        KillAndSweep(sim, r2);
        KillAndSweep(sim, r3); // formed pile Members 3 at [11,4]

        CorpsePile f1 = sim.State.CorpsePiles.Single(p => p.Tile == new Vec2i(13, 5));
        CorpsePile f2 = sim.State.CorpsePiles.Single(p => p.Tile == new Vec2i(11, 4));
        Assert.Equal(3, f1.Members);
        Assert.Equal(3, f2.Members);
        f1.AgeSeconds = 8.0; // pin the formed ages
        f2.AgeSeconds = 5.0;

        Enemy s = MakeEnemy(7, new Vec2i(12, 5), hp: 20); // Chebyshev 1 from both formed piles
        sim.State.Enemies.Add(s);
        KillAndSweep(sim, s); // merge: Members 7, age = max(8, 5) + Dt

        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(12, 5), pile.Tile); // merged at the trigger tile
        Assert.Equal(7, pile.Members);
        Assert.True(Math.Abs(pile.AgeSeconds - (8.0 + TickClock.Dt)) < 1e-4,
            "max of formed ages wins (8 + this tick's aging), not min");
    }

    [Fact]
    public void SameTickDeaths_ResolveInIdOrder()
    {
        // AC 6 (determinism pin): two deaths on one tick resolve in Id order —
        // added out of order (Id 2 first) to prove Id order, not insertion
        // order, drives the record/merge sequence.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy two = MakeEnemy(2, new Vec2i(12, 5));
        Enemy one = MakeEnemy(1, new Vec2i(12, 6)); // Chebyshev 1 from two
        sim.State.Enemies.AddRange(new[] { two, one });

        sim.Advance(TickClock.Dt); // one tick: both die (Hp 0), Id order

        Assert.Empty(sim.State.Enemies);
        Assert.Equal(2, sim.State.CorpsePiles.Count); // count 2 < 3 → two solos
        // Id 1 resolves first: its entry is recorded first.
        Assert.Equal(new Vec2i(12, 6), sim.State.CorpsePiles[0].Tile);
        Assert.Equal(1, sim.State.CorpsePiles[0].Members);
        Assert.Equal(new Vec2i(12, 5), sim.State.CorpsePiles[1].Tile);
        Assert.Equal(1, sim.State.CorpsePiles[1].Members);
    }
}