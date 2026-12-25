---
story-key: M3a-007-25d-depth-pass
step: 6a
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: f749d8d + 9a26db48 + 254cf72b + f1e64fe0
produced-at: 2026-12-25 14:26
---

# Manual Test Plan: M3a-007-25d-depth-pass

View-only depth pass: extruded ground boxes (16 units, top face y = 0, downward),
directional shadows + SSAO, camera re-pitched 50° from vertical / yawed 10°.
`Bloomfall.Sim` untouched. Step 5 left all work **uncommitted** on the branch —
QA verifies the dirty tree as-is (step 7 owns commits).

## Environment contract

- **Branch:** `sdlc/M3a-007-25d-depth-pass` (off main @ `f749d8d`), **dirty working
  tree** — 8 tracked files modified (ViewMath.cs, GridRenderer.cs, Boot.cs + 3 test
  files + worklog/pipeline.json) and untracked knowledge entry + evidence dir.
  Do NOT commit, stash, or clean; run against the tree as-is.
- **Stale-assembly checklist (before any Godot run):**
  1. `dotnet run --project tools/SyncData`
  2. `dotnet build BLOOMFALL.sln`
  3. For editor runs: restart/reload the Godot editor (Build → Reload Current Project).
     For CLI runs a fresh Godot process loads the fresh Debug assembly (no reload needed).
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
- **Seeds:** the sim boots seeded by default (`Bloomfall boot — run seeded` log line);
  the `--sprite-qa` hook is itself seeded (7 enemy types, bulb fed to s2). Record the
  seed/boot line from each run log in the evidence — determinism makes cases re-runnable.
- **Host quirks (from step-5 worklog, cycle 5):** macOS has no `timeout(1)` — run Godot
  in background + SIGTERM kill after ~8 s (exit **143 expected**); the shell reaps
  nohup'd children when the command exits non-zero — keep launch → bounds → capture →
  kill in ONE exit-0 command; `screencapture -R` takes POINTS (÷2 Retina); titlebar =
  64 px → content crop rows 64..712; the `--resolution 1152x648` flag didn't take on
  this host (window stays 576×356 pt) — the 576×324 content viewport is exactly 16:9 so
  the crop still lands on 1152×648 and ortho Size is exactly the pinned 1045.985.
- **Harness:** BACKLOG-005 (`--qa-script`/`--qa-screenshot`/state dump) not landed —
  cases use current tooling: `dotnet test` filters, headless smoke log greps,
  `--sprite-qa` hook + `screencapture`, PIL pixel probes (Python port of ViewMath
  exists in step-5 evidence `depth-pass-wave1.pil.log`).
