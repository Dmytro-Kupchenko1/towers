---
story-key: BACKLOG-005-godot-qa-harness
step: 1
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/story.md
subject-revision: ff62309 + b6bd3f5f
produced-at: 2026-12-26 12:00
---

# Story Plan: BACKLOG-005-godot-qa-harness

## Restated story

As a developer running the AI SDLC, I want a scripted QA harness in the Godot
build so that manual QA (step 6b) can drive the game deterministically — set a
seed, execute actions, advance N ticks, dump `RunState`, and capture a
screenshot — instead of relying on headless log greps alone. The harness is the
"deterministic eyes" the visual/UX pipeline needs: `--qa-script` input driving
plus viewport-native `--qa-screenshot` at the standardized states
(*wave-combat*, *tending-hud*, *high-fertility-rot*, *modal-open*, per
`VISUAL_UX_BIBLE.md` §9). It builds on / replaces the ad-hoc `--scripted-loop`
and `--sprite-qa` hooks in `Scenes/Boot.cs` (those stay; the harness is a new
third mode). Pull-forward priority: runs before M4-003 and VIS-004.

## Acceptance criteria

1. **`--qa-script <file>` flag + pure-core script parser.** A plain-text script
   (one action per line) detected via `OS.GetCmdlineUserArgs()` (mirroring the
   `--scripted-loop` / `--sprite-qa` detection lines) and consumed by Boot.cs
   instead of free-running. Minimum action set: `seed <int>` (overrides the run
   seed), `advance <ticks>` (advance exactly N ticks via `Sim.Advance(TickClock.Dt)`
   — the fixed-delta deterministic path, no render-loop dependence),
   `place <organ> <x> <y>` (plant through the same mapper→`Sim.PlantOrganism`
   seam `--scripted-loop` uses; `<organ>` validated against `data/frames.json`
   ids, default organ `thorn`), `dump-state <path>` (serialize `RunState` to
   JSON — see AC 4). Unknown or malformed action lines → hard error printing the
   line number and the bad line, process exits non-zero. Parsing/dispatch logic
   lives in a zero-Godot-types pure core (ViewMath/InputMapper pattern) so
   `tests/Bloomfall.Game.Tests` can exercise it without the scene tree; Boot.cs
   is the only Godot-side wiring.
2. **Seed override precedes `Run` construction.** Because `Run(seed)` is built in
   `_Ready` today, the harness must parse the script (or at least its `seed`
   line) *before* constructing `Run`; default seed stays 1234 when no `seed`
   line is present. A `seed` line after other actions is an error (seed must be
   the first action if present).
3. **`--qa-screenshot <path>` flag.** After the script's final action completes
   (or, with no script, after the ticks given by `--qa-ticks <n>`; no flags at
   all → capture after the first processed frame), capture the viewport via
   `GetViewport().GetTexture().GetImage().SavePng(path)` and log the absolute
   path. Must produce a valid PNG file headless (`--headless`) and in GUI mode.
   The script's action set must be able to reach the four BIBLE §9 states
   (*wave-combat*, *tending-hud*, *high-fertility-rot*, *modal-open*) — the
   plan's test fixtures include one script per state.
4. **State dump = canonical checkpoint JSON.** `dump-state` writes
   `RunCheckpoint.CaptureJson(run)` — the existing mercy-checkpoint serializer
   (schema v1 envelope: seed, tick, map, RunState, sim transients, all six RNG
   streams) — so the dump round-trips through `RunCheckpoint.Restore` and is
   valid JSON with `schema_version: 1`.
5. **Determinism contract.** Same script + same seed ⇒ byte-identical
   `dump-state` JSON across two runs. Verified by a `tests/Bloomfall.Game.Tests`
   test that runs the pure-core harness twice over a real `Run` and compares the
   serialized bytes.
6. **Headless pure-core tests.** `tests/Bloomfall.Game.Tests` gains a
   `QaScriptTests` (or similar) file that: parses a script end-to-end against a
   real `Run(seed)`; asserts exact tick counts after `advance`; asserts the
   dump-state JSON parses and round-trips via `RunCheckpoint.Restore`; asserts
   the byte-identical determinism of AC 5; asserts unknown-line errors carry the
   line number. Plus source-text pins on Boot.cs for flag detection and the
   pre-flight (SpriteQaHookTests pattern — no Godot instantiation).
7. **Godot-editor-PID pre-flight.** Before a QA run, a pre-flight check detects
   running Godot **editor** processes (e.g. `pgrep -fl` for the Godot binary
   with editor semantics, excluding the headless QA run itself) and fails loudly
   listing the offending PID(s) rather than fighting an editor that rewrites
   `project.godot` (the VIS-001 QA pain point). Mechanically: the documented
   pre-flight command in `sdlc-manual-test/SKILL.md` exits non-zero and prints
   the PID when an editor is running; Boot.cs logs a `Bloomfall QA preflight`
   line when `--qa-script`/`--qa-screenshot` are active.
8. **`sdlc-manual-test` skill updated.** `.opencode/skills/sdlc-manual-test/SKILL.md`
   updated: harness-based cases (`--qa-script`, `--qa-screenshot`, golden PNGs at
   1152×648 for the §9 states) become the default headless/GUI execution mode;
   the current log-grep + `screencapture` cases remain as documented fallbacks.

## Scope

**In:**
- New pure-core QA script engine (parse + action dispatch) in `src/Bloomfall.Game`
  (e.g. `View/QaScript.cs` or `Scenes/QaScript.cs` — no Godot types in the core).
