namespace Bloomfall.Sim.Core;

/// <summary>
/// Phase state machine (GDD §4, ARCHITECTURE §3.1):
/// Scouting → Combat → Tending → Combat → ... → Victory | Defeat.
/// </summary>
public enum RunPhase
{
    Scouting,
    Combat,
    Tending,
    Victory,
    Defeat,
}