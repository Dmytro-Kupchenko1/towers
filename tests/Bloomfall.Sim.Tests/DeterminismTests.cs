using System.Text.Json;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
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

    /// <summary>Advance one float-exact tick (EnemyMarchTests convention).</summary>
    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Leak-only run through the scripted waves: no planting, no
    /// deaths, no corpse piles → fertility stays at starting 0.2, bloom never
    /// fires. Waves 1–4 drain SapLevel 100 → 7 (12 + 20 + 36 + 25 = 93);
    /// M3-002 scripts wave 5+, whose drain (38–97/wave) would defeat the run,
    /// so the harness heals SapLevel to 100 on every Ready that arms wave ≥ 5.
    /// M1-005 leak-only completions: 1296 / 1812 / 2402 / 3142 / 3664 (wave 6
    /// in progress at the 4000 cap). Corruptors (wave 4) lay corruptor-source
    /// rot along the east lane.</summary>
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

        // Drive both to the 4000 cap — well into scripted wave 6 (armed at the
        // wave-5 completion 3664). M3-002 auto-Ready: each park re-arms the
        // next wave the same tick, so Combat runs continuously; waves ≥ 5 heal
        // SapLevel to 100 on arm (the scripted drain would otherwise defeat).
        for (int t = 1; t <= 4000; t++)
        {
            a.Sim.Advance(TickClock.Dt);
            b.Sim.Advance(TickClock.Dt);
            if (a.Sim.State.Phase == RunPhase.Tending)
            {
                a.Sim.Ready();
                if (a.Sim.State.Wave >= 5) a.Sim.State.SapLevel = 100;
            }
            if (b.Sim.State.Phase == RunPhase.Tending)
            {
                b.Sim.Ready();
                if (b.Sim.State.Wave >= 5) b.Sim.State.SapLevel = 100;
            }
        }

        // Same tick, same wave, same terminal state: wave 6 armed at the
        // wave-5 completion (3664), in progress at the cap.
        Assert.Equal(4000, a.Sim.Tick);
        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(6, a.Sim.State.Wave);
        Assert.Equal(6, b.Sim.State.Wave);
        Assert.Equal(5, a.Sim.State.LastRewardedWave); // waves 1–5 rewarded once
        Assert.Equal(3664L, a.Sim.State.WaveActiveSinceTick); // wave-6 arm anchor
        Assert.Equal(RunPhase.Combat, a.Sim.State.Phase);
        // SapLevel: 100 healed at the wave-6 arm − wave-6 leaks so far
        // (1 husk × 6 leaked at 3985 + 1 cinderling × 2 leaked at 4000) = 92.
        Assert.Equal(92, a.Sim.State.SapLevel);
        Assert.Equal(92, b.Sim.State.SapLevel);
        Assert.False(a.Sim.State.FirstRotBloomFired);         // no piles → no bloom
        // Wave 6 in progress (8 husks dues 0–210 + 6 cinderlings dues 240–390,
        // anchor 3664): the first husk (spawn 3665) leaked at 3985; the first
        // cinderling (spawn 3904) leaks exactly at 4000. 7 husks + 3
        // cinderlings still on the field at the cap.
        Assert.Equal(10, a.Sim.State.Enemies.Count);
        Assert.Equal(10, b.Sim.State.Enemies.Count);

        // Corruptor rot trail from Cycle 3: corruptors crossed the east lane.
        Assert.Equal(11, a.Sim.State.RotTiles.Count);
        Assert.All(a.Sim.State.RotTiles, rot => Assert.Equal("corruptor", rot.Source));

        // Wallet: 120 starting + 30+35+40+45+50 wave rewards, trickle zeroed.
        Assert.Equal(320, a.Sim.State.Sap.Amount);
        Assert.Equal(320, b.Sim.State.Sap.Amount);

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
        // and the M1-005 1296/1812/2402/3142 park pins stay intact (thorn at
        // [13,8] would kill the wave-4 corruptors marching row 8 and park
        // early).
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
            Assert.Equal(new long[] { 1296, 1812, 2402, 3142 }[wave - 1], parkA); // M1-005 leak-only pins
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

        // Final state: wave 4 parked at 3142 → Ready armed sap-only wave 5;
        // its gate (SapLevel 7 < 54) stays unmet → Combat, wave 5 armed.
        Assert.Equal(3142 + 30, a.Sim.Tick); // 30 lockstep ticks past the last Ready
        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(RunPhase.Combat, a.Sim.State.Phase);
        Assert.Equal(5, a.Sim.State.Wave);
        Assert.Equal(5, b.Sim.State.Wave);
        Assert.Equal(4, a.Sim.State.LastRewardedWave);
        Assert.Equal(4, b.Sim.State.LastRewardedWave);
        Assert.Equal(3142L, a.Sim.State.WaveActiveSinceTick);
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

    /// <summary>M3-003 AC 5: the wave-11 mercy-checkpoint scenario — capture at
    /// wave-11 armed + 1 tick (due-0 husk squad released, impl-plan pinned
    /// capture convention), restore, and verify the restored run re-captures
    /// byte-identical, then advance both K=300 ticks with tick-by-tick hash
    /// equality (no park inside the window: wave-11 leak drain leaves
    /// SapLevel &gt; 0; corruptor rot trails snapshot + age identically).</summary>
    [Fact]
    public void Determinism_Wave11Checkpoint_RestoreBitIdentical()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave(); // M3-001: arm Combat (wave 1 pre-armed by ctor)
        run.Sim.SapTricklePerSecond = 0; // isolate from trickle (M3-002 harness)

        // Leak-only drive through the scripted waves (M3-002 harness pattern):
        // each park re-arms the next wave via auto-Ready; waves ≥ 5 heal
        // SapLevel to 100 on arm (per-wave drains 38/60/44/42/72/62 < 100).
        for (int t = 1; t <= 12000; t++)
        {
            run.Sim.Advance(TickClock.Dt);
            if (run.Sim.State.Phase == RunPhase.Tending)
            {
                run.Sim.Ready();
                if (run.Sim.State.Wave >= 5) run.Sim.State.SapLevel = 100;
            }
            // Stop at wave 11 armed + 1 tick (the pinned capture convention).
            if (run.Sim.State.Wave == 11
                && run.Sim.State.Phase == RunPhase.Combat
                && run.Sim.Tick >= run.Sim.State.WaveActiveSinceTick + 1)
                break;
        }

        Assert.Equal(11, run.Sim.State.Wave);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(run.Sim.State.WaveActiveSinceTick + 1, run.Sim.Tick);
        Assert.Equal(100, run.Sim.State.SapLevel); // healed at the wave-11 arm
        Assert.NotEmpty(run.Sim.State.Enemies);    // due-0 husk squad released

        // Capture at armed + 1 and restore.
        string json = RunCheckpoint.CaptureJson(run);
        string hashBefore = RunCheckpoint.Hash(json);

        var restored = RunCheckpoint.Restore(json);
        restored.Sim.SapTricklePerSecond = 0; // match the original's harness
        Assert.Equal(hashBefore, RunCheckpoint.Hash(RunCheckpoint.CaptureJson(restored)));

        // Advance both K=300 ticks: tick-by-tick hash equality, no park inside
        // the window (wave-11 spawn dues run to 720 — completion is later).
        for (int k = 0; k < 300; k++)
        {
            run.Sim.Advance(TickClock.Dt);
            restored.Sim.Advance(TickClock.Dt);
            Assert.Equal(run.Sim.Tick, restored.Sim.Tick);
            Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
            Assert.Equal(RunPhase.Combat, restored.Sim.State.Phase);
            Assert.True(run.Sim.State.SapLevel > 0, "wave-11 drain must not defeat in-window");
            Assert.Equal(RunCheckpoint.Hash(RunCheckpoint.CaptureJson(run)),
                RunCheckpoint.Hash(RunCheckpoint.CaptureJson(restored)));
        }

        // Final equality: full RunState JSON byte-identical.
        Assert.Equal(JsonSerializer.Serialize(run.Sim.State),
            JsonSerializer.Serialize(restored.Sim.State));
    }

    /// <summary>M3-004 Cycle 8 (AC 8): two runs, same seed, kills happen (wave-1
    /// thorn kill + a direct repeat-kill drop draw) → byte-identical RunState
    /// including the sample rack, and identical drops-stream positions.</summary>
    [Fact]
    public void Determinism_DropSequenceIdenticalSameSeed()
    {
        Bloomfall.Sim.Run MakeRun()
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            run.Sim.State.Phase = RunPhase.Combat;
            run.Sim.SapTricklePerSecond = 0; // isolate from trickle
            var outcome = run.Sim.PlantOrganism(
                new GameCommandPlantOrganism(new Vec2i(12, 7), "bulb", new[] { "thorn" }));
            Assert.True(outcome.Ok, outcome.Detail);
            return run;
        }

        var a = MakeRun();
        var b = MakeRun();
        AdvanceTicks(a.Sim, 130); // enemy 1 dies ~tick 85 (M1-005: 5.0 t/s march
                                  // enters the thorn range-4 at tick 37; first
                                  // shot fires there, second at tick 85) → first-kill guarantee
        AdvanceTicks(b.Sim, 130);

        // Direct repeat kill on both: same seed → identical drops draw.
        a.Sim.ResolveDrops(new Enemy { Id = 999, TypeId = "cinderling", Hp = 0, Tile = new Vec2i(12, 4) });
        b.Sim.ResolveDrops(new Enemy { Id = 999, TypeId = "cinderling", Hp = 0, Tile = new Vec2i(12, 4) });

        Assert.Contains("cinderling", a.Sim.State.FirstKilledTypes);
        Assert.Contains("thorn", a.Sim.State.Samples.Items); // run-start rack + guaranteed primary
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
        Assert.Equal(a.Sim.Streams.Get("drops").GetState(), b.Sim.Streams.Get("drops").GetState());
    }
}