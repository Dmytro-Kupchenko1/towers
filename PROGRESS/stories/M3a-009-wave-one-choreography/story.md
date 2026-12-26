---
story-key: M3a-009-wave-one-choreography
state: todo
lane: full
depends-on: [M1-005-wave-one-killable-tuning]
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (data/waves/heartwood.json + view telegraph/pacing code (Boot/ViewSync/Hud) + tests). Q2–Q5 yes (no sim-rule/GDD rewrite beyond the recorded wave-table re-pin; SpawnQueue already supports vent_groups)."
branch: —
pr: —
---

# User Story: Wave 1 is a stage, not a queue — both lanes, telegraphed groups, visible beats

As a player, I want wave 1 to use the whole map and announce itself — ember-telegraphed spawn
groups down both lanes, staggered march speeds, a first corpse pile forming at the kill zone,
a Heartwood threat beat on the first leak — so the first minute has rhythm instead of one
column of blobs walking into a green square.

## Context

- Current wave 1 (`data/waves/heartwood.json`): 6 cinderlings, single vent_north group, 30-tick
  interval, one lane (column 12) into the heartwood cluster. The east lane and half the map sit
  empty for the whole first minute (baseline captures in `PROGRESS/shared/WAVE1-SLICE/baseline/`).
- `SpawnQueue`/`vent_groups` already support multi-vent, multi-group waves (waves 2+ use them) —
  the capability exists, wave 1 just doesn't use it.
- Telegraph vocabulary exists: vent ember particles (VIS-004), SpawnQueue pending state is
  read-only projectable (VIS-007 pins the vent pulse); M3a-008 owns the hint chain + leak feedback.
- GDD Appendix B wave-1 shape (6 cinderlings, vent_north) is re-pin-able per the M1-005/M3-002
  precedent — record the delta in worklog.

## Acceptance criteria (draft — refined in step 1)

- [ ] Wave-1 table re-pin (data-only): both vents used — e.g. north group of 4 + east group of 2
      (or 3+3), staggered group starts, spawn intervals varied (tight burst + slow trickle) so
      march speeds differ on screen; total cinderlings stays 6–8 (M1-005 feasibility holds).
- [ ] Pre-group telegraph: ≥ 1 s of vent pulse/ember ramp before each group's first spawn
      (view-side projection over SpawnQueue; consumes or precedes VIS-007's vent pulse — one mechanism).
- [ ] First-kill beat: first corpse pile forms visibly in the kill zone with the death→pile morph
      (VIS-004 juice) readable at the diamond budget (VIS-007 contrast applies).
- [ ] Heartwood threat beat: first leak produces the M3a-008 flash + sap pip drop and a one-line
      hint ("the Heartwood feels it") — not a silent number change.
- [ ] Headless test: wave-1 spawn schedule asserts two vent groups with the telegraph lead time
      (SpawnQueue projection test, Sim suite).
- [ ] Golden evidence 1152×648: wave-1 combat at t≈5 s and t≈15 s showing both lanes active +
      telegraph + pile, in `PROGRESS/shared/M3a-009/evidence/`.
- [ ] `dotnet build BLOOMFALL.sln` + all three test suites green.

## Constraints / notes

- Depends on M1-005 (same wave table + feasibility numbers land first).
- Sim rules untouched; SpawnQueue/vent_groups consumed read-only.
- M6-002 tutorial beats layer on top later; this is wave-1 staging, not the beat framework.