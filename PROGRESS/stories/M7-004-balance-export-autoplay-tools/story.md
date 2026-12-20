---
story-key: M7-004-balance-export-autoplay-tools
state: todo
depends-on: [M6-002-mercy-replay-tutorial-beats]
---

# User Story: BalanceExport CSVs + headless auto-play bot

## Story

As a developer, I want BalanceExport generating the §15 economy spreadsheet CSVs from
live sim data and a headless auto-play bot completing 12 Heartwood waves, so the MVP
deliverable ships and tuning is data-driven.

## Context

- GDD §15 (economy spreadsheet deliverable: corpse→Compost yields, trickle, growth
  multipliers, leak damage, feeding costs). ARCHITECTURE §2 (tools/BalanceExport stub),
  §8 M7.
- Current state: `tools/BalanceExport` is a stub; no bot.

## Acceptance criteria (draft — refined in step 1)

- [ ] `tools/BalanceExport`: generates CSVs from live sim/data — corpse→Compost yields
  (decay vs Sickle vs Maw), Sap trickle curve, growth multipliers per band/stage, leak
  damage per enemy, feeding costs/stages, graft DPS table (from M4-001 calculator).
- [ ] Headless auto-play bot: deterministic policy (plant → feed → harvest → graft)
  completes all 12 Heartwood waves incl. Soloist; exits with win/loss + state hash.
- [ ] Bot runs in CI as a smoke test (same seed → identical hash across runs).
- [ ] Remaining tools finished: Wheelbarrow, Rain Calling (hazard-clear on fixed-season
  maps), Seed Cache (per GDD §9).
- [ ] Playtest tuning pass: pressure-wave pacing, Soloist fight, fertility tension —
  adjustments land in `data/`, not C#.

## Constraints / notes

- This is the MVP Definition-of-Done closer (§7 of MVP-PLAN.md): determinism proof +
  spreadsheet deliverable + bot.
- CSV format documented in `PROGRESS/knowledge/` for balance team handoff.