---
story-key: M2-003-corruptor-rot-wave-four
state: done
depends-on: [M2-001-corpse-decay-fertility, M0-002-flow-field-enemy-march]
branch: sdlc/M2-003-corruptor-rot-wave-four
pr: 12
---

# User Story: Corruptor + rot bloom — waves 2–4 playable

## Story

As a player, I want the Corruptor to walk-poison tiles into pure rot and waves 2–4 to
run with pressure wave 4, so the fertility gamble has a threat and M2 exits: the core
tension loop exists (wave 4 playable).

## Context

- GDD §10 (Corruptor: leaves rot on walk, pure rot no Compost), Appendix B waves 2–4
  (pressure wave 4). ARCHITECTURE §8 M2.
- Current state: only Cinderlings spawn; no Corruptor behavior.

## Acceptance criteria (draft — refined in step 1)

- [ ] Corruptor enemy: march + walk-poison — tiles it traverses become Rot tiles
  (no Compost yield, poison organisms per M2-001 rules).
- [ ] Rot bloom rule: >60% of map tiles rot → Fertility penalty event (exact rule from
  GDD §7; constants in data).
- [ ] Waves 2–4 spawnable headless with correct compositions (Corruptors appear wave 3+).
- [ ] Tests: walk-poison converts tiles; rot bloom threshold; wave 4 completes with
  leaks tracked.

## Constraints / notes

- Full wave table/director lands in M3-002; here a minimal spawn script suffices.
- Rot tiles from Corruptor differ from corpse rot (no decay payout) — keep distinct.