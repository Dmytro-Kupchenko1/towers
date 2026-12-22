using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-003 Cycle 3 (impl-plan, AC 2): corruptors carry `soil_poison` — each
/// tile they cross into gains a corruptor-source RotTile (idempotent), with
/// zero Compost/Fertility cost (pure hazard, §10). No timer constant: the
/// tile-transition trigger needs none. Speed 1.5 tiles/sec → float increment
/// 1.5 × Dt ≈ 0.025000002, and accumulated float drift pushes each crossing
/// to tick 41, 81, 121, … (EnemyMarchTests Risk #1 pattern — 40 nominal
/// ticks per tile, first crossing empirically at 41).
/// </summary>
public class CorruptorPoisonTests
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

    /// <summary>Hand-placed corruptor at the vent_east tile [23,8] (golden map).</summary>
    private static Enemy MakeCorruptor(int id, Vec2i tile) => new()
    {
        Id = id,
        TypeId = "corruptor",
        Hp = 50,
        LeakDamage = 3,
        SpeedTilesPerSec = 1.5f,
        Movement = "ground",
        Tile = tile,
        Progress = 0f,
    };

    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    [Fact]
    public void CorruptorPoison_LaysRotOnTileTransition()
    {
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy corruptor = MakeCorruptor(1, new Vec2i(23, 8));
        sim.State.Enemies.Add(corruptor);

        // 205 ticks = 5 tile crossings along the east lane (ticks 41/81/121/
        // 161/201): [22,8] … [18,8].
        AdvanceTicks(sim, 205);

        Assert.Equal(new Vec2i(18, 8), corruptor.Tile);
        for (int x = 22; x >= 18; x--)
        {
            Assert.Contains(sim.State.RotTiles,
                r => r.Tile == new Vec2i(x, 8) && r.Source == "corruptor");
        }
    }

    [Fact]
    public void CorruptorPoison_IdempotentOnRotTile()
    {
        // Crossing into an already-rot tile does not duplicate the entry.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Vec2i firstCross = new(22, 8);
        sim.State.RotTiles.Add(new RotTile { Tile = firstCross, Source = "corpse" });
        Enemy corruptor = MakeCorruptor(1, new Vec2i(23, 8));
        sim.State.Enemies.Add(corruptor);

        AdvanceTicks(sim, 45); // crosses into the pre-rot tile (tick 41)

        Assert.Equal(firstCross, corruptor.Tile);
        int count = 0;
        foreach (RotTile rot in sim.State.RotTiles)
            if (rot.Tile == firstCross)
                count++;
        Assert.Equal(1, count);
    }

    [Fact]
    public void CorruptorPoison_NoCompostNoFertility()
    {
        // Pure hazard: wallets untouched while the corruptor poisons.
        var run = MakeIsolatedCombatRun();
        SimType sim = run.Sim;
        Enemy corruptor = MakeCorruptor(1, new Vec2i(23, 8));
        sim.State.Enemies.Add(corruptor);

        int compostBefore = sim.State.Compost.Amount;
        double fertilityBefore = sim.State.Fertility.Value;

        AdvanceTicks(sim, 205);

        Assert.NotEmpty(sim.State.RotTiles); // poisoning actually happened
        Assert.Equal(compostBefore, sim.State.Compost.Amount);
        Assert.Equal(fertilityBefore, sim.State.Fertility.Value);
    }
}