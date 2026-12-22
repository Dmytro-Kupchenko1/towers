namespace Bloomfall.Sim.Waves;

/// <summary>
/// M3-001 (AC 9, Cycle 7): the Ready preview's per-vent composition — one
/// entry per vent the next wave spawns from, with pending enemy counts.
/// </summary>
/// <param name="VentId">Vent id from the map (data/maps/heartwood.json).</param>
/// <param name="Composition">Pending spawn counts per enemy id, first-seen order.</param>
public sealed record VentPreview(string VentId, IReadOnlyList<(string EnemyId, int Count)> Composition);

/// <summary>
/// The wave the next BeginWave()/Ready() will arm (<c>Sim.PreviewNextWave</c>):
/// wave number, sap reward (scripted and sap-only table), pressure flag, and
/// the per-vent spawn composition. Sap-only waves 5–11 carry an empty vent
/// list (no failure — they simply have no spawn schedule).
/// </summary>
public sealed record WavePreview(int WaveNumber, int SapReward, bool Pressure,
    IReadOnlyList<VentPreview> Vents);