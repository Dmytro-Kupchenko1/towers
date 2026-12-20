---
story-key: M4-002-sample-rack-bench-grafts
state: todo
depends-on: [M4-001-graft-table-dps-guardrails, M3-004-enemy-roster-behaviors, M2-002-sickle-feeding-growth]
---

# User Story: Sample rack + bench grafts — the signature mechanic live

## Story

As a player, I want enemy-kill organ samples to rack up (cap 6), bench-grind into
hybrids, and field-graft via the Graft Knife once per wave, so M4 exits: the signature
mechanic is live.

## Context

- GDD §6.1 (sample drops), §8/§9 (Graft Knife: 1 field graft/wave), Appendix A.7
  (12 MVP grafts), §15 (wave-3 Spit force-unlock). ARCHITECTURE §8 M4.
- Current state: drops exist (M3-004); no rack/bench/graft.

## Acceptance criteria (draft — refined in step 1)

- [ ] `SampleRack`: cap 6; overflow rule (oldest/lowest-value discarded per GDD);
  run-start samples = Thorn + Lure (Appendix B).
- [ ] Bench graft: combine 2 samples → hybrid organ via GraftTable (12 MVP grafts
  playable; others data-ready but unreachable in slice).
- [ ] Graft Knife: `GameCommand.FieldGraft(org, hybrid)` — 1 per wave, combat-legal.
- [ ] Wave-3 Spit force-unlock (guaranteed sample regardless of drops).
- [ ] Grafted hybrids apply stats through DamagePipeline (via M4-001 calculator).
- [ ] Tests: rack cap/overflow; bench yields correct hybrid; knife cooldown-per-wave;
  force-unlock fires wave 3.

## Constraints / notes

- Drop RNG uses the `drops` stream; bench grafting is deterministic (player choice).
- UI scene lands in M4-003; sim-side rack/bench logic is this story.