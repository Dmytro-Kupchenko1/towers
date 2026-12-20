---
name: SDLC Helper - Commit
description: Helper skill. Stage story-related changes and create a conventional commit on the story branch. Usable by any SDLC step or the orchestrator at any time.
---

# Helper: Commit

Commit the current work on branch `sdlc/<story-key>` cleanly. Do not push (use
`sdlc-create-pr` for that).

## Process

1. Verify you are on the intended story branch: `git branch --show-current`.
   If not on `sdlc/<story-key>`, stop and report.
2. `git status --short` and `git diff --stat`. Stage **only** files related to the
   story (code, tests, `data/`, story artifacts under `PROGRESS/stories/<story-key>/`).
   Never stage `.godot/`, editor caches, or unrelated dirty files.
3. Sanity check before committing: if `data/` changed, note that `tools/SyncData`
   must run before any Godot export build (do not run the export yourself).
4. Commit with one conventional message:
   - `feat(<scope>): <summary> (<story-key>)` for new behavior
   - `fix(<scope>): <summary> (<story-key>)` for fixes
   - `chore(<scope>): <summary> (<story-key>)` for tooling/data-only changes
5. Report: branch, staged files, commit SHA (`git rev-parse HEAD`), message.

## Rules

- One logical change per commit; if the work splits cleanly, make multiple commits.
- Never `git add -A` blindly; never commit secrets or `.env` files.
- If pre-commit checks fail (build/tests), fix or report — do not commit broken code.

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — <sha> on <branch>`
- `VERDICT: BLOCKED — <reason>`
