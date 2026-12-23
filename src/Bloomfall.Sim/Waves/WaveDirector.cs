using Bloomfall.Sim.Core;
using SimCore = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Waves;

/// <summary>
/// The wave director (M3-002 AC 5): owns arming semantics over the wave table
/// (data/waves/heartwood.json via <see cref="WaveScript"/>, which owns the
/// table itself). Run wires it from the run's seeded <see cref="Rng"/> — the
/// §3.14 named-stream seam. M3-002 adds no RNG draws (the spawn schedule is
/// deterministic by construction; the dual-run spawn-log test pins it); the
/// Rng is held for future streams (drops, wild-graft, …). <see cref="CurrentWave"/>
/// delegates to the Sim's wave state when wired, else 0 (unwired/test shape).
/// </summary>
public sealed class WaveDirector
{
    /// <summary>The wave table this director drives.</summary>
    public WaveScript Script { get; }

    private readonly Rng _rng;
    private readonly SimCore? _sim;

    public WaveDirector(WaveScript script, Rng rng, SimCore? sim = null)
    {
        Script = script;
        _rng = rng;
        _sim = sim;
    }

    /// <summary>The wave the director is driving: the Sim's armed wave when
    /// wired (Run wiring), else 0.</summary>
    public int CurrentWave => _sim?.State.Wave ?? 0;

    /// <summary>True when the driven wave has a spawn definition (table-driven
    /// terminality: the last scripted wave has no wave + 1).</summary>
    public bool HasCurrentWaveDefinition() => Script.HasWave(CurrentWave);
}