- **Evidence dir:** `PROGRESS/shared/M3a-007-25d-depth-pass/evidence/` (per
  PROGRESS/README convention; step 6b writes the TC-NN files there).

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 (decision recorded) | headless | none | `test -f PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md`; grep the file for the six field anchors: `ExtrusionDepth = 16f` (or "16 world units"), `ShadowEnabled`, `SsaoEnabled`, `pitch` + `yaw` (50°/10°), `orthographic kept`, side-albedo/N·L scheme | File exists; all six greps match ≥ 1 occurrence each; provenance line names story-key M3a-007-25d-depth-pass | `TC-01.log` (grep output) |
| TC-02 | AC 2 (tile extrusion) | headless | build green | `dotnet test tests/Bloomfall.Game.Tests --filter GridMeshLayout` | Exit 0; **8/8 passed** incl. `ExtrusionDepth_Pinned16_QuarterTile` (16f == TileSizePx/4), `BoxGeometry_TopFaceAtZero_ExtrudesDownward` ((32,−8,32)/(1504,−8,992) ±0.01), `GridRenderer_ExtrudedBoxBuild` (BoxMesh + ExtrusionDepth + Transform3D + CustomAabb min.Y = −80 ≤ −16), and golden guards `KindCounts_GoldenMap` 358/15/2/8/1 = 384, `Build_Produces384Cells_RowMajor` | `TC-02.log` |
| TC-03 | AC 3 (shadows + AO live; no crash) | headless | stale-assembly checklist done | (a) `dotnet test tests/Bloomfall.Game.Tests --filter ViewNodeBindingTests`; (b) headless smoke: background-run `cd src/Bloomfall.Game && Godot --headless .`, SIGTERM at 8 s; grep log | (a) Exit 0, **9/9 passed** incl. `Boot_Light_ShadowsEnabled_ExtentsCoverGrid` (ShadowEnabled = true, MaxDistance == 4000 ≥ 2600, Ortho enum), `Boot_Environment_SsaoEnabled` (radius ≥ 32, intensity 2.0), `Boot_Camera_RotationUsesPitchAndYaw`. (b) Log contains `Bloomfall boot — run seeded` + ≥ 1 `Bloomfall sim tick` line; grep count of `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script` == **0** (exit 143 from the kill is expected, not a failure) | `TC-03.tests.log` + `TC-03.smoke.log` |
| TC-04 | AC 4 (camera re-pitched/yawed, picking exact) | headless | build green | `dotnet test tests/Bloomfall.Game.Tests --filter "PitchAndYaw|OrthoFit|WorldToScreen|TileFromScreen|TileFromRay"` | Exit 0; all pass incl. `PitchAndYaw_RePinned` (pitch 50 / YawDegrees 10), `OrthoFit_WidthBinds_At1152x648` (Size 1045.985 ±0.01, camera (1034.044, 1285.575, 2020.813) ±0.01), `OrthoFit_Resize_RecomputesSize` (1394.646), `OrthoFit_FullHeightSemantics_GodotConvention` (px/unit 0.61951, discriminator FitCamera(800,4000) → 2883.52), `WorldToScreen_YawAware_TilePitchAndCorners` (pitch (39.05,4.43)/(−6.88,25.11)/(32.16,29.52) ±0.05; corner pins (0,0) (178.6,84.9) and (23,15) (973.4,563.1) ±0.1, all on-screen in 1152×648), `TileFromScreen_AllTiles_RoundTrip` (384 tiles), `TileFromRay_PinnedOblique_FromNewCamera` (straight-down → (12,1); oblique → (12,8) and (23,15); parallel sentinel kept) | `TC-04.log` |
| TC-05 | AC 5 (gates green) | headless | dirty tree as-is | Full gate sweep: `dotnet build BLOOMFALL.sln`; `dotnet test` × 3 suites (Sim/Game/Tool); `git diff --stat -- src/Bloomfall.Sim`; headless smoke (reuse TC-03b run or re-run) | Build: `0 Warning(s), 0 Error(s)`. Suites: each exits 0 with **Failed: 0** (expected counts at step 5: Sim 309 / Game 129 / Tool 57 — record actual; criterion is Failed == 0, not the count). `git diff --stat -- src/Bloomfall.Sim` prints **nothing**. Smoke: TC-03b criteria. (CI `godot-boot` is deferred to the step-7 PR — not QA-verifiable locally) | `TC-05.log` |
| TC-06 | AC 6 (readable 2.5D screenshot) | gui | stale-assembly checklist; display available (best-effort: if no display, record the reason — headless equivalents TC-02/03/04 still stand) | Launch `Godot --path src/Bloomfall.Game -- --sprite-qa` in background; wait ~9 s (wave-1 march, ~tick 540); find window bounds via System Events (NOT JXA CGWindowList — it fails on this host); `screencapture -x -R<points>`; crop titlebar rows 64..712 → 1152×648 PNG; kill Godot (exit 143 expected); then PIL probes (Python port of ViewMath from step-5 pil.log) | All of: (a) run log fires `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` AND `plant (11,8) ok=True` verbatim; (b) PNG is exactly **1152×648**; (c) contrast: lane-vs-base pairs (12,2)v(13,2), (12,1)v(11,1), (15,8)v(15,9), (14,8)v(14,9) worst diff **≥ 8/255 any channel** (step-5 measured 17/18/11/11); (d) tile sides visible: column scan at x = 300 from board top downward shows the ordered bands base-top (lum ≈ 107, e.g. (107,86,60)) → darker side strip (lum < top lum) → bg (≈ (11,13,22), lum < side lum); (e) angled grid, not squashed top-down: predicted corner pins land on board pixels — sample the 4 projected tile centers (0,0) (178.6,84.9), (23,0) (1076.7,186.7), (0,15) (75.3,461.3), (23,15) (973.4,563.1): each is NOT bg color (11,13,22)±3, and the board's top edge y varies along x with slope ≈ 4.43/39.05 ≈ 0.113 ± 0.05 (yaw proof); (f) sprites face camera: ≥ 1 sampled sprite pixel strip at the QA-hook spawn (bulb at tile (11,8) projected ≈ (627,213)-region per step-5 log) is non-ground (differs from base-top albedo band) — no edge-on degeneracy | `TC-06.png` (+ `TC-06.log` run log, `TC-06.pil.log` probes) |
| TC-07 | regression (nearest blast radius) | headless | build green | Full-suite regression sweep + hook/wiring guards: `dotnet test tests/Bloomfall.Game.Tests` (full); grep the TC-03b smoke log for the scripted-loop tick lines; confirm SpriteQaHookTests/SceneBindingTests/GridContrastTests ran green inside the full suite | Game.Tests exit 0, **Failed: 0** (expected 129 passed); smoke log shows `Bloomfall sim tick` lines (scripted loop / InputMapper wiring intact — M3a-001 constraint); the 4 `GridContrastTests` structural pins and all `SpriteQaHookTests` pins green inside the suite run (no pin deleted) | `TC-07.log` |

