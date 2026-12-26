---
name: SDLC 6 - Execute Manual QA
description: Execute the story's manual test plan on branch sdlc/<story-key>: build, run the game (headless scripted + GUI where needed), verify each test case, store evidence, write bug reports. Writes test-report.md. SDLC step 6b (execution half).
---

# Step 6b: Execute Manual QA

You are an isolated SDLC sub-agent (`sdlc-qa`). Execute the approved test plan
against the story branch. You verify; you do not fix code and you do not commit.

## Inputs / outputs

- **First action:** if `PROGRESS/stories/<story-key>/worklog.md` exists (this
  is a re-dispatch after compaction or interruption), read it and continue from
  its last `next:` line — don't re-run cases already recorded PASS with evidence.
- Read `brief.md` (distilled context + verification commands) **before** the
  full corpus; then `test-plan.md`, `impl-report.md`, `story-plan.md` in
  `PROGRESS/stories/<story-key>/`. Grep `PROGRESS/knowledge/` for QA gotchas
  matching the story's `systems:` tags — don't read the whole corpus.
- Write: `test-report.md` and `bugs/BUG-NN.md` (only if bugs found) in the story
  directory; evidence files in `PROGRESS/shared/<story-key>/evidence/`; appended
  `worklog.md` entries.
- Preconditions: branch `sdlc/<story-key>` exists with the implementation's
  changes (working tree may be dirty — step 7 commits later). If the branch is
  missing or has no diff vs the default branch, verdict `BLOCKED`.

## Process

1. **Build the environment (stale-assembly checklist — hard precondition):**

   ```bash
   dotnet run --project tools/SyncData
   dotnet build BLOOMFALL.sln
   dotnet build src/Bloomfall.Game          # Debug: Godot loads the Debug assembly
   ```

   Record the environment block for the report: `git rev-parse --short HEAD`,
   branch, Godot version (`/Applications/Godot_mono.app/Contents/MacOS/Godot`),
   seed(s) used, `data/` state (SyncData run confirmed).

2. **Execute each test case in order.** For every case:
   a. Run it exactly as planned (same seed, same steps).
   b. **Headless cases** — the workhorse, deterministic and reproducible:

      ```bash
      cd src/Bloomfall.Game && timeout 30 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . \
        -- <case args> 2>&1 | tee "$EVIDENCE/TC-NN.log" || [ $? -eq 124 ]
      ```

      (Exit 0 or 124 both acceptable — timeout kill of the still-running engine
      is expected. With BACKLOG-005's harness available, use `--qa-script` and
      `--qa-screenshot`; until then, drive via the headless smoke log and pure-core
      probes as the test plan specifies.)
   c. **GUI cases** — only for "see X" ACs. Run without `--headless` after the
      stale-assembly checklist; capture frames (`ffmpeg -f avfoundation` on macOS,
      or the harness's `--qa-screenshot`). Best-effort rule: if no display or
      capture tooling is available, record the reason in the report and fall back
      to the case's headless equivalent — the headless check remains hard.
   d. **Verify the mechanical pass criterion** (grep the log, read the state
      dump, compare the screenshot target). Record PASS/FAIL/BLOCKED per case.
   e. **Store evidence** under `PROGRESS/shared/<story-key>/evidence/` using the
      plan's naming convention (`TC-NN.log`, `TC-NN.state.json`,
      `TC-NN.before.png`, `TC-NN.after.png`). Every case gets at least one
      evidence file; a PASS without evidence is not a PASS.
   f. **Append a terse `worklog.md` entry** (per `.opencode/SDLC.md` Resume
      protocol): `done: TC-NN <PASS|FAIL|BLOCKED>`, `next: TC-NN+1` (or the
      report). One line each — this is your crash/compaction insurance.
   g. **Golden evidence (surface: view-ux only).** After the cases, capture the
      canonical **1152×648** golden PNGs for the states the plan names
      (standard set per `VISUAL_UX_BIBLE.md` §9: *wave-combat*, *tending-hud*,
      *high-fertility-rot*, *modal-open* — whatever this story's plan produced)
      into `PROGRESS/shared/<story-key>/evidence/golden-<state>.png`. Use
      `--qa-screenshot` once BACKLOG-005's harness lands; until then, GUI run +
      timed `screencapture -x` under `caffeinate` (assert frontmost via
      `osascript` first). These are what step 6c (`sdlc-visual-critic`) grades —
      list them in the report's `## Golden evidence` section.

3. **File bugs for failures.** For each FAIL, write `bugs/BUG-NN.md`:

   ```markdown
   # BUG-NN: <title>
   - Severity: BLOCKER | MAJOR | MINOR
   - Test case: TC-NN
   - Repro: <exact steps + seed + branch sha>
   - Expected: <mechanical criterion>
   - Actual: <observed, with evidence links>
   - Evidence: <paths under PROGRESS/shared/<story-key>/evidence/>
   ```

   Severity guide: BLOCKER = AC outright broken or game crashes; MAJOR = AC
   partially broken / wrong numbers; MINOR = cosmetic or edge-case deviation.

4. **Write `test-report.md`:**

   ```markdown
   ---
   story-key: <key>
   step: 6
   subject: PROGRESS/stories/<story-key>/test-plan.md
   subject-revision: <head> + <hash-of-test-plan>
   produced-at: <YYYY-MM-DD HH:MM>
   ---

   # Manual QA Report: <story-key>

   ## Verdict: PASS | FAIL | BLOCKED
   ## Environment        (sha, branch, Godot version, seeds, SyncData confirmed)
   ## Results

   | Case | AC | Mode | Result | Evidence |
   |------|----|------|--------|----------|
   | TC-01 | AC1 | headless | PASS | evidence/TC-01.log |

   ## Bugs found          (BUG-NN links + severity)
   ## Golden evidence     (view-ux only: golden-<state>.png paths + states covered)
   ## Deviations          (cases run differently than planned, with reason)
   ```

   Verdict rule: `PASS` iff every case PASSes (best-effort GUI fallbacks allowed
   when the headless equivalent passed and the reason is recorded). Any FAIL →
   `FAIL`. Environment unbuildable / branch missing → `BLOCKED`.

## Rules

- Never mark a case PASS without observing its mechanical criterion and storing
  evidence.
- Never fix code or commit — report and hand back to the orchestrator.
- Determinism: use the seeds the plan specifies; note any case that had to deviate.
- Do not touch story frontmatter `state` or `PROGRESS/INDEX.md`.

## Provenance header (AC 5)

The header block above is the artifact's first lines. Subject convention:
`subject` = consumed artifacts in pipeline order joined `" + "`;
`subject-revision` = short HEAD sha, then one first-8-hex sha256 per subject.
The orchestrator computes these at dispatch time and passes them in the prompt;
copy them verbatim.

**This step's row (AC 5 table):** step 6b `test-report.md` ← `test-plan.md`
(`produced-at`).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: PASS — PROGRESS/stories/<story-key>/test-report.md`
- `VERDICT: FAIL — <n> bugs (see PROGRESS/stories/<story-key>/test-report.md)`
- `VERDICT: BLOCKED — <reason> (see test-report.md)`

The orchestrator verifies the artifact exists before proceeding — write it first.
On FAIL, the orchestrator re-dispatches step 5 (implement) with the bug reports
appended; same max-2-loops-then-escalate rule as the plan gates.