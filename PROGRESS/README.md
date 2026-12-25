# PROGRESS — Project Progress Tracker

Source of truth for AI-driven SDLC progress. Committed to the repo (not gitignored).

## Story key format

`<milestone>-<NNN>-<slug>`

| Part | Rule | Example |
|------|------|---------|
| milestone | `M0`–`M7` (ARCHITECTURE §8), optionally suffixed with a letter for patch milestones (e.g. `M3a` = post-M3 repair slice), `BACKLOG` if unmapped, or `VIS` for the visual-polish slice | `M3`, `M3a`, `VIS` |
| NNN | zero-padded 3-digit sequence **within the milestone**; orchestrator assigns the next free number at intake | `004` |
| slug | kebab-case, lowercase, 3–6 words describing the story | `tickclock-night-phase` |

- Regex: `^(M[0-7][a-z]?|BACKLOG|VIS)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$`
- Full key example: `M3-004-tickclock-night-phase`
- Directory: `PROGRESS/stories/<story-key>/`
- Branch: `sdlc/<story-key>`

## Layout

```
PROGRESS/
├── README.md          # this file — conventions
├── INDEX.md           # story board: key | title | state | depends-on | branch | PR
├── knowledge/         # append-only shared knowledge (decisions, gotchas, patterns)
├── shared/            # shared data artifacts (exports, metrics, generated tables)
├── night-reports/     # night-shift morning reports (one per cycle)
└── stories/
    └── <story-key>/   # ALL story-related files live here
        ├── story.md                  # frontmatter tracker + raw story
        ├── brief.md                  # step 1 — distilled context for all later steps
        ├── story-plan.md             # step 1
        ├── story-evaluation.md       # step 2 gate
        ├── impl-plan.md              # step 3 (TDD)
        ├── impl-plan-evaluation.md   # step 4 gate
        ├── impl-report.md            # step 5
        ├── test-plan.md              # step 6a (manual QA plan; fast lane: absent)
        ├── test-report.md            # step 6b (manual QA verdict; fast lane: absent)
        ├── review.md                 # step 7
        ├── worklog.md                # append-only resume state (every step)
        ├── pipeline.json             # orchestrator step manifest (resume point)
        └── ESCALATION.md             # only when escalated
```

See `.opencode/SDLC.md` § Resume protocol for the `brief.md` / `worklog.md` /
`pipeline.json` contracts.

## State machine

`todo` → `new` → `in progress` → `code review` → `in test` → `done`

Side-state: `blocked` — set by the orchestrator while a story is escalated to the
human (INDEX row records the blocked step number). Restored to the pre-escalation
state when the human answers and the pipeline resumes.

- Written only by the orchestrator, in `story.md` frontmatter.
- `INDEX.md` mirrors the state; keep both in sync at every state change.
- `done` is set only after the PR merge is confirmed — by the human (daytime) or
  by the night-shift merge gate (`gh pr view` shows merged; see
  `.opencode/agents/sdlc-night-shift.md`).

## Knowledge & shared data

- `knowledge/` — append-only. After a story finishes (done or escalated), reusable
  learnings go here: decisions made, gotchas hit, patterns established. Format:
  dated entries with the story key reference.
- `shared/` — data artifacts that stories produce for others to consume
  (balance exports, generated tables). Stories must not duplicate data that lives here.
