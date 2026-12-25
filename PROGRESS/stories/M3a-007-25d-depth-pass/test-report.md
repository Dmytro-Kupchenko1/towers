---
story-key: M3a-007-25d-depth-pass
step: 6b
subject: PROGRESS/stories/M3a-007-25d-depth-pass/test-plan.md + PROGRESS/stories/M3a-007-25d-depth-pass/impl-report.md
subject-revision: f749d8d + b7f40571 + f1e64fe0
produced-at: 2026-12-25 14:50
---

# Manual QA Report: M3a-007-25d-depth-pass

## Verdict: PASS

7/7 test cases pass, 0 bugs. All mechanical criteria from `test-plan.md` met,
including the GUI capture with fresh pixel measurements.

## Environment

- **Branch:** `sdlc/M3a-007-25d-depth-pass`, HEAD `f749d8d`, **dirty tree verified
  as-is** (8 tracked modified: pipeline.json, worklog.md, Boot.cs, GridRenderer.cs,
  ViewMath.cs + 3 test files; untracked: knowledge entry, story evidence dir,
  impl-report.md, test-plan.md, shared evidence dir). No commits, no stash, no
  code fixes — step 7 owns the commit.
- **Stale-assembly checklist** honored before every Godot run: `dotnet run
  --project tools/SyncData` → `dotnet build BLOOMFALL.sln` (0 Warning(s), 0
  Error(s)) → fresh Godot process per run (no editor reload needed for CLI runs).
- **Godot:** 4.8.stable.mono.official.6b1d9928d (`/Applications/Godot_mono.app`).
- **Seeds:** every run boots seeded (`Bloomfall boot — run seeded, phase=Combat`);
  `--sprite-qa` hook is itself seeded (7 enemy types, bulb fed to s2). Cases are
  re-runnable.
