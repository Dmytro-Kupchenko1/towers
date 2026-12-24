---
story-key: M3a-003-25d-view-conversion
step: 6b
subject: PROGRESS/stories/M3a-003-25d-view-conversion/test-plan.md + PROGRESS/stories/M3a-003-25d-view-conversion/impl-report.md
subject-revision: 381be7a + 51fd7f02 + cdbe1db9
produced-at: 2026-12-24 20:52
---

# Manual QA Report: M3a-003-25d-view-conversion

## Verdict: PASS

Loop-1 re-dispatch after the original FAIL (BUG-01). All 13 cases now pass or are
deferred-by-plan: TC-10 re-runs clean under step 5 loop 1's ortho/lighting fix
(L1-A full-height ortho `size`, L1-B WorldEnvironment + DirectionalLight3D), and the
affected cases (TC-02/03/04/06/07/12) re-verified green. TC-13 remains deferred to
step 7 (CI-only `godot-boot`), per the plan's own disposition.

Provenance note: `test-plan.md` sha256-first-8 is unchanged (`51fd7f02`, dispatch value
kept). `impl-report.md` gained the Loop 1 section after the original dispatch, so its
hash is now `cdbe1db9` (was `4e58d13e` pre-loop-1) — recorded as true, not copied.

## Environment

- HEAD: `381be7a` (branch `sdlc/M3a-003-25d-view-conversion`; story + loop-1 changes uncommitted — step 7 owns the commit).
- Godot: `/Applications/Godot_mono.app/Contents/MacOS/Godot` — 4.8.stable.mono official 6b1d9928d (Metal/Forward+, Apple M1 Max).
- Seeds: 1234 (Boot pin) for all runtime cases.
- Stale-assembly checklist re-run before loop-1 captures: `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` (0 warn / 0 err) → fresh Godot process per run.
- QA hooks A/B re-added as throwaway scaffolding for the loop-1 captures (they were stripped by the prior QA run), then stripped again; post-strip rebuild 0/0, suites 284/107/57 green.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 | headless | PASS | evidence/TC-01.log (knowledge entry D1–D4 greps all match; unchanged by loop 1) |
| TC-02 | AC 2 | headless | PASS (re-run) | evidence/TC-02.loop1.log (desktop+mobile `forward_plus` ×1, gl_compatibility 0, ProjectConfigTests 2/2) |
| TC-03 | AC 2, AC 8 (boot), AC 3/4 boot-safety | headless | PASS (re-run) | evidence/TC-03.loop1.log (boot line + 5 tick lines, 0 errors, exit 143) |
| TC-04 | AC 8 (scripted-loop), AC 6 | headless | PASS (re-run) | evidence/TC-04.loop1.log (planted (11,8) ok=True, Ready ok=True, wave 2 active, wave advance, 0 FAILED) |
| TC-05 | AC 3 | headless | PASS | evidence/TC-05.log (SceneBinding 6/6; tscn/Boot pins; unchanged by loop 1) |
| TC-06 | AC 6 (pure math) | headless | PASS (re-run) | evidence/TC-06.loop1.log (ViewMath 13/13 incl. new full-height pins, ClickToPlant 3/3) |
| TC-07 | AC 6 (runtime picking) | headless + gui | PASS (re-run) | evidence/TC-07.loop1.log — (554,335)→(11,8) Plant ok=True orgs=1; (510,335)→(10,8) None orgs=0; corners (0,0)/(23,15) exact. Screen math unchanged by L1-A. GUI injection caveat as before (Deviations 4); GUI-run equivalent verified in the prior loop (TC-07.gui2.log) |
| TC-08 | AC 4 | headless | PASS | evidence/TC-08.log (GridMeshLayout 5/5 + keep-green 6/6; unchanged by loop 1) |
| TC-09 | AC 5 | headless | PASS | evidence/TC-09.log (ViewNodeBinding 6/6 + keep-green 15/15 vs pin 14 — Deviation 3; 5 sprite PNGs) |
| TC-10 | AC 9 (+3/4/5/7 visual) | gui | **PASS (loop-1 re-run)** | evidence/TC-10.loop1.log (QA-CAM size=950,4), TC-10.loop1.pil.log, TC-10.loop1.wave1.{ref,a,b}.png — all 10 criteria PASS: (1) three pngs >10 KB; (2a) diff 208, (2b) diff 0<10, (2c) diff 101≥10; (3a) 70≥8, (3b) 12≥8; (4) 5781≥30; (5) 6905≥10; (6a) 1348≥15, (6b) meter (67,99,47) green-dominant, (6c) 543≥10. Extras: vents on-screen (north (598,160) diff 194, east (1078,335) diff 192), all four corners render (diff ~101–102). Visual: readable 2.5D scene — dark-night bg, visible base soil, north lane with marching Cinderlings, heartwood disc + root ring, east lane to vent, readable HUD |
| TC-11 | AC 7 | headless | PASS | evidence/TC-11.log (Hud 23/23, HudSnapshot 2/2, Hud.cs+DreamModal.cs diffs empty; unchanged by loop 1) |
| TC-12 | AC 10 | headless | PASS (re-run) | evidence/TC-12.loop1.log (sim diffs empty both ways, data diff empty, res/data clean, build 0/0, suites 284/107/57) |
| TC-13 | AC 8 (CI half) | deferred — step 7 PR | DEFERRED | CI-only; step 7 records the `godot-boot` job result in TC-13.log |

