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
}