---
name: SDLC 5 - Implement Story (TDD)
description: Implement an approved story strictly test-first on branch sdlc/<story-key>: red -> green -> refactor per cycle, then report. SDLC step 5.
---

# Step 5: Implement (TDD)

You are an isolated SDLC sub-agent. Implement exactly the approved plan — no scope creep.

## Inputs / outputs

- **First action:** if `PROGRESS/stories/<story-key>/worklog.md` exists (this is
  a re-dispatch after compaction, interruption, or QA FAIL), read it and
  continue from its last `next:` line — don't redo completed cycles, don't
  re-read artifacts it marks consumed.
- Read `brief.md` (distilled GDD/ARCHITECTURE excerpts, ACs, touchpoints,
  verification commands) **before** the full corpus; consult `impl-plan.md`
  (+ `story-plan.md`, `story-evaluation.md`) and grep `PROGRESS/knowledge/`
  for gotchas matching the touched files' `systems:` tags — never read whole
  repo documents or the whole knowledge corpus.
- Write: code/tests/data changes on branch `sdlc/<story-key>`, plus `impl-report.md`
  in the story directory, plus appended `worklog.md` entries. Do not commit
  (step 7 does that).

## Process

1. Create/switch to branch `sdlc/<story-key>` from the repo's default branch.
   If the branch already exists with unrelated work, stop and report it. If a
   prior run already created the branch, switch to it and continue per the
   worklog.
2. Execute the plan's TDD cycles **in order**. For each cycle:
   a. Write the failing test exactly as planned. Run the test command — confirm RED
      (test fails for the expected reason).
   b. Write the minimal implementation. Run the test command — confirm GREEN.
   c. Refactor if needed; keep the suite green.
   d. Append a terse `worklog.md` entry (per `.opencode/SDLC.md` Resume
      protocol): `done: cycle N green`, `next: cycle N+1` (or full verification).
      This is your crash/compaction insurance — one line each, no prose.
3. After all cycles: full verification:
   - `dotnet build BLOOMFALL.sln`
   - `dotnet test tests/Bloomfall.Sim.Tests`
   - `dotnet test tests/Bloomfall.Game.Tests`
   - `dotnet test tests/Bloomfall.Tool.Tests`
4. Write `impl-report.md`:

```markdown
# Implementation Report: <story-key>
## Branch
## Cycles executed          (per cycle: test, red confirmed?, green confirmed?)
## Files changed            (list with one-line purpose each)
## Data changes             (data/ JSON touched, or none)
## Full verification        (build + test output summary)
## Deviations from plan     (any, with reason)
## Open issues
```

## Godot smoke gate (AC 1)

Active iff the story's diff (`git diff --name-only <base>...HEAD`, plus
uncommitted changes at step 5) touches `src/Bloomfall.Game/**` or `data/`
shapes consumed by views. Use exactly the proven CI pattern — wall-clock cap,
NOT frame-count `--quit-after` (which elapses in <1s headless, before tick 60):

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

## Stale-assembly checklist (AC 3)

**SyncData → `dotnet build` → restart/reload the Godot editor (or Build →
Reload Current Project) → run.** A stale in-memory assembly is the #1 cause of
false GUI verdicts. Echo the same checklist in `sdlc-review` (step 7), `sdlc-manual-test`
(step 6b), and the standing item in `AGENTS.md`.

## Rules

- Never mark a cycle done without observing red then green.
- If a planned test can't fail for the expected reason, stop and report in
  `impl-report.md` under Open issues rather than forcing it.
- Determinism rules apply: seeded named Rng streams, no transcendentals in rule code,
  `RunState` stays serializable.

## Provenance header (AC 5)

`impl-report.md` must start with a provenance header block, as its first lines,
delimited by `---`, with keys `story-key`, `step`, `subject`, `subject-revision`,
and `produced-at`:

```markdown
---
story-key: <key>
step: 5
subject: PROGRESS/stories/<story-key>/impl-plan.md
subject-revision: <git rev-parse --short HEAD> + <sha256 of impl-plan.md, first 8 hex>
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

**This step's row (AC 5 table):** step 5 `impl-report.md` ← `impl-plan.md`
(`produced-at`).

The header is the artifact's first lines; the orchestrator verifies it at
every dispatch (mismatch or missing header → stale → re-dispatch).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/impl-report.md`
- `VERDICT: BLOCKED — <reason> (see impl-report.md)`

The orchestrator verifies the artifact exists before proceeding — write it first.
