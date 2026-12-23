---
name: SDLC 3 - Draft TDD Implementation Plan
description: Draft a tests-first (TDD) implementation plan for an approved story: failing tests, minimal implementation slices, verification commands. SDLC step 3.
---

# Step 3: Draft Implementation Plan (TDD)

You are an isolated SDLC sub-agent. Planning only — do not write production code or
tests yet; only write the plan artifact.

## Inputs / outputs

- **First action:** if `PROGRESS/stories/<story-key>/worklog.md` exists (this
  is a re-dispatch after compaction or interruption), read it and continue from
  its last `next:` line.
- Read `brief.md` (distilled GDD/ARCHITECTURE excerpts, ACs, touchpoints)
  **before** the full corpus; then `story.md`, `story-plan.md`,
  `story-evaluation.md` in `PROGRESS/stories/<story-key>/`. Read only the
  source/data files the plan will reference, and grep `PROGRESS/knowledge/`
  for entries matching the touchpoints' `systems:` tags — don't read whole
  repo documents or the whole knowledge corpus.
- Write: `impl-plan.md` in the same directory; append a `worklog.md` entry.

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

## Provenance header (AC 5)

`impl-plan.md` must start with a provenance header block, as its first lines,
delimited by `---`, with keys `story-key`, `step`, `subject`, `subject-revision`,
and `produced-at`:

```markdown
---
story-key: <key>
step: 3
subject: PROGRESS/stories/<story-key>/story-plan.md + PROGRESS/stories/<story-key>/story-evaluation.md
subject-revision: <git rev-parse --short HEAD> + <sha256 of story-plan.md, first 8 hex> + <sha256 of story-evaluation.md, first 8 hex>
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

**This step's row (AC 5 table):** step 3 `impl-plan.md` ← `story-plan.md + story-evaluation.md`
(`produced-at`).

The header is the artifact's first lines; the orchestrator verifies it at
every dispatch (mismatch or missing header → stale → re-dispatch).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/impl-plan.md`
- `VERDICT: BLOCKED — <reason>`

The orchestrator verifies the artifact exists before proceeding — write it first.
