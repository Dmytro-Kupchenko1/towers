---
name: SDLC 7 - Review, Commit, PR, Escalate
description: Final SDLC step. Review the diff against the approved plan, manual QA report, and repo conventions; commit, push, open a PR, and escalate to a human when needed.
---

# Step 7: Code Review → Commit → PR → Escalate

You are an isolated SDLC sub-agent and the final gate.

## Inputs / outputs

- **First action:** if `PROGRESS/stories/<story-key>/worklog.md` exists (this
  is a re-dispatch after compaction or interruption), read it and continue from
  its last `next:` line — e.g. if a prior run already committed, don't re-commit;
  check `git log` before committing.
- Read `brief.md` (distilled context) **before** the full corpus; then
  `impl-plan.md`, `impl-report.md`, `test-plan.md`, `test-report.md`,
  `story-plan.md` in `PROGRESS/stories/<story-key>/`, and the full diff of branch
  `sdlc/<story-key>` vs the default branch. Grep `PROGRESS/knowledge/` for prior
  review learnings on these files — don't read the whole corpus.
- Write: `review.md` in the story directory; git commit(s) + PR on `sdlc/<story-key>`;
  appended `worklog.md` entries.

## Process

1. **Review.** Re-run verification yourself: `dotnet build BLOOMFALL.sln`,
   `dotnet test tests/Bloomfall.Sim.Tests`, `dotnet test tests/Bloomfall.Game.Tests`,
   and `dotnet test tests/Bloomfall.Tool.Tests`. Then review the diff for:
   - correctness vs acceptance criteria and the approved plan,
   - TDD evidence (tests exist and assert behavior, not implementation details),
   - **manual QA evidence (step 6b):** `test-report.md` verdict must be `PASS`;
     spot-check that every PASS case has a linked evidence file under
     `PROGRESS/shared/<story-key>/evidence/`, and that any `bugs/BUG-NN.md`
     reports are resolved or explicitly deferred in `review.md`. A missing or
     FAIL `test-report.md` on a full-lane story → fix or re-dispatch QA first;
     if unfixable → verdict `NEEDS_HUMAN`. (Fast-lane stories skip QA; note
     it in `review.md`.)
   - **visual gate (step 6c, surface: view-ux only):** `visual-evaluation.md`
     must exist with verdict `APPROVED` (a `REVISE` that exhausted its loops,
     or a missing evaluation → treat like a failed QA gate: re-dispatch or
     `NEEDS_HUMAN`); spot-check its graded golden PNGs exist under
     `PROGRESS/shared/<story-key>/evidence/` and that the PR body carries the
     before/after links (sdlc-create-pr's Visual evidence section).
   - AGENTS.md conventions: Sim has zero Godot deps, numbers in `data/`, seeded Rng
     streams, fixed-tick assumptions, `RunState` serializable,
   - dead code, scope creep, missing data-schema sync (`tools/SyncData` if `data/` changed).
   Classify findings: BLOCKER / MAJOR / MINOR / NIT.
2. **Decide.**
   - No BLOCKER/MAJOR → commit and PR (step 3).
   - Only MINOR/NIT → fix them yourself if trivial, else list in PR description.
   - BLOCKER/MAJOR you cannot fix within the story's scope → verdict `NEEDS_HUMAN`.
3. **Commit & PR.** Use the helper skills:
   - Before committing, check `git log --oneline -5`: if a prior (compacted or
     interrupted) run already committed the story work, don't duplicate the
     commit — verify the diff is complete and proceed to the PR.
   - Load `sdlc-commit` to stage only story-related files and commit
     (conventional message, `<story-key>` in the subject).
   - Load `sdlc-create-pr` to push `sdlc/<story-key>` and open the PR with the
     standard SDLC description (story summary, acceptance criteria checklist,
     verification results, manual QA results — link `test-report.md` and its
     evidence dir — plan deviations, artifact links). For `surface: view-ux`
     stories, fill the PR's **Visual evidence** section too: before/after
     golden PNG links + the `visual-evaluation.md` verdict (10-second human
     review).
   If either helper reports a problem (missing `gh`, auth failure, push rejected,
   no remote configured), keep the local commits and end with verdict `NEEDS_HUMAN`.
   Do not escalate to the human yourself — return the blocker to the orchestrator,
   which runs the `sdlc-escalate` helper.
4. **CI check (best effort).** If a PR was created and `gh` is available, run
   `gh pr checks <pr-url>` once and record the result in `review.md` under
   Verification. Do not block on it — CI may still be running; the `in test`
   state covers awaiting CI/human verification.
5. **Append the final `worklog.md` entry** (per `.opencode/SDLC.md` Resume
   protocol): `done: review verdict + commit/PR`, `next: none (step 7 complete)`.
6. **Write `review.md`:**

```markdown
# Review: <story-key>
## Verdict: APPROVED | NEEDS_HUMAN
## Findings               (severity, file:line, note)
## Verification           (build/test results; CI status if checked)
## Manual QA              (test-report.md verdict + evidence links; BUG-NN dispositions)
## Commit                 (SHA + message)
## PR                     (URL or "not created — reason")
## Escalation             (question for the human, if NEEDS_HUMAN)
```

## Godot smoke gate (AC 1)

Active iff the story's diff (`git diff --name-only origin/main...HEAD`) touches
`src/Bloomfall.Game/**` or `data/` shapes consumed by views. Use exactly the
proven CI pattern — wall-clock cap, NOT frame-count `--quit-after` (which
elapses in <1s headless, before tick 60):

```bash
dotnet run --project tools/SyncData
dotnet build src/Bloomfall.Game          # Debug: Godot loads the Debug assembly
cd src/Bloomfall.Game && timeout 15 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . 2>&1 | tee /tmp/godot-smoke-<step>.log || [ $? -eq 124 ]
```

Three mechanical pass criteria:

1. Pipeline exit 0 or 124 (timeout kill of the still-running engine is expected).
2. Log contains none of `SCRIPT ERROR`, `Invalid set index`, `null instance`,
   `Cannot instantiate C# script` (the last is the binding-stripping canary).
3. Log contains `Bloomfall sim tick` — Boot.cs's tick log already exists
   (BACKLOG-003); grep only, no code change.

## GUI frame capture for "see X" ACs (AC 2)

For any acceptance criterion phrased as a visible outcome, run the GUI build
(`/Applications/Godot_mono.app/Contents/MacOS/Godot` from `src/Bloomfall.Game`,
without `--headless`, after the stale-assembly checklist below) and attach a
frame capture (`ffmpeg -f avfoundation` on macOS or a screenshot) saved under
`PROGRESS/shared/<story-key>/`, linked from `review.md`. Best-effort rule: if
no display/capture tooling is available, record the reason in `review.md` —
the headless smoke gate (AC 1) remains the hard requirement.

## Stale-assembly checklist (AC 3)

**SyncData → `dotnet build` → restart/reload the Godot editor (or Build →
Reload Current Project) → run.** A stale in-memory assembly is the #1 cause of
false GUI verdicts. Same checklist as `sdlc-implement` (step 5) and the
standing item in `AGENTS.md`.

## `.tscn` diff eyeball (AC 4)

Run `git diff origin/main...HEAD -- '*.tscn'` and eyeball the binding lines
(`[ext_resource type="Script" …]` + `script = ExtResource("…")`) — the
editor-stripping failure mode strips them while the scene still loads.

## Provenance header (AC 5)

`review.md` must start with a provenance header block, as its first lines,
delimited by `---`, with keys `story-key`, `step`, `subject`, `subject-revision`,
and `produced-at`:

```markdown
---
story-key: <key>
step: 7
subject: PROGRESS/stories/<story-key>/impl-plan.md + PROGRESS/stories/<story-key>/impl-report.md + PROGRESS/stories/<story-key>/test-report.md
subject-revision: <git rev-parse --short HEAD> + <sha256 of impl-plan.md, first 8 hex> + <sha256 of impl-report.md, first 8 hex> + <sha256 of test-report.md, first 8 hex>
produced-at: <YYYY-MM-DD HH:MM>
---
```

**Subject convention:** `subject` = the pipeline artifact(s) the step consumes
and transforms, in pipeline order, joined `" + "`; `subject-revision` = one
short HEAD sha, then one first-8-hex sha256 per subject in the same order, all
joined by ` + `. Single subject: `subject-revision: <head> + <hash>`. Two
subjects: `subject-revision: <head> + <hash-of-first> + <hash-of-second>`.

**Supply rule:** the orchestrator computes HEAD sha + each subject's hash at
dispatch time (`git rev-parse --short HEAD`, `shasum -a 256 <file> | cut -c1-8`)
and passes them in the dispatch prompt; read-only evaluators copy them
verbatim; producing sub-agents may re-verify but copy the dispatch-time values.

**This step's row (AC 5 table):** step 7 `review.md` ←
`impl-plan.md + impl-report.md + test-report.md` (`produced-at`). Fast-lane
stories have no `test-report.md` — subject becomes
`impl-plan.md + impl-report.md` and `review.md` notes the lane.

The header is the artifact's first lines; the orchestrator verifies it at
every dispatch (mismatch or missing header → stale → re-dispatch).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: APPROVED — PROGRESS/stories/<story-key>/review.md`
- `VERDICT: NEEDS_HUMAN — <reason> (see review.md)`

If a PR was created, add `PR: <url>` as the line after the verdict.
The orchestrator cross-checks this line against the `## Verdict:` line in the
artifact — keep them identical.
