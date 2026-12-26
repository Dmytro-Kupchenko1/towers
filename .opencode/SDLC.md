# BLOOMFALL AI SDLC (skeleton v0.1)

AI-driven development workflow. Each step runs in an **isolated sub-agent** (fresh
context); state is handed between steps exclusively through artifacts on disk.

## How to run

Start an OpenCode session with the **sdlc-orchestrator** agent (select it in the agent
picker, or `default_agent` in config), then give it a user story:

```text
Run the SDLC for: "As a player, I want feral enemies to spawn at night so that..."
```

The orchestrator creates `PROGRESS/stories/<story-key>/story.md` and dispatches each step
to a dedicated least-privilege sub-agent (`sdlc-planner`, `sdlc-ux-designer`,
`sdlc-evaluator`, `sdlc-implement-orchestrator`/`sdlc-implementer`,
`sdlc-tech-artist`, `sdlc-qa`, `sdlc-visual-critic`, `sdlc-reviewer`;
falls back to `general` if
unavailable). You can also run a single step manually by telling any agent:

```text
Load skill sdlc-plan-story and run it for story-key <key>.
```

### Night shift (manual)

Say **"start night shift"** to the `sdlc-night-shift` agent (pick it in the agent
picker, or dispatch it as a subagent from any session). The foreman runs one
cycle: triage in-flight PRs (merge on green CI + QA PASS), then ready `todo` stories in
dependency order (cap: `maxStoriesPerNight` in `.opencode/night-shift.json`),
each story in a **fresh `sdlc-orchestrator` session**, and merge-gates each PR
via the `sdlc-merge` helper (CI green + review APPROVED + QA PASS → merge commit,
branch deleted, `state: done`). It appends each story's outcome to
`PROGRESS/night-reports/<date>.md` incrementally as stories complete — your
morning read. Config: `.opencode/night-shift.json`.

## Pipeline & artifacts

```
.opencode/                              # workflow definitions
├── agents/
│   ├── sdlc-orchestrator.md            # primary agent: dispatch + gates + escalation
│   ├── sdlc-planner.md                 # subagent: steps 1, 3, 6a (writes only story dirs)
│   ├── sdlc-ux-designer.md             # subagent: step 1b — UX/readability/juice spec (view-ux only)
│   ├── sdlc-evaluator.md               # subagent: steps 2, 4 (read-only gate, no shell)
│   ├── sdlc-implement-orchestrator.md  # subagent: step 5 split mode (cycle loop, dispatches RED/GREEN/ART workers)
│   ├── sdlc-test-implementer.md        # subagent: step 5 worker — RED half (tests/** only)
│   ├── sdlc-code-implementer.md        # subagent: step 5 worker — GREEN half + finish (src/ + data/, never tests)
│   ├── sdlc-tech-artist.md             # subagent: step 5 worker — ART half (Bloomfall.Game view + tools/, never tests/Sim/data)
│   ├── sdlc-implementer.md             # subagent: step 5 solo mode — fast lane / ≤3 cycles (full code/shell)
│   ├── sdlc-qa.md                      # subagent: step 6b (full shell: build + run Godot)
│   ├── sdlc-visual-critic.md           # subagent: step 6c — visual/UX gate (read-only, vision; view-ux only)
│   ├── sdlc-playtester.md              # subagent: milestone playtest audit (screen-only gamer)
│   ├── sdlc-reviewer.md                # subagent: step 7 (full code/shell + git/gh)
│   └── sdlc-night-shift.md             # foreman: night batch loop + merge gate ("start night shift")
├── skills/
│   ├── sdlc-plan-story/SKILL.md          # 1. story.md        → story-plan.md
│   ├── sdlc-ux-spec/SKILL.md             # 1b. UX spec:       → ux-spec.md + visual digest in brief.md (view-ux)
│   ├── sdlc-evaluate-story/SKILL.md      # 2. gate:           → story-evaluation.md (APPROVED/REVISE)
│   ├── sdlc-plan-implementation/SKILL.md # 3. TDD plan:       → impl-plan.md
│   ├── sdlc-evaluate-plan/SKILL.md       # 4. gate:           → impl-plan-evaluation.md
│   ├── sdlc-implement/SKILL.md           # 5. implement TDD orchestrator: cycle loop → impl-report.md
│   ├── sdlc-implement-cycle/SKILL.md     # 5. cycle worker: RED / GREEN / ART / FINISH / SOLO roles
│   ├── sdlc-test-plan/SKILL.md           # 6a. manual QA plan: → test-plan.md
│   ├── sdlc-manual-test/SKILL.md         # 6b. execute QA:    → test-report.md + evidence + bugs
│   ├── sdlc-visual-review/SKILL.md       # 6c. visual gate:   → visual-evaluation.md (APPROVED/REVISE/NEEDS_HUMAN; view-ux)
│   ├── sdlc-playtest/SKILL.md            # milestone playtest audit → PROGRESS/playtests/<milestone>-playtest.md
│   ├── sdlc-review/SKILL.md              # 7. review/commit/PR → review.md + PR
│   ├── sdlc-commit/SKILL.md              # helper: stage + conventional commit
│   ├── sdlc-create-pr/SKILL.md           # helper: push + gh pr create
│   ├── sdlc-status/SKILL.md              # helper: read-only board/resume report
│   ├── sdlc-escalate/SKILL.md            # helper: ESCALATION.md + blocking report
│   └── sdlc-merge/SKILL.md               # helper: merge gate (CI green + QA PASS → merge, set done)
├── night-shift.json                     # night shift config (caps, merge strategy, CI wait)
└── templates/story.md

PROGRESS/                               # project progress tracker (committed)
├── README.md                          # story-key format, layout, state machine
├── INDEX.md                           # story board (generated by tools/StoryBoard)
├── knowledge/                         # append-only shared learnings
├── shared/                            # shared data artifacts
├── playtests/                         # milestone playtest audits + draft VIS/UX stories
└── stories/<story-key>/               # ALL story-related files (see table below)
```

