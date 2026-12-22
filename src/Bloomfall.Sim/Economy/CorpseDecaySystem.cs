namespace Bloomfall.Sim.Economy;

using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;

/// <summary>
/// Corpse pile decay system (M2-001, GDD §7.1 / ARCHITECTURE §3.4).
/// Pure arithmetic (+ − × ÷), zero RNG drawn (§3.14), zero Godot deps.
///
/// Pinned step position: runs inside <see cref="Bloomfall.Sim.Core.Sim"/>.Step
/// after CombatStep (piles aged + new deaths recorded) and before leak
/// resolution. No phase gate of its own — the existing Defeat-only early
/// return covers it (Combat-only freeze is M3-001, impl-plan Risk #8).
/// </summary>
public static class CorpseDecaySystem
{
    /// <summary>
    /// GDD C.1 (line 482): 10 consecutive seconds standing on a rot tile fires
    /// the toxic-soil trigger. Pinned CODE constant — no data key exists (a
    /// data key belongs to M5-001, impl-plan Risk #5).
    /// </summary>
    public const double ToxicSoilSeconds = 10;

    /// <summary>
    /// One decay tick. No-ops when <c>cfg.DecaySeconds ≤ 0</c> (empty default
    /// Sim convention, mirrors <c>SapTricklePerSecond = 0</c>). Piles resolve
    /// in <see cref="RunState.CorpsePiles"/> list order — deterministic, no
    /// RNG, no reordering.
    /// </summary>
    public static void Step(RunState state, CorpsePileConfig cfg, double rotBloomThreshold)
    {
        if (cfg.DecaySeconds <= 0)
            return;

        // Decay grant pass (AC 1): Fresh piles crossing DecaySeconds pay
        // decay_banks_compost Compost + decay_fertility_gain Fertility
        // ONE-SHOT — the Fresh → Decaying transition is the latch.
        foreach (CorpsePile pile in state.CorpsePiles)
        {
            if (pile.State == CorpsePileState.Fresh && pile.AgeSeconds >= cfg.DecaySeconds)
            {
                state.Compost.Grant(cfg.DecayBanksCompost);
                state.Fertility.Add(cfg.DecayFertilityGain);
                pile.State = CorpsePileState.Decaying;
            }
        }

        // Rot bloom pass (M2-003 Cycle 4, AC 4, GDD §7 line 142 /
        // ARCHITECTURE §3.6): while Fertility is strictly above
        // `rot_bloom_threshold` and the one-shot latch is unset, EVERY corpse
        // pile converts to corpse-source rot — bypassing the 45 s decay and
        // 90 s rot timers, paying no decay Compost and no Fertility (payouts
        // live in the safe band). Pinned slot: after the decay-grant pass,
        // before the rot-conversion pass, so a same-tick decay crossing blooms
        // immediately (impl-plan Cycle 4). List order, no RNG (§3.14).
        if (!state.FirstRotBloomFired && state.Fertility.Value > rotBloomThreshold)
        {
            foreach (CorpsePile pile in state.CorpsePiles)
                state.RotTiles.Add(new RotTile { Tile = pile.Tile, Source = "corpse", AgeSeconds = 0 });
            state.CorpsePiles.Clear();
            state.FirstRotBloomFired = true; // one-shot latch — never re-fires
        }

        // Rot conversion pass (AC 2): piles crossing RotThresholdSeconds are
        // removed from State.CorpsePiles and leave exactly one RotTile at
        // their tile — idempotent on an occupied tile (list-scan, no
        // duplicates; the existing rot tile keeps aging, never replaced).
        // List order preserved for same-tick conversions.
        for (int i = 0; i < state.CorpsePiles.Count; i++)
        {
            CorpsePile pile = state.CorpsePiles[i];
            if (pile.AgeSeconds < cfg.RotThresholdSeconds)
                continue;

            state.CorpsePiles.RemoveAt(i);
            i--;

            bool occupied = false;
            foreach (RotTile rot in state.RotTiles)
            {
                if (rot.Tile == pile.Tile)
                {
                    occupied = true;
                    break;
                }
            }
            if (!occupied)
                state.RotTiles.Add(new RotTile { Tile = pile.Tile });
        }

        // Rot tiles age every tick (AC 2; CorpseDecaySystem is their only
        // timer — CombatStep ages corpse piles, rot lives here).
        foreach (RotTile rot in state.RotTiles)
            rot.AgeSeconds += TickClock.Dt;

        // Poison pass (AC 3, GDD C.1 line 482): organisms standing on a rot
        // tile accumulate consecutive seconds; at ≥ ToxicSoilSeconds (10 s,
        // pinned code constant — no data key; a key belongs to M5-001) the
        // toxic-soil trigger latches. Off-tile resets the counter to 0
        // (step-off rule); re-standing restarts from 0. No mutation, no HP
        // damage (organisms have no HP — mutation is M5-001). List order,
        // no RNG. The ">60% Fertility zones" parenthetical in GDD C.1 is NOT
        // a gate here (evaluator note 3 — ARCHITECTURE §3.4 has no fertility
        // condition; discrepancy recorded for the M5-001 knowledge entry).
        foreach (Organism organism in state.Organisms)
        {
            bool onRot = false;
            foreach (RotTile rot in state.RotTiles)
            {
                if (rot.Tile == organism.Tile)
                {
                    onRot = true;
                    break;
                }
            }

            if (onRot)
            {
                organism.RotStandingSeconds += TickClock.Dt;
                if (organism.RotStandingSeconds >= ToxicSoilSeconds)
                    organism.ToxicSoilTriggered = true; // latch
            }
            else
            {
                organism.RotStandingSeconds = 0;
            }
        }
    }
}