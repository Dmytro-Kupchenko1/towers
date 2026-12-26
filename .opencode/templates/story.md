---
story-key: <milestone>-<NNN>-<slug>   # e.g. M3-004-tickclock-night-phase; see PROGRESS/README.md
state: todo                  # todo | new | in progress | code review | in test | done | blocked
lane: full                   # full | fast (fast = see .opencode/SDLC.md Lanes; confirmed by user)
surface: sim-only            # sim-only | view-ux (see .opencode/SDLC.md Surface gating; view-ux adds steps 1b/6c + ART cycles)
depends-on: []               # story keys that must reach 'done' first, e.g. [M2-003-night-phase]
branch: —                    # optional — orchestrator sets via `storyboard set <key> <state> --branch <branch>`
pr: —                        # optional — orchestrator sets via `storyboard set <key> <state> --pr <url>`
---

# User Story: <title>

## Story

As a <role>, I want <capability>, so that <benefit>.

## Context

<links to GDD sections, ARCHITECTURE refs, screenshots, prior decisions>

## Acceptance criteria (draft — refined in step 1)

- [ ] <criterion>

## Constraints / notes

- <e.g. numbers must come from data/ JSON, determinism required, milestone Mx>