Helpers (`sdlc-commit`, `sdlc-create-pr`, `sdlc-status`, `sdlc-escalate`) are
step-independent. Escalation is centralized: **only the orchestrator escalates** —
steps return `NEEDS_HUMAN`/`BLOCKED` reports upward, and the orchestrator runs
`sdlc-escalate` for any uncertain case (doubled REVISE gates, doc contradictions,
scope ambiguity, missing auth).

## Lanes

- **Full lane** (default): steps 1–7 with the dedicated agents above.
- **Fast lane**: for small, low-risk stories — data-only JSON tweaks, docs,
  workflow/meta tooling, or ≤2 source files with obvious test coverage; no
  gameplay-rule changes, no new sim systems, no GDD number/schema changes.
  The orchestrator proposes it at intake and the user confirms; `lane: fast` is
  recorded in the story frontmatter. Pipeline: intake → one implement dispatch
  (test-first if behavior changes, writes `impl-report.md`) → step 7
  review/commit/PR. Steps 1–4 and 6a–6b are skipped; the headless smoke gate
  (in steps 5 and 7) is the only QA. If scope grows beyond the criteria,
  the implementer reports `BLOCKED` and the story is promoted to the full lane.
  Eligibility is decided by the mechanical table in WP-6 (SDLC-IMPROVEMENTS-PLAN),
  recorded as `lane-rationale:` in the story frontmatter.
- **Hotfix lane** (post-merge polish, decided 2026-12-20 — WP-7): direct-to-main
  commits allowed **after a story's PR merged** for: view/bug fixes to the
  just-shipped story, docs, and knowledge. Constraints: conventional commit
  messages, no new features, no sim-rule changes, knowledge entry appended when
  a learning is made, `PROGRESS/INDEX.md` untouched. The six M0-003 post-merge
  commits (`b651fac`…`5722790`) are retroactively accepted under this lane.

## Surface gating (`surface:` frontmatter)

Pure-sim stories pay nothing for the view/UX wiring (context-economy rule from
`notices/workflow_issues.md`). At intake the orchestrator classifies each story
**mechanically** and records `surface: sim-only | view-ux` in `story.md`
frontmatter + `pipeline.json`:

- `view-ux` iff the story key starts with `VIS-`/`UX-` **or** its ACs touch
  `src/Bloomfall.Game/**`, `res/**` (sprites/ui/shaders/themes), or `tools/`
  asset scripts; otherwise `sim-only`. Mislabels surface at step 1b/2 and the
  orchestrator relabels.
- `view-ux` stories add: **step 1b** (`sdlc-ux-designer` → `ux-spec.md` +
  visual digest appended to `brief.md`), an **ART worker** per asset/shader/
  theme cycle in step 5 (`sdlc-tech-artist`), golden 1152×648 evidence PNGs in
  step 6b, **step 6c** (`sdlc-visual-critic` → `visual-evaluation.md`), and
  before/after PNG links in the step-7 PR body. `view-ux` stories always run
  the full lane (fast lane is sim-only).
