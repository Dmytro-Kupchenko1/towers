---
story-key: M5-003-nightmare-guard-brood-cap
state: todo
depends-on: [M5-001-feral-triggers-gnasher-leacher, M3-005-dream-framework-three-dreams]
---

# User Story: Nightmare guard + brood merge

## Story

As a player, I want a >80%-full wave to spawn a rot-geyser Feral via the nightmare guard
(and vent fertility penalty), with brood merge at 1.6× HP, so the pressure-wave failure
state has a payoff.

## Context

- GDD Appendix C.7 (nightmare guard resolution), §15 (feral cap 3, Dream B → 4, 4th
  Feral → +10% Fertility), C.6 (brood merge 1.6× HP). ARCHITECTURE §8 M5.
- Current state: Ferals + cap exist (M5-001); Dream B cap modifier exists (M3-005).

## Acceptance criteria (draft — refined in step 1)

- [ ] Nightmare guard: wave completion with >80% of enemies alive/unkilled → rot-geyser
  Feral spawns at the Heartwood; vents lose −15% Fertility + grant 15 Compost.
- [ ] `nightmare-target` RNG stream picks the geyser target deterministically.
- [ ] Brood merge: adjacent Ferals of same archetype merge into one at 1.6× HP (cap
  slots consumed = 1).
- [ ] Cap interaction: 4th Feral (only reachable via Dream B cap 4) → +10% Fertility
  event.
- [ ] Tests: guard threshold + payout; merge math; cap-4 fertility event; stream
  determinism.

## Constraints / notes

- Ancient-corruption trigger + wild Feral Sprout spawn are out of MVP (audit C7,
  later maps) — leave data hooks only.