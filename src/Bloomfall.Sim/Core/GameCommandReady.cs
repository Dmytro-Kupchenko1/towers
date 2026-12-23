namespace Bloomfall.Sim.Core;

/// <summary>
/// Player command seam (M3-001, GDD §4 phase state machine): the player-paced
/// resume from Tending back into Combat. Lives sim-side: M1-004's InputMapper
/// emits this same type — don't duplicate it (M1-002 precedent).
/// </summary>
public readonly record struct GameCommandReady();

/// <summary>
/// First-failure rejection reason for Ready. Validation order is pinned in
/// <c>Sim.ReadyCommand</c>: phase — Tending is the only legal phase — then the
/// M3-005 dream gate (D1): a pending dream blocks the seam until
/// <c>Sim.ChooseDream</c> resolves it (deterministic first-failure reason,
/// mirroring <see cref="PlantRejection"/>).
/// </summary>
public enum ReadyRejection
{
    None,
    PhaseIllegal,
    DreamPending,
}

/// <summary>Result of a Ready command: ok flag + first-failure rejection + human-readable detail.</summary>
/// <param name="Ok">True when the next wave armed and Combat resumed.</param>
/// <param name="Rejected">First-failure rejection reason (<see cref="ReadyRejection.None"/> on success).</param>
/// <param name="Detail">Why it failed (names the offending phase); null on success.</param>
public readonly record struct ReadyOutcome(bool Ok, ReadyRejection Rejected, string? Detail);