namespace Bloomfall.Sim.Core;

/// <summary>
/// Deterministic seeded RNG (xoshiro256** seeded via SplitMix64).
/// Same seed + same call sequence → same run (ARCHITECTURE §1.3),
/// which is what the weekly challenge (§11) and balance sims rely on.
/// </summary>
public sealed class Rng
{
    private ulong _s0, _s1, _s2, _s3;

    public Rng(int seed)
    {
        ulong s = (ulong)seed;
        _s0 = SplitMix64(ref s);
        _s1 = SplitMix64(ref s);
        _s2 = SplitMix64(ref s);
        _s3 = SplitMix64(ref s);
    }

    private static ulong SplitMix64(ref ulong s)
    {
        s += 0x9E3779B97F4A7C15UL;
        ulong z = s;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    private static ulong RotateLeft(ulong value, int bits) =>
        (value << bits) | (value >> (64 - bits));

    public ulong NextUInt64()
    {
        ulong result = unchecked(RotateLeft(_s1 * 5, 7) * 9);
        ulong t = _s1 << 17;

        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;
        _s2 ^= t;
        _s3 = RotateLeft(_s3, 45);
        return result;
    }

    /// <summary>
    /// Full internal state export (M3-003, AC 3 — checkpoint RNG-position
    /// identity): the four xoshiro256** words. Captured for the main Rng and
    /// every named stream in the versioned envelope (ARCHITECTURE §5).
    /// </summary>
    public (ulong S0, ulong S1, ulong S2, ulong S3) GetState() => (_s0, _s1, _s2, _s3);

    /// <summary>Restore a state exported by <see cref="GetState"/> — the next
    /// draws continue the original sequence exactly.</summary>
    public void SetState(ulong s0, ulong s1, ulong s2, ulong s3)
    {
        _s0 = s0;
        _s1 = s1;
        _s2 = s2;
        _s3 = s3;
    }

    /// <summary>Uniform int in [0, maxExclusive).</summary>
    public int NextInt(int maxExclusive) =>
        (int)(NextUInt64() % (ulong)maxExclusive);

    /// <summary>Uniform double in [0, 1).</summary>
    public double NextDouble01() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    public bool Chance(double probability) => NextDouble01() < probability;

    public T Pick<T>(IReadOnlyList<T> items) => items[NextInt(items.Count)];
}