### Notes per case

- **TC-01** boundary: if any of the six fields is missing, AC 1 fails — the knowledge
  entry is the decision record, not optional prose.
- **TC-02** negative/boundary: the golden-count guards (358/15/2/8/1 = 384) are the
  boundary — any per-kind count drift or row-major order change fails the case.
- **TC-03** boundary: shadow extents must cover the ~2600 view-depth grid span
  (MaxDistance == 4000 pin); SSAO headless no-crash is the AC 3 crash proof only —
  the GUI evidence (TC-06) carries the visual half (impl-plan Risk 1: SSAO may
  silently no-op headless).
- **TC-04** boundary: the parallel-ray sentinel (`dir.Y == 0` → (−99999,−99999)) and
  the height-binding discriminator (2883.52) are the edge cases inside the filter.
- **TC-05** boundary: empty `git diff --stat -- src/Bloomfall.Sim` is the hard
  determinism-contract gate; any output fails.
- **TC-06** boundary: contrast < 8/255 fails → retune path (ambient energy, TintAlpha,
  SSAO intensity) per impl-plan Cycle 5 — do not delete GridContrastTests pins.
- **TC-07** covers the diff's blast radius from impl-report's files-changed list:
  Boot.cs edits (InputMapper/`--sprite-qa` wiring, M3a-001), GridRenderer box swap
  (contrast/tint/rot z-order), ViewMath rewrite (picking chain), plus the untouched
  sim (empty diff, TC-05).

## Coverage map

| AC | Cases | Coverage note |
|----|-------|---------------|
| AC 1 decision record | TC-01 | Full — file + six-field grep |
| AC 2 tile extrusion | TC-02, TC-06(d) | Headless pins + GUI side-band proof |
| AC 3 shadows/AO live | TC-03, TC-06(f/c) | Source pins + smoke crash proof; SSAO visual only observable in GUI (headless dummy rasterizer may no-op — recorded) |
| AC 4 camera/picking | TC-04, TC-06(e) | Exact pins + GUI corner-pixel proof |
| AC 5 gates green | TC-05, TC-03(b) | Local gates fully covered; **CI `godot-boot` not locally verifiable** — deferred to step-7 PR (CI is authoritative) |
| AC 6 screenshot evidence | TC-06 | Full — capture + 6 mechanical sub-checks |
| Regression | TC-07 | Full-suite + wiring guards |

No AC is left uncovered. The only non-mechanical residue is the CI `godot-boot` job
(step-7 PR) and the aesthetic "readable" judgment, which TC-06 decomposes into
mechanical pixel checks (side bands, contrast ≥ 8, corner pins on board, yaw slope).

## Out of scope

- CI `godot-boot` workflow (runs on the step-7 PR; CI is authoritative).
- Audio, performance/frame-time, memory.
- Editor-interactive play (QA runs are scripted: headless smoke + `--sprite-qa` hook).
- `Bloomfall.Sim` behavior beyond the empty-diff gate (view-only story; sim logic
  regression belongs to its own suites, which TC-05/TC-07 run anyway).
- Sprite art quality (M3a-005 placeholders; this story must not depend on the art
  pipeline).
- Perspective-camera mode, HUD/DreamModal overlays, `project.godot` renderer keys.
- Soil-tint/rot-decal readability beyond the contrast measurement (GDD §15 fertility
  meter is a later story; z-order lifts +2/+3 are structurally pinned by
  GridContrastTests).