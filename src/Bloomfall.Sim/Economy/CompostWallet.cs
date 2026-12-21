namespace Bloomfall.Sim.Economy;

/// <summary>
/// Compost wallet (GDD §7, M1-001). Same shape as <see cref="SapWallet"/>:
/// integer amount, floor at 0. Sources (corpse decay/harvest, Maw eating)
/// land in later stories (M1-003/M2-001); the wallet exists now so planting
/// and feeding have a real cost pool.
/// </summary>
public sealed class CompostWallet
{
    public int Amount { get; set; }

    public void Grant(int amount) => Amount += amount;

    /// <summary>Spend Compost, clamped to the available balance (AC-6). Returns amount actually spent.</summary>
    public int Spend(int amount)
    {
        int spent = Math.Min(Amount, amount);
        Amount -= spent;
        return spent;
    }
}