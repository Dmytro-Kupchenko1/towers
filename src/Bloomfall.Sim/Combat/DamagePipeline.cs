namespace Bloomfall.Sim.Combat;

using Bloomfall.Sim.Entities;

/// <summary>
/// M1-003 (AC 4): the single damage path for projectile hits. Thorn lands a
/// flat 12 DMG (data/organs.json `dmg`); <see cref="Apply"/> subtracts and
/// clamps at 0 — HP never goes negative (Cycle 4 pin).
///
/// M3-004 Cycle 2 (AC 2): husk armor is live — each hit deals
/// max(0, dmg − enemy.Armor) (armor-0 types keep the flat M1-003 math).
///
/// Stub hooks (GDD Appendix A baseline; landing milestones named):
/// - Spit DoT ×3 (damage-over-time ticks): M2.
/// - Eye crit (+100%, cap A.9): M4.
/// - Leech sap conversion (8 Sap per wave, cap A.9): M2.
/// None exist in M1-003 — no status fields, no Sap movement from combat.
/// </summary>
public static class DamagePipeline
{
    /// <summary>Apply direct damage: HP −= max(0, dmg − armor), clamped at 0
    /// (M3-004 Cycle 2: husk armor flat reduction; armor-0 identity).</summary>
    public static void Apply(int dmg, Enemy enemy)
    {
        enemy.Hp = Math.Max(0, enemy.Hp - Math.Max(0, dmg - enemy.Armor));
    }

    // TODO M2 — Spit DoT: per-tick ×3 damage-over-time application.
    // TODO M4 — Eye crit: +100% damage roll (no RNG in the combat path —
    //   determinism pin §3.14; crit source lands with the Eye organ).
    // TODO M2 — Leech: convert damage to Sap (8 per wave, cap A.9).
}