using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Waves;

namespace Bloomfall.Sim.Boss;

/// <summary>
/// M3a-004 soloist minimal boss (GDD §10.4, ACs 3–6): the pure math behind
/// the soloist's organ-rewrite contract. Static helpers only — ZERO RNG draws
/// (the rewrite loop is deterministic: threshold order, scan-order ties),
/// integer threshold math throughout (+ − × ÷; the single epsilon lives on
/// the Enraged fraction multiply), no transcendentals (§3.14). Consumers:
/// <c>Sim</c> spawn block (start HP) and the CombatStep boss-threshold slot.
/// </summary>
public static class Soloist
{
    /// <summary>
    /// Starting HP for a boss spawn (AC 6, pinned decision 6).
    /// <see cref="RunModifiers.SoloistStartHpFraction"/> &gt; 0 (Enraged,
    /// Dream C Option B: 0.4) → floor of the fraction × maxHp with a 1e-9
    /// epsilon absorbing the float multiply (0.4 × 300 = 120 exactly).
    /// Fraction 0 (standard) → full maxHp — Risk-7 reading: the dream default
    /// of 0 means "no HP reduction", NOT "spawn at 0 HP".
    /// </summary>
    public static int StartHp(int maxHp, RunModifiers mods)
    {
        if (RunModifiers.SoloistStartHpFraction > 0)
            return (int)(RunModifiers.SoloistStartHpFraction * maxHp + 1e-9);
        return maxHp;
    }

    /// <summary>
    /// Rewrite threshold HP points, descending (AC 3/6, pinned decision 6).
    /// Standard (fraction 0, count 3): {maxHp, maxHp × 3/5, maxHp/5} as
    /// INTEGER math = {300, 180, 60} for the pinned 300 HP soloist. Count ≠ 3
    /// standard fallback: evenly spaced from 1.0 (unreachable with current
    /// data — no standard modifier sets count ≠ 3). Enraged (fraction &gt; 0):
    /// startHp = <see cref="StartHp"/> (120 at 0.4 × 300); step = startHp /
    /// count INTEGER division (120 / 4 = 30); thresholds startHp − i × step,
    /// i = 0..count−1 → {120, 90, 60, 30} — integer 90 fires at exactly Hp 90
    /// (the 0.3 × 300 = 89.99… float trap the integer math catches).
    /// </summary>
    public static int[] ThresholdHpPoints(int maxHp, RunModifiers mods)
    {
        int count = RunModifiers.SoloistRewriteCount;
        if (count <= 0)
            return System.Array.Empty<int>();

        if (RunModifiers.SoloistStartHpFraction > 0)
        {
            int startHp = StartHp(maxHp, mods);
            int step = startHp / count; // integer division (decision 6)
            var thresholds = new int[count];
            for (int i = 0; i < count; i++)
                thresholds[i] = startHp - i * step;
            return thresholds;
        }

        if (count == 3)
            return new[] { maxHp, maxHp * 3 / 5, maxHp / 5 };

        // Evenly spaced from 1.0 (count ≠ 3 standard — unreachable with
        // current data; documented fallback per decision 6).
        var spaced = new int[count];
        for (int i = 0; i < count; i++)
            spaced[i] = (int)(maxHp * (1.0 - (double)i / count) + 1e-9);
        return spaced;
    }

    /// <summary>
    /// Highest raw-DPS organ id across all organisms (AC 4, A.9, pinned
    /// decision 7): DPS = (organ.Dmg ?? 0) × (organ.Rate ?? 0) double
    /// multiply — statless organs (lash/spit/hum in data/organs.json) score 0.
    /// Scan order: organism list order × slot order; strict `&gt;` keeps the
    /// FIRST on ties → all-zero falls to the first slotted organ. No
    /// organisms (or no slotted organs) → null (the copy fires with no organ;
    /// fizzle path). No RNG — the scan is the tie-break.
    /// </summary>
    public static string? HighestDpsOrganId(IReadOnlyList<Organism> organisms, OrganCatalog catalog)
    {
        string? best = null;
        // Negative-infinity seed: the FIRST slotted organ always latches, so
        // an all-statless scan (all DPS 0) still returns the first organ in
        // scan order (strict `>` keeps it on ties — decision 7).
        double bestDps = double.NegativeInfinity;
        foreach (Organism organism in organisms)
        {
            foreach (string organId in organism.OrganSlots)
            {
                OrganDef? def = catalog.Find(organId);
                double dps = (def?.Dmg ?? 0) * (def?.Rate ?? 0);
                if (dps > bestDps)
                {
                    bestDps = dps;
                    best = organId;
                }
            }
        }
        return best;
    }

    /// <summary>
    /// Nearest organism tile to <paramref name="from"/> (AC 5, pinned decision
    /// 8): minimum Chebyshev distance, strict `&lt;` → ties go to the FIRST in
    /// list order. No organisms → null (the copy shot targets the soloist's
    /// own tile — distance 0, arrives next tick, fizzles).
    /// </summary>
    public static Vec2i? NearestOrganismTile(Vec2i from, IReadOnlyList<Organism> organisms)
    {
        Vec2i? best = null;
        int bestDist = int.MaxValue;
        foreach (Organism organism in organisms)
        {
            int dist = Vec2i.ChebyshevDistance(from, organism.Tile);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = organism.Tile;
            }
        }
        return best;
    }
}