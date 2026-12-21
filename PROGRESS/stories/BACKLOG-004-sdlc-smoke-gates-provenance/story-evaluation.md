---
story-key: BACKLOG-004-sdlc-smoke-gates-provenance
step: 2
subject: PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/story-plan.md
subject-revision: f983111 + f8019e1b
evaluated-at: 2026-12-21 07:32
---

# Story Evaluation: BACKLOG-004-sdlc-smoke-gates-provenance

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** `story.md` carries the user story, context (WP-1/WP-2 motivation,
   BACKLOG-003 prerequisites, knowledge refs), 7 ACs, and constraints. `story-plan.md`
   restates the story, gives per-AC verification, scope in/out, a touchpoints table,
   dependencies, 6 named risks, and a test strategy. Nothing material is missing.

2. **Testability — PASS.** Every AC maps to an explicit mechanical check: AC 1 → grep/inspection
   of both `SKILL.md` files (trigger condition, command block, three pass criteria); AC 2 →
   inspection of `sdlc-review/SKILL.md` + exercise on next view story; AC 3 → grep in
   `AGENTS.md` + both skills; AC 4 → `dotnet test tests/Bloomfall.Game.Tests` + recorded red
   probe; AC 5 → grep across all six skills + orchestrator template; AC 6 → inspection of
   `sdlc-orchestrator.md`; AC 7 → the positive/negative grep pair on this story's own
   `story-evaluation.md`. All verifiable without ambiguity.

3. **GDD alignment — PASS (effectively N/A).** No game numbers, no `data/` schema changes, no
   GDD edits — pure pipeline/tooling work per `SDLC-IMPROVEMENTS-PLAN.md` Explicit non-goals.
   No contradiction with `CONSISTENCY_AUDIT.md`.

4. **Architecture alignment — PASS.** Touchpoints respect ARCHITECTURE §2/§3: `Bloomfall.Sim`
   untouched (net8.0, zero Godot); the only code is `tests/Bloomfall.Game.Tests/SceneBindingTests.cs`
   (net10.0 test project), specified as **pure text parsing** — no Godot types instantiated,
   consistent with the M0-003 knowledge note (Node2D crashes headless xunit) and the
   `ViewSyncTests.RepoRoot()` pattern (verified present at `tests/Bloomfall.Game.Tests/ViewSyncTests.cs:19`).
   Numbers stay in `data/` (untouched). CI claim verified: `Game.Tests` already runs in
   `ci.yml` (`Test (game)` step) and the `godot-boot` job already implements the exact
   `timeout 15 … || [ $? -eq 124 ]` wall-clock pattern the skill must copy — no new jobs needed.

5. **Scope — PASS.** One task: doc edits across six skills + orchestrator agent doc + AGENTS.md
   and one new test file. Reuses BACKLOG-003's landed artifacts (Boot.cs tick log, CI pattern)
   rather than rebuilding them. No hidden mega-features. The AC 1 gate being **dormant on this
   story's docs/tests-only diff** is accepted: the trigger (`src/Bloomfall.Game/**` or view-consumed
   `data/` shapes) is mechanically defined and genuinely false for this diff; the plan's risk-1
   mitigation — run the gate commands once manually and record output in `impl-report.md` as
   pattern proof — is sufficient, and the first real exercise is the next view-touching story.
   The open question about also triggering on `tests/Bloomfall.Game.Tests/**` is correctly
   deferred to step 3 with the story text as written.

6. **Determinism — PASS (N/A).** Docs + one parsing test only; no sim randomness introduced,
   seeded Rng streams and `RunState` serializability untouched.

## Header-convention coherence check (AC 5)

- The AC 5 subject table pins one rule (subject = pipeline inputs in pipeline order;
  subject-revision = one HEAD sha + one first-8-hex sha256 per subject, joined ` + `) and is
  applied consistently: this artifact's dispatch header (`subject: …/story-plan.md`,
  `subject-revision: f983111 + f8019e1b`, `evaluated-at`) matches the step-2 row, and
  `story-plan.md`'s own header (`subject: …/story.md`, `subject-revision: f983111 + 996a5efd`,
  `produced-at`) matches the step-1 producing row. Timestamp keys are used correctly per
  artifact class (gate → `evaluated-at`, producing → `produced-at`). Coherent across producing
  vs gate artifacts.
- The supply rule (orchestrator computes at dispatch; read-only evaluators copy verbatim) matches
  the evaluator's actual permission model (no shell), and risk 5 correctly identifies the
  omission case as a stale-gate re-dispatch.

## Repo claims verified during this evaluation

- `src/Bloomfall.Game/Scenes/Boot.tscn`: binds `res://Scenes/Boot.cs` via
  `[ext_resource type="Script" … id="1_boot"]` + `script = ExtResource("1_boot")` — the exact
  shape AC 4 pins.
- `src/Bloomfall.Game/Scenes/Boot.cs`: emits `Bloomfall sim tick — tick=N` once per 60-tick
  crossing (BACKLOG-003) — AC 1's grep target exists; no code change needed.
- `.github/workflows/ci.yml`: `godot-boot` job with sha256-pinned Godot 4.8-stable mono, Debug
  build requirement (with the "Cannot instantiate C# script" comment), `timeout 15` wall-clock
  cap with exit-124 tolerance, `Bloomfall sim tick` grep; `Game.Tests` already in `build-test`.
- `PROGRESS/stories/BACKLOG-003-sdlc-ci-storyboard-hardening/story.md`: `state: done`, PR #4 —
  dependency satisfied.
- `.opencode/agents/sdlc-orchestrator.md`: "trust artifacts, not replies" gate §4 present —
  the extension point AC 6 targets.
- Knowledge `2026-12-m0-003-godot-grid-view.md`: Node2D/headless-xunit crash (note 2) and
  `res://res/data` resolution (note 3) confirmed; the pure-text-parsing test design follows them.

## Notes for implementer

1. **Pin the Node-base list explicitly** in `SceneBindingTests.cs` (AC 4 item 4's "…" ellipsis is
   fine for the plan prose, but the test needs a concrete allowlist: `Node`, `Node2D`, `Control`,
   `CanvasItem`, `Camera2D`, `Node3D`, etc.). Mirror `ViewSyncTests.RepoRoot()`'s walk and the
   existing doc-comment style.
2. **Write the AC 5 convention identically in all six skills + the orchestrator doc** (risk 3) —
   the grep-based AC 7 verification only works if the `subject-revision` format is byte-identical
   across artifacts.
3. **Red probe for AC 4**: strip *both* the `script = ExtResource("1_boot")` line and the
   `[ext_resource … id="1_boot"]` line from `Boot.tscn` (the `da28b41` failure shape), confirm
   the test fails for the expected reason, restore, confirm green; record both in `impl-report.md`.
4. **AC 1 dormant-gate mitigation**: run the command block once during implementation (SyncData →
   Debug build → `timeout 15 … --headless .`), paste the tick line + exit/timeout status into
   `impl-report.md` as pattern proof.
5. **AC 2 best-effort rule is accepted as written**: missing capture tooling → record reason in
   `review.md`; the headless smoke gate stays the hard requirement.
6. **Step-6 HEAD drift**: when documenting AC 6, keep the pinned rule that `subject-revision` is
   compared against the orchestrator's *recorded* dispatch-time values, never recomputed at
   verification time.