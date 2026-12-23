namespace Bloomfall.Sim.Core;

/// <summary>
/// The named per-system RNG streams (ARCHITECTURE §3.14: `drops`,
/// `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`). Derived
/// deterministically from the run seed via a SplitMix64 chain (the same
/// constants as <see cref="Rng"/>): stream i's seed is the i-th chain output
/// cast unchecked to int. The five streams are wired on Sim from day one and
/// captured in the checkpoint envelope from day one (M3-003, impl-plan pinned
/// decision 8) — they start unused; stochastic systems draw from them in
/// M3-004+ (the chain derivation is pinned in RngTests; changing it later
/// changes stream positions — checkpoint incompatibility across schema
/// versions, impl-plan Risk 6).
/// </summary>
public sealed class RngStreams
{
    /// <summary>The five §3.14 stream names, in derivation order.</summary>
    public static readonly string[] StreamNames =
    {
        "drops",
        "wild-graft",
        "rot-feed",
        "nightmare-target",
        "contagion",
    };

    private readonly Dictionary<string, Rng> _streams;

    public RngStreams(int seed)
    {
        ulong s = (ulong)seed;
        var streams = new Dictionary<string, Rng>(StringComparer.Ordinal);
        foreach (string name in StreamNames)
            streams[name] = new Rng(unchecked((int)SplitMix64(ref s)));
        _streams = streams;
    }

    /// <summary>All streams (name → Rng), insertion order = derivation order.</summary>
    public IReadOnlyDictionary<string, Rng> Streams => _streams;

    /// <summary>The named stream; unknown name fails fast.</summary>
    public Rng Get(string name) =>
        _streams.TryGetValue(name, out Rng? rng)
            ? rng
            : throw new KeyNotFoundException($"unknown RNG stream '{name}' (expected one of: {string.Join(", ", StreamNames)})");

    private static ulong SplitMix64(ref ulong s)
    {
        s += 0x9E3779B97F4A7C15UL;
        ulong z = s;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}