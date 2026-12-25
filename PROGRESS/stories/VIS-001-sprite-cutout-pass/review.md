---
story-key: VIS-001-sprite-cutout-pass
step: 7
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/impl-plan.md + PROGRESS/stories/VIS-001-sprite-cutout-pass/impl-report.md + PROGRESS/stories/VIS-001-sprite-cutout-pass/test-report.md
subject-revision: 0f50201 + e7c4b2c2 + 2f224138 + b9ad3025
produced-at: 2026-12-25 20:33
---

# Review: VIS-001-sprite-cutout-pass

## Verdict: APPROVED

Full lane (QA run, test-report.md verdict PASS 8/8). Lane note: full lane — QA
evidence required and present.

## Findings

Reviewed the full uncommitted diff on `sdlc/VIS-001-sprite-cutout-pass` (base
`0f50201`): `tools/sprite_cut/cut.py` (rewrite: edge flood-fill cutout with
adaptive tolerance `clamp(24 + 2·stddev, 28, 80)`, leak guards 0.92/0.97,
sanctioned chroma fallback for stalk_s0/stalk_s3, tight opaque-bbox crop,
bottom-center normalize with content bottom row pinned to 90 + alpha
binarization, baked Gaussian-blur contact shadow with blur-tail floor, 2 px
dark outline (16,14,20)); 27 regenerated sheets; new
`tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` (pure-C# PNG RGBA decode +
5 AC 1–3 probes over the 27-sheet walk); `src/Bloomfall.Game/View/
ViewSyncNode.cs` (QA-FAIL loop-1 fix: shared `ViewSpriteMaterial` —
Transparency=Alpha, RenderPriority=10 — via MaterialOverride on both Sprite3D
sites); PROGRESS artifacts.

- **No BLOCKER / MAJOR findings.**
- MINOR-1 (sanctioned deviation, recorded): story-plan/impl-plan listed
  `ViewSyncNode.cs` as out of scope ("only sheet contents change"), but the
  QA-FAIL loop-1 fix (BUG-01 lane occlusion + BUG-02 tint wash) required it.
  Documented in impl-report.md §"Loop-1 files changed" and sanctioned as an
  allowlist extension in test-report.md §TC-07. The sprite contract itself
  (Billboard=FixedY, PixelSize, offset (0,48,0)) is unchanged.
- MINOR-2 (process churn, repaired): the long-open Godot editor stripped the
  `renderer/rendering_method="forward_plus"` key from `project.godot` twice
  during QA (20:18 and again before this review). Restored via `git checkout`
  at review time; diff vs HEAD empty; `ProjectConfigTests.Renderer_IsForwardPlus`
  green in the 134/134 run below. Recurs on every GUI editor run — standing
  host quirk, not a story defect.
- NIT-1: `tools/sprite_cut/cut.py` ends without a trailing newline (pre-existing
  pattern carried through the rewrite). Non-blocking.
- NIT-2: evidence dir is `PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/`
  (story-key dir per PROGRESS/README), not the story text's
  `PROGRESS/shared/VIS-001/evidence/`; mapping recorded in test-report.md.
- Housekeeping: `src/Bloomfall.Game/addons/` (Xogot `xo` addon 31 MB +
  engine-generated `GodotApplePlugins*`, 414 MB total) is editor tooling junk,
  untracked, and **excluded from the commit** (regenerates itself after
  deletion; left untracked).
- Hard boundaries verified: `git diff -- src/Bloomfall.Sim data` **empty**;
  no `.import` diffs; no stray forensic harness files (`tc06_dump*`,
  `QaForensics*`, `qa_forensics*` all absent); determinism untouched (no RNG
  in cut.py or the new tests; double-run sha256 idempotency pinned by TC-04).
- TDD evidence: RED confirmed per cycle in impl-report (assertion-red on solid
  cards / bloom_s3 bottom 74 / no outline ring / no shadow pixels), GREEN
  3/3 → 5/5; tests assert behavior (pixel probes), not implementation details.
- Conventional-commit / AGENTS.md conventions: Sim zero-Godot untouched;
  numbers stay in `data/` (untouched); new test follows the SpriteCoverageTests
  file-walk convention; SyncData run before the smoke gate (res/data diff
  empty after sync — already in sync).

### Acceptance criteria (7/7 met)

