using System.Text.Json;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>AC 9: waves 1–4 end-to-end determinism — two seeded runs with
/// identical inputs must produce byte-identical RunState (mercy checkpoint /
/// replay contract, ARCHITECTURE §3).</summary>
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
    /// Leak-only completions: 309 / 738 / 1328; wave-4 terminal at 2068.
    /// Corruptors (wave 4) lay corruptor-source rot along the east lane.</summary>
    [Fact]
    public void Determinism_TwoRunsWaves1To4_IdenticalState()
    {
        Bloomfall.Sim.Run MakeRun()
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            run.Sim.State.Phase = RunPhase.Combat;
            run.Sim.State.Wave = 1;
            run.Sim.SapTricklePerSecond = 0;
            return run;
        }

        var a = MakeRun();
        var b = MakeRun();

        // Drive both to well past the wave-4 terminal tick (2068); cap 4000.
        for (int t = 1; t <= 4000; t++)
        {
            a.Sim.Advance(TickClock.Dt);
            b.Sim.Advance(TickClock.Dt);
        }

        // Same tick, same wave, same terminal state.
        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(4, a.Sim.State.Wave);
        Assert.Equal(4, b.Sim.State.Wave);
        Assert.Equal(4, a.Sim.State.LastRewardedWave);
        Assert.Equal(1328L, a.Sim.State.WaveActiveSinceTick); // wave-4 activation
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
}