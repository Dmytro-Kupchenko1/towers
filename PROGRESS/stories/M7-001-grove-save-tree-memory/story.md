---
story-key: M7-001-grove-save-tree-memory
state: todo
depends-on: [M6-002-mercy-replay-tutorial-beats]
---

# User Story: Grove save + Tree memory between runs

## Story

As a player, I want my grove (Seeds, seed pool, Codex, win count) persisted between
runs, with the Tree remembering per-map branch lattices across runs, so the meta loop
exists.

## Context

- GDD §11 (meta: Seeds, seed pool, Codex, win count), §5 (Tree memory: branch-lattice
  overlay between runs). ARCHITECTURE §8 M7; companions stub only (§15).
- Current state: Seeds tracked in RunState (M6-001); Codex stub (M4-003); no persistence.

## Acceptance criteria (draft — refined in step 1)

- [ ] `user://saves/grove.json`: Seeds balance, seed pool, Codex entries (hybrids +
  dream lore), win count; atomic write, corruption-safe load.
- [ ] Run-end commit: Seeds/payouts/Codex writes flushed; run start reads grove.
- [ ] Tree memory: per-map branch-lattice overlay state persisted (Heartwood lattice
  changes across runs render as overlay).
- [ ] Companions: stub field only (no behavior).
- [ ] Tests: save/load round-trip; corrupt file → fresh grove with error log; Seeds
  accumulate across simulated runs.

## Constraints / notes

- Godot `user://` path resolution lives in the Game layer; sim stays path-agnostic
  (save payload is a serializable struct).