using SimCore = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim;

/// <summary>
/// Aggregate root: wires all systems, owns the tick (ARCHITECTURE §2).
/// </summary>
public sealed class Run
{
    public SimCore Sim { get; }

    public Run(int seed) => Sim = new SimCore(seed);
}