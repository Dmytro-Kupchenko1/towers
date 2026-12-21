---
story-key: BACKLOG-004-sdlc-smoke-gates-provenance
state: in test
lane: full
depends-on: [BACKLOG-003-sdlc-ci-storyboard-hardening]
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (sdlc-implement, sdlc-review, sdlc-evaluate-story, sdlc-evaluate-plan, sdlc-orchestrator docs + AGENTS.md + new xunit test). Q2–Q5 yes (no sim/systems/GDD/data-schema changes; coverage = one new test + mechanical probes)."
branch: sdlc/BACKLOG-004-sdlc-smoke-gates-provenance
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/5
---

# User Story: SDLC hardening phase 2 — view-layer smoke gates + gate provenance headers

As a developer using the AI SDLC, I want view-touching stories to pass a mechanical
Godot smoke gate and every gate/producing artifact to carry provenance metadata, so
that "shipped but renders nothing" and premature/stale gates can't slip through.

## Context

- Source plan: `PROGRESS/SDLC-IMPROVEMENTS-PLAN.md` (WP-1 pipeline side, WP-2).
- Motivation (WP-1): M0-003's AC was "see the march"; steps 2–6 verified only
  pure-core tests and shipped `ViewSyncNode` rendering nothing. Three more bugs
  (camera `zoom=0`, editor-stripped `Boot.tscn` script binding `da28b41`, ignored
  filled-rect width) surfaced only via user screenshots.
- Motivation (WP-2): M0-001's step-2 gate ran *before* its subject existed;
  artifacts carry no "evaluated what, when, which revision" metadata.
- BACKLOG-003 (merged, PR #4) already landed the CI side: `godot-boot` job with
  sha256-pinned Godot 4.8-stable mono, 15s wall-clock cap (NOT `--quit-after 120`
  — that counts frames and elapses in <1s headless), and `Boot.cs` per-60-tick log
  line (`Bloomfall sim tick — tick=N`). The smoke gate reuses the same pattern.
- `Boot.tscn` currently binds `res://Scenes/Boot.cs` via `[ext_resource type="Script"]`
  + `script = ExtResource("1_boot")` — the exact shape the binding guard must check.
- Knowledge: `2026-12-m0-003-godot-grid-view.md` (res:// → project root → res://res/data;
  Node2D crashes headless xunit — the .tscn guard test must be pure text parsing).

## Acceptance criteria (draft — refined in step 1)

- [ ] **AC 1 — Godot smoke gate in skills:** `sdlc-implement` (step 5) and
  `sdlc-review` (step 6) gain a smoke-gate section, active iff the story's diff
  touches `src/Bloomfall.Game/**` or `data/` shapes consumed by views. Commands:
  `dotnet run --project tools/SyncData`, then headless Godot run with a wall-clock
  cap (the proven CI pattern, not frame-count `--quit-after`). Mechanical pass
  criteria: (1) exit 0; (2) no `SCRIPT ERROR` / `Invalid set index` / null-node
  errors in the log; (3) sim progressed — `Bloomfall sim tick` line present in the
  log (Boot.cs tick log already exists from BACKLOG-003; gate just greps it).
- [ ] **AC 2 — GUI frame capture for "see X" ACs:** `sdlc-review` gains: for
  acceptance criteria phrased as visible outcomes, the reviewer runs the GUI build
  and attaches a frame capture (screenshot/ffmpeg) to `review.md` — the M0-003
  "screenshot as evidence" pattern made routine.
- [ ] **AC 3 — stale-assembly standing checklist:** documented in AGENTS.md and
  echoed into both skills' GUI-verification section: SyncData → `dotnet build` →
  restart/reload the Godot editor → run. Stale in-memory assembly = #1 cause of
  false GUI verdicts.
- [ ] **AC 4 — `.tscn` binding guard test:** new xunit test in
  `tests/Bloomfall.Game.Tests`: scans `src/Bloomfall.Game/Scenes/*.tscn`, extracts
  script `Ext Resource` paths, asserts each referenced `.cs` exists and declares a
  partial class deriving from a Node base. Pure text parsing (no Godot scene tree),
  runs in CI as-is (Game.Tests already in CI via BACKLOG-003). Red probe:
  temporarily strip the `script = ExtResource` line from `Boot.tscn` → test fails.
  Reviewer additionally runs `git diff origin/main...HEAD -- '*.tscn'` and eyeballs
  binding lines (documented in sdlc-review).
- [ ] **AC 5 — provenance header format (WP-2):** required header block on gate
  artifacts (`story-evaluation.md`, `impl-plan-evaluation.md`) and producing
  artifacts (`story-plan.md`, `impl-plan.md`, `impl-report.md`, `review.md`):
  `story-key`, `step`, `subject` (path of the evaluated/input artifact),
  `subject-revision` (`git rev-parse --short HEAD` + sha256 of subject file, first
  8 hex), `evaluated-at`/`produced-at` timestamp. Evaluator skills document the
  format and the rule that the orchestrator supplies HEAD sha + subject hash in the
  dispatch prompt (evaluators are read-only, no shell); sub-agents copy it in.
- [ ] **AC 6 — orchestrator header verification (WP-2):** `sdlc-orchestrator.md`
  dispatch-prompt template includes computing HEAD sha + subject file hash;
  verdict verification extends to: header present, `subject` matches the intended
  input, `subject-revision` matches what the orchestrator computed at dispatch
  time. Mismatch → stale gate → re-dispatch.
- [ ] **AC 7 — dogfood on this story:** BACKLOG-004 itself runs through the
  pipeline with headers: this story's `story-evaluation.md` and
  `impl-plan-evaluation.md` carry correct headers (subject-revision matching the
  dispatch-time computation); the orchestrator's verification step is exercised
  (a hand-crafted header with a wrong revision would be rejected — demonstrate the
  check mechanically, e.g. by verifying a deliberately wrong hash fails the grep).

## Constraints / notes

- No changes to `Bloomfall.Sim` rule code, GDD numbers, or `data/` schemas.
- Boot.cs tick log already exists (BACKLOG-003) — do not re-add; AC 1 only greps.
- CI needs no new jobs: Game.Tests (with the new binding-guard test) already runs.
- Local Godot path `/Applications/Godot_mono.app/Contents/MacOS/Godot` for the
  smoke gate; CI unaffected.
- Header timestamps: sub-agents write them; determinism of sim unaffected (docs/tests only).