## Bugs found

- [BUG-01](bugs/BUG-01.md) — MAJOR, **FIXED in step 5 loop 1, re-verified by this QA loop-1 re-run** (see annotation at the top of the bug file and TC-10 loop-1 evidence). No new bugs.

## Loop-1 re-verification (BUG-01 fix)

Original FAIL: TC-10 (2c) south-row diff 0 (base tiles pixel-identical to clear color) and
(3b) lane-vs-base diff 6 < 8, plus 2× render/pick pitch mismatch and both vents off-screen.

Fix under test (impl-report.md § Loop 1): L1-A `FitCamera` full-height ortho convention
(Size 950.4 @1152×648, 1267.2 @800×600; camera position and screen mapping unchanged);
L1-B programmatic WorldEnvironment (dark-night background (0.04,0.05,0.09),
AmbientSource.Color energy 1.0) + straight-down DirectionalLight3D 1.25,
AmbientCompensation 3→1.5, TintAlpha 0.35→0.5, 4 new GridContrastTests pins.

QA re-run results: `QA-CAM size=950,4` confirms the full-height convention landed;
every original TC-10 criterion passes with wide margins (south row 101, lane-vs-base 12,
heartwood-vs-base 70); the two off-screen defects are gone (both vents and all four grid
corners render on-screen); the capture is visually a readable 2.5D wave-1 march scene
(strictly better than step 5's pre-fix `ac9-wave1-2.5d.png`). Picking pins re-verified
unchanged (TC-06 13/13 incl. the new `OrthoFit_FullHeightSemantics_GodotConvention`;
TC-07 corner/screen pins exact).

## Deviations

1. **QA hooks added by QA (both loops).** The plan's `--qa-pick` / `--qa-shot` hooks were
   absent from the step-5 tree; added as throwaway scaffolding in `Boot.cs` for TC-07/TC-10
   (loop 1: re-added, used, stripped again). Hook A forces 1152×648 because headless
   viewports are 64×64 regardless of project settings. Post-strip tree verified hook-free
   (grep 0 refs; rebuild 0/0; suites green).
2. **Test filters.** The plan's exact `--filter FullyQualifiedName=<Class>` matches nothing
   (test FQNs carry method names) — used class-scoped `FullyQualifiedName~<Class>`.
3. **TC-09 keep-green count.** Actual 15 vs the plan's pin 14; recorded, case still PASS.
4. **TC-07 GUI injection unreachable.** Synthetic HID events from this shell session never
   reach the Godot window (verified via screencapture + CGEventPost/System Events attempts);
   the hard headless criterion passes and the GUI-run synthesized-pick equivalent was
   verified in the prior loop (TC-07.gui2.log: QA-VIEWPORT 1152×648, QA-PICK (554,335)→
   (11,8) Plant, QA-PLANT ok=True orgs=1). Screen math is unchanged by loop 1, so the
   headless re-run pins apply to the GUI viewport as well.
5. **Step-5 capture size.** `ac9-wave1-2.5d.png` is 1152×712 vs the plan's 1152×648;
   loop-1 captures are exactly 1152×648.
6. **TC-13 deferred** to step 7 (CI-only job), per the plan's disposition.
7. **Provenance drift.** `impl-report.md` hash changed after the original dispatch
   (Loop 1 section appended): header records `cdbe1db9`, not the dispatch's `4e58d13e`;
   `test-plan.md` unchanged (`51fd7f02` kept).