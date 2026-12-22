---
story-key: M2-002-sickle-feeding-growth
state: in test
depends-on: [M2-001-corpse-decay-fertility, M1-002-plant-organisms-root-nodes]
branch: sdlc/M2-002-sickle-feeding-growth
pr: 11
---

# User Story: Tool belt + Sickle/Shears + feeding growth

## Story

As a player, I want Maren's seven-tool belt with the Sickle harvesting corpses into
Compost and feeding organisms to grow them through stages, so the core tension loop
(harvest vs feed vs fertility) exists.

## Context

- GDD §8/§9 (seven tools, Maren attunement: Sickle/Shears −30% cd, +50% effect),
  §7.1 (feeding 10 Compost/stage; over-feed >40 Compost/tending → Feral trigger, M5),
  §6 (growth stages × band multipliers). ARCHITECTURE §3.6, §3.1 action matrix.
- Current state: organisms are static Sprouts (M1-002); no tools.

## Acceptance criteria (draft — refined in step 1)

- [ ] `ToolBelt`: 7 slots (Sickle, Prune Shears, Graft Knife, Lantern, Wheelbarrow,
  Rain Calling, Seed Cache); cooldowns tick **combat-only**; Maren attunement applied.
- [ ] Sickle: harvest corpse pile within range → 12 Compost + age-prorated Fertility.
- [ ] Prune Shears: Feral revert tool (behavior lands M5-001); stub command now.
- [ ] Feeding: `GameCommand.FeedOrganism(org, compost)` — 10 Compost/stage, stage cap per
  frame; growth multiplier from fertility band applies to RATE/DMG.
- [ ] Over-feed counter: >40 Compost fed in one tending phase flagged on RunState
  (Feral trigger consumed in M5-001).
- [ ] Tests: harvest yields; cooldown gating by phase; feeding cost/stage math; band
  multipliers; over-feed threshold.

## Constraints / notes

- Graft Knife/Lantern/Wheelbarrow/Rain Calling/Seed Cache commands exist but behaviors
  fill in M4/M5/M7 — keep the belt shape complete from day one.