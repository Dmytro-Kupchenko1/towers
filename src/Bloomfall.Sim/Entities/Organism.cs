namespace Bloomfall.Sim.Entities;

/// <summary>
/// A living tower (ARCHITECTURE §3.4): frame + organ slots + growth stage
/// + fed-compost counter + kill-history ledger. Stub — fleshed out with §6 data.
/// </summary>
public sealed class Organism
{
    public string FrameId = "bulb";
    public string[] OrganSlots = System.Array.Empty<string>();

    /// <summary>0=Sprout, 1=Juvenile, 2=Mature, 3=Ancient.</summary>
    public int GrowthStage;

    public int FedCompost;
    public bool IsFeral;
}