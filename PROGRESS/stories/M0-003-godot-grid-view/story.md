---
story-key: M0-003-godot-grid-view
state: done
lane: full
depends-on: [M0-002-flow-field-enemy-march]
branch: sdlc/M0-003-godot-grid-view
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/3 (merged)
---

# User Story: Godot grid view — see the march

## Story

As a developer, I want a Godot scene rendering the Heartwood grid, vents, Root Nodes,
Heartwood and marching Cinderlings with interpolated transforms, so the sim is visible
and M0 is complete.

## Context

- ARCHITECTURE §4.1 (scenes, ViewSync, interpolation), §2 (`Bloomfall.Game` layout).
- Current state: `Scenes/Boot.cs` constructs a `Run` and advances it; nothing renders.
- Godot editor is not installed here — build-verify via dotnet only.

## Acceptance criteria (draft — refined in step 1)

- [ ] `GridRenderer`: tile grid (placeholder art OK — production sprites land in M1-004),
  vents, Root Nodes, Heartwood drawn from sim state.
- [ ] `ViewSync`: one view per sim entity, transform interpolated with `Alpha`; pooled views
  for enemies; no per-frame allocations/string lookups.
- [ ] Minimal HUD readout: Sap Level, wave, tick.
- [ ] `dotnet build BLOOMFALL.sln` green; no sim logic in the view layer.

## Constraints / notes

- Views are read-only projections of the sim (ARCH §9); never mutate sim state directly.