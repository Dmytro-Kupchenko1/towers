# AI SDLC Workflow Evaluation — BLOOMFALL / towers (2026-12-20)

**Method:** traced all 15 towers sessions in `~/.local/share/opencode/opencode.db` (3 orchestrator runs,
11 sub-agent children, 1 intake session) at message/tool-call level, cross-checked against `PROGRESS/`
artifacts, `git log`, and merged PRs #1–#3.

## The three runs at a glance

| Run | Window | Gates | Loops | Outcome | Tokens (in/out) |
|---|---|---|---|---|---|
| **M0-001** map load | 15:51–17:14 | Step 2 ✅, Step 4 ✅ (first pass) | 0 | PR #1 merged `045a074`, `done`, 37 tests | 290k / 73k |
| **M0-002** enemy march | 17:17–19:30 | Step 2 ✅, Step 4 ❌→✅ | 1 (cycle-7 re-seal) | PR #2 merged `46050e2`, `done`, 9 cycles | 572k / 106k |
| **M0-003** grid view | 19:31–22:02 | Step 2 ❌→✅, Step 4 ✅ | 1 (ViewMath pin + data path) | PR #3 merged `ad7f135`, `done`, 58+14 tests | 553k / 108k |

Plus a pre-run intake session (15:35–15:50) that executed a **premature step-2 gate** on M0-001 before any
plan existed → REVISE; the orchestrator correctly resumed from step 1 instead of trusting the stale gate.

## What went well (with evidence)

1. **Artifact-first state is real, and it worked under stress.** M0-001 resumed mid-stride from a stale
   board; the state machine (`todo → new → in progress → code review → in test → done`) was honored in all
   three runs with INDEX mirrored at every transition.
2. **The verdict contract is enforced, not decorative.** Every gate transition in all three traces shows
   `grep "## Verdict"` + artifact-exists checks before proceeding. The orchestrator never trusted
   sub-agent reply text alone.
3. **Both REVISE loops caught genuine defects:**
   - **M0-002 cycle 7:** the "sealed lane" test wasn't actually sealing — it measured the gradient path,
     not beeline. The fix pre-asserts `Distance([12,0]) == int.MaxValue`, and the re-gate *independently
     re-derived every pinned number against the repo*.
   - **M0-003:** the evaluator recomputed the ViewMath interpolation and found the pinned `(800, 144)` px
     was arithmetically wrong (`(800, 129.6)`), plus the `res://data` → `res://res/data` SyncData path
     error. This is exactly the "gates that recompute" behavior that makes the workflow worth having.
4. **The orchestrator acts as corrector, not relay.** It caught the M0-002 reviewer prematurely setting
   `done` while PR #2 was open (fixed to `in test`), recovered from a failed INDEX edit and a merge
   conflict during closeout, and diagnosed the user's "Sap stuck at 100" screenshot with headless + GUI +
   ffmpeg-frame evidence instead of hand-waving.
5. **Human-merge rule held:** `done` only after `gh pr view` confirmed MERGED for all three PRs.
6. **Knowledge loop closes:** knowledge entry per story; M0-003's post-merge bug findings appended and
   committed (`5722790`); the stale AGENTS.md claim ("Godot not installed") was discovered, corrected, and
   committed (`610c0de`).
7. **Least-privilege agents + session reuse:** M0-003 reused the step-2 evaluator session for the step-4
   gate (carrying context without a fresh session) — a sensible optimization.
8. **Honest deviations:** M0-003's impl-report recorded its `GlobalizePath` substitution etc. rather than
   pretending the plan was followed verbatim.

## What needs adjustment (prioritized)

**P1 — Verification stops at the sim boundary; the view layer is untested by the pipeline.** M0-003's AC
was *"see the march"*, yet steps 2–6 verified only pure-core tests — and the shipped result rendered
**nothing**: `ViewSyncNode` created bare `Node2D`s with no `_Draw`. Three more bugs surfaced only via the
user's screenshots (camera-fit `zoom=0` in the editor's `_Ready`, the editor stripping the `Boot.tscn`
script binding, filled-rect width ignored). Fix: for any story touching `Bloomfall.Game`, make a
**headless smoke run** (the command is now in AGENTS.md) a required step-5/6 verification, and add a
headless Godot boot job to CI. "Tests pass ≠ view works" is the single biggest hole in M0.

**P2 — Gate artifacts lack provenance.** The premature M0-001 evaluation existed *before* its subject, and
artifacts carry no "evaluated which revision / when" metadata, so a stale gate looks identical to a fresh
one. Require a header (target file, date, revision) in every evaluation.

**P3 — State double-write.** The orchestrator hand-edits `story.md` + `INDEX.md` at every transition (two
writers of one fact = drift; one edit even errored mid-run on M0-002). Either single-source the state or
script the transition. Related: the reviewer set `done` once — the agent spec should bind state writes to
the orchestrator alone (it held in practice, by luck).

