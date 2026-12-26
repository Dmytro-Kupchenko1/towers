---
name: SDLC Helper - Create PR
description: Helper skill. Push the story branch and open a GitHub PR with the standard SDLC description. Usable by any SDLC step or the orchestrator at any time.
---

# Helper: Create PR

Push `sdlc/<story-key>` and open a PR. Never merge; a human reviews and merges.

## Process

1. Confirm the branch exists, has commits, and is pushed-clean state:
   `git status` should be clean (or only ignore-able files dirty). If uncommitted
   story work remains, run the `sdlc-commit` helper first.
2. Push: `git push -u origin sdlc/<story-key>`.
3. Check for an existing PR first (`gh pr view`); if one exists, update it instead
   of creating a duplicate.
4. Create the PR with `gh pr create` using this description template:

```markdown
## Story
<story-key> — one-line story summary (from PROGRESS/stories/<story-key>/story.md)

## Acceptance criteria
- [ ] <criterion 1>
- [ ] <criterion 2>

## Verification
- Build: dotnet build BLOOMFALL.sln — <result>
- Tests: dotnet test tests/Bloomfall.Sim.Tests — <result>

## Visual evidence (view-ux stories only — omit for sim-only)
- Golden frames: <links to PROGRESS/shared/<story-key>/evidence/golden-*.png
  (before/after where the story changed a shipped state) — 10-second human review>
- Visual gate: <visual-evaluation.md verdict: APPROVED/REVISE>

## Deviations from plan
<any, or "none">

## Artifacts
PROGRESS/stories/<story-key>/ (plan, evaluations, impl report, review)
```

5. Report: PR URL, or the exact failure if creation failed.

## Rules

- If `gh` is missing/unauthenticated, no remote is configured, or push is rejected,
  keep the local commits and end with `VERDICT: NEEDS_HUMAN — <reason>` (the
  orchestrator should then run `sdlc-escalate`).
- Base branch = the repo's default branch; never open a PR against another feature branch.

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — <pr-url>`
- `VERDICT: NEEDS_HUMAN — <reason>`
