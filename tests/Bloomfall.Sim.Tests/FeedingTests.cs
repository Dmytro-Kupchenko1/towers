using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-002-sickle-feeding-growth: Compost feeding (GDD §8, AC-8/AC-9/AC-11/
/// AC-12) — stage advancement at data-driven <c>feeding.compost_per_growth_stage</c>
/// (10/stage), the uniform Ancient cap (R-3), the pinned first-failure
/// rejection order, the over-feed latch + reset seam (R-6/D-2), RunState
/// belt/over-feed serializability, and same-seed determinism. No RNG is drawn
/// anywhere in this story.
/// </summary>
public class FeedingTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Fresh run in Combat (M1-001 knowledge #2: tests set the phase
    /// directly — no phase machine until M3-001).</summary>
    private static SimType MakeCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        return run.Sim;
    }

    /// <summary>Plants the golden bulb at the root-node tile (12, 7) — the
    /// PlantingTests precedent.</summary>
    private static Organism PlantBulb(SimType sim)
    {
        PlantOutcome planted = sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(planted.Ok);
        return sim.State.Organisms[0];
    }

    // ---------- Cycle 8: Feeding math + rejections (AC-8) ----------

    [Fact]
    public void Feed_AdvancesStage_Costs10PerStage()
    {
        // AC-8: feeding spends feeding.compost_per_growth_stage (10, data-driven)
        // per GrowthStage; the spend is exact (no partial Compost), FedCompost
        // accumulates per organism, and State.CompostFedThisPhase tracks the
        // phase counter. Tending and Combat are both legal phases.
        SimType sim = MakeCombatRun();
        sim.State.Compost.Amount = 100;
        Organism org = PlantBulb(sim);
        Assert.Equal(0, org.GrowthStage);

        // Feed 10 → stage 1, wallet −10 exactly, FedCompost 10.
        FeedOutcome first = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.True(first.Ok);
        Assert.Equal(FeedRejection.None, first.Rejected);
        Assert.Equal(1, org.GrowthStage);
        Assert.Equal(90, sim.State.Compost.Amount);
        Assert.Equal(10, org.FedCompost);
        Assert.Equal(10, sim.State.CompostFedThisPhase);

        // Feed 25 → floor(25/10) = 2 stages (cap 3−1 = 2 allows it), spend
        // exactly 20 — no partial 5.
        FeedOutcome second = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 25));
        Assert.True(second.Ok);
        Assert.Equal(3, org.GrowthStage);
        Assert.Equal(70, sim.State.Compost.Amount);
        Assert.Equal(30, org.FedCompost);
        Assert.Equal(30, sim.State.CompostFedThisPhase);

        // Amount 5 → 0 stages, spend 0, ok (floor(5/10) = 0).
        FeedOutcome tiny = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 5));
        Assert.True(tiny.Ok);
        Assert.Equal(3, org.GrowthStage);
        Assert.Equal(70, sim.State.Compost.Amount);

        // Amount 20 from stage 0 → +2 stages → stage 2, spend 20, FedCompost
        // cumulative (stage reset is direct — the cap math is what matters).
        org.GrowthStage = 0;
        FeedOutcome twenty = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 20));
        Assert.True(twenty.Ok);
        Assert.Equal(2, org.GrowthStage);
        Assert.Equal(50, sim.State.Compost.Amount);
        Assert.Equal(50, org.FedCompost);
        Assert.Equal(50, sim.State.CompostFedThisPhase);

        // Tending is legal (mirrors planting: strict Combat gate is the
        // trickle's rule, not feeding's).
        sim.State.Phase = RunPhase.Tending;
        FeedOutcome tended = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.True(tended.Ok);
        Assert.Equal(3, org.GrowthStage);
        Assert.Equal(40, sim.State.Compost.Amount);
    }

    [Fact]
    public void Feed_Rejections()
    {
        // AC-8: pinned first-failure order — PhaseIllegal → NoOrganism →
        // IsFeral → StageCapReached → InsufficientCompost. InsufficientCompost
        // never partially spends (sufficiency checked before Spend; the wallet
        // clamp in CompostWallet.Spend would otherwise eat the difference).
        SimType sim = MakeCombatRun();
        sim.State.Compost.Amount = 100;
        Organism org = PlantBulb(sim);

        // Scouting → PhaseIllegal (first in the order).
        sim.State.Phase = RunPhase.Scouting;
        FeedOutcome scouting = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.False(scouting.Ok);
        Assert.Equal(FeedRejection.PhaseIllegal, scouting.Rejected);
        sim.State.Phase = RunPhase.Combat;

        // Empty tile → NoOrganism.
        FeedOutcome empty = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(20, 20), 10));
        Assert.False(empty.Ok);
        Assert.Equal(FeedRejection.NoOrganism, empty.Rejected);

        // Feral organism → IsFeral (set directly — M2-003 lands feral behavior).
        org.IsFeral = true;
        FeedOutcome feral = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.False(feral.Ok);
        Assert.Equal(FeedRejection.IsFeral, feral.Rejected);

        // Order proof: feral + insufficient Compost simultaneously → IsFeral wins.
        sim.State.Compost.Amount = 5;
        FeedOutcome feralShort = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.Equal(FeedRejection.IsFeral, feralShort.Rejected);
        org.IsFeral = false;

        // Ancient (stage 3) → StageCapReached (uniform R-3 cap).
        org.GrowthStage = 3;
        sim.State.Compost.Amount = 100;
        FeedOutcome capped = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.False(capped.Ok);
        Assert.Equal(FeedRejection.StageCapReached, capped.Rejected);

        // Wallet short → InsufficientCompost with NO spend (wallet untouched).
        org.GrowthStage = 0;
        sim.State.Compost.Amount = 5;
        FeedOutcome shortWallet = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.False(shortWallet.Ok);
        Assert.Equal(FeedRejection.InsufficientCompost, shortWallet.Rejected);
        Assert.Equal(5, sim.State.Compost.Amount); // no partial spend
        Assert.Equal(0, org.GrowthStage);
        Assert.Equal(0, org.FedCompost);
    }

    // ---------- Cycle 9: Uniform stage cap (AC-9, R-3) ----------

    [Fact]
    public void Feed_AncientIsCap()
    {
        // AC-9 / R-3: the Ancient stage-3 cap is UNIFORM across frames (no
        // per-frame stage ladder exists in frames.json — asserted with the bulb
        // frame only). Stage 3 → StageCapReached, no spend; from stage 2,
        // amount 50 truncates to 1 stage (cap 3−2 = 1), spend exactly 10.
        SimType sim = MakeCombatRun();
        sim.State.Compost.Amount = 100;
        Organism org = PlantBulb(sim);

        org.GrowthStage = 3;
        FeedOutcome ancient = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.False(ancient.Ok);
        Assert.Equal(FeedRejection.StageCapReached, ancient.Rejected);
        Assert.Equal(3, org.GrowthStage);
        Assert.Equal(100, sim.State.Compost.Amount); // no spend

        org.GrowthStage = 2;
        FeedOutcome truncated = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 50));
        Assert.True(truncated.Ok);
        Assert.Equal(3, org.GrowthStage); // min(floor(50/10), 3−2) = 1 stage
        Assert.Equal(90, sim.State.Compost.Amount); // spend exactly 10, not 50
        Assert.Equal(10, org.FedCompost);
    }

    // ---------- Cycle 11: Over-feed latch + reset seam (AC-11, R-6/D-2) ----------

    [Fact]
    public void Overfeed_LatchesAbove40_ResetsOnSeam()
    {
        // AC-11 / R-6 / D-2: the over-feed trigger is STRICTLY GREATER than
        // data/fertility.json feeding.overfeed_trigger_compost_per_tending_phase
        // (40). Counter 40 → false; 50 → latch true, monotonic within the phase.
        // ResetOverfeedCounter() clears counter AND latch (fresh phase instance;
        // M3-001 wires it on transition).
        SimType sim = MakeCombatRun();
        sim.State.Compost.Amount = 100;
        Organism org = PlantBulb(sim);
        int trigger = (int)sim.Feeding.OverfeedTriggerCompostPerTendingPhase;
        Assert.Equal(40, trigger); // golden data pin

        // 4 × 10 = 40 → latch false (strict >). Stage cap allows only 3 feeds
        // of 10 from stage 0 — reset the stage directly between feeds so the
        // counter (not the cap) is what this test exercises.
        for (int i = 0; i < 4; i++)
        {
            org.GrowthStage = 0;
            FeedOutcome feed = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
            Assert.True(feed.Ok);
        }
        Assert.Equal(40, sim.State.CompostFedThisPhase);
        Assert.False(sim.State.OverfeedTriggered);

        // One more feed → 50 > 40 → latch true, monotonic within the phase.
        org.GrowthStage = 0;
        FeedOutcome fifth = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.True(fifth.Ok);
        Assert.Equal(50, sim.State.CompostFedThisPhase);
        Assert.True(sim.State.OverfeedTriggered);

        // Further feeds keep it true (monotonic).
        org.GrowthStage = 0;
        sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
        Assert.True(sim.State.OverfeedTriggered);

        // Reset seam: counter AND latch clear (D-2).
        sim.ResetOverfeedCounter();
        Assert.Equal(0, sim.State.CompostFedThisPhase);
        Assert.False(sim.State.OverfeedTriggered);
    }

    // ---------- Cycle 12: Serialization + determinism (AC-12) ----------

    [Fact]
    public void RunState_RoundTrips_BeltAndOverfeed()
    {
        // AC-12: the new belt/over-feed fields survive a JSON round-trip
        // (mercy checkpoint / replay depend on RunState serializability).
        SimType sim = MakeCombatRun();
        sim.State.Compost.Amount = 100;
        PlantBulb(sim);
        sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(5, 5))); // spends 7 (attuned)
        sim.UseTool(new GameCommandUseTool("lantern", new Vec2i(6, 6))); // spends 90
        sim.PruneOrganism(new GameCommandPruneOrganism(new Vec2i(12, 7))); // spends 10.5
        // Feed 50 → 3 stages (cap), spend 30, counter 30; reset stage, feed 20
        // → 2 stages, spend 20, counter 50 > 40 → latch trips.
        FeedOutcome f1 = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 50));
        Assert.True(f1.Ok);
        Assert.False(sim.State.OverfeedTriggered); // 30 is not > 40 yet
        sim.State.Organisms[0].GrowthStage = 0;
        FeedOutcome f2 = sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 20));
        Assert.True(f2.Ok);
        Assert.Equal(50, sim.State.CompostFedThisPhase);
        Assert.True(sim.State.OverfeedTriggered);

        string json = JsonSerializer.Serialize(sim.State);
        RunState? restored = JsonSerializer.Deserialize<RunState>(json);
        Assert.NotNull(restored);

        // Belt cooldowns identical.
        Assert.Equal(sim.State.ToolCooldowns.Count, restored!.ToolCooldowns.Count);
        foreach ((string key, double value) in sim.State.ToolCooldowns)
            Assert.Equal(value, restored.ToolCooldowns[key]);

        // Over-feed counter + latch identical.
        Assert.Equal(sim.State.CompostFedThisPhase, restored.CompostFedThisPhase);
        Assert.Equal(sim.State.OverfeedTriggered, restored.OverfeedTriggered);
        Assert.Equal(50, restored.CompostFedThisPhase);
        Assert.True(restored.OverfeedTriggered);
    }

    [Fact]
    public void Determinism_SameSeedSameCommands()
    {
        // AC-12: two same-seed runs driven by the identical scripted sequence
        // serialize byte-identically (WaveOneLoopTests precedent). No RNG is
        // drawn in this story — the belt/feeding/band math stays pure.
        SimType a = MakeCombatRun();
        SimType b = MakeCombatRun();

        foreach (SimType sim in new[] { a, b })
        {
            sim.State.Compost.Amount = 100;
            sim.PlantOrganism(new GameCommandPlantOrganism(new Vec2i(12, 7), "bulb", new[] { "thorn" }));
            sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(12, 8)));
            sim.PruneOrganism(new GameCommandPruneOrganism(new Vec2i(12, 7)));
            sim.UseTool(new GameCommandUseTool("lantern", new Vec2i(5, 5)));
            sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 20));
            sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 25));
            for (int i = 0; i < 340; i++)
                sim.Advance(Bloomfall.Sim.Core.TickClock.Dt);
        }

        Assert.Equal(JsonSerializer.Serialize(a.State), JsonSerializer.Serialize(b.State));
    }
}