---
story-key: BACKLOG-004-sdlc-smoke-gates-provenance
step: 3
subject: PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/story-plan.md + PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/story-evaluation.md
subject-revision: f983111 + f8019e1b + 8aafab2c
produced-at: 2026-12-21 08:15
---

# Implementation Plan: BACKLOG-004-sdlc-smoke-gates-provenance

Follows the APPROVED `story-plan.md` (refined ACs 1–7, subject convention table,
SceneBindingTests design, AC 7 demo procedure) and `story-evaluation.md` notes 1–6.
Scope: docs (six skills + orchestrator agent doc + AGENTS.md) + one new xunit test +
one pre-existing-red pin fix in Tool.Tests (Cycle 1, justified below). No `Bloomfall.Sim`,
GDD, or `data/` changes.

**Baseline verified during planning (2026-12-21, on main @ f983111):**

- `dotnet build BLOOMFALL.sln` → 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` → 58 passed, 0 failed.
- `dotnet test tests/Bloomfall.Game.Tests` → 14 passed, 0 failed.
- `dotnet test tests/Bloomfall.Tool.Tests` → 55 passed, **1 failed (pre-existing)**:
  `IndexGeneratorTests.BoardStore_LiveRepo_LoadsThirtyStoriesWithValidKeys` expects 30
  stories, finds 31 — the intake commit f983111 added `BACKLOG-004`'s `story.md`
  (story #31) without bumping the pin. main is red on this suite; Cycle 1 fixes it.
- Only scene file: `src/Bloomfall.Game/Scenes/Boot.tscn` (single `[ext_resource
  type="Script" path="res://Scenes/Boot.cs" id="1_boot"]` + `script = ExtResource("1_boot")`).
- `src/Bloomfall.Game/res/data` is tracked and in sync (CI `data-sync` job), so the
  Cycle 8 SyncData run produces no commit-worthy diff.
- AC 7 grep pair re-run during planning against the real artifact: positive
  `grep -n "^subject-revision: f983111 + f8019e1b" …/story-evaluation.md` → matches
  line 5 (PASS); negative probe (temp copy with `subject-revision: 0000000 + deadbeef`)
  → same grep fails (rejected as stale, as expected). Record both outputs in
  `impl-report.md` (the pair was executed at step-2 gate verification per AC 7).
- All doc-cycle red probes below were confirmed failing at baseline (no skill carries
  `subject-revision` yet; neither step-5/6 skill has `timeout 15`; orchestrator doc has
  no header rule; AGENTS.md has no named stale-assembly checklist item; sdlc-review has
  no `avfoundation`).

## Criterion → test map

| AC | Test / mechanical probe | Cycle |
|----|------------------------|-------|
| Pre-existing red (Tool.Tests pin) | `IndexGeneratorTests.BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys` (renamed; count-agnostic floor assertion) | 1 |
| AC 1 — Godot smoke gate in skills | grep probes: `timeout 15` command block + three pass-criteria strings in `sdlc-implement/SKILL.md` and `sdlc-review/SKILL.md`; manual smoke run recorded in `impl-report.md` (dormant-gate mitigation, story-plan risk 1 / eval note 4) | 4, 5, 8 |
| AC 2 — GUI frame capture | grep probe: `avfoundation`/`PROGRESS/shared/<story-key>` + best-effort rule in `sdlc-review/SKILL.md`; exercised on the next view-touching story (out of scope for this diff) | 5 |
| AC 3 — stale-assembly checklist | grep probes: named checklist item in `AGENTS.md`; echo in both `sdlc-implement/SKILL.md` and `sdlc-review/SKILL.md` | 4, 5, 7 |
| AC 4 — `.tscn` binding guard | `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` — 5 xunit facts + recorded red probe (strip Boot.tscn bindings → red; restore → green) | 2 |
| AC 5 — provenance header format | grep probes: `subject-revision` in all six `SKILL.md`; timestamp keys (`evaluated-at` steps 2/4, `produced-at` steps 1/3/5/6); convention block byte-identical across the six | 3 |
| AC 6 — orchestrator header verification | grep probe: `subject-revision` + recorded-values rule in `.opencode/agents/sdlc-orchestrator.md` | 6 |
| AC 7 — dogfood | AC 7 positive/negative grep pair on this story's `story-evaluation.md` (outputs recorded in `impl-report.md`); header presence on this story's artifacts at every dispatch | 8 |

## TDD cycles

- [ ] Cycle 1: Fix stale Tool.Tests story-count pin (prerequisite — suite baseline green)
- [ ] Cycle 2: `SceneBindingTests.cs` — `.tscn` binding guard (the one real TDD cycle)
- [ ] Cycle 3: AC 5 provenance header convention in all six skills
- [ ] Cycle 4: AC 1 smoke gate + AC 3 echo in `sdlc-implement`
- [ ] Cycle 5: AC 1 smoke gate + AC 2 frame capture + AC 3 echo + AC 4 diff eyeball in `sdlc-review`
- [ ] Cycle 6: AC 6 orchestrator dispatch-template provenance + header verification
- [ ] Cycle 7: AC 3 AGENTS.md standing checklist + agent-doc inspection
- [ ] Cycle 8: AC 7 dogfood proof + manual AC 1 smoke run (evidence recording)

### Cycle 1: Fix stale Tool.Tests story-count pin

- Failing test: `tests/Bloomfall.Tool.Tests/IndexGeneratorTests.cs`,
  `BoardStore_LiveRepo_LoadsThirtyStoriesWithValidKeys` — **already red at baseline**
  (expected 30, actual 31; intake commit f983111 added story #31). Observe and record
  the red first (`dotnet test tests/Bloomfall.Tool.Tests`).
- Minimal implementation: make the live-repo assertion count-agnostic so future intakes
  (BACKLOG-005, M1 stories) can't re-stale it: rename to
  `BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys`, replace
  `Assert.Equal(30, records.Count)` with
  `Assert.True(records.Count >= 30, ...)` (30 = floor at BACKLOG-003 merge; message
  includes the actual count). Keep the key regex and non-empty-state assertions
  unchanged. Update the class doc-comment ("live 30-story parse smoke" → floor-30
  wording).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Tool.Tests` — red (pre-existing, recorded) →
  green (56 passed). Justification for scope: the dispatch pins this suite in full
  verification and requires green between cycles; the fix is one test file, consistent
  with the story's docs/tests-only character. Flagged here explicitly so step 4 sees it.