- `sim-only` stories run the unchanged pipeline: no 1b, no ART worker, no 6c.
- **`VISUAL_UX_BIBLE.md`** (repo root) is the pinned visual source of truth —
  camera/projection math, palettes, z-layers, freeze rules, Godot gotchas.
  Step 1 quotes ~15 relevant lines into `brief.md`; downstream agents never
  re-investigate the art corpus.
- **Milestone playtests** (`sdlc-playtester`, skill `sdlc-playtest`) run at
  milestone boundaries or on demand — not per story — and draft `VIS-*`/`UX-*`
  backlog stories under `PROGRESS/playtests/drafts/` for human approval.

## Knowledge read-back

`PROGRESS/knowledge/` is append-only (dated entries per `PROGRESS/knowledge/README.md`;
entries carry optional `systems:` tags matching touchpoint folders). The
orchestrator filters it by the story's touchpoints at dispatch time and passes
only matching entries to each step's prompt (the step-1 `brief.md` already
contains them); each step may also read the directory (and `PROGRESS/shared/`)
directly, but grep-first — never read the whole corpus. When a story finishes
(done or escalated), reusable learnings are appended with their `systems:` tags.

Per-story artifacts land in `PROGRESS/stories/<story-key>/`:

| File | Produced by | Purpose |
|------|-------------|---------|
| `story.md` | orchestrator (intake) | verbatim user story + frontmatter tracker |
| `story-plan.md` | step 1 | acceptance criteria, scope, risks |
| `brief.md` | step 1 | distilled context for all later steps (see Resume protocol) |
| `ux-spec.md` | step 1b (view-ux) | readability budget, input affordances, motion/freeze envelopes, art-direction pins |
| `story-evaluation.md` | step 2 | gate verdict |
| `impl-plan.md` | step 3 | TDD cycles |
| `impl-plan-evaluation.md` | step 4 | gate verdict |
| `impl-report.md` | step 5 | red/green evidence, files changed |
| `test-plan.md` | step 6a | manual QA test cases (mechanical pass criteria) |
| `test-report.md` | step 6b | per-case PASS/FAIL + evidence links |
| `bugs/BUG-NN.md` | step 6b | bug reports (only when QA finds failures) |
| `visual-evaluation.md` | step 6c (view-ux) | art-direction/squint/UI-craft gate verdict |
| `review.md` | step 7 | findings, commit SHA, PR URL, escalation |
| `worklog.md` | every step (append-only) | resume state: done / position / next / gotchas |
| `pipeline.json` | orchestrator | step manifest: status, verdict, subject-revision, loops |

Manual QA evidence lives in `PROGRESS/shared/<story-key>/evidence/`
(`TC-NN.log`, `TC-NN.state.json`, `TC-NN.before.png`, …), linked from
`test-report.md`.

## Resume protocol (context economy)

Agents run in fresh contexts and get compacted mid-run; compaction summaries
preserve the objective but **not working state**. Three disk artifacts carry
that state so a resumed run never re-derives it:

1. **`brief.md`** (step 1, planner) — the story's distilled context: the GDD
   § excerpts and ARCHITECTURE constraints it actually touches, relevant
   `CONSISTENCY_AUDIT.md` resolutions, knowledge entries filtered by
   `systems:` tags, the numbered ACs, the touchpoint file list, and the
   verification commands. Every later step reads `brief.md` **first** and
   consults the full corpus (GDD, ARCHITECTURE, knowledge) only by grep or
   targeted read when the brief doesn't answer the question. Reading whole
   repo docs per step is the single biggest context tax in this pipeline.
2. **`worklog.md`** (every step, append-only) — resume state. Each producing
   agent appends one terse entry after each meaningful unit (TDD cycle, QA
   case, gate verdict, commit):

   ```markdown
   ## <YYYY-MM-DD HH:MM> — step <n> (<role>)
   - done: <what this run completed>
   - position: <if interrupted mid-work: file / cycle / test case>
   - next: <the single next action for a resumed run>
   - gotchas: <one line each; omit if none>
   ```

   A (re-)dispatched agent's **first action** is to read `worklog.md` if it
   exists and continue from its last `next:` line — not re-read artifacts it
   marks consumed, not redo completed work.