- Boot.cs wiring: flag detection in `_Ready`, script execution in `_Process`
  (fixed-delta `Advance` like `ScriptedStep`), `dump-state` via
  `RunCheckpoint.CaptureJson`, screenshot capture, editor-PID pre-flight log.
- `tests/Bloomfall.Game.Tests`: QaScript core tests + Boot.cs source-text pins.
- `.opencode/skills/sdlc-manual-test/SKILL.md` update (default mode + pre-flight).
- Example QA scripts (fixture files under the story dir or `tests/` fixtures).

**Out:**
- `Bloomfall.Sim` changes — `Run(int seed, string? dataRoot)` already accepts any
  seed; no sim-side hook is missing. Sim diff must stay empty.
- Retiring `--scripted-loop` / `--sprite-qa` (CI + step 6b greps depend on them;
  the harness is additive).
- Golden PNG generation/committing (that's step 6b's job; this story ships the
  tooling that makes it deterministic).
- `data/` JSON content — script format is tooling, not game content.
- GDScript scenes (VIS-001's `tc06_dump.tscn` improvisation is exactly what this
  replaces; C#-side only).

## Touchpoints

- `src/Bloomfall.Game/Scenes/Boot.cs` — flag detection, `_Ready` reorder (script
  parse before `new Run`), `_Process` scripted execution, screenshot, pre-flight.
- `src/Bloomfall.Game/` (new file) — pure-core QA script parser/dispatcher.
- `tests/Bloomfall.Game.Tests/` — new test file(s) + fixtures.
- `.opencode/skills/sdlc-manual-test/SKILL.md` — default-mode + pre-flight update.
- Read-only references: `src/Bloomfall.Sim/RunCheckpoint.cs` (CaptureJson/Restore),
  `src/Bloomfall.Game/Input/InputMapper.cs`, `src/Bloomfall.Game/View/ViewMath.cs`.

## Dependencies & constraints

- `depends-on: []` — nothing pending; orthogonal to BACKLOG-003/004.
- ARCHITECTURE §1 boundary: harness core stays Godot-free so xunit runs it; Boot.cs
  is the only Godot-side wiring (M3a-001 InputMapper pattern).
- Determinism (ARCHITECTURE §3): `advance` uses `TickClock.Dt` fixed delta exactly
  like `ScriptedStep`; no frame-count or wall-clock dependence. `RunCheckpoint.CaptureJson`
  is the canonical fixed-order serializer — reuse, don't fork.
- Data root: Boot resolves `res://res/data` with repo-root fallback; the harness
  keeps that resolution (script actions that plant/validate frames must use the
  same data root as the Run).
- BIBLE §9: golden states are *wave-combat*, *tending-hud*, *high-fertility-rot*,
  *modal-open* at 1152×648; the script action set must reach all four (tending
  requires advancing until wave-1 clear parks Tending; modal-open requires a
  pending dream — sim-driven, reachable by advancing to a dream wave).
- Stale-assembly checklist (AGENTS.md / step 6b): SyncData → build → editor reload
  applies to GUI QA runs; the skill update must keep it.

## Risks & open questions

1. **Headless screenshot may be blank.** Godot headless uses a dummy rendering
   driver — `GetImage()` can return a black/empty PNG. AC 3 requires a *valid PNG
   file* headless; real pixels are only guaranteed in GUI mode. The step 6b skill
   update must state this (headless capture = plumbing proof; GUI capture = golden
   pixels). If GUI-mode capture proves unreliable, fall back stays `screencapture`.
2. **`_Ready` reordering.** Moving script parse before `new Run` must not break the
   non-scripted path (default seed 1234, same data-root resolution). Regression:
   existing headless smoke + CI godot-boot greps must still pass.
3. **Editor-PID detection is heuristic.** `pgrep` patterns for "editor vs headless
   run" can false-positive on the QA run itself. Mitigation: match editor-specific
   process args (editor window/project path), exclude the current PID; document the
   exact command in the skill so it's reviewable.
4. **`place` frame vs organ naming.** `PlantOrganism(tile, frameId, organs)` takes a
   frame id + organ list; the draft AC's `place <organ> <x> <y>` conflates them.
   Resolved in AC 1: `<organ>` is validated as a `frames.json` id (frame), organ
   list defaults to `["thorn"]`. Implementer keeps this pinned.
5. **Tending/modal reachability in scripts.** Reaching *tending-hud* needs a full
   wave-1 clear (unpinned duration; M3a-001's 4000-tick budget precedent);
   *modal-open* needs a pending dream (a dream wave). Fixture scripts must use
   generous `advance` budgets and assert phase in the log; if a state proves
   unreachable headless, record it as a deviation, not a silent pass.
6. **`--qa-screenshot` with no script needs a defined capture point** (AC 3 pins:
   `--qa-ticks <n>`, else first frame). Implementer must not invent a fourth mode.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Game.Tests` (xunit, no Godot scene tree — AGENTS.md).
- **Pure-core tests (new `QaScriptTests`):** parser accepts/rejects with line
  numbers; `seed` ordering rule; `advance` tick-count exactness against a real
  `Run(seed)`; `dump-state` JSON parses, has `schema_version: 1`, round-trips via
  `RunCheckpoint.Restore`; byte-identical determinism over two runs (AC 5).
- **Source-text pins (SpriteQaHookTests pattern):** Boot.cs detects
  `--qa-script`/`--qa-screenshot` via `OS.GetCmdlineUserArgs()`; logs the
  pre-flight line; uses `RunCheckpoint.CaptureJson` for dumps.
- **Manual/headless evidence (step 6b, not CI):** run one fixture script per §9
  state headless, verify exit code + dump + PNG file existence; GUI run for real
  1152×648 golden pixels.