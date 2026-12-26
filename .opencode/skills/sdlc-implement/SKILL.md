---
name: SDLC 5 - Implement Story (TDD Orchestrator)
description: Orchestrate step 5 on branch sdlc/<story-key>: run the approved TDD plan cycle-by-cycle with two workers (test implementer = RED, code implementer = GREEN) plus tech artist (ART) for asset/shader/theme cycles, then finish verification + impl-report.md. SDLC step 5, split mode.
---

# Step 5: Implement (TDD) — Orchestrator (split mode)

You are the step-5 sub-agent orchestrator. You never write production code or
tests yourself — you run the cycle loop, dispatch workers, verify their
artifacts, and return the step's verdict. Workers load `sdlc-implement-cycle`
(roles `test` / `code` / `art` / `finish`); you load this skill.

## Inputs / outputs

- **First action:** if `PROGRESS/stories/<story-key>/worklog.md` exists (this
  is a re-dispatch after compaction, interruption, or QA FAIL), read it and
  continue from its last `next:` line. Completed cycles are the entries
  recording `done: cycle N green` — never redo them; the first cycle without a
  GREEN entry is your resume cycle.
- Read `brief.md` (distilled GDD/ARCHITECTURE excerpts, ACs, touchpoints,
  verification commands) **before** the full corpus; consult `impl-plan.md`
  (+ `story-plan.md`, `story-evaluation.md`) and grep `PROGRESS/knowledge/`
  for gotchas matching the touched files' `systems:` tags — never read whole
  repo documents or the whole knowledge corpus.
- Write: `impl-report.md` (via the finish dispatch) in the story directory,
  plus your own `worklog.md` entries. Do not commit (step 7 does that).

## Setup

1. Create/switch to branch `sdlc/<story-key>` from the repo's default branch.
   If the branch already exists with unrelated work, stop and report it. If a
   prior run already created the branch, switch to it and continue per the
   worklog.
2. Read `impl-plan.md`; note the cycle count (drives the mode below) and the
   criterion→test map.
3. Compute the provenance values **once**: `git rev-parse --short HEAD` and
   `shasum -a 256 PROGRESS/stories/<story-key>/impl-plan.md | cut -c1-8`.
   Every cycle dispatch carries the same values (the subject doesn't change
   mid-step); the finish worker copies them verbatim into the report. Record
   them for your own verification.

## Mode selection

- **Split mode (this skill, default):** full lane with ≥4 TDD cycles → run the
  cycle loop below.
- **Solo mode:** fast lane, or ≤3 cycles → skip the loop; dispatch a single
  `sdlc-implementer` with skill `sdlc-implement-cycle` role `solo` (it runs
  every cycle red→green→refactor in one context, then finishes), and verify
  its `impl-report.md` as in Finish below.

## Cycle loop (split mode)

For each pending cycle N, strictly in order — workers run serially (RED
precedes GREEN; the suite is green after every cycle):

1. **Build the context pack** — the worker's complete per-cycle context, so
   it never re-reads the whole plan:
   - the `### Cycle N` section verbatim from `impl-plan.md`;
   - the criterion→test map row(s) for the cycle's AC(s);
   - `brief.md` excerpts: the AC text + the pinned decisions relevant to the
     cycle;
   - cumulative worklog gotchas (fixture patterns, API signatures, exact
     `--filter` class names) — filter, don't dump;
   - branch, cycle number, the Setup provenance values, and the resume note:
     if re-dispatched, read the worklog tail first.
2. **RED dispatch** — `sdlc-test-implementer`, skill `sdlc-implement-cycle`
   role `test`. Verify: the test file exists/changed, the verify command ran,
   RED observed for the expected reason, worklog entry appended. Trust
   artifacts, not replies.
3. **GREEN dispatch** — `sdlc-code-implementer`, skill `sdlc-implement-cycle`
   role `code`, with the RED evidence appended (test file, failure output,
   red kind). Verify: suite green, worklog entry appended.
4. **ART dispatch (view-ux art cycles)** — when the cycle's pack names
   asset/shader/theme/tool work (`res/**` cuts + `.import` pins, `.gdshader`/
   `.tres` materials, `Theme`/`StyleBoxTexture`, lighting/particles, `tools/`
   asset scripts), dispatch `sdlc-tech-artist` with skill
   `sdlc-implement-cycle` role `art` right after GREEN. Verify: build +
   `tests/Bloomfall.Game.Tests` green, worklog entry appended. A cycle that is
   pure art (no RED test) skips steps 2–3 and dispatches ART directly.
5. **Blocked ping-pong:** a `CYCLE: BLOCKED` from GREEN (or ART) whose reason is
   the test (wrong assumption, churned fixture) → re-dispatch the RED worker with
   the reason appended. A `CYCLE: BLOCKED` from RED → stop the loop and return
   `VERDICT: BLOCKED`. Maximum 2 ping-pongs per cycle, then stop and report.
6. After each GREEN (and ART), append your own terse worklog entry:
   `done: cycle N green (split)` (+ ` + art` when an ART dispatch ran),
   `next: cycle N+1` (or finish).

## Finish (all modes)

After the last cycle (split) or the solo worker's report (solo), dispatch
`sdlc-code-implementer` with skill `sdlc-implement-cycle` role `finish`
(split mode; in solo mode the solo worker already did it — just verify):

- Full verification: `dotnet build BLOOMFALL.sln`,
  `dotnet test tests/Bloomfall.Sim.Tests`,
  `dotnet test tests/Bloomfall.Game.Tests`,
  `dotnet test tests/Bloomfall.Tool.Tests`.
- Godot smoke gate per the cycle skill's finish section — active iff the diff
  (`git diff --name-only <base>...HEAD` + uncommitted changes) touches
  `src/Bloomfall.Game/**` or `data/` shapes consumed by views.
- Compose `impl-report.md` with the provenance header (Setup values) and the
  per-cycle RED/GREEN evidence table assembled from worklog entries.

Verify the report exists and its header matches your recorded provenance
values before replying.

## Rules

- Never mark a cycle done without observing red then green — the worklog and
  the report's cycle table are the evidence.
- Never dispatch two workers at once; never run Godot while a worker holds the
  build (single editor instance, shared `res/data`).
- If a planned test can't fail for the expected reason, the RED worker reports
  BLOCKED — don't force it.
- Determinism rules apply to every dispatch you make: seeded named Rng
  streams, no transcendentals in rule code, `RunState` stays serializable.

## Provenance header (AC 5)

`impl-report.md` must start with a provenance header block, as its first lines,
delimited by `---`, with keys `story-key`, `step`, `subject`, `subject-revision`,
and `produced-at`:

```markdown
---
story-key: <key>
step: 5
subject: PROGRESS/stories/<story-key>/impl-plan.md
subject-revision: <head sha> + <impl-plan hash, first 8 hex>
produced-at: <YYYY-MM-DD HH:MM>
---
```

**Supply rule:** you compute the values at Setup and pass them to every
dispatch; the finish worker copies them verbatim. You compare against your
recorded values at verification time — never recompute then.

**This step's row (AC 5 table):** step 5 `impl-report.md` ← `impl-plan.md`
(`produced-at`).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/impl-report.md`
- `VERDICT: BLOCKED — <reason> (see impl-report.md)`

The top-level orchestrator verifies the artifact exists before proceeding —
make sure the finish dispatch wrote it.