namespace Bloomfall.Sim.Core;

/// <summary>
/// Player command seam (M3-005, GDD §7 Dreams): choose one option (A/B) of
/// the pending dream. Lives sim-side: the dream modal emits this same type
/// (GameCommandReady precedent — one command per file, M1-002 precedent).
/// </summary>
public readonly record struct GameCommandChooseDream(string DreamId, string OptionId);

/// <summary>
/// First-failure rejection reason for ChooseDream. Validation order is pinned
/// in <c>Sim.ChooseDream</c> (D7, deterministic first-failure): phase →
/// pending/already-chosen → dream id → option id (mirroring
/// <see cref="ReadyRejection"/>).
/// </summary>
public enum DreamRejection
{
    None,
    PhaseIllegal,
    NoPendingDream,
    UnknownDream,
    UnknownOption,
    AlreadyChosen,
}

/// <summary>Result of a ChooseDream command: ok flag + first-failure rejection + human-readable detail.</summary>
/// <param name="Ok">True when the choice was recorded and the pending dream cleared.</param>
/// <param name="Rejected">First-failure rejection reason (<see cref="DreamRejection.None"/> on success).</param>
/// <param name="Detail">Why it failed (names the offending id); null on success.</param>
public readonly record struct DreamOutcome(bool Ok, DreamRejection Rejected, string? Detail);
