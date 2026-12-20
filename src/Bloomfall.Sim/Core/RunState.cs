namespace Bloomfall.Sim.Core;

/// <summary>
/// Mutable run state: phase, wave, wallets, fertility.
/// Grows with the systems it feeds (ARCHITECTURE §3).
/// </summary>
public sealed class RunState
{
    public RunPhase Phase { get; set; } = RunPhase.Scouting;

    /// <summary>Current wave number (1-based; 0 before the first wave).</summary>
    public int Wave { get; set; }

    /// <summary>Sap wallet (§7). Trickle source: Heartwood Sap Level.</summary>
    public int Sap { get; set; }

    /// <summary>Compost wallet (§7). From corpse decay/harvest and Maw eating.</summary>
    public int Compost { get; set; }

    /// <summary>Fertility 0..1+ (§7.1). Power and poison: drives growth multiplier and rot.</summary>
    public double Fertility { get; set; }
}