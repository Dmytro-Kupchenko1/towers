# Review: BACKLOG-003-sdlc-ci-storyboard-hardening

## Verdict: APPROVED

Step 6 review of branch `sdlc/BACKLOG-003-sdlc-ci-storyboard-hardening` (29be646 +
fix 106e45e) vs `main` (base 09e3a44). Both prior gates APPROVED
(`story-evaluation.md`, `impl-plan-evaluation.md`). One MAJOR CI defect found in
the story's own new `godot-boot` job, reproduced, fixed in-scope, and confirmed
green on CI re-run. No remaining BLOCKER/MAJOR.

## Findings

- **MAJOR (fixed in-scope, 106e45e)** — `.github/workflows/ci.yml` godot-boot
  job: "SyncData + build game" step built with `--configuration Release`. Godot,
  launched directly (`godot --headless .`), loads the C# assembly from
  `.godot/mono/temp/bin/Debug/` regardless of configuration; on a fresh CI
  checkout only `bin/Release/` exists, so boot died with
  `ERROR: Cannot instantiate C# script because the associated class could not be
  found. Script: 'res://Scenes/Boot.cs'` and no tick line (CI run 50702498887).
  Reproduced locally: with `bin/Debug/` removed, the identical error appears;
  with a Debug-only build, boot emits tick lines and 0 `SCRIPT ERROR`. Fixed by
  building Debug (default configuration) with an explanatory comment; CI re-run
  50704514201 confirms godot-boot pass.
- No other BLOCKER/MAJOR. No MINOR/NITs requiring fixes.

Review notes (checked, sound):

- `tools/StoryBoard`: net8.0, zero external deps, pure core — `Frontmatter` is
  text-only (no console/FS/Godot), `set` is validate-then-write + INDEX regen in
  one atomic call, `report` is read-only string output, INDEX generation is
  byte-level idempotent (tested). In solution with full config + nesting.
- `tests/Bloomfall.Tool.Tests`: 56 xunit tests covering frontmatter parse/
  round-trip, INDEX contract (order, header, slug fallback, idempotency),
  set/report/CLI contracts, project shape; fixtures use temp roots and a live
  30-story parse smoke. Tests assert behavior, not implementation details.
- `Boot.cs` tick log: reads `Sim.Tick` only, logs one line per 60-tick crossing;
  logging-only, no determinism/RunState impact.
- `res/data`: 11 JSONs tracked (matches data/ layout incl. `maps/`, `waves/`,
  `dreams/`); `.gitignore` whole-dir ignore removed; SyncData output identical
  to `data/` (porcelain clean post-sync).
- Docs (`.opencode/SDLC.md`, agents, skills, template): state transitions only
  via `storyboard set` (orchestrator-only); `sdlc-status` rewritten around
  `storyboard report`; planner/implementer/reviewer explicitly forbidden from
  frontmatter `state` edits; template `branch:`/`pr:` are real optional keys.
- `PROGRESS/INDEX.md`: generated with "do not edit" header; the 7 title-only
  diffs vs HEAD were the planned seed; six stories carry seeded `branch:`/`pr:`
  (matches HEAD INDEX exactly).
- Knowledge `2026-12-m0-003`: single `verified-on: 2026-12-20` line added under
  the existing "Post-merge manual verification bugs (2026-12-20…)" section —
  legitimate WP-5 backfill (stale count 1 → 0), not a weakening of the check.
- impl-report deviations 1–6 all sound: fixture key M9→M7 (plan's own example
  violated the pinned key regex), ReportTests fixture bug fix, verified-on
  backfill, six-vs-seven seed count (evaluation's arithmetic slip), real
  template keys, `--quit-after` frames → 15s wall clock with exit 124 accepted
  (reasoning verified against the ci.yml comment; frames elapse in <1s headless,
  before tick 60).
- Godot sha256 pin independently verified: downloaded
  `Godot_v4.8-stable_mono_linux_x86_64.zip` hashes to
  `f470bda737ca82c46049b8a94886f56242652b3d65e3dae40606a34a53d60324` — matches
  ci.yml exactly.

## Verification

Re-run by reviewer (all green):

- Build: `dotnet build BLOOMFALL.sln` — OK, 0 warnings, 0 errors.
- Tests: `tests/Bloomfall.Sim.Tests` 58/58; `tests/Bloomfall.Game.Tests` 14/14;
  `tests/Bloomfall.Tool.Tests` 56/56 — all passed.
- `dotnet run --project tools/StoryBoard -- report` — exit 0:
  `STATUS — 30 stories (5 done, 0 blocked, 25 in flight)`,
  `VERDICT: DONE — 30 stories (5 done, 0 blocked)`, INDEX DRIFT: none,
  STALE KNOWLEDGE: 0.
- `dotnet run --project tools/SyncData` + `git status --porcelain -- src/Bloomfall.Game/res/data`
  — clean (only the 11 pre-commit staged `A` entries; content identical to `data/`).
- Local headless smoke (Godot 4.8.stable.mono, 12s wall clock): boot line
  present, 11 tick lines (tick=60…660), 0 `SCRIPT ERROR`. Debug-only variant
  (mirrors the CI fix): 7 tick lines, 0 errors, no instantiation error.
- CI (best effort, `gh pr checks`, PR #4):
  - Run 50702498887 (commit 29be646): build-test pass (35s), data-sync pass
    (21s), **godot-boot fail (40s)** — Release-only assembly path defect above.
  - Fix 106e45e pushed; re-run 50704514201: build-test pass (35s), data-sync
    pass (19s), godot-boot pass (33s). All green.

## Commit

- `29be646` — `feat(sdlc): BACKLOG-003 CI coverage, Godot boot job, StoryBoard tool`
  (48 files, +1999/−65: CI, .gitignore, sln, Boot.cs, res/data ×11, INDEX.md,
  knowledge backfill, 6 story frontmatter seedings, .opencode docs,
  tools/StoryBoard, tests/Bloomfall.Tool.Tests, story artifacts).
- `106e45e` — `fix(ci): godot-boot builds Debug — Godot loads assembly from bin/Debug (BACKLOG-003-sdlc-ci-storyboard-hardening)`.
- This review artifact is committed in a follow-up commit on the same branch.

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/4 (base `main`, head
`sdlc/BACKLOG-003-sdlc-ci-storyboard-hardening`; not merged — human merge only).

## Escalation

None.