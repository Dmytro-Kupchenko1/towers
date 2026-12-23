---
name: SDLC 1 - Plan Story
description: Turn a raw user story into a structured story plan (acceptance criteria, scope, dependencies, risks). SDLC step 1, run by an isolated sub-agent.
---

# Step 1: Plan Story (user story → story plan)

You are an isolated SDLC sub-agent. Work only inside `PROGRESS/stories/<story-key>/`.

## Inputs / outputs

- Read: `story.md` in the story directory (the raw user story); if
  `worklog.md` exists (re-dispatch after compaction/interruption), read it first
  and continue from its last `next:` line. Grep `PROGRESS/knowledge/` for
  entries whose `systems:` tags match the story's touchpoints — never read the
  whole corpus; the orchestrator may pass filtered excerpts.
- Write: `story-plan.md` and `brief.md` in the same directory; append to
  `worklog.md`. Do not modify any other files.

## Process

1. Read `story.md` — including its frontmatter (`story-key`, `state`, `depends-on`).
   Then gather context **economically**: `BLOOMFALL_GDD.md` and `ARCHITECTURE.md`
   are large — grep for the story's systems/sections (e.g. `grep -n "§" BLOOMFALL_GDD.md`,
   section headers, system names) and read only the matching excerpts plus the
   ARCHITECTURE sections it actually touches (§2 layout, §3 sim contracts as
   relevant). Check `CONSISTENCY_AUDIT.md` only if a known contradiction is
   relevant. `AGENTS.md` is short — read it.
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

5. Write `brief.md` — the story's distilled context for every later step, so
   they never re-read the corpus. Exactly these sections:

```markdown
# Brief: <story-key>
## Story                (one-paragraph restatement + link to story.md)
## Acceptance criteria  (the numbered ACs, verbatim from story-plan.md)
## GDD excerpts         (the exact § text/numbers this story touches, quoted,
                         with § refs — later steps must not re-open the GDD)
## Architecture constraints (relevant ARCHITECTURE §/rules, quoted)
## Consistency notes    (relevant CONSISTENCY_AUDIT.md resolutions, or "none")
## Knowledge            (filtered PROGRESS/knowledge/ entries matching the
                         touchpoints' systems: tags, headers + one-line gist)
## Touchpoints          (file/folder list with one-line purpose each)
## Verification commands (exact commands later steps must run)
```

Keep `brief.md` under ~150 lines — distill, don't paste whole documents.

6. Append a `worklog.md` entry (see `.opencode/SDLC.md` Resume protocol):
   `done: story-plan.md + brief.md written`, `next: step 2 (evaluate story plan)`.

## Rules

- Acceptance criteria must be verifiable by `dotnet test` or explicit manual check.
- Game numbers must trace to `data/` JSON or the GDD — never invent numbers.
- Respect hard boundaries: no Godot API in `Bloomfall.Sim`; numbers live in `data/`.

## Provenance header (AC 5)

`story-plan.md` must start with a provenance header block, as its first lines,
delimited by `---`, with keys `story-key`, `step`, `subject`, `subject-revision`,
and `produced-at`:

```markdown
---
story-key: <key>
step: 1
subject: PROGRESS/stories/<story-key>/story.md
subject-revision: <git rev-parse --short HEAD> + <sha256 of story.md, first 8 hex>
produced-at: <YYYY-MM-DD HH:MM>
---
```

**Subject convention:** `subject` = the pipeline artifact(s) the step consumes
and transforms, in pipeline order, joined `" + "`; `subject-revision` = one
short HEAD sha, then one first-8-hex sha256 per subject in the same order, all
joined by ` + `. Single subject: `subject-revision: <head> + <hash>`. Two
subjects: `subject-revision: <head> + <hash-of-first> + <hash-of-second>`.

**Supply rule:** the orchestrator computes HEAD sha + each subject's hash at
dispatch time (`git rev-parse --short HEAD`, `shasum -a 256 <file> | cut -c1-8`)
and passes them in the dispatch prompt; read-only evaluators copy them
verbatim; producing sub-agents may re-verify but copy the dispatch-time values.

**This step's row (AC 5 table):** step 1 `story-plan.md` ← `story.md`
(`produced-at`).

The header is the artifact's first lines; the orchestrator verifies it at
every dispatch (mismatch or missing header → stale → re-dispatch).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/story-plan.md`
- `VERDICT: BLOCKED — <reason>`

The orchestrator verifies the artifact exists before proceeding — write it first.