**P4 — Knowledge staleness.** "No git remote" was wrong within one story; entries are append-only with no
supersession. Add a verified-on/supersedes field.

**P5 — Lane criteria are fuzzy** (SDLC.md admits it): M0-001 ran full lane despite fast-lane spirit;
M0-003's lane call was improvised. Make it mechanical (file count / new sim system / rule changes).

**P6 — CI under-covers.** It runs `Bloomfall.Sim.Tests` only — M0-003's new `Game.Tests` (14 tests) aren't
in CI, and SyncData (`data/` → `res/data/`) consistency — the exact drift risk ARCHITECTURE §9 worries
about — is unverified.

**P7 — Post-merge polish bypassed the pipeline.** M0-003 made 6 direct commits on `main`
(`b651fac`…`5722790`) plus an AGENTS.md edit. Fine as hotfixes, but it erodes "everything via PR"; either
accept explicitly or route through the fast lane.

**P8 — BACKLOG-001/002 are still "in progress — no remote"**, having run manually outside the orchestrator
(a known SDLC.md gap). Fold them back or close them explicitly.

**P9 — Small hygiene items:** M0-003 ended with an *aborted tool call* dispatching M1-001 (no dangling
state was written — M1-001 is still `todo` — but there was no clean recovery/report); untracked `img*.png`
screenshots sit in the repo root; `origin/HEAD` points at a story branch; M0-001 used a
`return "waiting"` polling hack.

**P10 — Parallelism unused.** MVP-PLAN defines waves, but all runs were strictly serial. M0's dependency
chain is serial anyway, but M1 waves could use worktrees when you scale up.

## Godot/BLOOMFALL-specific notes

- The **sim/Godot boundary held** perfectly: all rule code stayed in `Bloomfall.Sim`, and `Game.Tests`
  followed the ViewMath/ViewPool pure-core pattern. Determinism pins (Sap 100→94→88, spawn ticks) were
  respected and re-verified.
- The **stale-assembly trap** (Godot runs a pre-built DLL; editor needs restart after `dotnet build`) bit
  the user's GUI run and is now documented — good, but it's a recurring hazard worth a standing checklist
  item for any GUI verification.
- The **editor stripping `.tscn` script bindings** is a Godot-specific failure mode that the pipeline has
  no defense against; the knowledge entry covers it, but a `git diff` check on scene files before merging
  would catch it mechanically.

## Overall verdict

**The skeleton works.** Three stories through six steps in one day, two productive REVISE loops that caught
real math/wiring errors, zero escalations, all PRs merged with human confirmation, knowledge written back
every run. The gates independently recompute — that's the highest-value property and it earned its keep
twice. The structural gap is that **verification ends at the sim boundary**: the moment a story touches the
Godot view, the pipeline's tests are blind to rendering, and only manual play catches bugs (M0-003 shipped
invisible enemies). Close that gap — headless smoke in step 5/6 + a CI boot job — plus gate provenance
(P2) and state single-sourcing (P3), and the pipeline is fit for M1.

---

### Appendix: session trace

| Session | Agent | Window | Role |
|---|---|---|---|
| `ses_d6c1ed3a8…` | build | 15:35–15:50 | M0-001 intake; premature step-2 gate → REVISE |
| `ses_d6c104d3f…` | sdlc-orchestrator | 15:51–17:14 | M0-001 run (clean) + in-session SDLC evaluation |
| `ses_d6c0f4e0f…` / `ses_d6c098470…` / `ses_d6c03e383…` / `ses_d6bf7d842…` / `ses_d6bf0839b…` / `ses_d6bdeb5b8…` | planner/evaluator/planner/evaluator/implementer/reviewer | 15:52–16:54 | M0-001 steps 1–6 |
| `ses_d6bc19fb8…` | sdlc-orchestrator | 17:17–19:30 | M0-002 run |
| `ses_d6bc0c9d9…` / `ses_d6bb9df8b…` / `ses_d6bb47b58…` / `ses_d6ba01d12…` / `ses_d6b88779a…` / `ses_d6b84eee9…` / `ses_d6b7ab37e…` / `ses_d6b55f6a4…` | planner/evaluator/planner/evaluator(planner rev)/evaluator re-gate/implementer/reviewer | 17:18–19:23 | M0-002 steps 1–6 incl. REVISE loop |
| `ses_d6b4726e7…` | sdlc-orchestrator | 19:31–22:02 | M0-003 run + post-merge debugging + M1-001 start (aborted) |
| `ses_d6b4560b9…` / `ses_d6b3ca90d…` / `ses_d6b2628b5…` / `ses_d6b11874e…` / `ses_d6afea194…` | planner/evaluator(steps 2+4 reused)/planner/implementer/reviewer | 19:33–21:04 | M0-003 steps 1–6 |