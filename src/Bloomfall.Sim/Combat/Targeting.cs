using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Sim.Combat;

/// <summary>
/// Organism targeting (M1-003, ARCHITECTURE §3.5): nearest ground enemy within
/// Chebyshev `range` tiles of the firing tile. M1-003 eligibility is
/// `Movement == "ground"` only — flying (Hum/Lure air rules) and burrower
/// (Rootlock/Eye) eligibility land M3b/M4; taunt/Marked rerouting lands M4.
/// No RNG anywhere in this path (§3.14): ties break by lowest Id, so identical
/// inputs produce identical targeting deterministically.
/// </summary>
public static class Targeting
{
    /// <summary>
    /// Nearest eligible enemy within Chebyshev `range` of <paramref name="fromTile"/>;
    /// tie → lowest <see cref="Enemy.Id"/>; none eligible → null.
    /// </summary>
    /// <param name="stats">
    /// Per-enemy-type stats lookup (RunState.Enemies → data/enemies.json). Unused
    /// by M1-003 ground-only targeting (eligibility reads <see cref="Enemy.Movement"/>);
    /// reserved for M3b/M4 air/burrower/taunt rules so the signature stays pinned.
    /// </param>
    public static Enemy? SelectTarget(Vec2i fromTile, int range, IEnumerable<Enemy> enemies,
        Func<Enemy, EnemyStats> stats)
    {
        Enemy? best = null;
        int bestDistance = int.MaxValue;

        foreach (Enemy enemy in enemies)
        {
            // M1-003: ground-only. TODO M3b: flying eligibility (Hum pulses hit
            // air); TODO M4: burrower/taunt/Marked rules (ARCHITECTURE §3.5).
            if (enemy.Movement != "ground")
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