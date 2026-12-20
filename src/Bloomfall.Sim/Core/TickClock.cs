namespace Bloomfall.Sim.Core;

/// <summary>
/// Fixed 60 Hz tick accumulator (ARCHITECTURE §3.1).
/// The renderer interpolates between ticks using <see cref="Alpha"/>.
/// </summary>
public sealed class TickClock
{
    public const int TickRate = 60;
    public const float Dt = 1f / TickRate;

    private float _accumulator;

    /// <summary>Total simulation ticks elapsed. Never advances during Tending.</summary>
    public long Tick { get; private set; }

    /// <summary>Interpolation fraction [0,1) into the next tick, for the view layer.</summary>
    public float Alpha { get; private set; }

    /// <summary>Feed real delta seconds; returns how many fixed ticks to step.</summary>
    public int Consume(float deltaSeconds)
    {
        _accumulator += deltaSeconds;
        int steps = 0;
        while (_accumulator >= Dt)
        {
            _accumulator -= Dt;
            Tick++;
            steps++;
        }
        Alpha = _accumulator / Dt;
        return steps;
    }
}