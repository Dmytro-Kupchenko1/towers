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
to a dedicated least-privilege sub-agent (`sdlc-planner`, `sdlc-evaluator`,
`sdlc-implementer`, `sdlc-reviewer`; falls back to `general` if unavailable). You can
also run a single step manually by telling any agent:

```text
Load skill sdlc-plan-story and run it for story-key <key>.
```

## Pipeline & artifacts

```
.opencode/                              # workflow definitions
├── agents/
│   ├── sdlc-orchestrator.md            # primary agent: dispatch + gates + escalation
│   ├── sdlc-planner.md                 # subagent: steps 1, 3 (writes only story dirs)
│   ├── sdlc-evaluator.md               # subagent: steps 2, 4 (read-only gate, no shell)
│   ├── sdlc-implementer.md             # subagent: step 5 (full code/shell)
│   └── sdlc-reviewer.md                # subagent: step 6 (full code/shell + git/gh)
├── skills/
│   ├── sdlc-plan-story/SKILL.md          # 1. story.md        → story-plan.md
│   ├── sdlc-evaluate-story/SKILL.md      # 2. gate:           → story-evaluation.md (APPROVED/REVISE)
│   ├── sdlc-plan-implementation/SKILL.md # 3. TDD plan:       → impl-plan.md
│   ├── sdlc-evaluate-plan/SKILL.md       # 4. gate:           → impl-plan-evaluation.md
│   ├── sdlc-implement/SKILL.md           # 5. implement TDD:  → code + impl-report.md
│   ├── sdlc-review/SKILL.md              # 6. review/commit/PR → review.md + PR
│   ├── sdlc-commit/SKILL.md              # helper: stage + conventional commit
│   ├── sdlc-create-pr/SKILL.md           # helper: push + gh pr create
│   ├── sdlc-status/SKILL.md              # helper: read-only board/resume report
│   └── sdlc-escalate/SKILL.md            # helper: ESCALATION.md + blocking report
└── templates/story.md

PROGRESS/                               # project progress tracker (committed)
├── README.md                          # story-key format, layout, state machine
├── INDEX.md                           # story board (mirrors story.md states)
├── knowledge/                         # append-only shared learnings
├── shared/                            # shared data artifacts
└── stories/<story-key>/               # ALL story-related files (see table below)
```

Helpers (`sdlc-commit`, `sdlc-create-pr`, `sdlc-status`, `sdlc-escalate`) are
step-independent. Escalation is centralized: **only the orchestrator escalates** —
steps return `NEEDS_HUMAN`/`BLOCKED` reports upward, and the orchestrator runs
`sdlc-escalate` for any uncertain case (doubled REVISE gates, doc contradictions,
scope ambiguity, missing auth).

## Lanes

- **Full lane** (default): steps 1–6 with the dedicated agents above.
- **Fast lane**: for small, low-risk stories — data-only JSON tweaks, docs,
  workflow/meta tooling, or ≤2 source files with obvious test coverage; no
  gameplay-rule changes, no new sim systems, no GDD number/schema changes.
  The orchestrator proposes it at intake and the user confirms; `lane: fast` is
  recorded in the story frontmatter. Pipeline: intake → one implement dispatch
  (test-first if behavior changes, writes `impl-report.md`) → step 6
  review/commit/PR. Steps 1–4 are skipped. If scope grows beyond the criteria,
  the implementer reports `BLOCKED` and the story is promoted to the full lane.
  Eligibility is decided by the mechanical table in WP-6 (SDLC-IMPROVEMENTS-PLAN),
  recorded as `lane-rationale:` in the story frontmatter.
- **Hotfix lane** (post-merge polish, decided 2026-12-20 — WP-7): direct-to-main
  commits allowed **after a story's PR merged** for: view/bug fixes to the
  just-shipped story, docs, and knowledge. Constraints: conventional commit
  messages, no new features, no sim-rule changes, knowledge entry appended when
  a learning is made, `PROGRESS/INDEX.md` untouched. The six M0-003 post-merge
  commits (`b651fac`…`5722790`) are retroactively accepted under this lane.

## Knowledge read-back