1. **True alpha cutout, all 27 sheets** — `SpriteCutoutTests.All27Sheets_CornersTransparent_And_Silhouette_NotCard` green (corner alpha == 0, opaque bbox strictly inside the cell, per-row count variation); QA TC-01 PASS.
2. **Bottom-center anchoring** — `..._Anchored_BottomCenter` green (center-x 42–54, opaque bottom ≥ 88; bloom_s3's 74 healed); QA TC-02 PASS.
3. **Outline + baked contact shadow** — `..._DarkOutline_BoundaryDarkerThanInterior` + `..._BakedContactShadow_BelowBottom` green (−25 luminance margin, shadow band rows 93–95 alpha ∈ [20,200] L ≤ 110); QA TC-03 PASS; GUI strict rings confirmed post-fix (TC-06(f)).
4. **Repeatable, idempotent pipeline** — `python3 tools/sprite_cut/cut.py` regenerates all 27 sheets (python3 + Pillow only); QA TC-04 PASS (run1 == run2 == disk snapshot, 27/27 byte-identical); chroma fallback recorded in worklog for stalk_s0/stalk_s3 per AC 4.
5. **Headless asset-integrity test** — new `SpriteCutoutTests.cs` (pure-C# IHDR + DeflateStream inflate + defilter, fail-loudly format pin); `SpriteCoverageTests` 5/5 green unchanged.
6. **QA evidence** — GUI `--sprite-qa` capture `TC-06R.png` (1152×648) in `PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/`; all 8 sprite windows ≥ 200 mask px with strict L≤40 rings; no rectangular gray borders.
7. **Build + tests green** — re-verified at step 7 (see Verification).

## Verification (re-run at step 7, 2026-12-25 20:30–20:33)

- Stale-assembly checklist: `dotnet run --project tools/SyncData` (synced; res/data diff empty) → `dotnet build BLOOMFALL.sln` → **0 warnings / 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` → **309/309** green (Failed: 0).
- `dotnet test tests/Bloomfall.Game.Tests` → **134/134** green (Failed: 0; includes SpriteCutoutTests 5/5, ProjectConfigTests.Renderer_IsForwardPlus green after the project.godot restore).
- `dotnet test tests/Bloomfall.Tool.Tests` → **58/58** green (Failed: 0).
- **Godot smoke gate** (diff touches `src/Bloomfall.Game/**`): headless
  `Godot --headless .` killed after 8 s (expected timeout-kill). (1) ran until
  kill, no crash ✓; (2) 0 matches for `SCRIPT ERROR` / `Invalid set index` /
  `null instance` / `Cannot instantiate C# script` ✓; (3) `Bloomfall sim tick`
  ×5 (ticks 60–300) ✓. PASS.
- `git diff --stat -- src/Bloomfall.Sim data` → empty ✓. `project.godot` diff
  vs HEAD → empty ✓ (restored before commit).
- CI check: see PR section below (best-effort, recorded post-PR).

## Manual QA

- `test-report.md` verdict: **PASS — 8/8 cases** (QA re-run after QA-FAIL loop 1).
- Evidence: `PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/` (75 files). Spot-checked every PASS case has linked evidence: TC-01.log, TC-02.log, TC-03.log, TC-04.{pre,run1,run2}.sha + .log, TC-05.log, TC-06R.{png,log,pil.log} + tc06r_probe.py, TC-07.log, TC-08.log — all present.
- Bug dispositions:
  - `bugs/BUG-01.md` (MAJOR, Ground_Lane MultiMesh occlusion of ventE/bulb + ventN bottom-clipping) — **CLOSED, fixed-verified**: ViewSyncNode.cs transparent-pass sprite material; TC-06R masks 1394–3287 with strict rings 561–771 (pre-fix 0/invisible).
  - `bugs/BUG-02.md` (MINOR, SoilTint washes ring past L≤40) — **CLOSED, fixed-verified**: RenderPriority=10 sorts sprites after the tint; strict L≤40 pin never raised (TC-06R rings 561–1310 with tint present).
- No new bugs filed.

## Commit

- `17e668f` — `feat(sprites): alpha cutout pass — silhouette sheets, dark outline, baked contact shadow, bottom-center anchor (VIS-001-sprite-cutout-pass)` (120 files: cut.py, 27 sprite PNGs, SpriteCutoutTests.cs, ViewSyncNode.cs, PROGRESS artifacts + evidence; `src/Bloomfall.Game/addons/` editor tooling junk left untracked/excluded).

## PR

- https://github.com/Dmytro-Kupchenko1/towers/pull/25 (base `main`, head
  `sdlc/VIS-001-sprite-cutout-pass`; commits `17e668f` + `fa02392`).
- CI (best-effort check at 20:36): `build-test`, `data-sync`, `godot-boot` all
  **pending** — not blocking; the `in test` state covers awaiting CI/human
  verification. Note: the test plan's own disposition defers the CI
  `godot-boot` gate to this PR.

## Escalation

None — no BLOCKER/MAJOR findings; approved.