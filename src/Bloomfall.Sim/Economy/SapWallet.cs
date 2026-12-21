namespace Bloomfall.Sim.Economy;

/// <summary>
/// Sap wallet (GDD §7, M1-001). Integer amount, floor at 0 — spending below
/// balance spends only the available amount and never goes negative. Fed by
/// the combat sap trickle and wave rewards; distinct from Heartwood Sap Level
/// (§7 naming rule): wallet operations never touch `RunState.SapLevel`.
/// Simple `{ get; set; }` shape so System.Text.Json round-trips it on
/// RunState (mercy checkpoint/replay contract, ARCHITECTURE §1).
/// </summary>
public sealed class SapWallet
{
    public int Amount { get; set; }

    /// <summary>Add Sap (trickle, wave rewards, Leech conversion — named seam, M1-001).</summary>
    public void Grant(int amount) => Amount += amount;

    /// <summary>
    /// Spend Sap, clamped to the available balance (AC-6 floor at 0).
    /// Returns the amount actually spent.
    /// </summary>
    public int Spend(int amount)
    {
        int spent = Math.Min(Amount, amount);
        Amount -= spent;
        return spent;
    }
}