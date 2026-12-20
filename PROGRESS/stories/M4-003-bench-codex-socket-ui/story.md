---
story-key: M4-003-bench-codex-socket-ui
state: todo
depends-on: [M4-002-sample-rack-bench-grafts]
---

# User Story: Graft bench + Codex + socket UI

## Story

As a player, I want a drag-and-drop GraftBench scene with live combo preview, a Codex
stub recording discovered hybrids/lore, and socket UI on organisms, so grafting is
usable in the client.

## Context

- ARCHITECTURE §4 (Godot scenes), §8 M4. GDD §9 (bench UX), Codex = meta persistence
  stub (real save lands M7-001).
- Current state: sim-side bench exists (M4-002); no UI. Godot editor not installed —
  build-verify via dotnet only.

## Acceptance criteria (draft — refined in step 1)

- [ ] `GraftBench` scene: drag samples → pair slots; combo preview via DpsCalculator
  (read-only projection of sim state).
- [ ] Socket UI: per-organism socket display (frame sockets count), graft swap feedback.
- [ ] Codex stub: discovered hybrids + dream lore entries recorded to meta-save stub
  (`user://saves/` path reserved; persistence finalized M7-001).
- [ ] All mutations go through `GameCommand`s; no direct sim writes from UI.
- [ ] `dotnet build` green.

## Constraints / notes

- Placeholder art acceptable; production UI polish is M7-002.
- Keep scene scripts thin — logic lives in sim.