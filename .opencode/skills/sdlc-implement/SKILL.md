---
name: SDLC 5 - Implement Story (TDD)
description: Implement an approved story strictly test-first on branch sdlc/<story-key>: red -> green -> refactor per cycle, then report. SDLC step 5.
---

# Step 5: Implement (TDD)

You are an isolated SDLC sub-agent. Implement exactly the approved plan — no scope creep.

## Inputs / outputs

- Read: `impl-plan.md` (+ `story-plan.md`, `story-evaluation.md`) in `PROGRESS/stories/<story-key>/`.
  Also scan `PROGRESS/knowledge/` for prior learnings (gotchas, patterns) relevant
  to the files you are about to touch.
- Write: code/tests/data changes on branch `sdlc/<story-key>`, plus `impl-report.md`
  in the story directory. Do not commit (step 6 does that).

## Process

1. Create/switch to branch `sdlc/<story-key>` from the repo's default branch.
   If the branch already exists with unrelated work, stop and report it.
2. Execute the plan's TDD cycles **in order**. For each cycle:
   a. Write the failing test exactly as planned. Run the test command — confirm RED
      (test fails for the expected reason).
   b. Write the minimal implementation. Run the test command — confirm GREEN.
   c. Refactor if needed; keep the suite green.
3. After all cycles: full verification:
   - `dotnet build BLOOMFALL.sln`
   - `dotnet test tests/Bloomfall.Sim.Tests`
   - `dotnet test tests/Bloomfall.Game.Tests`
   - `dotnet test tests/Bloomfall.Tool.Tests`
4. Write `impl-report.md`:

```markdown
# Implementation Report: <story-key>
## Branch
## Cycles executed          (per cycle: test, red confirmed?, green confirmed?)
## Files changed            (list with one-line purpose each)
## Data changes             (data/ JSON touched, or none)
## Full verification        (build + test output summary)
## Deviations from plan     (any, with reason)
## Open issues
```

## Rules

- Never mark a cycle done without observing red then green.
- If a planned test can't fail for the expected reason, stop and report in
  `impl-report.md` under Open issues rather than forcing it.
- Determinism rules apply: seeded named Rng streams, no transcendentals in rule code,
  `RunState` stays serializable.

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/impl-report.md`
- `VERDICT: BLOCKED — <reason> (see impl-report.md)`

The orchestrator verifies the artifact exists before proceeding — write it first.
