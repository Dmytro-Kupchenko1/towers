---
story-key: M3-003-runstate-snapshot-restore
state: done
depends-on: [M3-002-wave-director-twelve-waves]
branch: sdlc/M3-003-runstate-snapshot-restore
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/15
---

# User Story: RunState snapshot/restore — bit-identical mercy checkpoints

## Story

As a developer, I want full `RunState` serialization including entity state and RNG
stream positions, with a wave-11 checkpoint that restores bit-identically, so the mercy
refight (M6-002) and replay tooling have a solid foundation.

## Context

- ARCHITECTURE §3.14 (RunState fully serializable; determinism contract), §8 M3.
- GDD §15 (first-loss mercy: refight wave 11 with +20 Sap).
- Current state: `RunState` holds raw fields; no serialization.

## Acceptance criteria (draft — refined in step 1)

- [ ] `RunState` snapshot: wallets, fertility, phase, wave index, entities (organisms +
  enemies + piles + rot), grid obstacles, all named RNG stream positions.
- [ ] Serialize/deserialize (JSON or binary — pick one, document in knowledge/).
- [ ] Wave-11 checkpoint capture + restore: state hash before save == after restore.
- [ ] Tests: round-trip hash equality; restore mid-combat with active projectiles;
  RNG stream position equality (next draw identical).

## Constraints / notes

- No Godot types in the serialized graph.
- This is the technical precondition for M6-002 mercy; design the checkpoint API now.