---
story-key: M0-001-data-driven-map-load
state: done
depends-on: []
branch: sdlc/M0-001-data-driven-map-load
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/1 (merged)
---

# User Story: Data-driven map load — heartwood.json → MapGrid

## Story

As a developer, I want `MapGrid` loaded from `data/maps/heartwood.json` with schema and
referential validation, so all map geometry (grid size, Root Nodes, Vents, Heartwood,
branch lattice) is data-driven and malformed content fails fast with a clear error.

## Context

- ARCHITECTURE §3.2 (grid/map model), §2 (`data/` canonical), §9 (data drift risk).
- GDD §5, Appendix B (Heartwood map spec: 24×16, 8 Root Nodes ring, 2 lanes, N+E vents).
- Current state: `MapGrid` is a hardcoded 24×16 with no Root Nodes/Vents/Heartwood;
  `data/maps/heartwood.json` is a skeleton (counts only, no positions).

## Acceptance criteria (draft — refined in step 1)

- [ ] `data/maps/heartwood.json` populated with concrete tile positions: grid size, 8 Root
  Nodes, 2 vents, Heartwood tile, candidate branch-lattice segments.
- [ ] Map loader parses the file into `MapGrid`; exposes Root Node tiles, Vent tiles,
  Heartwood tile; `Blocked` wall set remains mutable (branches/Maws).
- [ ] Load-time validation: schema + referential integrity; clear fail-fast errors.
- [ ] Tests: golden-file load; malformed JSON and missing Root Nodes/Vents fail with clear errors.
- [ ] Zero Godot references; net8.0.

## Constraints / notes

- Geometry lives in `data/`, not C#. Designed for optional z-axis (The Crown) — implement flat.