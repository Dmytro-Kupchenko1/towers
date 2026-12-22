---
story-key: M2-001-corpse-decay-fertility
state: in test
depends-on: [M1-003-projectiles-corpse-piles]
branch: sdlc/M2-001-corpse-decay-fertility
pr: 10
---

# User Story: Corpse decay → Compost + Fertility

## Story

As a developer, I want corpse piles to decay on the §7.1 timer into Compost and Fertility,
and over-age into Rot tiles, so the rot half of the fertility gamble exists.

## Context

- GDD §7.1: pile decay 45s → +8 Compost, +4% Fertility; Sickle harvest = 12 Compost +
  age-prorated Fertility; 90s (or season turn) → Rot tile; Maw eats piles at 1.5× decay,
  no Fertility. ARCHITECTURE §3.6/§3.7.
- Current state: piles exist but are inert (M1-003).

## Acceptance criteria (draft — refined in step 1)

- [ ] `CorpseDecaySystem`: 45s decay timer per pile; on decay grant +8 Compost, +4% Fertility
  (constants from `data/fertility.json`).
- [ ] Sickle harvest path: 12 Compost + Fertility prorated by pile age (cap = full 4%).
- [ ] Over-age (90s, no harvest) → Rot tile on the grid; rot tile poisons organisms standing
  on it (10s timer, damage per GDD §7).
- [ ] Fertility bands computed from meter: ×1.0 (<20%), ×1.25 (20–40%), ×1.5 (40–60%),
  ×2.0 (>60%) — exposed for growth (M2-002) and Maw (later).
- [ ] Maw eating hook stubbed (1.5× rate, no Fertility) — full Maw lands with frames.
- [ ] Tests: decay yields exact §7.1 numbers; harvest proration; rot conversion; band
  boundaries (19/20/40/60/61%).

## Constraints / notes

- Determinism: rot-feed stream exists now (wild hybrid roll lands in M5-002).
- Fertility is the run-wide meter on `RunState`, not per-tile.