- **Host quirks applied:** no `timeout(1)` → background launch + SIGTERM (exit 143
  expected); launch → bounds → capture → kill kept in one exit-0 command;
  `screencapture -R` in points; window stayed 576×356 pt (the `--resolution` flag
  didn't take, as in cycle 5) → raw 1152×712 → crop rows 64..712 → 1152×648.
- **Harness:** BACKLOG-005 not landed — `dotnet test` filters, headless smoke log
  greps, `--sprite-qa` + `screencapture`, PIL probes (Python port of ViewMath).

## Results

| TC | AC | Mode | Result | Key evidence |
|----|----|------|--------|--------------|
| TC-01 | AC 1 decision record | headless | **PASS** | `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` exists; all six field anchors grep ≥ 1 (`ExtrusionDepth = 16f`/“16 world units”, `ShadowEnabled`, `SsaoEnabled` ×4, pitch ×5/yaw ×2, `orthographic`, `N·L` ×2); provenance names the story-key. → `TC-01.log` |
| TC-02 | AC 2 tile extrusion | headless | **PASS** | `--filter GridMeshLayout`: 8/8, Failed 0. Pins confirmed: `ExtrusionDepth_Pinned16_QuarterTile`, `BoxGeometry_TopFaceAtZero_ExtrudesDownward`, `GridRenderer_ExtrudedBoxBuild`, golden guards `KindCounts_GoldenMap` (358/15/2/8/1 = 384) + `Build_Produces384Cells_RowMajor` + 3 further guards. → `TC-02.log` |
| TC-03 | AC 3 shadows/AO live, no crash | headless | **PASS** | (a) `--filter ViewNodeBindingTests`: 9/9 incl. `Boot_Light_ShadowsEnabled_ExtentsCoverGrid` (MaxDistance 4000 ≥ 2600), `Boot_Environment_SsaoEnabled`, `Boot_Camera_RotationUsesPitchAndYaw`. (b) Smoke: boot-seeded line + 5 tick lines (60–300); all 4 crash canaries == 0; exit 143 (expected SIGTERM). → `TC-03.tests.log` + `TC-03.smoke.log` |
| TC-04 | AC 4 camera/picking | headless | **PASS** | Filter `PitchAndYaw|OrthoFit|WorldToScreen|TileFromScreen|TileFromRay`: 9/9, Failed 0. Pins: pitch 50/yaw 10, Size 1045.985 @1152×648, camera (1034.044, 1285.575, 2020.813), resize 1394.646, full-height discriminator 2883.52, corner pins (178.6, 84.9)/(973.4, 563.1) ±0.1 on-screen, 384-tile round-trip, oblique ray pins, parallel sentinel kept. → `TC-04.log` |
| TC-05 | AC 5 gates green | headless | **PASS** | Build 0/0. Suites: Sim **309/309**, Game **129/129**, Tool **57/57** — all Failed 0, exit 0 (counts match step-5 expectations exactly). `git diff --stat -- src/Bloomfall.Sim` **empty** (determinism-contract gate). Smoke reused from TC-03b (5 ticks, 0 SCRIPT ERROR). → `TC-05.log` |
| TC-06 | AC 6 readable 2.5D screenshot | GUI | **PASS** | Fresh `--sprite-qa` run; window 576×356 pt @ (740,446) (identical to cycle 5); raw 1152×712 → `TC-06.png` exactly **1152×648**; godot exit 143. Sub-checks (all PASS, fresh measurements — SSAO dither re-measured, not copied): (a) both pinned log lines verbatim + 11 tick lines + 0 SCRIPT ERROR; (c) lane-vs-base contrast **17/18/11/11 → worst 11 ≥ 8** (identical to cycle-5 pins; heartwood-vs-base 132; bg (11,13,22)); (d) x=300 ordered bands: top rows 86..498 (max lum 85.0, (107,87,61)) → side strip row 499 (70,80,67) lum 72.3 < 85.0 → bg row 500+; (e) all 4 corner pins on board (not bg±3): (0,0)→(179,85), (23,0)→(1077,187), (0,15), (23,15); top-edge slope **0.1135 ≈ 0.1134 ± 0.05** (yaw proof); (f) 104 grayish sprite pixels in march-lane region (first (110,116,119) ≈ cycle-5 (113,116,119)) + 1547 non-ground in bulb region → sprites face camera, no edge-on degeneracy. Visual inspection: angled yaw board, extrusion side band, SSAO contact darkening, HUD tick 696. → `TC-06.png` + `TC-06.log` + `TC-06.pil.log` |
| TC-07 | regression | headless | **PASS** | Full Game suite exit 0: **Total 129 / Passed 129 / Failed 0**. Wiring-guard pins green inside the suite — 13 pin lines: SpriteQaHookTests 3/3, SceneBindingTests **6/6**, GridContrastTests 4/4 (no pin deleted; worklog's earlier “5/5” for SceneBinding was a miscount, corrected in worklog). Smoke log shows boot + 5 `Bloomfall sim tick` lines (scripted-loop/InputMapper wiring intact, M3a-001); TC-06 GUI log shows hook lines + `plant (11,8) ok=True`. → `TC-07.log` |

## Bugs

None.

## Deviations / notes

1. **CI `godot-boot` not locally verifiable** — deferred to the step-7 PR per the
   plan's coverage map (CI is authoritative). Local gates (TC-05) fully covered.
2. **SceneBindingTests pin count**: worklog entry for TC-07 said 5/5; the detailed
   suite log shows 6/6 (total guard pins 13, not 12). Report reflects the log.
3. **PIL probe v1 → v2**: first probe's band logic consumed the side strip into
   the top band (side lum 72.3 vs threshold 50) and naive edge scans picked up HUD
   text pixels; v2 splits bands at lum 75 and uses a warm-board filter (r−b ≥ 20).
   Measurements re-taken fresh on the new capture, not copied from cycle 5.
4. **Window size quirk**: `--resolution 1152x648` flag doesn't take on this host
   (window stays 576×356 pt, as recorded in the step-5 worklog); the 576×324
   content viewport is exactly 16:9, so the 64-px-titlebar crop still lands on
   exactly 1152×648 and ortho Size is exactly the pinned 1045.985.
5. All step-5 work remains **uncommitted** on the branch; this QA run made no code
   changes. Evidence lives in `PROGRESS/shared/M3a-007-25d-depth-pass/evidence/`.

## Evidence index

- `PROGRESS/shared/M3a-007-25d-depth-pass/evidence/TC-01.log`
- `.../TC-02.log`
- `.../TC-03.tests.log`, `.../TC-03.smoke.log`
- `.../TC-04.log`
- `.../TC-05.log`
- `.../TC-06.png`, `.../TC-06.log`, `.../TC-06.pil.log`
- `.../TC-07.log`