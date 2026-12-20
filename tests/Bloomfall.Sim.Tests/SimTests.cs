using Bloomfall.Sim.Core;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

public class SimTests
{
    [Fact]
    public void Advance_StepsExactlyAt60Hz()
    {
        var sim = new SimType(seed: 7);
        sim.Advance(1f);
        Assert.Equal(60, sim.Tick);
    }

    [Fact]
    public void SameSeed_SameInitialState()
    {
        var a = new SimType(seed: 99);
        var b = new SimType(seed: 99);
        Assert.Equal(a.State.Phase, b.State.Phase);
        Assert.Equal(a.Tick, b.Tick);
    }
}