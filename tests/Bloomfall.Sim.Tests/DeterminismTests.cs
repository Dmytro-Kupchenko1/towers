using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>AC 9/10: waves 1–4 end-to-end determinism — two seeded runs with
/// identical inputs must produce byte-identical RunState (mercy checkpoint /
/// replay contract, ARCHITECTURE §3). M3-001: runs drive through the phase
/// transitions (wave parks Tending → Ready re-arms the next wave).</summary>
public class DeterminismTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Leak-only run to wave-4 terminal: no planting, no deaths, no
    /// corpse piles → fertility stays at starting 0.2, bloom never fires.
    /// Total SapLevel drain = 12 (w1) + 20 (w2) + 36 (w3) + 25 (w4) = 93 → 7.
    /// Leak-only completions: 309 / 738 / 1328; wave-4 parks Tending at 2068.
    /// Corruptors (wave 4) lay corruptor-source rot along the east lane.
    /// M3-001: auto-Ready re-arms through the parks; wave 5 (sap-only) arms at
    /// 2068 but its gate (SapLevel 7 &lt; 54) stays unmet through the cap.</summary>
    [Fact]
    public void Determinism_TwoRunsWaves1To4_IdenticalState()
    {
        Bloomfall.Sim.Run MakeRun()
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            run.Sim.BeginWave(); // M3-001: arm Combat (wave 1 pre-armed by ctor)
            run.Sim.SapTricklePerSecond = 0;
            return run;
        }

        var a = MakeRun();
        var b = MakeRun();

        // Drive both to well past the wave-4 terminal tick (2068); cap 4000.
        // M3-001 auto-Ready: each park (309/738/1328/2068) re-arms the next
        // wave the same tick, so Combat runs continuously to the cap.
        for (int t = 1; t <= 4000; t++)
        {
            a.Sim.Advance(TickClock.Dt);
            b.Sim.Advance(TickClock.Dt);
            if (a.Sim.State.Phase == RunPhase.Tending) a.Sim.Ready();
            if (b.Sim.State.Phase == RunPhase.Tending) b.Sim.Ready();
        }

        // Same tick, same wave, same terminal state.
        Assert.Equal(4000, a.Sim.Tick);
        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(5, a.Sim.State.Wave); // wave 5 armed via Ready at 2068
        Assert.Equal(5, b.Sim.State.Wave);
        Assert.Equal(4, a.Sim.State.LastRewardedWave); // sap-only wave 5 unrewarded
        Assert.Equal(2068L, a.Sim.State.WaveActiveSinceTick); // wave-5 arm anchor
        Assert.Equal(RunPhase.Combat, a.Sim.State.Phase); // gate inert, still armed
        Assert.Equal(7, a.Sim.State.SapLevel);                // 100 − 93 leak drain
        Assert.False(a.Sim.State.FirstRotBloomFired);         // no piles → no bloom
        Assert.Empty(a.Sim.State.Enemies);
        Assert.Empty(b.Sim.State.Enemies);

        // Corruptor rot trail from Cycle 3: corruptors crossed the east lane.
        Assert.NotEmpty(a.Sim.State.RotTiles);
        Assert.All(a.Sim.State.RotTiles, rot => Assert.Equal("corruptor", rot.Source));

        // Wallet: 120 starting + 30+35+40+45 wave rewards, trickle zeroed.
        Assert.Equal(270, a.Sim.State.Sap.Amount);
        Assert.Equal(270, b.Sim.State.Sap.Amount);

        // Full RunState equality via JSON (spawn history, rot tiles + sources,
        // wallets, SapLevel, WaveActiveSinceTick, LastRewardedWave,
        // FirstRotBloomFired — everything the checkpoint/replay needs).
        string jsonA = JsonSerializer.Serialize(a.Sim.State);
        string jsonB = JsonSerializer.Serialize(b.Sim.State);
        Assert.Equal(jsonA, jsonB);
    }

    /// <summary>Drive one run to its next park/terminal transition; returns the
    /// park tick. Guards against a runaway loop.</summary>
    private static long DriveToPark(SimType sim, int maxTicks = 5000)
    {
        int guard = 0;
        while (sim.State.Phase == RunPhase.Combat && guard < maxTicks)
        {
            sim.Advance(TickClock.Dt);
            guard++;
        }
        Assert.True(guard < maxTicks, "wave never completed (no park transition)");
        Assert.NotEqual(RunPhase.Combat, sim.State.Phase);
        return sim.Tick;
    }

    /// <summary>M3-001 AC 10: two runs, same seed (1234), identical command +
    /// transition sequence — BeginWave, drive each wave to its park, Ready
    /// resumes, with a Plant/Feed command interspersed at fixed points — must
    /// produce identical Tick/Phase/Wave/LastRewardedWave/WaveActiveSinceTick/
    /// wallets/entity state at the sampled park ticks and at the end. No new
    /// RNG streams; RunState gains no fields (every transition uses existing
    /// serializable state).</summary>
    [Fact]
    public void Determinism_TwoRunsWithTransitions_IdenticalState()
    {
        Bloomfall.Sim.Run MakeRun()
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            run.Sim.SapTricklePerSecond = 0; // isolate transitions from trickle
            run.Sim.State.Compost.Amount = 100;
            return run;
        }

        var a = MakeRun();
        var b = MakeRun();
        a.Sim.BeginWave();
        b.Sim.BeginWave();
        Assert.Equal(RunPhase.Combat, a.Sim.State.Phase);
        Assert.Equal(RunPhase.Combat, b.Sim.State.Phase);

        // Root-ring tiles, planted as BARE bulbs (no organs → no fire, no
        // kills): organisms don't block the flow field, so the leak-only drain
        // and the 309/738/1328/2068 park pins stay intact (thorn at [13,8]
        // would kill the wave-4 corruptors marching row 8 and park early).
        var plantTiles = new[] { new Vec2i(13, 7), new Vec2i(11, 7), new Vec2i(13, 8) };
        var sampleTicks = new List<long>();
        var sampleJsonA = new List<string>();
        var sampleJsonB = new List<string>();

        // Drive waves 1–4 in lockstep: park → Ready (the transition under test)
        // → interspersed command → 30 lockstep Combat ticks.
        for (int wave = 1; wave <= 4; wave++)
        {
            long parkA = DriveToPark(a.Sim);
            long parkB = DriveToPark(b.Sim);
            Assert.Equal(parkA, parkB);
            Assert.Equal(new long[] { 309, 738, 1328, 2068 }[wave - 1], parkA); // leak-only pins
            Assert.Equal(RunPhase.Tending, a.Sim.State.Phase);
            Assert.Equal(wave, a.Sim.State.Wave);        // parked, not advanced
            Assert.Equal(wave, a.Sim.State.LastRewardedWave);

            // Ready resumes Combat and arms wave+1 — anchor re-set to the park
            // tick on both runs.
            a.Sim.Ready();
            b.Sim.Ready();
            Assert.Equal(RunPhase.Combat, a.Sim.State.Phase);
            Assert.Equal(wave + 1, a.Sim.State.Wave);
            Assert.Equal(parkA, a.Sim.State.WaveActiveSinceTick);
            Assert.Equal(a.Sim.State.WaveActiveSinceTick, b.Sim.State.WaveActiveSinceTick);

            // Interspersed commands: plant on waves 1–3, feed on wave 4.
            if (wave <= 3)
            {
                var pa = a.Sim.PlantOrganism(new GameCommandPlantOrganism(plantTiles[wave - 1], "bulb", Array.Empty<string>()));
                var pb = b.Sim.PlantOrganism(new GameCommandPlantOrganism(plantTiles[wave - 1], "bulb", Array.Empty<string>()));
                Assert.True(pa.Ok, pa.Detail);
                Assert.Equal(pa.Ok, pb.Ok);
            }
            else
            {
                var fa = a.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(13, 7), 10));
                var fb = b.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(13, 7), 10));
                Assert.True(fa.Ok, fa.Detail);
                Assert.Equal(fa.Ok, fb.Ok);
            }

            // Sample the lockstep states at the resume point, then run 30 ticks.
            sampleTicks.Add(a.Sim.Tick);
            sampleJsonA.Add(JsonSerializer.Serialize(a.Sim.State));
            sampleJsonB.Add(JsonSerializer.Serialize(b.Sim.State));
            for (int i = 0; i < 30; i++)
            {
                a.Sim.Advance(TickClock.Dt);
                b.Sim.Advance(TickClock.Dt);
            }
        }

        // Final state: wave 4 parked at 2068 → Ready armed sap-only wave 5;
        // its gate (SapLevel 7 < 54) stays unmet → Combat, wave 5 armed.
        Assert.Equal(2068 + 30, a.Sim.Tick); // 30 lockstep ticks past the last Ready
        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(RunPhase.Combat, a.Sim.State.Phase);
        Assert.Equal(5, a.Sim.State.Wave);
        Assert.Equal(5, b.Sim.State.Wave);
        Assert.Equal(4, a.Sim.State.LastRewardedWave);
        Assert.Equal(4, b.Sim.State.LastRewardedWave);
        Assert.Equal(2068L, a.Sim.State.WaveActiveSinceTick);
        Assert.Equal(7, a.Sim.State.SapLevel);          // 100 − 93 leak drain (off-lane plants)
        Assert.Equal(3, a.Sim.State.Organisms.Count);   // waves 1–3 planted
        Assert.Equal(3, b.Sim.State.Organisms.Count);
        Assert.Equal(120 - 3 * 40 + 150, a.Sim.State.Sap.Amount); // −120 plants +150 rewards
        Assert.Equal(90, a.Sim.State.Compost.Amount);   // 100 − 10 feed

        // Sampled-tick equality (the transition chain is reproducible tick by
        // tick) and full final RunState equality.
        for (int i = 0; i < sampleJsonA.Count; i++)
            Assert.Equal(sampleJsonA[i], sampleJsonB[i]);
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }
}