---
story-key: BACKLOG-005-godot-qa-harness
state: in test
lane: full
surface: view-ux
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (src/Bloomfall.Game Boot.cs + new QA harness code + xunit tests + .opencode/skills/sdlc-manual-test references). Q2–Q5 yes (no sim-rule/GDD changes; sim core untouched — harness drives Run from the view shell; coverage = new headless tests + scripted QA run)."
branch: sdlc/BACKLOG-005-godot-qa-harness
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/28
---

# User Story: Scripted Godot QA harness (`--qa-script`, `--qa-screenshot`, state dump)

As a developer running the AI SDLC, I want a scripted QA harness in the Godot
build so that manual QA (step 6b) can drive the game deterministically — set a
seed, execute actions, advance N ticks, dump `RunState`, and capture a
screenshot — instead of relying on headless log greps alone.

## Context

- `.opencode/skills/sdlc-manual-test/SKILL.md` (step 6b) defines the QA
  execution contract; today its cases can only use current tooling: headless
  smoke log greps, `dotnet test` probes of the pure core, scripted `RunState`
  assertions. Evidence naming: `PROGRESS/shared/<story-key>/evidence/TC-NN.*`.
- The sim is deterministic and seeded (`Rng`, fixed 60 Hz tick, `TickClock`);
  `RunState` is fully serializable (mercy checkpoints / replay depend on it) —
  a state dump is therefore a first-class QA artifact.
- Godot 4.8.stable.mono at `/Applications/Godot_mono.app/Contents/MacOS/Godot`;
  `Scenes/Boot.cs` constructs `Run` and drives `Sim.Advance` from `_Process`.
  Headless runs work (`--headless`); viewport capture via `get_image().save_png()`.
- AGENTS.md: Node2D/scene-tree code crashes headless xunit — keep the harness's
  testable logic (script parsing, action dispatch) in a pure core the Game tests
  can exercise without the scene tree.
- No dependency on BACKLOG-003/004 (merged/in-flight CI + provenance work);
  this story is orthogonal tooling.
- **Priority (2026-12-26): pulled forward — run before M4-003 and VIS-004.**
  The visual/UX pipeline (step 6c `sdlc-visual-critic`, golden-frame evidence
  in step 6b, `sdlc-playtester` milestone audits) needs deterministic eyes:
  `--qa-script` input driving + viewport-native `--qa-screenshot` at the
  standardized states (*wave-combat*, *tending-hud*, *high-fertility-rot*,
  *modal-open*, per `VISUAL_UX_BIBLE.md` §9). VIS-001's QA had to improvise a
  throwaway GDScript scene (`tc06_dump.tscn`), hit GDScript parse canaries, and
  battled an open Godot editor PID stripping `project.godot` — add a
  **pre-flight check for running Godot editor PIDs** (fail loudly with the
  offending PID rather than fighting it) to the harness ACs.
- **Priority (2026-12-26): pulled forward — run before M4-003 and VIS-004.**
  The visual/UX pipeline (step 6c `sdlc-visual-critic`, golden-frame evidence
  in step 6b, `sdlc-playtester` milestone audits) needs deterministic eyes:
  `--qa-script` input driving + viewport-native `--qa-screenshot` at the
  standardized states (*wave-combat*, *tending-hud*, *high-fertility-rot*,
  *modal-open*, per `VISUAL_UX_BIBLE.md` §9). VIS-001's QA had to improvise a
  throwaway GDScript scene (`tc06_dump.tscn`), hit GDScript parse canaries, and
  battled an open Godot editor PID stripping `project.godot` — add a
  **pre-flight check for running Godot editor PIDs** (fail loudly with the
  offending PID rather than fighting it) to the harness ACs.

## Acceptance criteria (draft — refined in step 1)

- [ ] `--qa-script <file>` CLI flag: a plain-text script (one action per line)
      that Boot.cs consumes instead of free-running. Supported actions at minimum:
      `seed <int>` (override the run seed), `advance <ticks>` (advance exactly N
      ticks via `Sim.Advance`, no render loop dependency), `place <organ> <x> <y>`,
      `dump-state <path>` (serialize `RunState` to JSON). Unknown action lines →
      hard error with the line number, exit non-zero.
- [ ] `--qa-screenshot <path>`: after the script (or after N ticks with no
      script), capture the viewport via `get_image().save_png()` to the given
      path; works headless (offscreen viewport) and in GUI mode.
- [ ] Determinism contract: same script + same seed ⇒ identical `dump-state`
      JSON (verified by a test running the harness twice and comparing bytes).
- [ ] State dump is valid JSON of `RunState` (round-trips through the existing
      serialization used for mercy checkpoints).
- [ ] Headless test in `tests/Bloomfall.Game.Tests` (or a pure-core test where
      scene-tree-free): runs a script end-to-end, asserts tick count and state
      dump contents.
- [ ] `.opencode/skills/sdlc-manual-test/SKILL.md` updated: harness-based cases
      become the default headless execution mode (current log-grep cases remain
      as fallback).

## Constraints / notes

- Harness code lives in `src/Bloomfall.Game` (view shell) but parsing/dispatch
  logic must be testable without the scene tree (ViewMath/ViewPool pattern).
- Sim core (`Bloomfall.Sim`) stays untouched unless a seed-override hook is
  genuinely missing — prefer driving it from the Game side.
- Numbers/config in the script format are tooling, not game content — no
  `data/` JSON required.
