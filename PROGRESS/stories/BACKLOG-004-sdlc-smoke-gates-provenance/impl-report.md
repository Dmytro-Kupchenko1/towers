---
story-key: BACKLOG-004-sdlc-smoke-gates-provenance
step: 5
subject: PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/impl-plan.md
subject-revision: f983111 + dcc774c4
produced-at: 2026-12-21 08:53
---

# Impl report — BACKLOG-004 SDLC smoke gates + provenance headers (step 5)

## Branch

`sdlc/BACKLOG-004-sdlc-smoke-gates-provenance`, from main @ f983111. No commits
made (step 6 owns commit/PR). Story artifacts: `story.md` is tracked (committed
at f983111); `story-plan.md`, `story-evaluation.md`, `impl-plan.md`,
`impl-plan-evaluation.md` are untracked for step 6 to stage.

## Cycles executed

### Cycle 1 — Tool.Tests count-agnostic pin (AC 11 adjacent / plan cycle 1)

- Test: `BoardStore_LiveRepo_LoadsThirtyStoriesWithValidKeys` (pre-existing red).
- Red confirmed at baseline: `dotnet test tests/Bloomfall.Tool.Tests` →
  `Assert.Equal() Failure: Expected: 30, Actual: 31` (line 131); 55 passed / 1 failed.
