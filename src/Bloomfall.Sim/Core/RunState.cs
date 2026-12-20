using Bloomfall.Sim.Entities;

namespace Bloomfall.Sim.Core;

/// <summary>
/// Mutable run state: phase, wave, wallets, fertility, Heartwood Sap Level,
/// and marching enemies. Fully serializable (mercy checkpoints / replays,
/// ARCHITECTURE §1). Grows with the systems it feeds (ARCHITECTURE §3).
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

    /// <summary>
    /// Live mutable Heartwood Sap Level (§7). The immutable `Heartwood` record
    /// keeps the starting value only; leaks subtract from this (clamped at 0),
    /// and reaching 0 ends the run in Defeat. Default 100 (evaluator note 3).
    /// </summary>
    public int SapLevel { get; set; } = 100;

    /// <summary>Enemies currently marching toward the Heartwood (M0-002).</summary>
    public List<Enemy> Enemies { get; set; } = new();
}