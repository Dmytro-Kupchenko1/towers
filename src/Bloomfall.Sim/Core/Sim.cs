using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Pathing;

namespace Bloomfall.Sim.Core;

/// <summary>
/// Simulation core. Fixed 60 Hz tick, seeded RNG, zero Godot dependencies
/// (ARCHITECTURE §1, §3). The Godot project is a thin renderer/input shell.
/// </summary>
public sealed class Sim
{
    private readonly TickClock _clock = new();
    private readonly Rng _rng;

    public RunState State { get; }
    public MapGrid Grid { get; }

    /// <summary>BFS flow field from the Heartwood (ARCHITECTURE §3.3). Empty default map → no Heartwood, field stays sentinel.</summary>
    public FlowField Field { get; }

    public RunPhase Phase => State.Phase;
    public long Tick => _clock.Tick;
    public float Alpha => _clock.Alpha;

    public Sim(int seed, MapGrid? grid = null)
    {
        _rng = new Rng(seed);
        Grid = grid ?? new MapGrid();
        State = new RunState();
        Field = new FlowField(Grid);
        if (Grid.Heartwood is not null)
            Field.Recompute();
    }

    /// <summary>
    /// Advance real time. Steps the sim in fixed ticks; the view interpolates
    /// with <see cref="Alpha"/>. During Tending the caller simply does not call
    /// this (zero tick advancement — ARCHITECTURE §3.1).
    /// </summary>
    public void Advance(float deltaSeconds)
    {
        int steps = _clock.Consume(deltaSeconds);
        for (int i = 0; i < steps; i++)
            Step();
    }

    private void Step()
    {
        // TODO (§3.1): sap trickle (1/8s), corpse decay timers, combat,
        // spawn queues, tool cooldowns. Systems get wired in via Run.cs.
    }
}