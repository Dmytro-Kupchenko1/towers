using Bloomfall.Sim.Economy;

namespace Bloomfall.Sim.Grafting;

/// <summary>
/// The organ-sample rack (GDD §6.1, M3-004): samples collected this run, in
/// drop order. Plain serializable state — lives in <see cref="Core.RunState"/>
/// so mercy checkpoints / replays capture it (mirrors <see cref="CompostWallet"/>
/// shape). Cap/overflow rules live on Sim.SampleDropRules (data/enemies.json
/// `sample_drops`).
/// </summary>
public sealed class SampleRack
{
    /// <summary>Sample organ ids on the rack, in acquisition order.</summary>
    public List<string> Items { get; set; } = new();
}