---
story-key: M6-001-soloist-boss-copy-escorts
state: todo
depends-on: [M3-004-enemy-roster-behaviors, M4-001-graft-table-dps-guardrails, M5-002-contagion-lantern-revert]
---

# User Story: Soloist boss — copy, escorts, echoes, death payout

## Story

As a player, I want the Soloist (300 HP) to ignore branches, copy my highest-DPS organ
at 100/60/20% strength, arrive with escort squads and wave-10 echoes, and pay 60
Compost + 3 Seeds + 2 missing organs on death, so M6 exits: complete vertical slice.

## Context

- GDD §10 (Soloist stats), §15 (copy 100/60/20%, escorts @60/20%, echoes, death payout),
  CONSISTENCY_AUDIT C.6 (prefers live Feral organ when tied). ARCHITECTURE §8 M6.
- Current state: full roster + grafts + ferals live; no boss.

## Acceptance criteria (draft — refined in step 1)

- [ ] Soloist: 300 HP, Boss movement archetype (ignores branch lattice — walks straight
  through), immune to knockback.
- [ ] Copy: picks highest-DPS organ via DpsCalculator; operates it at 100% (phase 1),
  60% (phase 2), 20% (phase 3) — phase thresholds per GDD §10; prefers a live Feral
  organ on ties (C.6).
- [ ] Escort squads spawn at 60%/20% thresholds.
- [ ] Wave-10 echoes: mini-Ferals spawn if Fertility >70% at wave start.
- [ ] Death payout: 60 Compost + 3 Seeds + 2 missing MVP organs granted to rack/meta.
- [ ] Tests: copy selection determinism (incl. Feral tie-break); phase strength math;
  escort/echo triggers; payout.

## Constraints / notes

- Seeds = meta currency (persistence lands M7-001); track in RunState now.
- Boss fight is the MVP climax — tune pacing in M7-004 playtest.