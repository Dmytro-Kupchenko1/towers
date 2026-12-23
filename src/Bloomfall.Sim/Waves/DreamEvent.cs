namespace Bloomfall.Sim.Waves;

/// <summary>
/// Dream trigger event (M3-002 AC 4, GDD Dreams table): emitted by Sim step
/// (5b) when a scripted wave carrying `dream: true` in data/waves/heartwood.json
/// completes (waves 2/6/10 on Heartwood). Emitted exactly once per wave — the
/// same one-shot <c>Wave &gt; LastRewardedWave</c> gate that guards the wave
/// reward — before the Tending park. Transient Sim-level list for M3-002
/// (story-plan Touchpoints; not a RunState field — persistence lands with the
/// dream-content systems).
/// </summary>
public sealed record DreamEvent(int AfterWave);