3. **`pipeline.json`** (orchestrator) — the step manifest (status, verdict,
   recorded `subject-revision`, loop count per step, plus branch/HEAD/PR).
   After each step's artifact passes verification the orchestrator updates it;
   on any resume (interrupted session, compaction, night-shift re-dispatch)
   the resume point is simply **the first step not `done`**.

Dispatch prompts carry a resume header telling the sub-agent to read
`worklog.md` + `brief.md` first. Night reports are appended incrementally
after each story (`.opencode/agents/sdlc-night-shift.md`), so a foreman
compaction loses at most the story in flight.

## Progress tracking (in-repo)

**Story key format** (see `PROGRESS/README.md`): `<milestone>-<NNN>-<slug>`, e.g.
`M3-004-tickclock-night-phase` — milestone `M0`–`M7` or `BACKLOG`, zero-padded
sequence within the milestone (assigned by the orchestrator at intake), kebab-case slug.

`story.md` carries frontmatter: `story-key`, `state`
(`todo` → `new` → `in progress` → `code review` → `in test` → `done`; `blocked`
is a side-state set while a story is escalated), `lane` (`full` or `fast`, see
Lanes below), `surface` (`sim-only` or `view-ux`, see Surface gating below),
`depends-on` (story keys that must be `done` first), and optional
`branch:`/`pr:` links. **State transitions run only via `storyboard set` and only
by the orchestrator** (`dotnet run --project tools/StoryBoard -- set <key> <state>
[--branch <branch>] [--pr <pr>]`) — it updates the story frontmatter and
regenerates `PROGRESS/INDEX.md` in one step. `PROGRESS/INDEX.md` is **generated**
("Generated by tools/StoryBoard — do not edit" header), not hand-mirrored; never
edit it by hand, and no other step writes `state`. `done` is set only after the
PR merge is confirmed — by the human in daytime, or by the night-shift merge
gate (`gh pr view` shows merged). Step 1 flags unsatisfied dependencies; the
orchestrator resolves ordering at intake. Reusable learnings are appended to
`PROGRESS/knowledge/` when a story finishes; shared data lives in `PROGRESS/shared/`.

## Verdict contract

Every sub-agent's **final reply line** must be exactly:

| Step | Final line |
|------|-----------|
| 1 plan story | `VERDICT: DONE — PROGRESS/stories/<key>/story-plan.md` or `VERDICT: BLOCKED — <reason>` |
| 1b UX spec (view-ux) | `VERDICT: DONE — PROGRESS/stories/<key>/ux-spec.md` or `VERDICT: BLOCKED — <reason>` |
| 2 evaluate story | `VERDICT: APPROVED — <path>/story-evaluation.md` or `VERDICT: REVISE — <same>` |
| 3 impl plan | `VERDICT: DONE — PROGRESS/stories/<key>/impl-plan.md` or `VERDICT: BLOCKED — <reason>` |
| 4 evaluate plan | `VERDICT: APPROVED — <path>/impl-plan-evaluation.md` or `VERDICT: REVISE — <same>` |
| 5 implement | `VERDICT: DONE — PROGRESS/stories/<key>/impl-report.md` or `VERDICT: BLOCKED — <reason>` |
| 5 cycle RED (split) | `CYCLE: RED — <test file>` or `CYCLE: BLOCKED — <reason>` |
| 5 cycle GREEN (split) | `CYCLE: GREEN — <suite summary>` or `CYCLE: BLOCKED — <reason>` |
| 5 cycle ART (split, view-ux) | `CYCLE: GREEN — <asset/suite summary>` or `CYCLE: BLOCKED — <reason>` |
| 5 cycle finish (split) | `CYCLE: FINISH — <impl-report.md path>` or `CYCLE: BLOCKED — <reason>` |
| 6a test plan | `VERDICT: DONE — PROGRESS/stories/<key>/test-plan.md` or `VERDICT: BLOCKED — <reason>` |
| 6b manual test | `VERDICT: PASS — PROGRESS/stories/<key>/test-report.md` or `VERDICT: FAIL — <n> bugs (see test-report.md)` or `VERDICT: BLOCKED — <reason>` |
| 6c visual gate (view-ux) | `VERDICT: APPROVED — <path>/visual-evaluation.md`, `VERDICT: REVISE — <same>`, or `VERDICT: NEEDS_HUMAN — <reason>` |
| 7 review | `VERDICT: APPROVED — <path>/review.md` or `VERDICT: NEEDS_HUMAN — <reason>` (+ `PR: <url>` line if created) |
| playtest audit | `VERDICT: DONE — PROGRESS/playtests/<milestone>-playtest.md` or `VERDICT: BLOCKED — <reason>` |
| commit helper | `VERDICT: DONE — <sha> on <branch>` or `VERDICT: BLOCKED — <reason>` |
| create-pr helper | `VERDICT: DONE — <pr-url>` or `VERDICT: NEEDS_HUMAN — <reason>` |
| status helper | `VERDICT: DONE — <n> stories (<done> done, <blocked> blocked)` |
| escalate helper | `VERDICT: ESCALATED — <key>` or `VERDICT: RESUMED — resuming at step <n>` |

