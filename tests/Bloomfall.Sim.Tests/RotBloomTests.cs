using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-003 Cycle 4 (AC 4 + AC 8 mechanics): the rot bloom rule — while
/// Fertility is above data/fertility.json `rot_bloom_threshold` (0.6), every
/// corpse pile converts to corpse-source rot tiles, bypassing the 45 s decay
/// and 90 s rot timers and paying no Compost or Fertility (payouts live in
/// the safe band). One-shot latch via <see cref="RunState.FirstRotBloomFired"/>
/// (impl-plan Cycle 4: "latch is one-shot — set on first bloom; subsequent
/// ticks do not re-fire"). GDD §7 line 142 / ARCHITECTURE §3.6.
/// </summary>
public class RotBloomTests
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
    /// piles only (same shape as CorpseDecayTests). Golden data wires
    /// rot_bloom_threshold = 0.6 and starting fertility 0.2.</summary>
    private static Bloomfall.Sim.Run MakeIsolatedCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.Script = null;
        run.Sim.SapTricklePerSecond = 0;
        return run;
    }

    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Fresh pile seeded at age 0 (bloom bypasses timers — age is irrelevant).</summary>
    private static CorpsePile FreshPile(int x, int y) => new()
    {
        Tile = new Vec2i(x, y),
        Members = 3,
        AgeSeconds = 0,
    };

    [Fact]
    public void RotBloom_AboveThreshold_ConvertsPile()
    {
        // AC 4: Fertility 0.65 > threshold 0.6 → the fresh pile converts to a
        // Source = "corpse" rot tile on the first tick above threshold; no
        // decay payout (Compost +0, Fertility +0 — payouts live in the safe
        // band); the one-shot latch is set.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.Fertility.Value = 0.65;
        sim.State.CorpsePiles.Add(FreshPile(12, 5));

        AdvanceTicks(sim, 1);

        Assert.Empty(sim.State.CorpsePiles);
        RotTile rot = Assert.Single(sim.State.RotTiles);
        Assert.Equal(new Vec2i(12, 5), rot.Tile);
        Assert.Equal("corpse", rot.Source);
        Assert.Equal(0, sim.State.Compost.Amount); // no payout
        Assert.Equal(0.65, sim.State.Fertility.Value, precision: 5); // no payout
        Assert.True(sim.State.FirstRotBloomFired);
    }

    [Fact]
    public void RotBloom_AtOrBelowThreshold_PileSurvives()
    {
        // Strict `>`: Fertility exactly at the threshold (0.6) does NOT bloom —
        // the pile survives as a pile (and never decay-grants: age 0.2 s < 45 s).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.Fertility.Value = 0.6;
        sim.State.CorpsePiles.Add(FreshPile(12, 5));

        AdvanceTicks(sim, 12); // age ≈ 0.2 s — well under the 45 s decay timer

        Assert.Equal(0.6, sim.State.Fertility.Value, precision: 5);
        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(CorpsePileState.Fresh, pile.State);
        Assert.Empty(sim.State.RotTiles);
        Assert.False(sim.State.FirstRotBloomFired);
    }

    [Fact]
    public void RotBloom_BypassesDecayTimers()
    {
        // AC 4: bloom bypasses the 45 s decay and 90 s rot timers — an age-0 s
        // pile blooms on the very first tick above threshold.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.Fertility.Value = 0.65;
        sim.State.CorpsePiles.Add(FreshPile(12, 6));

        AdvanceTicks(sim, 1); // age ≈ 0.017 s ≪ 45 s decay threshold

        Assert.Empty(sim.State.CorpsePiles);
        RotTile rot = Assert.Single(sim.State.RotTiles);
        Assert.Equal(new Vec2i(12, 6), rot.Tile);
        Assert.Equal("corpse", rot.Source);
        Assert.True(sim.State.FirstRotBloomFired);
    }

    [Fact]
    public void RotBloom_LatchFiresOnce()
    {
        // One-shot latch: after the first bloom, subsequent ticks do not
        // re-fire — a fresh pile placed while Fertility is still above the
        // threshold survives as a pile (no second bloom conversion).
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.Fertility.Value = 0.65;
        sim.State.CorpsePiles.Add(FreshPile(12, 5));

        AdvanceTicks(sim, 1); // first bloom fires, latch set
        Assert.True(sim.State.FirstRotBloomFired);

        sim.State.CorpsePiles.Add(FreshPile(12, 7)); // fresh pile, still > threshold
        AdvanceTicks(sim, 12); // no re-fire

        Assert.Equal(1, sim.State.RotTiles.Count); // only the first bloom's rot tile
        CorpsePile pile = Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(new Vec2i(12, 7), pile.Tile);
        Assert.Equal(CorpsePileState.Fresh, pile.State);
    }

    [Fact]
    public void RotBloom_DriveFertilityViaDecayGrants()
    {
        // AC 8 mechanics (unit-level; the empirical crossing wave is QA-only,
        // story-plan AC 8 / Risk 2): 11 fresh piles decay at 45 s (2700 ticks),
        // each paying +8 Compost / +0.04 Fertility → +0.44 total (0.2 → 0.64 >
        // 0.6) → the bloom pass converts ALL 11 piles to corpse-source rot the
        // same tick, no bloom payout; Compost = starting + 11 × 8 decay grants.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        for (int i = 0; i < 11; i++)
            sim.State.CorpsePiles.Add(FreshPile(12, 5 + i)); // direct placement — no merge

        AdvanceTicks(sim, 2700); // 45 s — every pile crosses on the final tick

        Assert.Equal(88, sim.State.Compost.Amount); // 11 × 8 decay grants
        Assert.Equal(0.64, sim.State.Fertility.Value, precision: 5); // 0.2 + 11 × 0.04
        Assert.Empty(sim.State.CorpsePiles); // bloom pass consumed every pile
        Assert.Equal(11, sim.State.RotTiles.Count);
        Assert.All(sim.State.RotTiles, r => Assert.Equal("corpse", r.Source));
        Assert.True(sim.State.FirstRotBloomFired);
    }
}