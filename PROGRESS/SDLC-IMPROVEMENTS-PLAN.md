# SDLC Improvements Plan — BLOOMFALL (2026-12-20)

**Source:** `PROGRESS/SDLC-EVALUATION-2026-12-20.md` (trace of 3 orchestrator runs, 11 sub-agents).
**Authors:** senior AI architect / OpenCode / Godot review pass.
**Scope:** pipeline + tooling + CI hardening so the workflow is fit for M1 (27 stories, parallel waves).
**Baseline:** M0 done (PRs #1–#3 merged), BACKLOG-001/002 work landed, remote now exists.

---

## Guiding principles

1. **Close the sim/view verification gap first** — it is the only hole where shipped code was wrong
   (invisible enemies) and no automated check could have caught it.
2. **Mechanical over ceremonial** — every "trust the agent" rule becomes a script, a header check,
   or a CI job. The evaluation proved gates that *recompute* earn their keep; everything else is noise.
3. **Dogfood** — the hardening items themselves run through the SDLC pipeline (BACKLOG stories),
   which also exercises the new mechanics (provenance headers, headless smoke, story-board script).
4. **Don't parallelize an unhardened pipeline** — worktrees (P10) wait until WP-1..WP-4 land.

---

## WP-1 — View-layer verification: headless smoke + CI boot job  *(P1, Godot-specific)*

**Problem.** M0-003's AC was "see the march"; steps 2–6 verified only pure-core tests and shipped
`ViewSyncNode` rendering nothing. Three more bugs (camera `zoom=0`, editor-stripped `Boot.tscn`
script binding, ignored filled-rect width) surfaced only via user screenshots.

**Fix — pipeline side (skills/agents):**

- `sdlc-implement` (step 5) and `sdlc-review` (step 6) gain a **Godot smoke gate**, active iff the
  story's diff touches `src/Bloomfall.Game/**` or `data/` shapes consumed by views:
  ```bash
  dotnet run --project tools/SyncData
  cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless --quit-after 120 . 2>&1 | tee /tmp/godot-smoke.log
  ```
  Pass criteria (mechanical, in the skill):
  1. exit code 0;
  2. no `SCRIPT ERROR` / `Invalid set index` / null-node errors in the log;
  3. sim progressed (Boot logs tick count — add a one-line tick log to `Boot.cs` if absent);
  4. for "see X" acceptance criteria, reviewer additionally runs the GUI build and attaches a
     frame capture (`ffmpeg -f avfoundation` or a screenshot) to `review.md` — the M0-003
     "screenshot as evidence" pattern, made routine.
- **Stale-assembly standing checklist** (AGENTS.md item, echoed into both skills' GUI-verification
  section): SyncData → `dotnet build` → **restart/reload the Godot editor** → run. A stale in-memory
  assembly is the #1 cause of false GUI verdicts.
- **`.tscn` binding guard** (editor-stripping failure mode): add an xunit test in
  `tests/Bloomfall.Game.Tests` that scans `src/Bloomfall.Game/Scenes/*.tscn`, extracts script
  `Ext Resource` paths, and asserts each referenced `.cs` exists and declares a class deriving
  from the expected NodeBase. Runs in CI without Godot; catches `da28b41`-class regressions
  mechanically. Reviewer also runs `git diff origin/main...HEAD -- '*.tscn'` and eyeballs binding lines.

**Fix — CI side (`.github/workflows/ci.yml`):** new job `godot-boot` on ubuntu-latest:

1. `setup-dotnet` 10.0.x (GodotSharp needs it);
2. download Godot 4.8.stable.mono from GitHub releases, extract to `/opt/godot`;
3. `dotnet run --project tools/SyncData` (res/data is **not** committed — verified; CI must generate it);
4. `dotnet build src/Bloomfall.Game` then `--headless --quit-after 120`, fail on `SCRIPT ERROR`.

**Acceptance:** a deliberately broken view (e.g. remove `_Draw`) fails step 5's smoke gate and the
CI boot job; `.tscn` test fails when a binding is stripped; BACKLOG story demonstrates both.

---

## WP-2 — Gate provenance headers  *(P2)*

**Problem.** The premature M0-001 step-2 gate ran *before* its subject existed; artifacts carry no
"evaluated what, when, which revision" metadata, so a stale gate is indistinguishable from a fresh one.

**Fix:**

- Every gate artifact (`story-evaluation.md`, `impl-plan-evaluation.md`) and every producing artifact
  gets a required header block, written by the sub-agent:
  ```markdown
  ---
  story-key: <key>
  step: <2|4|...>
  subject: <path of evaluated artifact>
  subject-revision: <git rev-parse --short HEAD> + <sha256 of subject file, first 8 hex>
  evaluated-at: <YYYY-MM-DD HH:MM>
  ---
  ```
- Evaluator skills (`sdlc-evaluate-story`, `sdlc-evaluate-plan`) compute it; the evaluator is
  read-only-but-shell? — it has no shell. So the **orchestrator supplies `HEAD` sha + subject file
  hash in the dispatch prompt** (it already runs shell for verdict checks), and the evaluator copies
  it into the header. Orchestrator's existing verdict verification (`grep "## Verdict"` + exists)
  extends to: **header present, `subject` matches the intended input, `subject-revision` matches
  what the orchestrator computed at dispatch time**. Mismatch → stale gate → re-dispatch.
- This mechanically kills premature/stale gates: M0-001's intake case becomes impossible to miss.

**Acceptance:** run one story; orchestrator rejects a hand-crafted header with wrong revision;
evaluation artifact shows the header.

---

## WP-3 — Single-source story state  *(P3)*

**Problem.** Orchestrator hand-edits `story.md` frontmatter + `INDEX.md` at every transition — two
writers of one fact; one edit even errored mid-run on M0-002. Reviewer set `done` once (held by luck).

**Fix:**

- New tiny tool: `tools/StoryBoard` (dotnet console, net8.0, zero deps) with two commands:
  - `storyboard set <story-key> <state> [--branch <b>] [--pr <url>]` — writes `story.md` frontmatter
    and regenerates `PROGRESS/INDEX.md` **from all frontmatter** (single writer, atomic, no drift).
  - `storyboard report` — the `sdlc-status` helper's data source (states, resume point, INDEX drift,
    unsatisfied deps) — replaces the skill's ad-hoc reading.
