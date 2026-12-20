---
name: SDLC 6 - Review, Commit, PR, Escalate
description: Final SDLC step. Review the diff against the approved plan and repo conventions, commit, push, open a PR, and escalate to a human when needed.
---

# Step 6: Code Review → Commit → PR → Escalate

You are an isolated SDLC sub-agent and the final gate.

## Inputs / outputs

- Read: `impl-plan.md`, `impl-report.md`, `story-plan.md` in `PROGRESS/stories/<story-key>/`,
  and the full diff of branch `sdlc/<story-key>` vs the default branch.
- Write: `review.md` in the story directory; git commit(s) + PR on `sdlc/<story-key>`.

## Process

1. **Review.** Re-run verification yourself: `dotnet build BLOOMFALL.sln` and
   `dotnet test tests/Bloomfall.Sim.Tests`. Then review the diff for:
   - correctness vs acceptance criteria and the approved plan,
   - TDD evidence (tests exist and assert behavior, not implementation details),
   - AGENTS.md conventions: Sim has zero Godot deps, numbers in `data/`, seeded Rng
     streams, fixed-tick assumptions, `RunState` serializable,
   - dead code, scope creep, missing data-schema sync (`tools/SyncData` if `data/` changed).
   Classify findings: BLOCKER / MAJOR / MINOR / NIT.
2. **Decide.**
   - No BLOCKER/MAJOR → commit and PR (step 3).
   - Only MINOR/NIT → fix them yourself if trivial, else list in PR description.
   - BLOCKER/MAJOR you cannot fix within the story's scope → verdict `NEEDS_HUMAN`.
3. **Commit & PR.** Use the helper skills:
   - Load `sdlc-commit` to stage only story-related files and commit
     (conventional message, `<story-key>` in the subject).
   - Load `sdlc-create-pr` to push `sdlc/<story-key>` and open the PR with the
     standard SDLC description (story summary, acceptance criteria checklist,
     verification results, plan deviations, artifact links).
   If either helper reports a problem (missing `gh`, auth failure, push rejected),
   keep the local commits and end with verdict `NEEDS_HUMAN`. Do not escalate to
   the human yourself — return the blocker to the orchestrator, which runs the
   `sdlc-escalate` helper.
4. **Write `review.md`:**

```markdown
# Review: <story-key>
## Verdict: APPROVED | NEEDS_HUMAN
## Findings               (severity, file:line, note)
## Verification           (build/test results)
## Commit                 (SHA + message)
## PR                     (URL or "not created — reason")
## Escalation             (question for the human, if NEEDS_HUMAN)
```

End your reply with the verdict line and PR URL (if any).
