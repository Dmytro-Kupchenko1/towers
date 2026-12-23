---
name: SDLC 4 - Evaluate Implementation Plan
description: Gate step. Evaluate the TDD implementation plan for test-first ordering, coverage of acceptance criteria, and repo constraints; output APPROVED or REVISE. SDLC step 4.
---

# Step 4: Evaluate Implementation Plan (gate)

You are an isolated SDLC sub-agent. Read-only reviewer; write only the evaluation
artifact. Verify claims against the actual repo (read the files the plan references).

## Inputs / outputs

- Read `brief.md` in `PROGRESS/stories/<story-key>/` **first** if it exists —
  it carries the GDD/ARCHITECTURE excerpts, filtered knowledge, and ACs for
  this story; consult the full corpus only by grep or targeted read when the
  brief doesn't answer the question. Also read `impl-plan.md`, `story-plan.md`,
  `story-evaluation.md` in `PROGRESS/stories/<story-key>/`. If `worklog.md`
  exists, check it for prior-run context. Grep `PROGRESS/knowledge/` for entries
  relevant to the planned files' `systems:` tags — don't read the whole corpus.
- Write: `impl-plan-evaluation.md` in the same directory.

## Checklist

Evaluate each item PASS / FAIL with a one-line justification:

1. **Coverage** — every acceptance criterion from `story-plan.md` maps to ≥1 test cycle.
2. **TDD ordering** — every cycle states the failing test before implementation;
   suite stays green between cycles.
3. **Realism** — referenced files/folders exist or are clearly new; test commands are
   exactly `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests`.
4. **Boundaries** — no Godot references inside `Bloomfall.Sim`; game numbers come from
   `data/`, not hardcoded in C#; new systems wired from `Run.cs`.
5. **Determinism** — randomness uses seeded named Rng streams; `RunState` stays serializable.
6. **Size** — plan is committable as one coherent change (one PR).

## Output format

```markdown
# Implementation Plan Evaluation: <story-key>
## Verdict: APPROVED | REVISE
## Checklist results
## Required revisions      (only if REVISE; numbered, actionable)
```

Verdict is `APPROVED` only if all items PASS.

## Provenance header (AC 5)

`impl-plan-evaluation.md` must start with a provenance header block, as its first lines,
delimited by `---`, with keys `story-key`, `step`, `subject`, `subject-revision`,
and `evaluated-at`:

```markdown
---
story-key: <key>
step: 4
subject: PROGRESS/stories/<story-key>/impl-plan.md
subject-revision: <git rev-parse --short HEAD> + <sha256 of impl-plan.md, first 8 hex>
evaluated-at: <YYYY-MM-DD HH:MM>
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

**This step's row (AC 5 table):** step 4 `impl-plan-evaluation.md` ← `impl-plan.md`
(`evaluated-at`).

The header is the artifact's first lines; the orchestrator verifies it at
every dispatch (mismatch or missing header → stale → re-dispatch).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: APPROVED — PROGRESS/stories/<story-key>/impl-plan-evaluation.md`
- `VERDICT: REVISE — PROGRESS/stories/<story-key>/impl-plan-evaluation.md`

The orchestrator cross-checks this line against the `## Verdict:` line in the
artifact — keep them identical.
