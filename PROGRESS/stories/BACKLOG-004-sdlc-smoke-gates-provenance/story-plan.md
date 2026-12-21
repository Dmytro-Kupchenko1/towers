---
story-key: BACKLOG-004-sdlc-smoke-gates-provenance
step: 1
subject: PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/story.md
subject-revision: f983111 + 996a5efd
produced-at: 2026-12-21 07:22
---

# Story Plan: BACKLOG-004-sdlc-smoke-gates-provenance

## Restated story

As a developer using the AI SDLC, I want view-touching stories to pass a mechanical
Godot smoke gate and every gate/producing artifact to carry provenance metadata
(what was evaluated/produced, at which revision, when), so that (WP-1) "shipped but
renders nothing" view bugs can't slip through pure-core test verification, and
(WP-2) premature/stale gate verdicts are mechanically detectable.

This is SDLC hardening phase 2 (`PROGRESS/SDLC-IMPROVEMENTS-PLAN.md` WP-1 pipeline
side + WP-2), dogfooded on this story itself. BACKLOG-003 (PR #4, merged `ce36ad8`)
already landed the CI side: `godot-boot` job with the proven 15s wall-clock pattern
and the `Boot.cs` per-60-tick log line — this story reuses that pattern, does not
rebuild it.

## Acceptance criteria

Each AC is individually verifiable by `dotnet test` or an explicit mechanical check
(grep/inspection commands given).

- **AC 1 — Godot smoke gate in skills (WP-1).** `sdlc-implement` (step 5) and
  `sdlc-review` (step 6) each gain a "Godot smoke gate" section, **active iff** the
  story's diff (`git diff --name-only <base>...HEAD`, plus uncommitted changes at
  step 5) touches `src/Bloomfall.Game/**` or `data/` shapes consumed by views. The
  section specifies exactly the proven CI pattern — wall-clock cap, NOT frame-count
  `--quit-after` (which elapses in <1s headless, before tick 60):

  ```bash
  dotnet run --project tools/SyncData
  dotnet build src/Bloomfall.Game          # Debug: Godot loads the Debug assembly
  cd src/Bloomfall.Game && timeout 15 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . 2>&1 | tee /tmp/godot-smoke-<step>.log || [ $? -eq 124 ]
  ```

  Mechanical pass criteria, stated in the skill: (1) pipeline exit 0 or 124 (timeout
  kill of the still-running engine is the expected outcome); (2) log contains none of
  `SCRIPT ERROR`, `Invalid set index`, `null instance`, `Cannot instantiate C# script`
  (the last is the binding-stripping canary from M0-003 knowledge); (3) log contains
  `Bloomfall sim tick` — Boot.cs's tick log already exists (BACKLOG-003); the gate
  only greps it, no code change.
  *Verify:* inspection — both `SKILL.md` files contain the section with the trigger
  condition, the commands above, and the three pass criteria.

- **AC 2 — GUI frame capture for "see X" ACs (WP-1).** `sdlc-review` gains: for any
  acceptance criterion phrased as a visible outcome, the reviewer runs the GUI build
  (`/Applications/Godot_mono.app/Contents/MacOS/Godot` from `src/Bloomfall.Game`,
  without `--headless`, after the AC 3 checklist) and attaches a frame capture
  (`ffmpeg -f avfoundation` on macOS or a screenshot) saved under
  `PROGRESS/shared/<story-key>/` and linked from `review.md`. Best-effort rule: if no
  display/capture tooling is available, the reviewer records the reason in
  `review.md` — the headless smoke gate (AC 1) remains the mechanical requirement.
  *Verify:* inspection of `sdlc-review/SKILL.md`; exercised on the next view-touching story.

- **AC 3 — Stale-assembly standing checklist (WP-1).** `AGENTS.md` gains an explicit
  named checklist item: **SyncData → `dotnet build` → restart/reload the Godot editor
  (or Build → Reload Current Project) → run**; a stale in-memory assembly is the #1
  cause of false GUI verdicts. Both skills' GUI-verification sections (AC 1/AC 2)
  echo the same checklist. (AGENTS.md currently carries a partial version in its
  Commands section — formalize it as the standing item.)
  *Verify:* grep inspection — checklist present in `AGENTS.md` and in both skills.

