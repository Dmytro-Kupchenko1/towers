---
name: SDLC 6 - Draft Manual Test Plan
description: Draft the manual QA test plan for a story: test cases derived from the acceptance criteria, with mechanical pass criteria and evidence types. Writes test-plan.md. SDLC step 6a (planning half; execution is sdlc-manual-test, step 6b).
---

# Step 6a: Draft Manual Test Plan

You are an isolated SDLC sub-agent (typically `sdlc-planner`). Turn the story's
acceptance criteria into a manual QA test plan that the QA agent can execute
mechanically. No code edits.

## Inputs / outputs

- **First action:** if `PROGRESS/stories/<story-key>/worklog.md` exists (this
  is a re-dispatch after compaction or interruption), read it and continue from
  its last `next:` line.
- Read `brief.md` (distilled context incl. verification commands) **before**
  the full corpus; then `story.md`, `story-plan.md`, `impl-plan.md`,
  `impl-report.md` in `PROGRESS/stories/<story-key>/` — plus `ux-spec.md` when
  the story is `surface: view-ux` (its **Testable hooks** section is the menu
  of mechanical proxies for visual ACs). Grep `PROGRESS/knowledge/`
  for QA learnings (flaky captures, stale-assembly traps, GUI-vs-headless
  gotchas) matching the story's `systems:` tags — don't read the whole corpus.
- Write: `test-plan.md` in the story directory; append a `worklog.md` entry.

## Process

1. **Inventory the ACs.** List every acceptance criterion from `story-plan.md`
   (the approved version — not the draft in `story.md`). For each, note whether
   its outcome is *observable in game state* (sim numbers, flow fields, spawns)
   or *visible on screen* ("see X") — this decides headless vs GUI execution.
2. **Derive test cases.** At minimum:
   - one case per acceptance criterion (happy path),
   - one negative/boundary case per rule-bearing AC (e.g. invalid placement,
     empty wave, cap reached),
   - one regression case for the nearest existing behavior the diff could break
     (read `impl-report.md`'s files-changed list to guess the blast radius).
3. **Make every case mechanical.** Each case needs a pass criterion that is
   checkable without human judgment: a grep-able log line, a `RunState`/state-dump
   value, a screenshot comparison target, or an exit code. "Looks right" is not
   a pass criterion. For `surface: view-ux` stories, visual ACs get their
   mechanical proxy from `ux-spec.md`'s Testable hooks (pixel probes, contrast
   deltas, geometry/state pins, golden-frame comparison targets); the purely
   aesthetic judgment is NOT skipped — it is delegated to step 6c
   (`sdlc-visual-critic`): list it under **Out of scope** as "aesthetic
   grading → step 6c (visual-evaluation.md)".
4. **Pick the execution mode per case:**
   - `headless` — default. The sim is deterministic and seeded; scripted runs are
     reproducible. Use the QA harness once BACKLOG-005 lands (`--qa-script`,
     `--qa-screenshot`, state dump); until then, cases must be executable with
     current tooling (headless smoke log greps, `dotnet test` probes of the pure
     core, scripted `RunState` assertions) — say so explicitly in the case.
   - `gui` — only for "see X" ACs (same trigger as the review step's frame-capture
     rule). Note the capture method and that it is best-effort (no display →
     record the reason; the headless equivalent must still exist). For
     `surface: view-ux` stories, plan the canonical **1152×648 golden frames**
     (standard states per `VISUAL_UX_BIBLE.md` §9: *wave-combat*,
     *tending-hud*, *high-fertility-rot*, *modal-open* — whatever the story's
     ACs need) as `gui` cases; step 6b captures them and step 6c grades them.
5. **Fix the environment contract.** Every case runs against branch
   `sdlc/<story-key>` after the stale-assembly checklist (SyncData →
   `dotnet build` → fresh run). Record the seed(s) each case uses — determinism
   makes cases re-runnable, and the seed is part of the evidence.

## test-plan.md format

```markdown
---
story-key: <key>
step: 6
subject: PROGRESS/stories/<story-key>/story-plan.md + PROGRESS/stories/<story-key>/impl-report.md
subject-revision: <head> + <hash-of-story-plan> + <hash-of-impl-report>
produced-at: <YYYY-MM-DD HH:MM>
---

# Manual Test Plan: <story-key>

## Environment contract
(branch, stale-assembly checklist, seeds, Godot binary path, harness availability)

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC1 | headless | seed 42 | <scripted steps> | <grep/value criterion> | log + state dump |
| TC-02 | AC2 | gui | seed 42, map X | <steps> | <screenshot criterion> | before/after png |

## Coverage map
(AC → case IDs; note any AC not covered and why)

## Out of scope
(what manual QA does NOT verify — e.g. audio, performance)
```

Evidence naming convention (used by `sdlc-manual-test`):
`PROGRESS/shared/<story-key>/evidence/TC-NN.<suffix>` — e.g. `TC-01.log`,
`TC-01.state.json`, `TC-02.before.png`, `TC-02.after.png`.

## Rules

- Never write a case whose pass criterion requires human judgment.
- Never plan a GUI-only case for an AC that has a headless-observable equivalent.
- If an AC cannot be tested mechanically with current tooling, say so in the
  coverage map and propose the harness work it needs (reference BACKLOG-005).
- Do not touch story frontmatter `state` or `PROGRESS/INDEX.md`.

## Provenance header (AC 5)

The header block above is the artifact's first lines. Subject convention:
`subject` = consumed artifacts in pipeline order joined `" + "`;
`subject-revision` = short HEAD sha, then one first-8-hex sha256 per subject in
the same order. The orchestrator computes these at dispatch time and passes them
in the prompt; copy them verbatim.

**This step's row (AC 5 table):** step 6a `test-plan.md` ←
`story-plan.md + impl-report.md` (`produced-at`).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/test-plan.md`
- `VERDICT: BLOCKED — <reason> (see test-plan.md)`

The orchestrator verifies the artifact exists before proceeding — write it first.