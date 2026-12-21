---
story-key: M1-002-plant-organisms-root-nodes
state: done
depends-on: [M1-001-sap-compost-wallets]
branch: sdlc/M1-002-plant-organisms-root-nodes
pr: 7
---

# User Story: Plant organisms on Root Nodes

## Story

As a player, I want to spend Sap to plant a Bulb frame with a Thorn organ on a Root Node,
so towers exist and the plant→kill loop can start.

## Context

- ARCHITECTURE §3.2 (Root Nodes = fixed occupancy), §3.4 (Organism), §3.1 (phase action
  matrix: plant legal in Combat + Tending only). GDD §6 (frames/organs/sockets).
- Current state: `Organism` is a stub (frame id, empty slots, stage 0).

## Acceptance criteria (draft — refined in step 1)

- [ ] `data/frames.json` + `data/organs.json` loaded with schema validation (sockets per frame).
- [ ] Root Node occupancy map: one organism per node; planting validates occupancy + Sap cost.
- [ ] `GameCommand.PlantOrganism(node, frame, organs)` applied in deterministic input order;
  illegal-phase plants rejected.
- [ ] Bulb+Thorn baseline ≈ 12 DMG @ 1.0 RATE for its cost (GDD Appendix A baseline).
- [ ] Tests: plant costs Sap; double-plant on a node rejected; plant in Scouting rejected;
  socket count enforced per frame.

## Constraints / notes

- Growth stages/feeding land in M2-002; here organisms are static Sprouts.