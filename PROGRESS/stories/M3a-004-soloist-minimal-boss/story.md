---
story-key: M3a-004-soloist-minimal-boss
state: in test
depends-on: [M3-002-wave-director-twelve-waves, M3-004-enemy-roster-behaviors]
branch: sdlc/M3a-004-soloist-minimal-boss
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/21
---

# User Story: Wave-12 Soloist — minimal viable boss, not a HP sponge

## Story

As a player, I want the wave-12 Soloist to actually behave like the Appendix B boss —
walks the lane ignoring branches, immune to knockback, rewrites (copies) my highest-DPS
organ at 100/60/20% HP, arrives with its two escort squads, and pays 60 Compost on
death — so the run has a real climax instead of a stat-block bullet-sponge.

## Context

- Audit finding D3: `data/waves/heartwood.json` wave 12 already spawns `soloist` +
  2×8 Cinderling escorts and `enemies.json` pins its stats (300 HP, leak 25, 1.0 t/s),
  but `src/Bloomfall.Sim/Boss/` is an **empty directory** and M6-001 is todo.
  `enemies.json` admits it: "soloist stays a plain stat-block until M6 behaviors."
- This story pulls the M6-001 core forward so a completed 12-wave run (reachable after
  M3a-001) isn't anticlimactic. M6-001 keeps the remainder: wave-10 echoes, Feral-organ
  preference (C.6), death organ drops, Enraged Soloist dream-B params wiring.
- Sim hooks that exist: `RunModifiers.SoloistStartHpFraction` / `EnragedSoloist` /
  `SoloistRewriteCount` (M3-005 dream effects), `MovementArchetypes` Boss stub (M6.001),
  `PlayerHighestDpsOrgan` not yet tracked (needed here or in M6-001 — decide in plan).

## Acceptance criteria (draft — refined in step 1)

- [ ] `src/Bloomfall.Sim/Boss/Soloist.cs`: spawns per wave table; walks lane via flow
      field; **ignores branch walls entirely**; immune to KnockedBack.
- [ ] Copy mechanic: at 100/60/20% HP (HP-fraction thresholds, order-independent),
      copies the player's single highest-DPS **organ** (A.9 rule — one organ, never a
      full hybrid) and fires it; rewrite count readable from `RunModifiers`
      (Enraged → 4 rewrites at every 10%).
- [ ] Escort squads (2 × 8 Cinderlings, per wave-table dues) spawn and behave as
      normal Cinderlings.
- [ ] Death → giant corpse pile → auto-compost 60 Compost; run then goes to Victory
      (wave-12 completion path already exists in Sim.cs step 5b).
- [ ] Determinism: copy/rewrite draws use a named RNG stream (add `soloist-copy` or
      reuse an existing one — decide in plan; no unseeded RNG).
- [ ] Tests: threshold triggers at exact HP fractions; branch-ignore pathing; escort
      dues; 60 Compost payout; Enraged 4-rewrite variant; same seed → identical hash.

## Constraints / notes

- DPS calculation for "highest-DPS organ" reuses `DpsCalculator` if it exists, else a
  minimal raw-DPS comparison — keep it deterministic and table-driven.
- No boss visuals beyond what the view already renders (sprite is M3a-005; copy visual
  "gray organ on body" is M6/M7 juice).
- Soloist leak damage 25 means one leak is ~quarter of Heartwood HP — balance as pinned.