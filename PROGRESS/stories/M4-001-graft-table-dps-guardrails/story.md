---
story-key: M4-001-graft-table-dps-guardrails
state: todo
depends-on: [M1-003-projectiles-corpse-piles]
---

# User Story: Graft table — 45 combos, wild rules, DPS guardrails

## Story

As a developer, I want the full 45-combo hybrid table + wild-graft rules in data with a
DPS calculator and the A.9 guardrail suite in CI, so grafting balance is mechanically
enforced.

## Context

- GDD Appendix A.7 (12 MVP grafts), A.8 (full 45-combo table + wild rules), A.9
  (DPS guardrails: caps 16/22/24, Leech conversion ≤8 Sap/wave/hybrid, crit cap +100%).
  ARCHITECTURE §8 M4; determinism contract (wild-graft stream).
- Current state: `data/hybrids.json` skeleton; no graft system.
- **Starts early (wave 3):** data + tests only, no dependency on graft UI.

## Acceptance criteria (draft — refined in step 1)

- [ ] `data/hybrids.json` populated: all 45 organ-pair combos with hybrid stats from
  A.8; 12 MVP grafts flagged for the slice.
- [ ] `GraftTable`: pair lookup (order-insensitive), hybrid stat resolution.
- [ ] Wild-graft rules: 60/30/10 seeded roll on the `wild-graft` stream; flavor-only
  outcomes per A.8.
- [ ] `DpsCalculator`: deterministic DPS from frame+organs+stage+band multipliers.
- [ ] A.9 suite (xunit, runs in CI): caps 16/22/24 enforced; Leech ≤8 Sap/wave/hybrid;
  crit cap +100%; no combo exceeds guardrails.
- [ ] Tests: all 45 combos resolve; wild roll distribution deterministic per seed.

## Constraints / notes

- Numbers live in data; the calculator only reads the table.
- This story is the balance backbone for M4-002/003 and M6-001 (Soloist copy uses
  DpsCalculator to pick the highest-DPS organ).