**Orchestrator verification:** before acting on a verdict, confirm the artifact
exists and its `## Verdict:` line matches the reply's `VERDICT:` line. Mismatch or
missing artifact → re-dispatch the step once, then escalate. Trust artifacts,
not replies.

## Gates & escalation

- Steps 2 and 4 are gates: `APPROVED` proceeds, `REVISE` re-dispatches the producing
  step (max 2 loops per gate), then escalates to the human.
- Step 5 split mode (full lane, ≥4 cycles): `sdlc-implement-orchestrator` runs the
  cycle loop — a `CYCLE: BLOCKED` from GREEN whose reason is the test re-dispatches
  the RED worker (max 2 ping-pongs per cycle), then returns `VERDICT: BLOCKED`
  upward; the step-5 verdict contract and `impl-report.md` are unchanged.
- Step 6b is a QA verdict: `PASS` proceeds to step 7 (view-ux: to step 6c);
  `FAIL` re-dispatches step 5 (implement) with the `bugs/BUG-NN.md` reports
  appended to the prompt — same max-2-loops-then-escalate rule as the plan
  gates. Unfixable bugs → `NEEDS_HUMAN` → escalate.
- Step 6c (view-ux only) is a visual gate: `APPROVED` proceeds to step 7;
  `REVISE` re-dispatches step 5 with the numbered **Defects for step 5** list
  from `visual-evaluation.md` appended to the prompt (same max-2-loops rule);
  `NEEDS_HUMAN` is for subjective taste calls the spec/GDD/bible can't ground —
  in night shift it lands in the morning report instead of burning loops.
  Missing/incomplete evidence PNGs → `REVISE` with an "evidence gap" defect
  (step 6b re-run), never APPROVED by assumption.
- Step 7 escalates (`NEEDS_HUMAN`) on unfixable blockers, missing `gh`/auth/remote,
  or any conflict with AGENTS.md hard boundaries.
- Escalated stories get `state: blocked` via `storyboard set` (INDEX row updates
  with the blocked step number); the orchestrator restores the pre-escalation
  state when the human answers.
- Step 7 only opens a PR. In daytime a human reviews and merges; in night shift
  the `sdlc-night-shift` foreman merges via the `sdlc-merge` gate (CI green +
  review APPROVED + QA PASS → merge commit, branch deleted).
- CI (`.github/workflows/ci.yml`) builds the solution and runs all three test
  suites (Sim, Game, Tool), verifies `data/` ↔ `res/data` sync, and boots the
  game headless on every PR — the neutral verifier for AI-authored code.
  Step 7 records `gh pr checks` status best-effort; awaiting CI is the `in test`
  state.

## Known skeleton gaps (for next iterations)

- Story-key numbering (scanning `PROGRESS/stories/` for the next free `NNN`) and
  branch-base handling are conventions, not enforced tooling.
- No parallel-story support (worktrees) yet — stories run one at a time.
- No smoke story / dogfood run has exercised the full pipeline end-to-end yet
  (BACKLOG-001/002 were run manually outside the orchestrator).
- PR description lacks a standard "manual checks for the reviewer" section —
  step 7 must at minimum link `test-report.md` and its evidence dir.
- Manual QA cases run on current tooling (headless log greps, pure-core probes);
  the scripted QA harness (`--qa-script`, `--qa-screenshot`, state dump) is
  tracked as BACKLOG-005 — **pulled forward 2026-12-26**: it is the prerequisite
  for deterministic golden-frame evidence (step 6b), the visual gate (step 6c),
  and playtester audits; schedule it before M4-003 / VIS-004.
