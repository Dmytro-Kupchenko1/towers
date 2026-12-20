---
story-key: M5-001-feral-triggers-gnasher-leacher
state: todo
depends-on: [M2-002-sickle-feeding-growth, M3-001-phase-state-machine]
---

# User Story: Feral triggers + Gnasher/Leacher

## Story

As a player, I want toxic-soil and over-feed triggers to mutate organisms into Ferals
during a one-tending-phase window, with Gnasher/Leacher behavior and kill/shears
resolutions, so rot has teeth.

## Context

- GDD Appendix C (C1 toxic soil, C2 over-feed, C.3 bleed: Leacher 2/s capped at wave
  reward, 1/s near Root Nodes), §15 (Gnasher + Leacher, HP ×2, no stages).
  CONSISTENCY_AUDIT C3/C7 resolutions. ARCHITECTURE §8 M5.
- Current state: over-feed counter exists (M2-002); no Feral system.

## Acceptance criteria (draft — refined in step 1)

- [ ] Triggers: **toxic soil** (rot tile adjacency rule per C1) + **over-feed** (>40
  Compost/tending, counter from M2-002). Triggered organism → At-Risk state for one
  tending phase, then mutates to Feral if not resolved.
- [ ] `data/ferals.json`: Gnasher + Leacher populated (HP ×2 base, no growth stages).
- [ ] Gnasher: melee bruiser behavior on the lane. Leacher: drain 2/s from nearest
  organism, **capped at wave reward total**; 1/s drain when near Root Nodes (audit C3).
- [ ] Resolutions: kill → 50% Sap refund + dropped organs; Shears → 100% revert to
  normal Ancient (Shears command from M2-002).
- [ ] Feral cap 3 enforced (Dream B raises to 4 — M3-005 modifier consumed here).
- [ ] Tests: both triggers fire; mutation window timing; bleed caps; resolution payouts;
  cap enforcement.

## Constraints / notes

- Mutation uses the `contagion` stream where stochastic (C5 contagion lands M5-002).
- Ferals fight organisms AND enemies per GDD C-intro — verify faction rules in step 1.