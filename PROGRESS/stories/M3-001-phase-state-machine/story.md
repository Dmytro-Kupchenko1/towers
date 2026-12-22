---
story-key: M3-001-phase-state-machine
state: in test
lane: full
depends-on: [M2-002-sickle-feeding-growth]
branch: sdlc/M3-001-phase-state-machine
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/13
---

# User Story: Phase state machine — Scouting → Combat → Tending

## Story

As a player, I want the run to cycle Scouting → Combat → Tending with the sim frozen
during Tending and a player-paced Ready button, so the game has its distinctive rhythm.

## Context

- ARCHITECTURE §3.1 (phase machine + action matrix + boundary rules), §3.14 (tending =
  zero tick advancement). GDD §4 (phase loop).
- Current state: `RunPhase` enum exists; no transitions.

## Acceptance criteria (draft — refined in step 1)

- [ ] Phase transitions: Scouting (preview next wave, plant/prep allowed) → Combat
  (spawn + march + trickle) → Tending (frozen; harvest/feed/graft allowed; Ready ends).
- [ ] Action matrix enforced: illegal actions per phase rejected with clear errors.
- [ ] Boundary rules: tools with combat-only cooldowns don't tick in Tending; wave
  rewards granted at Combat→Tending boundary.
- [ ] Wave preview data exposed for Scouting (composition counts from wave table).
- [ ] Tests: transition legality; frozen-tending tick count = 0; cooldown gating;
  reward boundary timing.

## Constraints / notes

- `Run.Sim.Step()` stays a no-op during Tending — the caller (Boot/_Process) decides;
  sim exposes `Phase` and refuses advancement commands that are phase-illegal.