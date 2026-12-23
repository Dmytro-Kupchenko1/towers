using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Waves;

/// <summary>
/// One wave's spawn definition (M2-003 Cycle 6, AC 6): wave number, pressure
/// flag (data `pressure`, wave 4 only), sap reward, and the per-vent spawn
/// queues. Waves without a spawn schedule (sap-only placeholders, waves 5–11)
/// are reward-table entries, not script definitions.
/// </summary>
public sealed class WaveDefinition
{
    public int WaveNumber { get; }
    public bool Pressure { get; }
    public int SapReward { get; }
    public IReadOnlyList<SpawnQueue> Queues { get; }

    /// <summary>M3-002 AC 4 (GDD Dreams table): data `dream` flag — Sim step
    /// (5b) emits a <see cref="DreamEvent"/> when this wave completes (waves
    /// 2/6/10 on Heartwood). Additive trailing optional (default false).</summary>
    public bool Dream { get; }

    public WaveDefinition(int waveNumber, bool pressure, int sapReward,
        IReadOnlyList<SpawnQueue> queues, bool dream = false)
    {
        WaveNumber = waveNumber;
        Pressure = pressure;
        SapReward = sapReward;
        Queues = queues;
        Dream = dream;
    }
}

/// <summary>
/// The wave director's script (M2-003 Cycle 6): wave number → spawn
/// definition for every wave carrying a composition (waves 1–4 in
/// data/waves/heartwood.json). Sim drives the active wave's queues with
/// relative dues (<see cref="RunState.WaveActiveSinceTick"/>-relative),
/// grants each wave's reward once on completion, and advances while
/// <see cref="HasWave"/> — wave 4 is terminal (no wave 5 in the script).
/// Null script on Sim = no spawns (mirrors the old `Spawns = null`).
/// </summary>
public sealed class WaveScript
{
    private readonly Dictionary<int, WaveDefinition> _waves = new();

    public WaveScript(IEnumerable<WaveDefinition> definitions)
    {
        foreach (WaveDefinition definition in definitions)
            _waves[definition.WaveNumber] = definition;
    }

    /// <summary>True when the wave has a spawn definition in the script
    /// (drives wave advancement; sap-only waves are not in the script).</summary>
    public bool HasWave(int wave) => _waves.ContainsKey(wave);

    /// <summary>Fetches the wave's definition (spawn queues + pressure +
    /// reward metadata).</summary>
    public bool TryGetActive(int wave, out WaveDefinition definition)
        => _waves.TryGetValue(wave, out definition!);
}