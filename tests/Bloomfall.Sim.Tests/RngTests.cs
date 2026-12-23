using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>Determinism guarantees (ARCHITECTURE §1.3).</summary>
public class RngTests
{
    [Fact]
    public void SameSeed_ProducesSameSequence()
    {
        var a = new Rng(42);
        var b = new Rng(42);
        for (int i = 0; i < 100; i++)
            Assert.Equal(a.NextUInt64(), b.NextUInt64());
    }

    [Fact]
    public void DifferentSeed_ProducesDifferentSequence()
    {
        Assert.NotEqual(new Rng(1).NextUInt64(), new Rng(2).NextUInt64());
    }

    [Fact]
    public void NextDouble01_StaysInRange()
    {
        var rng = new Rng(7);
        for (int i = 0; i < 1000; i++)
        {
            double d = rng.NextDouble01();
            Assert.InRange(d, 0.0, 0.9999999999);
        }
    }

    // ---------- M3-003 Cycle 1: state export/import (AC 3) ----------

    [Fact]
    public void RngState_ExportImport_RoundTrips()
    {
        // Draw k=7 values, snapshot the internal state, draw 5 more, roll the
        // state back, and continue: the draws must repeat the 5 values drawn
        // after the snapshot exactly (checkpoint RNG-position identity).
        var rng = new Rng(42);
        var first = new ulong[7];
        for (int i = 0; i < 7; i++)
            first[i] = rng.NextUInt64();

        var (s0, s1, s2, s3) = rng.GetState();

        var after = new ulong[5];
        for (int i = 0; i < 5; i++)
            after[i] = rng.NextUInt64();

        rng.SetState(s0, s1, s2, s3);
        for (int i = 0; i < 5; i++)
            Assert.Equal(after[i], rng.NextUInt64());
    }

    // ---------- M3-003 Cycle 2: named streams (AC 3, ARCHITECTURE §3.14) ----------

    [Fact]
    public void RngStreams_SameSeed_SameDerivation()
    {
        // SplitMix64 chain derivation is pinned: same run seed → identical
        // per-stream initial states; a different seed diverges.
        var a = new RngStreams(1234);
        var b = new RngStreams(1234);
        foreach (string name in RngStreams.StreamNames)
        {
            Assert.Equal(a.Get(name).GetState(), b.Get(name).GetState());
            Assert.Equal(a.Get(name).NextUInt64(), new RngStreams(1234).Get(name).NextUInt64());
        }

        var c = new RngStreams(4321);
        foreach (string name in RngStreams.StreamNames)
            Assert.NotEqual(a.Get(name).GetState(), c.Get(name).GetState());
    }

    [Fact]
    public void RngStreams_ExposesFiveNamedStreams()
    {
        // ARCHITECTURE §3.14: exactly these five named streams.
        Assert.Equal(new[] { "drops", "wild-graft", "rot-feed", "nightmare-target", "contagion" },
            RngStreams.StreamNames);
        var streams = new RngStreams(1234);
        foreach (string name in RngStreams.StreamNames)
            Assert.NotNull(streams.Get(name));
        Assert.Equal(5, streams.Streams.Count);
    }
}