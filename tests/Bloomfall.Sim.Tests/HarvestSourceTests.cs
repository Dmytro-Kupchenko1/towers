using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-003 Cycle 2 (impl-plan, AC 3): rot tiles carry a `Source` — corpse rot
/// (the M2-001/M2-002 default, including bloomed rot) stays sickle-clearable
/// for 12 Compost; corruptor walk-poison rot is a pure hazard: cleared with
/// zero payout (§10). Maw eating is source-blind (story-plan Out).
/// </summary>
public class HarvestSourceTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Isolated combat run: no wave spawns, no sap trickle.</summary>
    private static Bloomfall.Sim.Run MakeIsolatedCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.Script = null;
        run.Sim.SapTricklePerSecond = 0;
        return run;
    }

    [Fact]
    public void Harvest_CorpseRotPays12()
    {
        // M2-001/M2-002 behavior unchanged: corpse-source rot (the default)
        // pays SickleBanksCompost (12) and no Fertility.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5), Source = "corpse" });

        int compostBefore = sim.State.Compost.Amount;
        double fertilityBefore = sim.State.Fertility.Value;

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok, outcome.Detail ?? "harvest failed");
        Assert.Equal(compostBefore + 12, sim.State.Compost.Amount);
        Assert.Equal(fertilityBefore, sim.State.Fertility.Value);
        Assert.Empty(sim.State.RotTiles);
    }

    [Fact]
    public void Harvest_CorruptorRotPays0()
    {
        // Corruptor-source rot is a pure hazard (§10): cleared, no payout.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5), Source = "corruptor" });

        int compostBefore = sim.State.Compost.Amount;

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok, outcome.Detail ?? "harvest failed");
        Assert.Equal(compostBefore, sim.State.Compost.Amount);
    }

    [Fact]
    public void Harvest_CorruptorRotCleared()
    {
        // The sickle still clears corruptor rot — it is just worth nothing.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(12, 5), Source = "corruptor" });

        HarvestOutcome outcome = sim.HarvestCorpsePile(new Vec2i(12, 5));

        Assert.True(outcome.Ok, outcome.Detail ?? "harvest failed");
        Assert.DoesNotContain(sim.State.RotTiles, r => r.Tile == new Vec2i(12, 5));
    }
}