`PROGRESS/knowledge/` is append-only (dated entries per `PROGRESS/knowledge/README.md`).
The orchestrator scans it at dispatch time and passes relevant entries to every
step's prompt; each step may also read it (and `PROGRESS/shared/`) directly.
When a story finishes (done or escalated), reusable learnings are appended.

Per-story artifacts land in `PROGRESS/stories/<story-key>/`:

| File | Produced by | Purpose |
|------|-------------|---------|
| `story.md` | orchestrator (intake) | verbatim user story + frontmatter tracker |
| `story-plan.md` | step 1 | acceptance criteria, scope, risks |
| `story-evaluation.md` | step 2 | gate verdict |
| `impl-plan.md` | step 3 | TDD cycles |
| `impl-plan-evaluation.md` | step 4 | gate verdict |
| `impl-report.md` | step 5 | red/green evidence, files changed |
| `review.md` | step 6 | findings, commit SHA, PR URL, escalation |

## Progress tracking (in-repo)

**Story key format** (see `PROGRESS/README.md`): `<milestone>-<NNN>-<slug>`, e.g.
`M3-004-tickclock-night-phase` — milestone `M0`–`M7` or `BACKLOG`, zero-padded
sequence within the milestone (assigned by the orchestrator at intake), kebab-case slug.

`story.md` carries frontmatter: `story-key`, `state`
(`todo` → `new` → `in progress` → `code review` → `in test` → `done`; `blocked`
is a side-state set while a story is escalated), `lane` (`full` or `fast`, see
Lanes below), and `depends-on` (story keys that must be `done` first). Only the
orchestrator writes `state` and mirrors it into `PROGRESS/INDEX.md`; `done` is set
only after the human confirms the PR merge. Step 1 flags unsatisfied dependencies;
the orchestrator resolves ordering at intake. Reusable learnings are appended to
`PROGRESS/knowledge/` when a story finishes; shared data lives in `PROGRESS/shared/`.

## Verdict contract

Every sub-agent's **final reply line** must be exactly:

| Step | Final line |
|------|-----------|
| 1 plan story | `VERDICT: DONE — PROGRESS/stories/<key>/story-plan.md` or `VERDICT: BLOCKED — <reason>` |
| 2 evaluate story | `VERDICT: APPROVED — <path>/story-evaluation.md` or `VERDICT: REVISE — <same>` |
| 3 impl plan | `VERDICT: DONE — PROGRESS/stories/<key>/impl-plan.md` or `VERDICT: BLOCKED — <reason>` |
| 4 evaluate plan | `VERDICT: APPROVED — <path>/impl-plan-evaluation.md` or `VERDICT: REVISE — <same>` |
| 5 implement | `VERDICT: DONE — PROGRESS/stories/<key>/impl-report.md` or `VERDICT: BLOCKED — <reason>` |
| 6 review | `VERDICT: APPROVED — <path>/review.md` or `VERDICT: NEEDS_HUMAN — <reason>` (+ `PR: <url>` line if created) |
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
- Step 6 escalates (`NEEDS_HUMAN`) on unfixable blockers, missing `gh`/auth/remote,
  or any conflict with AGENTS.md hard boundaries.
- Escalated stories get `state: blocked` (mirrored in INDEX with the blocked step
  number); the orchestrator restores the pre-escalation state when the human answers.
- Nothing is merged: step 6 only opens a PR; a human reviews and merges.
- CI (`.github/workflows/ci.yml`) builds the solution and runs the sim tests on
  every PR — the neutral verifier for AI-authored code. Step 6 records
  `gh pr checks` status best-effort; awaiting CI is the `in test` state.

## Known skeleton gaps (for next iterations)

- Story-key numbering (scanning `PROGRESS/stories/` for the next free `NNN`) and
  branch-base handling are conventions, not enforced tooling.
- No parallel-story support (worktrees) yet — stories run one at a time.
- No smoke story / dogfood run has exercised the full pipeline end-to-end yet
  (BACKLOG-001/002 were run manually outside the orchestrator).
- PR description lacks a standard "manual checks for the reviewer" section.
