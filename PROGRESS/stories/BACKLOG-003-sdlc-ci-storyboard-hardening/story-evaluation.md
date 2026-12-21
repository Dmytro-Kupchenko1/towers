# Story Evaluation: BACKLOG-003-sdlc-ci-storyboard-hardening

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md + story-plan.md carry the story, restatement,
   12 acceptance criteria, scope in/out, touchpoints, dependencies/constraints,
   9 risks, a decided test strategy, and pinned verification commands; every WP-1/3/4
   draft AC from story.md is refined with an explicit verification method.
2. **Testability — PASS.** Every AC maps to a check: ACs 1/2/4/5 to CI observation on
   the PR (with deliberate-red probes for ACs 1 and 4), ACs 7–10 to the new
   `tests/Bloomfall.Tool.Tests` xunit suite over temp-dir fixtures, ACs 11/12 to
   manual diff review recorded in review.md; AC 6 (Boot tick log) is the only
   non-xunit criterion, correctly justified by the Node2D-headless constraint
   (knowledge m0-003 #2) and made mechanically checkable via the godot-boot job log.
3. **GDD alignment — N-A.** Pure tooling/CI/pipeline work; no game numbers or
   behaviors are touched (plan explicitly excludes GDD numbers and `data/` schemas),
   so there is nothing to trace to the GDD and no contradiction surface.
4. **Architecture alignment — PASS.** StoryBoard lives in `tools/` per ARCHITECTURE §2
   and mirrors SyncData (net8.0, Exe, zero PackageReferences); `Bloomfall.Sim` stays
   untouched (net8.0/zero-Godot); the `data-sync` job mechanizes §9's data-drift
   mitigation; `RunState`/determinism contracts are untouched; a third suite is the
   §6-sanctioned extension of the test layout.
5. **Scope — PASS.** One coherent task: phase 1 of SDLC-IMPROVEMENTS-PLAN (WP-4, WP-1
   CI side, WP-3); WP-1 pipeline side, WP-2, WP-5 backfill (already landed — verified:
   all knowledge entries carry `verified-on`), WP-6, WP-9, and BalanceExport are
   explicitly out; no hidden mega-features.
6. **Determinism — PASS.** No RNG involved anywhere; the tick log reads the existing
   public `Sim.Tick` without mutating state; StoryBoard is deterministic text logic
   with tested idempotency (no timestamps in generated INDEX).

## Notes for implementer

1. **AC 11 seeding count is off by one.** INDEX.md shows **seven** stories carrying
   non-`—` Branch/PR values: BACKLOG-001 (branch + PR note), BACKLOG-002 (PR note),
   BACKLOG-003 itself (Branch `sdlc/BACKLOG-003-sdlc-ci-storyboard-hardening`), and
   M0-001/002/003 (branch + merged PR URLs). The plan enumerates only six
   (BACKLOG-001/002, M0-001/002/003). Seed BACKLOG-003's Branch into its frontmatter
   too (or re-set it via `storyboard set --branch` when the story moves to
   `in progress`); AC 11's row-by-row diff verification catches the omission either
   way, but "no information is lost" requires it to be explicit.
2. **Touchpoints table data count is wrong.** `data/` is 8 top-level JSON files +
   3 subdirs (`dreams/`, `maps/`, `waves/`, each containing `heartwood.json`) →
   SyncData output is 11 JSON files across 3 subdirs, not "10 JSON + 2 subdirs".
   AC 3's wording ("all JSON files incl. `maps/`, `waves/`, `dreams/`) is correct —
   follow AC 3, not the table.
3. **Risk 2's phase rationale is stale, conclusion sound.** `RunState.Phase` defaults
   to `Scouting` (RunState.cs:12) and nothing in `Run`/`Sim` sets `Combat` (the phase
   machine is M3-001, still todo); `Sim.Step()` is not phase-gated, so ticks advance
   from boot regardless. The AC 6 tick log will therefore appear well within
   `--quit-after 120`. Keep the risk's revisit trigger (re-check when M3-001 lands),
   but don't rely on "boots into Combat" in the impl-plan.
4. **AC 4 supersedes the draft AC deliberately.** story.md's draft says
   `git diff --exit-code`; the plan refines to `git status --porcelain` (catches
   untracked additions) and documents the gap in risk 5. Implement the porcelain
   check; it is strictly stronger and the divergence is already recorded.
5. **Godot pin verified independently (2026-12-20).** GitHub releases API for tag
   `4.8-stable` (published 2026-12-10) lists `Godot_v4.8-stable_mono_linux_x86_64.zip`
   with sha256 `f470bda737ca82c46049b8a94886f56242652b3d65e3dae40606a34a53d60324` —
   exact match with AC 5 (underscores confirmed). Pin the digest in the workflow's
   download step.
6. **Knowledge format is already ahead of the plan.** `PROGRESS/knowledge/README.md`
   already documents the `verified-on` format and references `storyboard report`
   counting stale entries (phase-0 hygiene). AC 9's default (entries lacking
   `verified-on` are stale) yields count 0 on the current board — all four story
   knowledge entries carry `verified-on: 2026-12-20` (verified). Align the
   `report` output wording with the README when implementing.
7. **Branch hygiene (risk 6) is real.** `PROGRESS/INDEX.md`, a knowledge file, and
   this story dir are modified/untracked on main. The orchestrator must commit the
   phase-0 hygiene follow-up before the implementer branches, or the INDEX
   regeneration diffs against a stale base.
8. **sdlc-status rewrite contract confirmed.** The skill's summary line
   (`VERDICT: DONE — <n> stories (<done> done, <blocked> blocked)`, SKILL.md line 40)
   must survive the AC 12 rewrite; `storyboard report` output must carry the counts
   the skill prints (risk 8).
9. **Test-strategy decision endorsed.** A dedicated net8.0 `tests/Bloomfall.Tool.Tests`
   mirroring Sim.Tests' pins (Test.Sdk 17.11.1, xunit 2.9.2, runner 2.8.2 — verified
   in both existing test csprojs) with `ProjectReference` → `tools/StoryBoard` keeps
   TFM alignment and the tools-are-net8.0 boundary; the caveat that
   `sdlc-implement`/`sdlc-review` defaults only run Sim.Tests is already handled by
   AC 12's doc update plus the pinned verification commands.