---
story-key: M3-002-wave-director-twelve-waves
state: in test
depends-on: [M3-001-phase-state-machine]
branch: sdlc/M3-002-wave-director-twelve-waves
---

# User Story: Wave director — full 12-wave Heartwood table

## Story

As a developer, I want `WaveDirector` driven by a populated `data/waves/heartwood.json`
(12 waves, vents, pressure waves 4/8/10, reward curve, dream triggers) with a soft-lock
guard, so the full run structure exists.

## Context

- GDD Appendix B (wave table), §7.1 (rewards +30→+90), §15 (pressure waves 4/8/10,
  dreams after 2/6/10, soft-lock guard +5 Sap/10s). ARCHITECTURE §8 M3.
- Current state: `WaveDirector` stub; waves JSON has rewards only (linear placeholder,
  flagged "confirm against Appendix B").

## Acceptance criteria (draft — refined in step 1)

- [ ] `data/waves/heartwood.json` populated per Appendix B: 12 waves, per-wave enemy
  composition + counts, vent assignments, pressure flags (4/8/10), dream triggers
  (after waves 2/6/10), exact reward curve (verify 30→90 against Appendix B, replace
  the interpolation placeholder).
- [ ] `WaveDirector`: spawn queues per wave, inter-wave pacing, pressure-wave scaling.
- [ ] Season schedule: Heartwood = Eternal Summer (fixed; no turns) — schedule data
  exists for other maps but is inert here.
- [ ] Soft-lock guard: no killable enemies and no progress for N ticks → +5 Sap trickle
  burst per 10s until resolved.
- [ ] Tests: table loads/validates; wave 1..12 sequence deterministic; pressure waves
  flagged; guard fires and pays out.

## Constraints / notes

- Same seed + same inputs → identical spawn schedule (named streams).
- Dream trigger = event emission only; dream content lands in M3-005.