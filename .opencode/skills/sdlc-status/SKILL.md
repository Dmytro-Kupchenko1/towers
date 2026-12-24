---
name: SDLC Helper - Status
description: Read-only pipeline status. Runs `dotnet run --project tools/StoryBoard -- report` (tools/StoryBoard scans PROGRESS/stories/*/story.md frontmatter) and formats its output: story states, pipeline position, resume points, INDEX drift, unsatisfied dependencies, stale knowledge. Usable by the orchestrator or any agent at any time.
---

# Helper: Status (read-only)

Report the state of all stories. Make no writes anywhere.

## Process

1. Run the board tool from the repo root:

   ```bash
   dotnet run --project tools/StoryBoard -- report
   ```

   It is read-only: it scans `PROGRESS/stories/*/story.md` frontmatter, parses
   `PROGRESS/INDEX.md`, and prints everything below. Exit 0 = success.
   If no stories exist, it reports an empty board.

2. The tool's output already carries every section this skill needs — relay it
   (verbatim or lightly reformatted), do not re-derive anything by hand:

   - `STATUS — <n> stories (<done> done, <blocked> blocked, <in flight> in flight)`
     summary line.
   - Resume table: `| key | state | last artifact | next step / resume action |` —
     pipeline position is the last existing artifact in order
     `story.md → story-plan.md → story-evaluation.md → impl-plan.md →
     impl-plan-evaluation.md → impl-report.md → test-plan.md → test-report.md →
     review.md`; `ESCALATION.md`
     present means the story is blocked/escalated. Every non-`done` story gets a
     concrete resume action, e.g. "M3-004: state 'in progress', last artifact
     impl-plan-evaluation.md (APPROVED) → dispatch step 5 (`sdlc-implement`
     orchestrator, or `sdlc-implement-cycle` solo for fast lane / ≤3 cycles)".
   - `INDEX DRIFT:` — stories missing from INDEX or state mismatches between
     INDEX rows and frontmatter (none expected after `storyboard set`/`regen`).
   - `UNSATISFIED DEPENDENCIES:` — any `depends-on` story not `state: done`.
   - `STALE KNOWLEDGE: <n>` — `## ` sections in `PROGRESS/knowledge/*.md`
     (README.md excluded) lacking `verified-on:`; check those entries before
     relying on them.

3. Key validation is handled by the tool (keys must match
   `^(M[0-7]|BACKLOG)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$`, see `PROGRESS/README.md`);
   invalid keys surface as drift/parse problems in the report.

## Output

```
STATUS — <n> stories (<done> done, <blocked> blocked, <in flight> in flight)

| key | state | last artifact | next step / resume action |
|-----|-------|---------------|---------------------------|
```

## Final line (verdict contract)

The tool prints the verdict line itself — relay it exactly:

`VERDICT: DONE — <n> stories (<done> done, <blocked> blocked)`

The orchestrator's artifact-verification logic depends on this exact format
(risk 8); do not paraphrase it.
