---
story-key: M0-002-flow-field-enemy-march
state: done
lane: full
depends-on: [M0-001-data-driven-map-load]
branch: sdlc/M0-002-flow-field-enemy-march
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/2 (merged)
---

# User Story: Flow field + enemy march — watch a wave walk and lose HP

## Story

As a developer, I want Cinderlings spawning from the vents and marching to the Heartwood
via a BFS flow field, dealing leak damage to Sap Level, so the M0 exit criterion holds:
you can watch a wave march and lose HP.

## Context

- ARCHITECTURE §3.3 (flow fields, unreachable-tile beeline policy, leak rule), §3.4 (Enemy).
- GDD §10 (leak rule: enemy reaching Heartwood deals leak damage, is consumed; 0 Sap Level → run ends).
- Current state: `FlowField.Recompute` and `Sim.Step` are empty stubs.

## Acceptance criteria (draft — refined in step 1)

- [ ] `FlowField`: BFS distance field from Heartwood over walkable tiles; recomputed on
  obstacle-set change (branch walls + Maw tiles); fully sealed lanes beeline (never freeze).
- [ ] `Enemy` entity + `Ground` movement archetype following the gradient.
- [ ] Cinderling spawns from North vent (minimal wave data; full director lands in M3-002).
- [ ] Leak rule: reaching Heartwood applies leak damage (Cinderling = 2) to Sap Level and
  consumes the enemy; Sap Level 0 → Defeat phase.
- [ ] `Sim.Step` wired: spawn queue + movement tick at fixed 60 Hz.
- [ ] Tests: BFS distances on a walled grid; sealed-lane beeline; leak damage; defeat at 0.

## Constraints / notes

- Movement archetypes (Flying/Burrower/Boss) stub interfaces now, implement in M3-004/M6-001.