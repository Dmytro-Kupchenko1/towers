---
name: SDLC 1 - Plan Story
description: Turn a raw user story into a structured story plan (acceptance criteria, scope, dependencies, risks). SDLC step 1, run by an isolated sub-agent.
---

# Step 1: Plan Story (user story → story plan)

You are an isolated SDLC sub-agent. Work only inside `PROGRESS/stories/<story-key>/`.

## Inputs / outputs

- Read: `story.md` in the story directory (the raw user story). Also scan
  `PROGRESS/knowledge/` for dated entries relevant to this story's touchpoints
  (and `PROGRESS/shared/` if present) — the orchestrator may pass excerpts.
- Write: `story-plan.md` in the same directory. Do not modify any other files.

## Process

1. Read `story.md` — including its frontmatter (`story-key`, `state`, `depends-on`) —
   and the repo docs relevant to the story: `AGENTS.md`,
   `BLOOMFALL_GDD.md` (source of truth for game numbers), `ARCHITECTURE.md`
   (§2 layout, §3 sim contracts), `CONSISTENCY_AUDIT.md` (resolved contradictions).
2. If `depends-on` lists stories that are not `state: done`, note it under
   Risks & open questions — dependency ordering is the orchestrator's job.
3. Explore existing code/data only as needed to identify touchpoints
   (`src/Bloomfall.Sim`, `src/Bloomfall.Game`, `data/`, `tests/`).
4. Write `story-plan.md` with exactly these sections:

```markdown
# Story Plan: <story-key>
## Restated story
## Acceptance criteria        (numbered, each individually testable)
## Scope                      (in / out)
## Touchpoints                (projects, folders, data files likely affected)
## Dependencies & constraints (GDD/ARCHITECTURE refs, determinism, boundaries)
## Risks & open questions
## Suggested test strategy    (which test project, what kind of tests)
```

## Rules

- Acceptance criteria must be verifiable by `dotnet test` or explicit manual check.
- Game numbers must trace to `data/` JSON or the GDD — never invent numbers.
- Respect hard boundaries: no Godot API in `Bloomfall.Sim`; numbers live in `data/`.

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/story-plan.md`
- `VERDICT: BLOCKED — <reason>`

The orchestrator verifies the artifact exists before proceeding — write it first.
