using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M1-004-wave-one-playable-loop: the wave-1 playable loop pinned end-to-end
/// on the golden map (AC 1/2/9). Zero sim/data changes — this suite pins what
/// M0-002/M1-001/M1-002/M1-003 already deliver when played as wave 1:
/// 6 × cinderling from vent_north [12,0] every 30 ticks, two Bulb+Thorn on
/// the root ring ([11,8] + [13,8]), 4 kills / 2 leaks, the 3-member corpse
/// pile merge, Sap Level drain, wallet, and determinism.
/// </summary>
public class WaveOneLoopTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Wave-1 playthrough run: golden map, Combat phase, wave 1,
    /// Bulb+Thorn planted at [11,8] and [13,8] on tick 0 (before any tick).</summary>
    private static Bloomfall.Sim.Run MakeWaveOneRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        PlantOutcome a = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" }));
        PlantOutcome b = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(13, 8), "bulb", new[] { "thorn" }));
        Assert.True(a.Ok, a.Detail);
        Assert.True(b.Ok, b.Detail);
        return run;
    }

    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>One observed kill: the tick it resolved and the tile it died
    /// on (the pile entry formed/merged at that tile).</summary>
    private readonly record struct Kill(long Tick, Vec2i Tile);

    [Fact]
    public void WaveOne_FullPlaythrough_Pinned()
    {
        // AC 1/2: wave 1 runs to completion — 6 spawns, kills by the two
        // Bulb+Thorn, leaks, merged corpse pile, Sap Level drain, wallet.
        var run = MakeWaveOneRun();
        SimType sim = run.Sim;
        Vec2i heartwoodTile = sim.Grid.Heartwood!.Tile;
        Assert.Equal(new Vec2i(12, 8), heartwoodTile); // golden map pin

        var spawnTicks = new List<long>();
        var kills = new List<Kill>();
        var leaks = new List<(long Tick, int SapDamage)>();
        bool everSpawned = false;
        long lastSpawnTick = 0;
        int prevPileMembers = 0;
        int prevSapLevel = sim.State.SapLevel;

        const int totalTicks = 340; // wave 1 completes by tick 309
        for (int t = 1; t <= totalTicks; t++)
        {
            var beforeIds = new HashSet<int>(sim.State.Enemies.Select(e => e.Id));
            sim.Advance(TickClock.Dt);
            long tick = sim.Tick;

            foreach (Enemy e in sim.State.Enemies)
                if (!beforeIds.Contains(e.Id))
                {
                    spawnTicks.Add(tick);
                    everSpawned = true;
                    lastSpawnTick = tick;
                }

            int pileDelta = sim.State.CorpsePiles.Sum(p => p.Members) - prevPileMembers;
            int sapDelta = prevSapLevel - sim.State.SapLevel;
            int gone = beforeIds.Count - sim.State.Enemies.Count(e => beforeIds.Contains(e.Id));

            // Every removal is a death (adds exactly one pile member) or a
            // leak (cinderling leak_damage = 2, data/enemies.json).
            Assert.Equal(pileDelta + sapDelta / 2, gone);

            if (pileDelta > 0)
            {
                // The death of this tick formed/triggered the pile entry with
                // age 0 (formed this tick); its tile is the death tile.
                CorpsePile formed = sim.State.CorpsePiles.First(p => p.AgeSeconds == 0);
                kills.Add(new Kill(tick, formed.Tile));
            }
            if (sapDelta > 0)
                leaks.Add((tick, sapDelta));

            prevPileMembers = sim.State.CorpsePiles.Sum(p => p.Members);
            prevSapLevel = sim.State.SapLevel;
        }

        // ---- Spawn pins: 6 × cinderling, dues i×30 (GDD Appendix B / M0-002) ----
        Assert.Equal(new long[] { 1, 30, 60, 90, 120, 150 }, spawnTicks);

        // ---- Wave completion gate inputs (AC 2; Boot's reward gate uses these) ----
        Assert.True(everSpawned);
        Assert.Empty(sim.State.Enemies);                 // wave complete (last removal tick 309)
        Assert.True(sim.Tick > lastSpawnTick);           // gate: tick > last due tick

        // ---- Kill pins: E1 (spawn 1) dies at [12,5] tick 100; E2 (30) at
        // [12,6] tick 160; E3 (60) at [12,7] tick 215; E5 (120) at [12,7]
        // tick 276 (the merge trigger). E4 (90) and E6 (150) leak untouched. ----
        Assert.Equal(
            new[]
            {
                new Kill(100, new Vec2i(12, 5)),
                new Kill(160, new Vec2i(12, 6)),
                new Kill(215, new Vec2i(12, 7)),
                new Kill(276, new Vec2i(12, 7)),
            },
            kills);

        // ---- Leak pins: E4 at tick 249, E6 at tick 309 (−2 Sap each) ----
        Assert.Equal(new[] { (249L, 2), (309L, 2) }, leaks);

        // ---- Corpse pile merge contract (M1-003): the [12,5] solo pile is
        // Chebyshev 2 from the [12,7] trigger → survives solo; [12,6] + [12,7]
        // + trigger merge at [12,7] → members 3, age from formation (tick 276). ----
        Assert.Equal(2, sim.State.CorpsePiles.Count);
        CorpsePile solo = sim.State.CorpsePiles.First(p => p.Tile == new Vec2i(12, 5));
        CorpsePile merged = sim.State.CorpsePiles.First(p => p.Tile == new Vec2i(12, 7));
        Assert.Equal(1, solo.Members);
        Assert.Equal(4.0, solo.AgeSeconds, 3);           // formed tick 100 → 240 ticks
        Assert.Equal(3, merged.Members);
        Assert.Equal(64.0 / 60.0, merged.AgeSeconds, 3); // formed tick 276 → 64 ticks

        // ---- Economy pins ----
        Assert.Equal(96, sim.State.SapLevel);            // 100 − 2 leaks × 2 (no defeat)
        Assert.Equal(40, sim.State.Sap.Amount);          // 120 starting − 2 × 40 Bulb; trickle
                                                         // (0.125/s × 5.67 s) never crosses 1.0
        Assert.Equal(2, sim.State.Organisms.Count);
        Assert.Empty(sim.State.Projectiles);             // all resolved by tick 340
    }

    [Fact]
    public void SameSeed_DoubleRun_IdenticalState()
    {
        // AC 9 (determinism): two identical wave-1 playthroughs → byte-identical
        // RunState (enemies, projectiles, corpse piles, wallets included).
        var a = MakeWaveOneRun();
        var b = MakeWaveOneRun();
        AdvanceTicks(a.Sim, 340);
        AdvanceTicks(b.Sim, 340);

        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.NotEmpty(a.Sim.State.CorpsePiles); // comparison is meaningful
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }
}