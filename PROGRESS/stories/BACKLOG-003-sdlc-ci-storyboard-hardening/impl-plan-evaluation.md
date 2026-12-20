# Implementation Plan Evaluation: BACKLOG-003-sdlc-ci-storyboard-hardening

## Verdict: APPROVED

## Checklist results

1. **Coverage** — PASS — all 12 acceptance criteria map to ≥1 cycle via the
   criterion→test map (AC 1–5 → Cycle 6 + CI inspection, AC 6 → Cycle 7 headless
   smoke + godot-boot job, AC 7–10 → Cycles 1–5 xunit, AC 11 → Cycle 8 + regen,
   AC 12 → Cycle 9); every AC has a named test class or explicit mechanical probe.
2. **TDD ordering** — PASS — Cycles 1–5 are strictly test-first xunit (failing test
   files enumerated before the minimal implementation, red→green verify commands per
   cycle, regression suites named); Cycles 6–10 are CI/asset/doc work with concrete
   mechanical probes (git check-ignore red state, absent CI jobs, missing tick line
   via headless grep, live-board report drift), which is the fair standard for work
   that cannot have an xunit red state; AC 6's no-xunit choice is justified by
   knowledge m0-003 #2 (Node2D crashes headless xunit) and story-plan AC 6 itself.
3. **Realism** — PASS — all referenced files exist or are clearly new; commands are
   exactly `dotnet build BLOOMFALL.sln` / `dotnet test tests/...` per AGENTS.md;
   baseline claims verified against the repo (see evidence below). Two trivial
   inaccuracies, neither affecting cycles or verification (notes below).
4. **Boundaries** — PASS — StoryBoard is net8.0/Exe/zero-`PackageReference` mirroring
   the verified `tools/SyncData/SyncData.csproj`; `Bloomfall.Sim` untouched (no Godot
   refs); Boot.cs change is logging-only reading the existing public `Sim.Tick`
   (Sim.cs:33); no game numbers (pure tooling/CI); Tool.Tests is net8.0 mirroring
   Sim.Tests pins (Test.Sdk 17.11.1, xunit 2.9.2, runner 2.8.2 — verified).
5. **Determinism** — PASS — INDEX generation is timestamp-free with a tested
   idempotency property (`regen(regen(x)) == regen(x)`); tick log reads `Sim.Tick`
   only, mutates no state, introduces no RNG; frontmatter round-trip fidelity is
   tested; `RunState` stays serializable and untouched.
6. **Size** — PASS — one coherent PR on `sdlc/BACKLOG-003-sdlc-ci-storyboard-hardening`
   covering SDLC-IMPROVEMENTS-PLAN phase 1 only (WP-1 CI side, WP-3, WP-4);
   out-of-scope items explicitly deferred to BACKLOG-004/005; risk 6 prerequisite
   (orchestrator commits phase-0 hygiene to main before the implementer branches) is
   stated in the plan and in Cycle 8.

## Verification evidence (claims checked against the repo)

- `data/` = 8 top-level JSON + `dreams/`, `maps/`, `waves/` each with
  `heartwood.json` = **11 JSON files** — matches the plan's corrected count
  (evaluator note 2); Cycle 6's `git ls-files` = 11 probe is right.
- `RunState.Phase` defaults to `Scouting` (RunState.cs:12); `Sim.Step` is private and
  gated only on `RunPhase.Defeat` (Sim.cs:65–69), so ticks advance from boot — Cycle 7's
  phase note is accurate; `Sim.Tick` is `public long` (Sim.cs:33).
- `.github/workflows/ci.yml`: build-test job only, sim tests only, no Game.Tests /
  Tool.Tests / data-sync / godot-boot — Cycle 6 red probe stands.
- `.gitignore` line 7 ignores `src/Bloomfall.Game/res/` — Cycle 6 removal + commit is
  the right change; `src/Bloomfall.Game/res/data` currently exists as untracked
  SyncData output.
- `BLOOMFALL.sln`: tools solution folder `{781ABC59-438F-4AEA-B028-32635D96FB16}`,
  tests folder `{97DC4F96-37B2-46FF-AACA-72D412AF638D}` — Cycle 1 nesting GUIDs match.
- `PROGRESS/stories/` holds 30 story dirs; `PROGRESS/INDEX.md` has 30 rows; exactly
  **six** rows (lines 8–13: BACKLOG-001/002/003, M0-001/002/003) carry non-`—`
  Branch/PR values — the plan's "six, not seven" correction of evaluator note 1 is
  confirmed, and BACKLOG-003's own branch seeding is correctly included.
- `PROGRESS/knowledge/`: 4 story entries + README, all carry file-level
  `verified-on: 2026-12-20` — consistent with the plan's stale-count baseline
  (see note 2 below for the section-level wrinkle).
- Godot release pin verified live against the GitHub releases API (2026-12-21):
  `Godot_v4.8-stable_mono_linux_x86_64.zip` exists in tag `4.8-stable`, 97,603,374
  bytes, sha256 `f470bda737ca82c46049b8a94886f56242652b3d65e3dae40606a34a53d60324`
  — exact match with AC 5 / Cycle 6.
- `.opencode/skills/sdlc-status/SKILL.md` verdict contract line 40 is exactly
  `VERDICT: DONE — <n> stories (<done> done, <blocked> blocked)` — Cycle 9 preserves
  it, and Cycle 4's STATUS summary line matches the skill's output format.
- `sdlc-implementer.md:17` / `sdlc-reviewer.md:15` currently pin only
  `dotnet test tests/Bloomfall.Sim.Tests` — Cycle 9's doc addition is needed and
  correctly scoped (also sdlc-implement/sdlc-review skills, per the story-plan caveat).
- `tests/Bloomfall.Game.Tests` has 14 `[Fact]` tests, net10.0 — matches AC 1's
  "all 14 Game.Tests passing" expectation.
- `tools/SyncData/Program.cs` uses the `FindRepoRoot` walk-up-to-`BLOOMFALL.sln`
  pattern Cycle 5 mirrors for StoryBoard's host.

## Notes for implementer (non-blocking)

1. **ci.yml line count:** the plan's Cycle 6 probe says "27 lines"; the file is 28.
   Immaterial to the probe's substance (build-test only, no other jobs).
2. **Stale-knowledge count baseline:** the plan pins "each `## ` section lacking
   `verified-on:` is stale" and claims the live count is **0**. Under that literal
   section-level formula the count is **1**: `2026-12-m0-003-godot-grid-view.md`'s
   `## Post-merge manual verification bugs` section (line 36) carries no
   section-level `verified-on:` (only the file-level one on line 2). At file level
   the count is 0. Fixture-based `ReportTests` are unaffected either way, and no
   cycle verification pins the live count to 0 — but the implementer should pick one
   interpretation (file-level = 0 today, or section-level = 1 today) and keep the
   `ReportTests` fixtures and the risk-4 write-up consistent with it.
3. **Risk 6 is real and load-bearing:** main currently has uncommitted phase-0
   hygiene changes (INDEX.md, knowledge correction, story dir). The orchestrator must
   commit those before the implementer branches, or Cycle 8's row-by-row INDEX diff
   compares against a stale base.
4. **Cycle 8 title diffs:** the 7 pre-enumerated H1-wording diffs (BACKLOG-001/002,
   M1-001, M3-003, M3-005, M4-002, M6-001) are a good migration-fidelity guard; keep
   the row-by-row review honest about them rather than "fixing" titles to match the
   old INDEX.