- `PROGRESS/INDEX.md` becomes **generated**: header line "Generated by tools/StoryBoard — do not edit".
- SDLC.md + orchestrator agent doc: state transitions run **only** via `storyboard set`, only by the
  orchestrator; agent permissions note that planner/implementer/reviewer never touch `state`
  (planner's path permission `PROGRESS/stories/**` already covers story.md — tighten the doc to
  forbid frontmatter `state` edits explicitly, since path perms can't express it).
- `sdlc-status` skill rewritten to call `storyboard report`.

**Acceptance:** `storyboard set` + `report` covered by a small xunit suite (frontmatter parse/regen
idempotent); one story run uses it end-to-end with zero hand edits.

---

## WP-4 — CI coverage: Game.Tests + SyncData drift  *(P6)*

**Problem.** CI runs `Bloomfall.Sim.Tests` only; M0-003's 14 `Game.Tests` never run in CI; the
`data/` → `res/data/` SyncData drift ARCH §9 worries about is unverified.

**Fix (one PR, `.github/workflows/ci.yml`):**

- Job `build-test` adds: `dotnet test tests/Bloomfall.Game.Tests --configuration Release --no-build`.
- New job `data-sync`: `dotnet run --project tools/SyncData` then
  `git diff --exit-code -- src/Bloomfall.Game/res/data` — catches shipped-data drift.
  **Decision (confirmed 2026-12-20): commit `res/data` to git** in the same PR — Godot exports need
  it anyway, and the drift check is the point.
- `godot-boot` job from WP-1.

**Acceptance:** CI red on a stripped `Game.Tests` failure and on an un-synced `data/` edit.

---

## WP-5 — Knowledge base: freshness + supersession  *(P4)*

**Problem.** "No git remote" was wrong within one story; entries are append-only with no
supersession, so stale entries read as current.

**Fix:**

- Extend `PROGRESS/knowledge/README.md` entry format:
  ```markdown
  ## <YYYY-MM-DD> — <story-key> — <topic>
  verified-on: <YYYY-MM-DD>          # last time the claim was re-checked against the repo
  supersedes: <entry header or —>    # optional; for corrections
  <what was learned, 1–3 sentences>
  ```
- Orchestrator's knowledge read-back (dispatch prompt) passes entries with `verified-on` and flags
  entries older than the current story's start date as "check before relying".
- `storyboard report` gains a "stale knowledge" count (entries without `verified-on` or older than
  10 stories) — cheap, surfaces rot without a new process.
- Backfill: add `verified-on: 2026-12-20` to the four existing entries; the "no git remote" claim
  gets a correction entry (remote exists now).

---

## WP-6 — Mechanical lane criteria  *(P5)*

**Problem.** M0-001 ran full lane despite fast-lane spirit; M0-003's lane call was improvised.
SDLC.md's criteria ("≤2 source files with obvious test coverage") are vibes.

**Fix — replace with a decision table the orchestrator answers yes/no at intake** (recorded in
`story.md` frontmatter as `lane-rationale:`):

| # | Question (all must be YES for fast) |
|---|---|
| 1 | Touches ≤2 source files (declared touchpoints, not guesses)? |
| 2 | No new sim system folder, no `RunState` shape change? |
| 3 | No GDD number changes, no `data/` schema changes (values OK, keys not)? |
| 4 | No `Bloomfall.Sim` rule-logic change (data load/glue OK)? |
| 5 | Test coverage obvious (existing suite covers it, or one new test)? |

- Implementer re-checks at end of step 5 against the **actual diff** (`git diff --name-only`);
  any NO → `BLOCKED` → promote to full lane (existing rule, now mechanical).
- M0-001-class cases (3 stories, one day, zero rule changes) would have been fast — the table makes
  that call at intake instead of by feel.

---

## WP-7 — Post-merge hotfix policy  *(P7 — decided: hotfix lane)*

**Problem.** M0-003 made 6 direct commits on `main` after merge. Fine as hotfixes, but it silently
erodes "everything via PR".

**Decision (confirmed 2026-12-20): formalize a hotfix lane.** Direct-to-main commits allowed
post-merge for: view/bug fixes to a just-shipped story, docs, knowledge. Constraints: conventional
commits, no new features, no sim-rule changes, knowledge entry appended, INDEX untouched.
Documented in SDLC.md §Lanes. The 6 existing M0-003 commits (`b651fac`…`5722790`) are
retroactively accepted under this lane.

---

## WP-8 — Backlog cleanup & hygiene  *(P8, P9 — do immediately, no pipeline)*

1. **BACKLOG-001/002** ("in progress — no remote" is stale — remote exists). **Decision (confirmed
   2026-12-20): verify empty branches, close as done.** Check `git log main..sdlc/BACKLOG-001-…`
   (and 002); if empty → set both `done` with note "landed via main, branch empty", update INDEX;
   if a branch has unmerged commits, open a PR for it instead.
2. `git remote set-head origin main` (currently points at a story branch).
3. Delete merged local story branches (`git branch -d sdlc/M0-00*` after confirming merged).
4. Move untracked `img*.png` screenshots to `PROGRESS/shared/m0-003/` (they're evidence) or gitignore.
5. **Abort-recovery rule** (orchestrator doc): after any aborted/interrupted dispatch, run
   `storyboard report` and state the board before the next action — the M1-001 aborted dispatch left
   no clean report. (With WP-3 this becomes one command.)
6. Drop the `return "waiting"` polling hack from orchestrator docs — background sub-agents notify
   natively now; polling is obsolete.

---

## WP-9 — Parallelism via worktrees  *(P10 — deferred until WP-1..4 land)*

**Problem.** All runs serial; MVP-PLAN §4.1 defines waves with parallel slots
(`{M2-002 ∥ M2-003}`, wave-4 triple, wave-8 quad) that are currently unusable.

**Fix (after hardening lands):**

- Orchestrator gains a parallel mode: for stories in the same wave with **disjoint file scopes**
  (checked from their declared touchpoints), run each in its own worktree
  (`tools.opencode.worktree_create` or `git worktree add ../towers-<key> -b sdlc/<key>`), one
  orchestrator session per story, shared `PROGRESS/` state via `storyboard` (WP-3 makes concurrent
  reads safe; writes are per-story frontmatter + regenerated INDEX — regenerate on merge).
- Gate: only enable for wave ≥3 stories; M1 wave 2 is a serial chain anyway.
- Conflict rule: two parallel stories touching the same `data/*.json` or the same sim folder are
  serialized, not parallelized.

---

## WP-10 — Step-5 split mode: RED/GREEN worker split  *(done 2026-12-24, commit `7d73de1`; pilot M3-005)*

**Problem.** A solo step-5 session carries the whole story in one context:
fixtures and gotchas are lost on compaction/resume (M3-004's warm cycles 6–8
were fast, but that warmth dies on any re-dispatch), and one agent writes both
the failing test and the implementation, blurring the TDD boundary.

**Fix (landed).** Split mode: `sdlc-implement-orchestrator` runs the cycle loop
and dispatches `sdlc-test-implementer` (RED — `tests/**` only) and
`sdlc-code-implementer` (GREEN — `src/**` + `data/**`, never tests) per cycle;
the `sdlc-implement-cycle` skill defines the RED/GREEN/FINISH/SOLO worker
contracts and the `CYCLE:` verdict lines. Mode rule: full lane with ≥4 cycles →
split; fast lane or ≤3 cycles → solo (`sdlc-implementer`, role `solo`).
Per-cycle context packs (cycle section verbatim + criterion→test rows + brief
excerpts + cumulative worklog gotchas + provenance values) keep cold-start
workers cheap; max 2 RED↔GREEN ping-pongs per cycle; sticky role sessions via
subagent `sessionID` follow-ups.

**Pilot result (M3-005, 2026-12-24).** 4 cycles in 57 min (23:57→00:54),
10 sessions (1 orchestrator + 4 RED + 4 GREEN + 1 finish), zero BLOCKED /
ping-pongs, zero compaction losses. 14.25 min/cycle vs the solo M3-004 baseline
cold-cycle rate of 15.4 min — Phase 1 criteria (≤40% wall-time overhead, zero
compaction losses) both pass. Cross-session gotcha handoff proven: cycle 3's
static-`RunModifiers` leak gotcha was consumed by cycle 4's RED harness.

**Remaining follow-ups:**

1. Ping-pong and BLOCKED-escalation paths are untested (the pilot was
   best-case, zero blocks) — watch the next full-lane story.
2. Dispatch count scales linearly (~2.5 sessions/cycle); re-measure on a
   ≥6-cycle story before assuming split stays cheap.
3. Split has no warm-context amortization: for stories whose late cycles are
   trivial, solo may stay faster — consider a "split early, solo late" hybrid
   only if that pattern actually shows up.

---

## Sequencing

| Phase | Items | Route | Est. |
|---|---|---|---|
| **0 — now** | WP-8 hygiene + BACKLOG-001/002 resolution; WP-7 decision; WP-5 knowledge backfill | direct commits (hotfix lane) | 1 session |
| **1 — BACKLOG-003** (full lane) | WP-4 CI coverage + WP-1 CI boot job + WP-3 StoryBoard tool | SDLC pipeline, dogfood | 1 story |
| **2 — BACKLOG-004** (full lane) | WP-1 pipeline side (smoke gates in skills, `.tscn` test, stale-assembly checklist) + WP-2 provenance headers | SDLC pipeline, dogfood | 1 story |
| **3 — BACKLOG-005** (fast lane) | WP-6 mechanical lanes + SDLC.md/agent-doc sync | fast lane | small |
| **4 — before M1 wave 3** | WP-9 worktrees | full lane | 1 story |

Phase 1 and 2 can be one story if the CI + tooling diff stays small; split if it grows (the
implementer's BLOCKED-promotion rule handles that automatically).

## Explicit non-goals

- No changes to `Bloomfall.Sim` rule code, GDD numbers, or `data/` schemas — this is pipeline work.
- No Godot editor automation beyond headless (editor GUI stays manual).
- No new skills beyond what's listed; `sdlc-status` is rewritten, not replaced.

## Decisions log

| # | Question | Decision | Date |
|---|----------|----------|------|
| 1 | Post-merge polish (WP-7) | Formalize hotfix lane (Option A) | 2026-12-20 |
| 2 | `res/data` in git (WP-4) | Commit it + SyncData drift check | 2026-12-20 |
| 3 | BACKLOG-001/002 (WP-8) | Verify empty branches, close as done | 2026-12-20 |
| 4 | Step-5 split mode (WP-10) | Adopt with safeguards; keep after M3-005 pilot passed both Phase 1 criteria | 2026-12-24 |