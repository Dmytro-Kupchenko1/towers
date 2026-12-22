---
name: SDLC Helper - Merge Gate
description: Helper skill. Wait for a story PR's CI to go green, merge it (merge commit, delete branch), sync main, and set the story state to done. Used by sdlc-night-shift; runnable manually for any story.
---

# Helper: Merge Gate

Merge a story's PR on the user's behalf — mechanically, no judgment beyond the
gates below. One PR per invocation.

## Inputs

- Story key; PR URL (or find it: `gh pr list --head sdlc/<story-key> --state open
  --json url,number`).
- Config: `.opencode/night-shift.json` — `mergeStrategy` (default `merge` =
  merge commit, matching repo history), `ciWaitMinutes` (default 30).

## Preconditions (all must hold, else SKIPPED)

1. `PROGRESS/stories/<story-key>/review.md` exists and its `## Verdict:` line is
   `APPROVED`.
2. Manual QA passed: `PROGRESS/stories/<story-key>/test-report.md` exists and its
   `## Verdict:` line is `PASS` — except for `lane: fast` stories, which skip QA
   (note the lane in the merge record).
3. No `PROGRESS/stories/<story-key>/ESCALATION.md`.
4. `gh pr view <url> --json state,mergeable` reports `OPEN` and `MERGEABLE`
   (branch not behind main).

## Process

1. **Watch CI.** From the repo root, bounded by the configured wait:

   ```bash
   timeout $(( $(jq -r .ciWaitMinutes .opencode/night-shift.json) * 60 )) \
     gh pr checks <pr-url> --watch --interval 30
   ```

   Exit 0 with all checks passed → continue. Any failure, or the timeout kill →
   `VERDICT: SKIPPED — <reason>` (leave the PR open; the story stays `in test`
   and is listed in the morning report).
2. **Re-check** `mergeable == MERGEABLE` immediately before merging (a merge on
   main may have landed while CI ran).
3. **Merge:** `gh pr merge <pr-url> --<mergeStrategy> --delete-branch`.
4. **Verify the merge actually happened:**
   `gh pr view <pr-url> --json state,mergedAt,mergeCommit` → `MERGED`; record
   the merge commit SHA.
5. **Sync main** (repo root; working tree must be clean first —
   `git status --porcelain` empty): `git checkout main && git pull --ff-only`.
6. **Update the board:**
   `dotnet run --project tools/StoryBoard -- set <story-key> done`.

## Rules

- Never merge on red CI, a CI timeout, BLOCKER/MAJOR review findings, a FAIL or
  missing (non-fast-lane) `test-report.md`, or an open escalation.
- Never force-merge, never rewrite main history, never touch other PRs.
- If `gh` is missing/unauthenticated or the push/merge is rejected: keep state
  as-is and return `NEEDS_HUMAN` with the exact error.

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: MERGED — <pr-url> (<merge-commit-sha>)`
- `VERDICT: SKIPPED — <reason>`
- `VERDICT: NEEDS_HUMAN — <reason>`