- **AC 4 — `.tscn` binding-guard test (WP-1).** New xunit test
  `tests/Bloomfall.Game.Tests/SceneBindingTests.cs`, **pure text parsing** (no Godot
  types instantiated — Node2D crashes headless xunit, M0-003 knowledge note 2). It
  walks to the repo root via the existing `BLOOMFALL.sln` pattern (see
  `ViewSyncTests.RepoRoot()`), then for every `src/Bloomfall.Game/Scenes/*.tscn`:
  1. the scene declares ≥1 `[ext_resource type="Script" ...]` (a scene with zero
     script bindings is exactly the `da28b41` editor-stripping failure);
  2. every node-level `script = ExtResource("id")` has a matching ext_resource entry
     of type `Script` with that id;
  3. each referenced `res://` path resolves to an existing `.cs` file under
     `src/Bloomfall.Game/` (res:// → project root);
  4. each referenced `.cs` declares a `partial class` deriving from a Godot Node-base
     type (`Node`, `Node2D`, `Control`, `CanvasItem`, `Camera2D`, …);
  5. pin: `Boot.tscn` binds `Scenes/Boot.cs` (the current golden shape).

  Runs in CI unchanged — `tests/Bloomfall.Game.Tests` is already in `ci.yml`
  (BACKLOG-003). **Red probe:** temporarily strip the `script = ExtResource("1_boot")`
  line (and the ext_resource line) from `Boot.tscn` → test fails; restore → green.
  `sdlc-review` additionally documents: run `git diff origin/main...HEAD -- '*.tscn'`
  and eyeball binding lines.
  *Verify:* `dotnet test tests/Bloomfall.Game.Tests` green with the new test; red
  probe observed and recorded in `impl-report.md`.

- **AC 5 — Provenance header format (WP-2).** A required header block, as the first
  lines of the artifact, delimited by `---`, on **all six step artifacts** — gate
  artifacts `story-evaluation.md` (step 2) and `impl-plan-evaluation.md` (step 4),
  producing artifacts `story-plan.md` (step 1), `impl-plan.md` (step 3),
  `impl-report.md` (step 5), `review.md` (step 6). Keys:

  ```markdown
  ---
  story-key: <key>
  step: <1..6>
  subject: <input artifact path(s), pipeline order, joined " + ">
  subject-revision: <git rev-parse --short HEAD> + <sha256 of subject file, first 8 hex>
  evaluated-at: <YYYY-MM-DD HH:MM>   # gate artifacts (steps 2, 4)
  produced-at: <YYYY-MM-DD HH:MM>    # producing artifacts (steps 1, 3, 5, 6)
  ---
  ```

  **Subject convention (the one coherent rule, stated here and in every skill):**
  `subject` = the pipeline artifact(s) the step consumes and transforms, in pipeline
  order; `subject-revision` = one short HEAD sha, then one first-8-hex sha256 per
  subject in the same order, all joined by ` + `.

  | Step | Artifact | `subject` | Timestamp key |
  |------|----------|-----------|---------------|
  | 1 | `story-plan.md` | `story.md` | `produced-at` |
  | 2 | `story-evaluation.md` | `story-plan.md` | `evaluated-at` |
  | 3 | `impl-plan.md` | `story-plan.md + story-evaluation.md` | `produced-at` |
  | 4 | `impl-plan-evaluation.md` | `impl-plan.md` | `evaluated-at` |
  | 5 | `impl-report.md` | `impl-plan.md` | `produced-at` |
  | 6 | `review.md` | `impl-plan.md + impl-report.md` | `produced-at` |

  Single-subject example (this artifact): `subject-revision: f983111 + 996a5efd`.
  Two subjects: `subject-revision: <head> + <hash-of-first> + <hash-of-second>`.
  **Supply rule:** the orchestrator computes HEAD sha + each subject's hash at
  dispatch time and includes them in the dispatch prompt (evaluators are read-only,
  no shell); sub-agents copy the supplied values verbatim. Producing sub-agents (who
  have shell) may re-verify with `git rev-parse --short HEAD` and
  `shasum -a 256 <file> | cut -c1-8` but copy the dispatch-time values.
  *Verify:* inspection — all six `SKILL.md` files document the format with their
  step's subject row and timestamp key; the orchestrator dispatch template (AC 6)
  includes the computation; this story's own artifacts carry matching headers.

- **AC 6 — Orchestrator header verification (WP-2).** `sdlc-orchestrator.md` changes:
  1. **Dispatch-prompt template** gains a provenance bullet: at dispatch time, compute
     `git rev-parse --short HEAD` and `shasum -a 256 <subject file> | cut -c1-8` for
     each subject of the step (per the AC 5 table) and pass them in the prompt; record
     the computed values.
  2. **Verdict verification** (existing "trust artifacts, not replies" + gate §4)
     extends to: header block present as the artifact's first lines with all keys;
     `subject` matches the intended input(s); `subject-revision` matches the
     dispatch-time computation (compare against the **recorded** values — at step 6 the
     reviewer has committed, so HEAD has moved and must not be recomputed). Mismatch
     or missing header → **stale gate → re-dispatch** (existing max-2-loops-then-
     escalate rule applies). Applies to gate artifacts (steps 2/4) and producing
     artifacts (steps 1/3/5/6) alike.
  *Verify:* inspection of `sdlc-orchestrator.md` — template bullet + verification rule present.

- **AC 7 — Dogfood on this story (WP-2).** BACKLOG-004 itself runs through the
  pipeline with headers:
  1. This story's `story-evaluation.md` and `impl-plan-evaluation.md` carry correct
     headers with `subject-revision` matching the dispatch-time computation; its
     `story-plan.md`, `impl-plan.md`, `impl-report.md`, `review.md` carry headers too.
  2. The orchestrator's verification is exercised **mechanically** at step-2 gate
     verification: (a) positive check — `grep -q "^subject-revision: <dispatch-value>"`
     on the real `story-evaluation.md` passes; (b) negative probe — a temp copy with a
     deliberately wrong revision (e.g. `subject-revision: 0000000 + deadbeef`) is run
     through the same grep and **must fail** → recorded as "rejected as stale". Both
     command outputs are recorded in the pipeline report / PR description and in the
     story's knowledge entry.
  *Verify:* the two grep results above, plus header presence in all six artifacts.

## Scope

**In:**

- `.opencode/skills/`: `sdlc-plan-story`, `sdlc-evaluate-story`,
  `sdlc-plan-implementation`, `sdlc-evaluate-plan`, `sdlc-implement`, `sdlc-review`
  — AC 5 headers in all six; AC 1 smoke-gate section in `sdlc-implement` +
  `sdlc-review`; AC 2 GUI capture + AC 3 checklist echo + AC 4 `.tscn` diff eyeball
  in `sdlc-review`.
- `.opencode/agents/sdlc-orchestrator.md` — AC 6 (dispatch template + header
  verification + stale → re-dispatch).
- `AGENTS.md` — AC 3 stale-assembly standing checklist.
- `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` — new (AC 4).
- Agent docs `sdlc-planner.md`, `sdlc-implementer.md`, `sdlc-reviewer.md` — inspect;
  change only if they contradict the new rules (headers live in skills; the
  orchestrator doc is the only agent doc that owns the dispatch template).

**Out:**

- `Bloomfall.Sim` rule code, GDD numbers, `data/` schemas (non-goals, plan §Explicit
  non-goals).
- `Boot.cs` (tick log already exists — AC 1 only greps) and `Boot.tscn` (binding
  intact; the test pins its current shape).
- `.github/workflows/ci.yml` — no new jobs; `Game.Tests` (with the new test) already
  runs, `godot-boot` already exists.
- `tools/StoryBoard`, `PROGRESS/INDEX.md`, story frontmatter `state` (orchestrator
  domain, WP-3).

## Touchpoints

| File | Change |
|------|--------|
| `.opencode/skills/sdlc-implement/SKILL.md` | AC 1 smoke gate, AC 3 echo, AC 5 header |
| `.opencode/skills/sdlc-review/SKILL.md` | AC 1 smoke gate, AC 2 frame capture, AC 3 echo, AC 4 `.tscn` diff eyeball, AC 5 header |
| `.opencode/skills/sdlc-evaluate-story/SKILL.md` | AC 5 header (gate variant, `evaluated-at`) |
| `.opencode/skills/sdlc-evaluate-plan/SKILL.md` | AC 5 header (gate variant, `evaluated-at`) |
| `.opencode/skills/sdlc-plan-story/SKILL.md` | AC 5 header (producing variant, `produced-at`) |
| `.opencode/skills/sdlc-plan-implementation/SKILL.md` | AC 5 header (producing variant) |
| `.opencode/agents/sdlc-orchestrator.md` | AC 6 dispatch template + verification |
| `AGENTS.md` | AC 3 checklist item |
| `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` | new test (AC 4) |
| Read-only references | `src/Bloomfall.Game/Scenes/Boot.tscn` + `Boot.cs` (binding shape, tick log), `.github/workflows/ci.yml` (proven pattern), `tests/Bloomfall.Game.Tests/ViewSyncTests.cs` (`RepoRoot()` pattern) |

## Dependencies & constraints

- **depends-on: BACKLOG-003-sdlc-ci-storyboard-hardening — `state: done`** (verified
  in its frontmatter; PR #4 merged `ce36ad8`). Its outputs are prerequisites and are
  already in the repo: CI `godot-boot` job with the 15s wall-clock + exit-124 pattern,
  `Boot.cs` `Bloomfall sim tick — tick=N` log, `Game.Tests` in CI, `tools/StoryBoard`.
- **Knowledge `2026-12-m0-003-godot-grid-view.md`:** Node2D/scene-tree code crashes
  headless xunit → the `.tscn` guard test must be pure text parsing; `res://` maps to
  project root (runtime data path `res://res/data`); editor-stripped bindings are the
  guarded failure mode; CLI runs hand off to an open editor instance (single-instance)
  — relevant to AC 2 GUI capture; stale in-memory assemblies run old code.
- **BACKLOG-003 review/impl learnings:** `--quit-after 120` counts frames and elapses
  in <1s headless — the smoke gate must use the CI's wall-clock `timeout 15` pattern;
  build Debug for local Godot runs (Godot loads the Debug assembly regardless of
  configuration, per the ci.yml comment).
- **Boundaries:** no Godot API in `Bloomfall.Sim` (untouched); numbers stay in `data/`
  (untouched); docs/tests only — sim determinism unaffected.
- **Local Godot path** for the smoke gate: `/Applications/Godot_mono.app/Contents/MacOS/Godot`;
  CI unaffected (it downloads its own pinned binary).
- Header timestamps are written by sub-agents; no sim-code impact.

## Risks & open questions

1. **AC 1's gate is dormant on this very story** — BACKLOG-004's diff touches
   `tests/Bloomfall.Game.Tests/**` and docs, not `src/Bloomfall.Game/**` or `data/`,
   so the trigger condition is false. Mitigation: during implementation, run the gate
   commands once manually and record the output in `impl-report.md` as pattern proof;
   the first real exercise is the next view-touching story. (Open question for step 3:
   whether the trigger should also fire on `tests/Bloomfall.Game.Tests/**` — the story
   text says no; keep as written.)
2. **GUI frame capture is best-effort on macOS** (screen-recording permission /
   ffmpeg avfoundation may be unavailable). Proposed rule (stated in AC 2): missing
   capture → record reason in `review.md`; headless smoke stays the hard gate. If the
   step-2 evaluator disagrees, revise there.
3. **Multi-subject `subject-revision` format** (`<head> + <h1> + <h2>`) extends the
   single-subject example given in the story; the convention is pinned in AC 5 and
   must be written identically in all six skills + the orchestrator doc to keep the
   grep-based verification unambiguous.
4. **Step 6 HEAD drift:** the reviewer commits before the orchestrator verifies, so
   `subject-revision` must be compared against the orchestrator's recorded
   dispatch-time values, not recomputed at verification time (pinned in AC 6).
5. **Evaluators have no shell** (agent permissions) — if the orchestrator omits the
   provenance computation from a dispatch prompt, the evaluator cannot compute it; the
   AC 6 template bullet makes the computation mandatory, and a missing header is a
   stale-gate re-dispatch.
6. **`SceneBindingTests` generalization:** the scan covers all `Scenes/*.tscn`, so
   future scenes are guarded automatically; only the `Boot.tscn → Boot.cs` pin is
   story-specific. No risk of false positives on `.uid` files (only `.tscn` scanned).

## Suggested test strategy

- **New automated test:** `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` (xunit,
  net10.0, pure file parsing — mirror `ViewSyncTests.RepoRoot()` walk and the
  `TestProjectSmokeTests`/`ViewSyncTests` doc-comment style). Asserts AC 4 items
  1–5. Runs in CI unchanged.
- **Red probe (TDD cycle 1 for the test):** strip the `script = ExtResource("1_boot")`
  line from `Boot.tscn` → test fails for the expected reason (binding missing);
  restore → green. Record red/green evidence in `impl-report.md`.
- **Doc changes (ACs 1–3, 5–6):** verified by explicit inspection/grep, e.g.
  `grep -l "subject-revision" .opencode/skills/*/SKILL.md` (expect all six),
  `grep -n "timeout 15" .opencode/skills/sdlc-implement/SKILL.md .opencode/skills/sdlc-review/SKILL.md`,
  and the AC 7 positive/negative grep pair on this story's `story-evaluation.md`.
- **Full verification:** `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Sim.Tests`
  (regression — no Sim changes expected). No `Bloomfall.Tool.Tests` impact.
- **Manual smoke proof** (risk 1 mitigation): run the AC 1 command block once during
  implementation; paste the tick line + exit/timeout status into `impl-report.md`.