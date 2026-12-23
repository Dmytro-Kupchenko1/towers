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

    /// <summary>Float-jitter tolerance (M3-001): a delta landing within this
    /// of a tick boundary counts as reaching it. Float division e.g. 29f/60f
    /// lands ~1.8e-7 short of 29×Dt — the accumulator must still fire 29
    /// ticks (PhaseStateMachineTests pins anchor+30 releases through it).</summary>
    private const float Epsilon = 1e-6f;

    /// <summary>
    /// Rehydrate the tick after a checkpoint restore (M3-003): sets Tick and
    /// resets the accumulator/Alpha to 0, so both runs advance identically
    /// (impl-plan pinned decision 10).
    /// </summary>
    public void SetTick(long tick)
    {
        Tick = tick;
        _accumulator = 0f;
        Alpha = 0f;
    }

    /// <summary>Feed real delta seconds; returns how many fixed ticks to step.</summary>
    public int Consume(float deltaSeconds)
    {
        _accumulator += deltaSeconds;
        int steps = 0;
        while (_accumulator >= Dt - Epsilon)
        {
            _accumulator -= Dt;
            Tick++;
            steps++;
        }
        if (_accumulator < 0)
            _accumulator = 0; // epsilon overshoot: never negative
        Alpha = _accumulator / Dt;
        return steps;
    }
}