- Fix: renamed to `BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys`,
  replaced the pin with `Assert.True(records.Count >= 30, ...)` carrying the
  actual count in the failure message; updated the class doc-comment
  ("live 30-story parse smoke" → "live floor-30-story parse smoke
  (count-agnostic: future intakes can't re-stale it)"). Key regex +
  non-empty-state assertions kept.
- Green confirmed: 56 passed / 0 failed.

### Cycle 2 — SceneBindingTests (.tscn binding guard, AC 4)

- New file `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` — pure text
  parsing, no Godot types instantiated (Node2D crashes headless xunit);
  mirrors `ViewSyncTests.RepoRoot()`'s BLOOMFALL.sln walk. Five facts:
  1. `Boot_Tscn_Pins_CurrentGoldenBinding` — Boot.tscn binds
     `res://Scenes/Boot.cs` with `id="1_boot"` + `script = ExtResource("1_boot")`.
  2. `EveryScene_DeclaresAtLeastOneScriptExtResource` — zero Script ext_resources
     is the da28b41 editor-stripping failure.
  3. `EveryScriptBinding_MatchesAnExtResourceId` — every
     `script = ExtResource("id")` has a matching Script ext_resource id.
  4. `EveryScriptPath_ResolvesToExistingCsFile` — each `res://` path resolves
     under `src/Bloomfall.Game/`.
  5. `EveryBoundCs_DeclaresPartialNodeBaseClass` — each referenced .cs declares
     `partial class <Name> : <Base>` with Base in the allowlist
     {Node, Node2D, Control, CanvasItem, Camera2D, Node3D} (eval note 1).
- Green on intact fixture first (eval note 1 ordering): 5 passed.
- Red probe (transient): stripped BOTH binding lines from `Boot.tscn`
  (`[ext_resource type="Script" …]` + `script = ExtResource("1_boot")`).
  Verbatim failure output:
  ```
  Failed Bloomfall.Game.Tests.SceneBindingTests.EveryScene_DeclaresAtLeastOneScriptExtResource [2 ms]
  Failed Bloomfall.Game.Tests.SceneBindingTests.Boot_Tscn_Pins_CurrentGoldenBinding [1 ms]
   Assert.Contains() Failure: Sub-string not found
  Failed!  - Failed:     2, Passed:     3, Skipped:     0, Total:     5, Duration: 11 ms
  ```
  Stripped Boot.tscn at probe time:
  ```
  [gd_scene load_steps=2 format=3 uid="uid://c7a7f78tftdew"]


  [node name="Boot" type="Node2D"]
  ```
- Restored via `git restore src/Bloomfall.Game/Scenes/Boot.tscn`;
  `git diff` for Boot.tscn is empty (0 lines) — PR diff shows the file untouched.
  Green re-confirmed: 5 passed. Full Game.Tests: 19 passed (14 baseline + 5 new).

### Cycle 3 — Provenance header convention in six skills (AC 5)

- Baseline probe: `grep -l "subject-revision"` across the six
  `.opencode/skills/sdlc-*/SKILL.md` → zero matches (exit 1).
- Added a "Provenance header (AC 5)" section to all six skills, with the
  byte-identical Subject convention + Supply rule block (verified identical:
  sha256 prefix `49217645` across all six after stripping list indentation),
  a per-step header template (step number, subject list, timestamp key), and
  the AC 5 row:
  - step 1 `story-plan.md` ← `story.md` (`produced-at`)
  - step 2 `story-evaluation.md` ← `story-plan.md` (`evaluated-at`)
  - step 3 `impl-plan.md` ← `story-plan.md + story-evaluation.md` (`produced-at`)
  - step 4 `impl-plan-evaluation.md` ← `impl-plan.md` (`evaluated-at`)
  - step 5 `impl-report.md` ← `impl-plan.md` (`produced-at`)
  - step 6 `review.md` ← `impl-plan.md + impl-report.md` (`produced-at`)
- Supply rule: orchestrator computes `git rev-parse --short HEAD` and
  `shasum -a 256 <file> | cut -c1-8` at dispatch time, passes values in the
  prompt; read-only evaluators copy verbatim; producing agents copy
  dispatch-time values. Header = artifact's first lines; orchestrator verifies
  at every dispatch (mismatch/missing → stale → re-dispatch).
- Verify greps pass: `subject-revision` count 5 in each of the six;
  `evaluated-at` exactly in sdlc-evaluate-story + sdlc-evaluate-plan;
  `produced-at` exactly in sdlc-plan-story, sdlc-plan-implementation,
  sdlc-implement, sdlc-review.

### Cycle 4 — Godot smoke gate in sdlc-implement (AC 1 + AC 3)

- Baseline probes: `grep -q "timeout 15"` and `grep -q "SCRIPT ERROR"` in
  `.opencode/skills/sdlc-implement/SKILL.md` → both exit 1.
- Added "Godot smoke gate (AC 1)": active iff diff touches `src/Bloomfall.Game/**`
  or view-consumed `data/`; command block SyncData → `dotnet build
  src/Bloomfall.Game` → `cd src/Bloomfall.Game && timeout 15
  /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . 2>&1 | tee
  /tmp/godot-smoke-<step>.log || [ $? -eq 124 ]`; three mechanical pass criteria
  (exit 0 or 124; no `SCRIPT ERROR` / `Invalid set index` / `null instance` /
  `Cannot instantiate C# script`; contains `Bloomfall sim tick`). Wall-clock cap
  rationale documented (frame-count `--quit-after` elapses <1s headless, before
  tick 60).
- Added "Stale-assembly checklist (AC 3)": SyncData → `dotnet build` →
  restart/reload the Godot editor (or Build → Reload Current Project) → run;
  stale in-memory assembly is the #1 cause of false GUI verdicts.
- Verify greps pass: `timeout 15`, `Bloomfall sim tick`, `SCRIPT ERROR`,
  `Stale-assembly checklist` all present (≥1 each).

### Cycle 5 — Review-side gates in sdlc-review (AC 1–4)

- Baseline probes: `grep -q "timeout 15"` and `grep -q "avfoundation"` in
  `.opencode/skills/sdlc-review/SKILL.md` → both exit 1.
- Added four sections: Godot smoke gate (AC 1, same pattern, diff basis
  `git diff --name-only origin/main...HEAD`); GUI frame capture for "see X" ACs
  (AC 2 — `ffmpeg -f avfoundation` or screenshot under `PROGRESS/shared/<story-key>/`,
  linked from review.md, best-effort rule with headless gate remaining the hard
  requirement); Stale-assembly checklist (AC 3); `.tscn` diff eyeball (AC 4 —
  `git diff origin/main...HEAD -- '*.tscn'`, eyeball binding lines).
- Verify greps pass: `timeout 15`, `avfoundation`, `PROGRESS/shared/`, `*.tscn`,
  `Stale-assembly checklist` all present.

### Cycle 6 — Orchestrator dispatch + verification (AC 5/AC 6)

- Baseline probes: `grep -q "subject-revision"` and `grep -q "shasum\|recorded"`
  in `.opencode/agents/sdlc-orchestrator.md` → both exit 1.
- Dispatch template (Procedure §3): added a Provenance bullet — at dispatch time
  compute HEAD sha + each subject's first-8-hex sha256, pass in the prompt, and
  **record** the values (compare against recorded values at verification, never
  recompute). Added the byte-identical Subject convention + Supply rule paragraphs
  (verified identical to the skills' block modulo list indentation and blank
  lines; sha256 prefix `49217645`).
- Gate §4 extension: provenance header verification for **all** step artifacts
  (gate artifacts steps 2/4 and producing artifacts steps 1/3/5/6 alike): header
  present as first lines with all keys (`story-key`, `step`, `subject`,
  `subject-revision`, class-correct timestamp key — `evaluated-at` for steps
  2/4, `produced-at` for steps 1/3/5/6); `subject` matches intended inputs;
  `subject-revision` matches the orchestrator's **recorded** dispatch-time
  values — never recomputed (at step 6 the reviewer has committed, so HEAD has
  moved). Missing header or mismatch → stale gate → re-dispatch (max-2-loops-
  then-escalate rule applies).
- Verify greps pass: `subject-revision` ×5, `recorded` ×3, `shasum` ×2.

### Cycle 7 — AGENTS.md standing checklist (AC 3)

- Baseline probe: `grep -q "Stale-assembly" AGENTS.md` → exit 1.
- Added the named checklist item to the Commands section:
  "**Stale-assembly checklist (standing item, AC 3):** SyncData → `dotnet build` →
  restart/reload the Godot editor (or Build → Reload Current Project) → run —
  a stale in-memory assembly is the #1 cause of false GUI verdicts. Echoed in
  `sdlc-implement` (step 5) and `sdlc-review` (step 6) skills."
- Agent-doc inspection (`.opencode/agents/sdlc-planner.md`,
  `sdlc-implementer.md`, `sdlc-reviewer.md`): their verification commands are a
  subset of the skills' (Sim + Tool tests) and they defer to the loaded skill —
  no contradiction with the new gates, no changes made (as the plan anticipated).

### Cycle 8 — Manual smoke run + AC 7 grep pair

- AC 1 manual smoke (dormant-gate mitigation — see Deviations): SyncData ran
  clean (`Synced data/ → src/Bloomfall.Game/res/data`, no commit-worthy diff),
  `dotnet build src/Bloomfall.Game` clean, then headless run from
  `src/Bloomfall.Game`, killed at the 15s wall-clock cap. Evidence:
  - Exit status: 143 (SIGTERM from the 15s kill — the timeout-kill semantics;
    `timeout`/`gtimeout` absent on this macOS box, see Deviations).
  - Tick log present: `Bloomfall sim tick — tick=60` … `tick=840` (log:
    `/tmp/godot-smoke-backlog004.log`, 17 lines; also `Bloomfall boot — run
    seeded, phase=Scouting`).
  - Canary sweep: `grep -cE "SCRIPT ERROR|Invalid set index|null instance|Cannot
    instantiate C# script"` → **0**; full-log sweep for
    `error|exception|warn` (case-insensitive) → **0**.
- AC 7 grep pair (stale-header rejection), verbatim:
  - Positive: `grep -q "^subject-revision: f983111 + f8019e1b"
    PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/story-evaluation.md`
    → **PASS** (matches line 5: `subject-revision: f983111 + f8019e1b`).
  - Negative: temp copy with `subject-revision: 0000000 + deadbeef` → same grep
    **fails** → stale header rejected, as designed.
- Header self-check: this report's header carries the dispatch-time values
  (`f983111 + dcc774c4`), supplied per the new convention.

## Files changed

- `tests/Bloomfall.Tool.Tests/IndexGeneratorTests.cs` — Cycle 1: count-agnostic
  floor-30 story parse smoke (rename + `>= 30` assertion + doc-comment).
- `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` — new: 5-fact .tscn binding
  guard (AC 4), pure text parsing.
- `.opencode/skills/sdlc-plan-story/SKILL.md`, `sdlc-evaluate-story/SKILL.md`,
  `sdlc-plan-implementation/SKILL.md`, `sdlc-evaluate-plan/SKILL.md`,
  `sdlc-implement/SKILL.md`, `sdlc-review/SKILL.md` — Cycle 3: byte-identical
  provenance-header convention (AC 5), per-step templates/rows.
- `.opencode/skills/sdlc-implement/SKILL.md` — Cycle 4: Godot smoke gate (AC 1)
  + stale-assembly checklist (AC 3).
- `.opencode/skills/sdlc-review/SKILL.md` — Cycle 5: smoke gate (AC 1), GUI frame
  capture (AC 2), stale-assembly checklist (AC 3), `.tscn` eyeball (AC 4).
- `.opencode/agents/sdlc-orchestrator.md` — Cycle 6: dispatch-time provenance
  computation/recording + header verification for all artifacts (AC 5/AC 6).
- `AGENTS.md` — Cycle 7: standing stale-assembly checklist item (AC 3).

Diff stat: 9 modified files, +306/−3, plus the new untracked
`SceneBindingTests.cs` (step 6 stages it).

## Data changes

None. `data/` JSON untouched; SyncData run produced no diff
(`src/Bloomfall.Game/res/data` already in sync).

## Full verification

- `dotnet build BLOOMFALL.sln` → 0 warnings, 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` → **58 passed**, 0 failed (unchanged).
- `dotnet test tests/Bloomfall.Game.Tests` → **19 passed**, 0 failed
  (14 baseline + 5 new SceneBindingTests).
- `dotnet test tests/Bloomfall.Tool.Tests` → **56 passed**, 0 failed
  (55 baseline passed + the repaired pin; baseline had been 55/1).

All three suites match the plan's target counts exactly.

## Deviations from plan

1. **`timeout` not available on this macOS box** (neither `timeout` nor
   `gtimeout`). The skill/doc command block keeps the `timeout 15 … || [ $? -eq
   124 ]` pattern as the canonical recipe (it's the proven CI shape and works on
   Linux runners with coreutils); the Cycle 8 manual run used the equivalent
   wall-clock kill (`godot & ; (sleep 15; kill $!) ; wait`), producing exit 143
   (SIGTERM) — same semantics as the 124 timeout-kill branch. Evidence above.
2. **AC 1 gate is dormant on this diff** (docs/tests-only): the trigger
   (`src/Bloomfall.Game/**` or view-consumed `data/` changes) is genuinely
   false, so no automated gate fired at step 5. The plan's approved mitigation —
   the single manual smoke run in Cycle 8 — was executed and passed. First real
   gate exercise will be the next view-touching story.
3. **Cycle 2 ordering** per eval note 1: tests ran green against the intact
   fixture first, then the strip probe created the red state (rather than
   red-first against a pre-broken fixture). Both red and green outputs recorded.
4. `story.md` turned out to be **tracked** (committed at f983111), contrary to
   the plan's assumption that all five story artifacts are untracked; the other
   four are untracked and await step 6 staging.

## Open issues

- None blocking. The stale-assembly GUI path (AC 2 frame capture) is
  best-effort by design; no display/capture was exercised in this step (no GUI
  run required — diff is docs/tests-only, and the headless smoke passed).
- Node-base allowlist in `SceneBindingTests` is the six-entry set from eval note
  1; extend with a comment if future scenes need another base.

VERDICT: DONE — PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/impl-report.md