### Cycle 2: `SceneBindingTests.cs` — `.tscn` binding guard (AC 4)

- Failing test: new file `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` (xunit,
  net10.0, **pure text parsing** — no Godot types instantiated, M0-003 knowledge note
  2; mirror `ViewSyncTests.RepoRoot()`'s `BLOOMFALL.sln` walk and the existing
  doc-comment style). Five `[Fact]`s:
  1. `Boot_Tscn_Pins_CurrentGoldenBinding` — `Boot.tscn` carries
     `[ext_resource type="Script" path="res://Scenes/Boot.cs" id="1_boot"]` and a
     node-level `script = ExtResource("1_boot")` (AC 4 item 5, the golden shape).
  2. `EveryScene_DeclaresAtLeastOneScriptExtResource` — every
     `src/Bloomfall.Game/Scenes/*.tscn` has ≥1 `[ext_resource type="Script" …]`
     (item 1; zero script bindings is exactly the `da28b41` editor-stripping failure).
  3. `EveryScriptBinding_MatchesAnExtResourceId` — every `script = ExtResource("id")`
     has a matching `[ext_resource … id="id"]` of type `Script` (item 2).
  4. `EveryScriptPath_ResolvesToExistingCsFile` — each `res://` path in Script
     ext_resources resolves to an existing file under `src/Bloomfall.Game/`
     (res:// → project root; item 3).
  5. `EveryBoundCs_DeclaresPartialNodeBaseClass` — each referenced `.cs` declares a
     `partial class` deriving from a base in the **explicit allowlist** (eval note 1):
     `Node`, `Node2D`, `Control`, `CanvasItem`, `Camera2D`, `Node3D` (extend the list
     with a comment if future scenes need it). `Boot.cs` matches
     `public partial class Boot : Node2D`. (item 4)
- Sequence (red observed, per eval note 3):
  a. Write the file → `dotnet test tests/Bloomfall.Game.Tests --filter SceneBindingTests`
     → baseline green (Boot.tscn intact; all 5 facts pass).
  b. **Red probe:** strip *both* the `[ext_resource type="Script" … id="1_boot"]` line
     and the `script = ExtResource("1_boot")` line from `Boot.tscn` (the `da28b41`
     shape) → rerun filtered → RED for the expected reason (facts 1/2/3 fail: no Script
     ext_resource / no binding). Record the failure output.
  c. Restore exactly: `git restore src/Bloomfall.Game/Scenes/Boot.tscn` → rerun →
     GREEN; confirm `git diff -- src/Bloomfall.Game/Scenes/Boot.tscn` is empty so the
     final PR diff shows Boot.tscn untouched. Record red/green evidence in
     `impl-report.md`.
- Minimal implementation: none beyond the test file (Boot.tscn is the probe fixture,
  not a deliverable change).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Game.Tests --filter SceneBindingTests`
  red (step b) → green (step c); then full
  `dotnet test tests/Bloomfall.Game.Tests` green (14 + 5 = 19 passed).

### Cycle 3: AC 5 provenance header convention in all six skills

- Failing probe (docs cycles get mechanical probes, not xunit red states):
  `grep -l "subject-revision" .opencode/skills/sdlc-plan-story/SKILL.md .opencode/skills/sdlc-evaluate-story/SKILL.md .opencode/skills/sdlc-plan-implementation/SKILL.md .opencode/skills/sdlc-evaluate-plan/SKILL.md .opencode/skills/sdlc-implement/SKILL.md .opencode/skills/sdlc-review/SKILL.md`
  → currently matches **zero** files (confirmed at baseline).
- Minimal implementation: add a "Provenance header" section to each of the six
  `SKILL.md` files containing, **byte-identically** (story-plan risk 3 — the grep-based
  AC 7 verification requires it):
  - the header template delimited by `---` with keys `story-key`, `step`, `subject`,
    `subject-revision`, and the class-correct timestamp key;
  - the subject convention: `subject` = the pipeline artifact(s) the step consumes and
    transforms, in pipeline order, joined `" + "`; `subject-revision` = one short HEAD
    sha + one first-8-hex sha256 per subject in the same order, joined `" + "`;
  - the supply rule: orchestrator computes HEAD sha + each subject's hash at dispatch
    time (`git rev-parse --short HEAD`, `shasum -a 256 <file> | cut -c1-8`) and passes
    them in the dispatch prompt; read-only evaluators copy them verbatim; producing
    sub-agents may re-verify but copy the dispatch-time values;
  - the step's own row from the AC 5 table: step 1 `story-plan.md` ← `story.md`
    (`produced-at`); step 2 `story-evaluation.md` ← `story-plan.md` (`evaluated-at`);
    step 3 `impl-plan.md` ← `story-plan.md + story-evaluation.md` (`produced-at`);
    step 4 `impl-plan-evaluation.md` ← `impl-plan.md` (`evaluated-at`);
    step 5 `impl-report.md` ← `impl-plan.md` (`produced-at`);
    step 6 `review.md` ← `impl-plan.md + impl-report.md` (`produced-at`).
  - the header is the artifact's first lines; the orchestrator verifies it at every
    dispatch (mismatch/missing → stale → re-dispatch).
- Data changes: none.
- Verify: `grep -c "subject-revision"` ≥ 1 in each of the six files;
  `grep -l "evaluated-at"` matches exactly `sdlc-evaluate-story` + `sdlc-evaluate-plan`;
  `grep -l "produced-at"` matches exactly `sdlc-plan-story`, `sdlc-plan-implementation`,
  `sdlc-implement`, `sdlc-review`. Suite unaffected (docs only) — stays green.

### Cycle 4: AC 1 smoke gate + AC 3 echo in `sdlc-implement`

- Failing probe: `grep -q "timeout 15" .opencode/skills/sdlc-implement/SKILL.md` →
  fails at baseline (confirmed).
- Minimal implementation: add two sections to `.opencode/skills/sdlc-implement/SKILL.md`:
  1. **Godot smoke gate (AC 1)** — active iff the story's diff
     (`git diff --name-only <base>...HEAD`, plus uncommitted changes at step 5) touches
     `src/Bloomfall.Game/**` or `data/` shapes consumed by views. Command block,
     exactly the proven CI pattern (wall-clock cap, NOT frame-count `--quit-after`):
     ```bash
     dotnet run --project tools/SyncData
     dotnet build src/Bloomfall.Game          # Debug: Godot loads the Debug assembly
     cd src/Bloomfall.Game && timeout 15 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . 2>&1 | tee /tmp/godot-smoke-<step>.log || [ $? -eq 124 ]
     ```
     Three mechanical pass criteria: (1) pipeline exit 0 or 124 (timeout kill of the
     still-running engine is expected); (2) log contains none of `SCRIPT ERROR`,
     `Invalid set index`, `null instance`, `Cannot instantiate C# script`; (3) log
     contains `Bloomfall sim tick` (Boot.cs tick log exists since BACKLOG-003 — grep
     only, no code change).
  2. **Stale-assembly checklist echo (AC 3)** — SyncData → `dotnet build` →
     restart/reload the Godot editor (or Build → Reload Current Project) → run; stale
     in-memory assembly = #1 cause of false GUI verdicts.
- Data changes: none.
- Verify: `grep -n "timeout 15" .opencode/skills/sdlc-implement/SKILL.md` (passes);
  `grep -c "Bloomfall sim tick" …` ≥ 1; `grep -c "SCRIPT ERROR" …` ≥ 1;
  checklist phrase present. Suite unaffected.

### Cycle 5: AC 1 smoke gate + AC 2 capture + AC 3 echo + AC 4 eyeball in `sdlc-review`

- Failing probes: `grep -q "timeout 15" .opencode/skills/sdlc-review/SKILL.md` and
  `grep -q "avfoundation" .opencode/skills/sdlc-review/SKILL.md` → both fail at
  baseline (confirmed).
- Minimal implementation: add to `.opencode/skills/sdlc-review/SKILL.md`:
  1. **Godot smoke gate (AC 1)** — same section as Cycle 4 (trigger condition, command
     block, three pass criteria), diff basis `git diff --name-only origin/main...HEAD`.
  2. **GUI frame capture for "see X" ACs (AC 2)** — for acceptance criteria phrased as
     visible outcomes, run the GUI build (Godot from `src/Bloomfall.Game`, without
     `--headless`, after the AC 3 checklist) and attach a frame capture
     (`ffmpeg -f avfoundation` on macOS or a screenshot) saved under
     `PROGRESS/shared/<story-key>/`, linked from `review.md`. Best-effort rule (eval
     note 5): if no display/capture tooling is available, record the reason in
     `review.md` — the headless smoke gate remains the hard requirement.
  3. **Stale-assembly checklist echo (AC 3)** — same checklist as Cycle 4.
  4. **`.tscn` diff eyeball (AC 4)** — run `git diff origin/main...HEAD -- '*.tscn'`
     and eyeball binding lines (editor-stripping failure mode).
- Data changes: none.
- Verify: `grep -n "timeout 15" .opencode/skills/sdlc-review/SKILL.md` (passes);
  `grep -c "avfoundation" …` ≥ 1; `grep -c "PROGRESS/shared/" …` ≥ 1;
  `grep -c "\*.tscn" …` ≥ 1. Suite unaffected.

### Cycle 6: AC 6 orchestrator dispatch-template provenance + header verification

- Failing probe: `grep -q "subject-revision" .opencode/agents/sdlc-orchestrator.md` →
  fails at baseline (confirmed).
- Minimal implementation: extend `.opencode/agents/sdlc-orchestrator.md`:
  1. **Dispatch template (Procedure §3 / Dispatch bullet list)** gains a provenance
     bullet: at dispatch time compute `git rev-parse --short HEAD` and
     `shasum -a 256 <subject file> | cut -c1-8` for each subject of the step (per the
     AC 5 subject table), pass the computed values in the prompt, and **record** them.
  2. **Verdict verification (gate §4, "trust artifacts, not replies")** extends to:
     header block present as the artifact's first lines with all keys; `subject`
     matches the intended input(s); `subject-revision` matches the orchestrator's
     **recorded** dispatch-time computation (eval note 6 / story-plan risk 4: at step 6
     the reviewer has committed, so HEAD has moved — never recompute at verification
     time). Missing header or mismatch → **stale gate → re-dispatch** (existing
     max-2-loops-then-escalate rule applies). Applies to gate artifacts (steps 2/4) and
     producing artifacts (steps 1/3/5/6) alike.
- Data changes: none.
- Verify: `grep -c "subject-revision" .opencode/agents/sdlc-orchestrator.md` ≥ 1;
  `grep -c "recorded" …` ≥ 1 (the no-recompute rule); `grep -c "shasum" …` ≥ 1.
  Suite unaffected.

### Cycle 7: AC 3 AGENTS.md standing checklist + agent-doc inspection

- Failing probe: `grep -q "Stale-assembly" AGENTS.md` → fails at baseline (confirmed;
  AGENTS.md's Commands section carries a partial version — formalize it).
- Minimal implementation: add a named standing checklist item to `AGENTS.md`
  (Commands section): **Stale-assembly checklist: SyncData → `dotnet build` →
  restart/reload the Godot editor (or Build → Reload Current Project) → run** — a
  stale in-memory assembly is the #1 cause of false GUI verdicts.
- Agent docs (`sdlc-planner.md`, `sdlc-implementer.md`, `sdlc-reviewer.md`): inspect,
  change only on contradiction (story-plan scope). **Inspected during planning: no
  contradictions** — headers live in skills, the orchestrator doc is the only agent doc
  owning the dispatch template; `sdlc-implementer.md`/`sdlc-reviewer.md` list a subset
  of the test suites but defer to their skills' full-verification lists (which include
  Game.Tests). No changes; record this inspection result in `impl-report.md`.
- Data changes: none.
- Verify: `grep -n "Stale-assembly" AGENTS.md` (passes); both skills' echoes (Cycles
  4–5) reference the same checklist wording. Suite unaffected.

### Cycle 8: AC 7 dogfood proof + manual AC 1 smoke run (evidence recording)

- Failing probe: none new — this cycle records evidence into `impl-report.md` (written
  at step 5 per the skill; the AC 7 items are the story's own dogfood proof).
- Minimal implementation / actions:
  1. **Manual smoke run (story-plan risk 1 / eval note 4 — AC 1's gate is dormant on
     this docs/tests-only diff, trigger condition genuinely false):** run the AC 1
     command block once — `dotnet run --project tools/SyncData`;
     `dotnet build src/Bloomfall.Game`;
     `cd src/Bloomfall.Game && timeout 15 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . 2>&1 | tee /tmp/godot-smoke-backlog004.log || [ $? -eq 124 ]` —
     and paste into `impl-report.md`: the `Bloomfall sim tick — tick=N` line, the
     exit/timeout status (0 or 124), and the absence of `SCRIPT ERROR` /
     `Invalid set index` / `null instance` / `Cannot instantiate C# script`. Note in
     the report that the first real gate exercise is the next view-touching story.
  2. **AC 7 grep pair:** record both outputs in `impl-report.md` (and they feed the PR
     description / story knowledge entry per AC 7): positive
     `grep -q "^subject-revision: f983111 + f8019e1b" PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/story-evaluation.md` → passes
     (already executed at step-2 verification; re-verified during planning 2026-12-21,
     matches line 5); negative probe — temp copy with `subject-revision: 0000000 + deadbeef`
     run through the same grep → **fails** → recorded as "rejected as stale".
  3. **Header checks at every subsequent dispatch:** this `impl-plan.md` carries the
     dispatch-supplied header (AC 5 step-3 row: two subjects, `produced-at`);
     `impl-report.md` (step 5) and `review.md` (step 6) must carry their headers
     (`impl-plan.md` subject; `impl-plan.md + impl-report.md` subjects respectively) —
     the orchestrator verifies each at dispatch time per AC 6.
- Data changes: none.
- Verify: `impl-report.md` contains the smoke-run evidence block and both grep-pair
  outputs; `grep -c "^subject-revision:" PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/*.md`
  ≥ 1 for every artifact produced so far.

**After all cycles — full verification (sdlc-implement Process §3):**

- `dotnet build BLOOMFALL.sln` → 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` → 58 passed (regression; no Sim changes).
- `dotnet test tests/Bloomfall.Game.Tests` → 19 passed (14 existing + 5 SceneBindingTests).
- `dotnet test tests/Bloomfall.Tool.Tests` → 56 passed (Cycle 1 fix; no other Tool changes).

## Branch

`sdlc/BACKLOG-004-sdlc-smoke-gates-provenance`, created from `main` at f983111
(`git switch -c sdlc/BACKLOG-004-sdlc-smoke-gates-provenance`). Commit at step 6 via
`sdlc-commit` (conventional message, story key in subject); PR via `sdlc-create-pr`.

## Out of scope for this task

- `Bloomfall.Sim` rule code, GDD numbers, `data/` schemas (story non-goals).
- `Boot.cs` (tick log exists — AC 1 only greps) and `Boot.tscn` (binding intact; the
  test pins its current shape; the Cycle 2 strip is a transient probe, restored before
  commit — the PR diff must show it untouched).
- `.github/workflows/ci.yml` — no new jobs; `Game.Tests` (with the new test) and
  `godot-boot` already run (BACKLOG-003).
- `tools/StoryBoard`, `PROGRESS/INDEX.md`, story frontmatter `state` (orchestrator
  domain, WP-3).
- Agent docs `sdlc-planner.md` / `sdlc-implementer.md` / `sdlc-reviewer.md` — inspected,
  no contradictions found (Cycle 7); no changes expected.
- Actually exercising AC 2's GUI frame capture on a real "see X" story — that happens
  on the next view-touching story; this story only documents the rule.
- The open question of also triggering the smoke gate on `tests/Bloomfall.Game.Tests/**`
  (story-plan risk 1): kept as written — trigger is `src/Bloomfall.Game/**` or
  view-consumed `data/` shapes only.

## Risks / fallbacks

1. **Pre-existing Tool.Tests red (baseline 55/56).** Cycle 1 fixes the pin
   (count-agnostic floor) so the mandated verification set is green. If step 4 objects
   to the scope addition, fallback: keep the fix anyway (one test file, same suite the
   dispatch mandates) or, failing that, record the red as a known pre-existing failure
   in `impl-report.md` Open issues — but a red suite at review is worse than a one-line
   test fix; recommend the fix.
2. **AC 1's gate is dormant on this very story** (docs/tests-only diff → trigger false).
   Approved mitigation: Cycle 8's one manual run, recorded in `impl-report.md` as
   pattern proof; first real exercise is the next view-touching story.
3. **Boot.tscn probe hygiene:** the red probe edits a tracked file mid-cycle. Restore
   with `git restore src/Bloomfall.Game/Scenes/Boot.tscn` and verify
   `git diff -- src/Bloomfall.Game/Scenes/Boot.tscn` is empty before ending step 5, so
   the PR diff never carries the stripped shape.
4. **Byte-identical AC 5 convention (story-plan risk 3):** write the convention block
   identically in all six skills + the orchestrator doc; verify with the Cycle 3 greps
   (`evaluated-at` in exactly the two gate skills, `produced-at` in exactly the four
   producing skills). The grep-based AC 7 verification only works if the
   `subject-revision` format is unambiguous.
5. **Step-6 HEAD drift (risk 4):** `subject-revision` is compared against the
   orchestrator's *recorded* dispatch-time values, never recomputed at verification
   time (pinned in Cycle 6's orchestrator edit).
6. **Evaluators have no shell (risk 5):** the AC 6 template bullet makes the
   dispatch-time computation mandatory; a missing header is a stale-gate re-dispatch.
7. **SceneBindingTests generalization (risk 6):** the scan covers all `Scenes/*.tscn`
   (currently only `Boot.tscn` — verified), so future scenes are guarded automatically;
   only the Boot pin is story-specific. No `.uid` false positives (only `.tscn` scanned).
8. **Step-4 evaluator checklist item 3** ("test commands are exactly
   `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests`"): this plan
   uses the dispatch-pinned set (build + Sim + Game + Tool), which matches what
   `sdlc-implement` and `sdlc-review` already prescribe as full verification — the
   evaluator should treat the dispatch's explicit command list as authoritative.
9. **GUI frame capture best-effort on macOS (risk 2):** rule as approved in eval note 5
   — missing capture tooling → record reason in `review.md`; headless smoke stays hard.