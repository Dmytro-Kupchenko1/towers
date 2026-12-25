using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Sim.Combat;

/// <summary>
/// Organism targeting (M1-003, ARCHITECTURE §3.5): nearest eligible enemy
/// within Chebyshev `range` tiles of the firing tile. M1-003 eligibility was
/// `Movement == "ground"` only; M3-004 Cycle 7 (AC 7) adds data-driven air
/// eligibility — callers pass the firing organ's <c>hits_air</c> flag
/// (<see cref="OrganDef.HitsAir"/>, data/organs.json) and flying enemies
/// become eligible under it. Burrowers stay ineligible (TODO M4: Rootlock/Eye
/// burrower rules); taunt/Marked rerouting lands M4. No RNG anywhere in this
/// path (§3.14): ties break by lowest Id, so identical inputs produce
/// identical targeting deterministically.
/// </summary>
public static class Targeting
{
    /// <summary>
    /// Nearest eligible enemy within Chebyshev `range` of <paramref name="fromTile"/>;
    /// tie → lowest <see cref="Enemy.Id"/>; none eligible → null.
    /// </summary>
    /// <param name="stats">
    /// Per-enemy-type stats lookup (RunState.Enemies → data/enemies.json). Unused
    /// by M1-003/M3-004 eligibility (reads <see cref="Enemy.Movement"/> +
    /// <paramref name="hitsAir"/>); reserved for M4 burrower/taunt rules so the
    /// signature stays pinned.
    /// </param>
    /// <param name="hitsAir">
    /// The firing organ's data-driven air flag (OrganDef.HitsAir ← data/organs.json
    /// `hits_air`). True → flying enemies are eligible; false → ground only.
    /// Trailing optional so M1-003 call sites stay source-compatible.
    /// </param>
    public static Enemy? SelectTarget(Vec2i fromTile, int range, IEnumerable<Enemy> enemies,
        Func<Enemy, EnemyStats> stats, bool hitsAir = false)
    {
        Enemy? best = null;
        int bestDistance = int.MaxValue;

        foreach (Enemy enemy in enemies)
        {
            // M3-004 Cycle 7 (AC 7): ground always eligible; flying eligible
            // only when the firing organ carries hits_air (data-driven, hum).
            // M3a-004 Cycle 1 (AC 2, pinned decision 2): `Movement == "boss"`
            // is always eligible — a boss is a ground-walker (ARCHITECTURE
            // Appendix B arena rule).
            // TODO M4: burrower/taunt/Marked rules (ARCHITECTURE §3.5).
            if (enemy.Movement != "ground" && enemy.Movement != "boss"
                && !(enemy.Movement == "flying" && hitsAir))
                continue;

            int distance = Vec2i.ChebyshevDistance(fromTile, enemy.Tile);
            if (distance > range)
                continue;

            // Nearest wins; equidistant → lowest Id (deterministic, no RNG).
            if (distance < bestDistance || (distance == bestDistance && enemy.Id < best!.Id))
            {
                best = enemy;
                bestDistance = distance;
            }
        }

        return best;
    }
}