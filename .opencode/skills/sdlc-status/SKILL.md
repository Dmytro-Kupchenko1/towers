---
name: SDLC Helper - Status
description: Read-only pipeline status. Scans PROGRESS/stories/*/story.md frontmatter, reports each story's state, pipeline position, and resume point. Usable by the orchestrator or any agent at any time.
---

# Helper: Status (read-only)

Report the state of all stories. Make no writes anywhere.

## Process

1. Enumerate `PROGRESS/stories/*/story.md` (ignore `.gitkeep` and non-story
   directories). If none exist, report an empty board.
2. For each story, read the frontmatter: `story-key`, `state`, `depends-on`.
   Validate the key against `^(M[0-7]|BACKLOG)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$`
   (see `PROGRESS/README.md`); flag invalid keys.
3. Determine pipeline position from which artifacts exist, in order:
   `story.md` → `story-plan.md` → `story-evaluation.md` (verdict?) →
   `impl-plan.md` → `impl-plan-evaluation.md` (verdict?) → `impl-report.md` →
   `review.md`. `ESCALATION.md` present means the story is blocked/escalated.
4. Cross-check `PROGRESS/INDEX.md` rows against frontmatter states; report any
   drift (a story missing from INDEX, or a state mismatch).
5. Check `depends-on`: list any dependency whose story is not `state: done`.

## Output

```
STATUS — <n> stories (<done> done, <blocked> blocked, <in flight> in flight)

| key | state | last artifact | next step / resume action |
|-----|-------|---------------|---------------------------|
```

For every story not `done`, state the concrete resume action, e.g.
"M3-004: state 'in progress', last artifact impl-plan-evaluation.md (APPROVED)
→ dispatch step 5 (`sdlc-implement`)".

## Final line (verdict contract)

`VERDICT: DONE — <n> stories (<done> done, <blocked> blocked)`