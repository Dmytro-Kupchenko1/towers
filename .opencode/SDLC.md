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
to a `general` sub-agent. You can also run a single step manually by telling any agent:

```text
Load skill sdlc-plan-story and run it for story-key <key>.
```

## Pipeline & artifacts

```
.opencode/                              # workflow definitions
├── agents/sdlc-orchestrator.md        # primary agent: dispatch + gates + escalation
├── skills/
│   ├── sdlc-plan-story/SKILL.md          # 1. story.md        → story-plan.md
│   ├── sdlc-evaluate-story/SKILL.md      # 2. gate:           → story-evaluation.md (APPROVED/REVISE)
│   ├── sdlc-plan-implementation/SKILL.md # 3. TDD plan:       → impl-plan.md
│   ├── sdlc-evaluate-plan/SKILL.md       # 4. gate:           → impl-plan-evaluation.md
│   ├── sdlc-implement/SKILL.md           # 5. implement TDD:  → code + impl-report.md
│   ├── sdlc-review/SKILL.md              # 6. review/commit/PR → review.md + PR
│   ├── sdlc-commit/SKILL.md              # helper: stage + conventional commit
│   ├── sdlc-create-pr/SKILL.md           # helper: push + gh pr create
│   └── sdlc-escalate/SKILL.md            # helper: ESCALATION.md + blocking report
└── templates/story.md

PROGRESS/                               # project progress tracker (committed)
├── README.md                          # story-key format, layout, state machine
├── INDEX.md                           # story board (mirrors story.md states)
├── knowledge/                         # append-only shared learnings
├── shared/                            # shared data artifacts
└── stories/<story-key>/               # ALL story-related files (see table below)
```

Helpers (`sdlc-commit`, `sdlc-create-pr`, `sdlc-escalate`) are step-independent.
Escalation is centralized: **only the orchestrator escalates** — steps return
`NEEDS_HUMAN`/`BLOCKED` reports upward, and the orchestrator runs `sdlc-escalate`
for any uncertain case (doubled REVISE gates, doc contradictions, scope ambiguity,
missing auth).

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
(`todo` → `new` → `in progress` → `code review` → `in test` → `done`), and
`depends-on` (story keys that must be `done` first). Only the orchestrator writes
`state` and mirrors it into `PROGRESS/INDEX.md`; `done` is set only after the human
confirms the PR merge. Step 1 flags unsatisfied dependencies; the orchestrator
resolves ordering at intake. Reusable learnings are appended to
`PROGRESS/knowledge/` when a story finishes; shared data lives in `PROGRESS/shared/`.

## Gates & escalation

- Steps 2 and 4 are gates: `APPROVED` proceeds, `REVISE` re-dispatches the producing
  step (max 2 loops per gate), then escalates to the human.
- Step 6 escalates (`NEEDS_HUMAN`) on unfixable blockers, missing `gh`/auth, or any
  conflict with AGENTS.md hard boundaries.
- Nothing is merged: step 6 only opens a PR; a human reviews and merges.

## Known skeleton gaps (for next iterations)

- No persistent queue/resume: an interrupted run must be restarted manually from
  artifacts; no `status` command yet.
- No per-step agent files (all steps reuse built-in `general`); dedicated step agents
  with tailored permissions (e.g. read-only evaluators) are a planned improvement.
- No CI hook: step 6 re-runs build/tests locally but doesn't wait for PR checks.
- Story-key numbering (scanning `PROGRESS/stories/` for the next free `NNN`) and
  branch-base handling are conventions, not enforced tooling.
