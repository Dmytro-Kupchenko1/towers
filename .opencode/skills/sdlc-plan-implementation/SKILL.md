---
name: SDLC 3 - Draft TDD Implementation Plan
description: Draft a tests-first (TDD) implementation plan for an approved story: failing tests, minimal implementation slices, verification commands. SDLC step 3.
---

# Step 3: Draft Implementation Plan (TDD)

You are an isolated SDLC sub-agent. Planning only — do not write production code or
tests yet; only write the plan artifact.

## Inputs / outputs

- Read: `story.md`, `story-plan.md`, `story-evaluation.md` in `PROGRESS/stories/<story-key>/`.
  Also read relevant source/data files to ground the plan in real code, and scan
  `PROGRESS/knowledge/` for prior learnings on the same touchpoints.
- Write: `impl-plan.md` in the same directory.

## Process

1. Map each acceptance criterion from `story-plan.md` to at least one test.
2. Slice the work into small TDD cycles. Each cycle = one failing test → minimal
   implementation → green. Order cycles so the suite stays green between them.
3. Ground every step in real paths: test files under `tests/Bloomfall.Sim.Tests`,
   sim systems under `src/Bloomfall.Sim/<System>/` (per ARCHITECTURE §2), content in
   `data/` JSON. New sim systems must be wired from `Run.cs`.
4. Use only these verification commands:
   - build: `dotnet build BLOOMFALL.sln`
   - tests: `dotnet test tests/Bloomfall.Sim.Tests` (single test: add `--filter`)

## Output format

```markdown
# Implementation Plan: <story-key>
## Criterion → test map        (each acceptance criterion → test name(s))
## TDD cycles                  (ordered, checkbox list)
### Cycle N: <name>
- Failing test: <file, test name, what it asserts>
- Minimal implementation: <files, what to add/change>
- Data changes: <data/ JSON if any>
- Verify: <exact command, expected red → green>
## Branch                      (sdlc/<story-key>)
## Out of scope for this task
## Risks / fallbacks
```

## Rules

- Tests strictly first: every cycle names the failing test before the implementation.
- Determinism: seeded `Rng` with named streams; no transcendentals in rule code.
- Keep cycles small enough that each ends with a green suite.

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/impl-plan.md`
- `VERDICT: BLOCKED — <reason>`

The orchestrator verifies the artifact exists before proceeding — write it first.
