# BUG-01: 2.5D grid renders at 2× the pick-mapping pitch; base soil tiles invisible (albedo == clear color); both vents off-screen

> **STATUS: FIXED (step 5 loop 1), re-verified by step 6b QA loop 1 on 2026-12-24.**
> L1-A: `ViewMath.FitCamera` full-height ortho `size` (Size 950.4 @1152×648; `QA-CAM size=950,4`
> in `TC-10.loop1.log`); screen mapping unchanged (43.6/21.8 px/tile pins re-verified TC-06/07).
> L1-B: programmatic WorldEnvironment (dark-night background, AmbientSource.Color 1.0) +
> straight-down DirectionalLight3D 1.25; AmbientCompensation 3→1.5; TintAlpha 0.35→0.5.
> QA re-run: all 10 TC-10 criteria PASS (`TC-10.loop1.pil.log`: south row diff 101, lane-vs-base
> 12, heartwood-vs-base 70, sprite band 5781, march 6905, HUD 1348/543, meter green-dominant);
> vents on-screen (diff 194/192), all four corners render (diff ~101–102). See
> `test-report.md` § Loop-1 re-verification and `TC-10.loop1.wave1.*.png`.

- Severity: MAJOR
- Test case: TC-10 (AC 9; degrades AC 3/4/5/7 visual verification)
- Repro: branch `sdlc/M3a-003-25d-view-conversion`, HEAD `381be7a` + uncommitted story diff; seed 1234; GUI run `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot . -- --qa-shot=<prefix>` (QA Hook B, 3-frame capture at forced 1152×648); PIL pixel checks per test-plan TC-10 screen-math section.
- Expected (mechanical criteria, test-plan TC-10):
  - (2c) south row pixel(598,488) differs from background pixel(5,5) by ≥ 10 in any channel;
  - (3b) lane pixel(598,226) vs base pixel(554,226) differ by ≥ 8;
  - (implicit AC 9) base tiles, lane tiles, and both vents visually distinguishable on the angled grid.
- Actual:
  - (2c) FAIL: pixel(598,488) == background exactly — diff 0. The 358 `Ground_Base` MultiMesh instances render **pixel-identical to the environment clear color** (87,60,31 in-run; (83,61,36) in screen capture): the base soil is visually nonexistent. Proof the mesh draws: runtime `MaterialOverride` magenta probe on `Ground_Base` (frame 149) makes every base tile appear across the window as (104,53,67) in `TC-10.wave1.a.png` — so the MultiMesh renders, but the shipped base albedo is indistinguishable from the background.
  - (3b) FAIL: lane(598,226) vs base(554,226) diff 6 (< 8). Lane tint (SoilTintView, alpha 0.35) yields (93,64,33) vs background (87,60,31) — a near-invisible band.
  - Render/pick projection mismatch: the grid renders at ~2× the tile pitch of the pick mapping. Measured render projection `screen_x = 619 + (wx−800)×1.3635`, `screen_y = 344 + (wz−544)×0.6875` → 87.3 px/tile x, 44 px/tile y; `ViewMath` pick mapping (and the plan's screen pins) is 43.6/21.8 px/tile. They agree only at the heartwood center (619,344). Consequences: tile (0,0) renders off-screen at (−461,−23); the visible grid spans only tiles ~5..18 × 0..15; **vent_north renders at screen y ≈ −2 and vent_east at x ≈ 1569 (> 1152) — both off-screen**.
  - Runtime probe `QA-CAM size=475,2 pos=(768,1000,2244.05) rot=(-30,0,0)` confirms the camera takes `ViewMath.FitCamera`'s Size=475.2 (margin 1.1, width-bound). Godot 4.8's orthographic `size` is the **full** frustum height, while `ViewMath.FitCamera`/`WorldToScreen`/`TileFromScreen` treat it as the **half** height (px/unit = viewportH/(2·Size) = 0.6818 instead of the actual 648/475.2 = 1.3635) — the 2× factor is exactly this half/full-height convention mismatch.
  - MultiMesh inventory is otherwise correct (`QA-GRID`: Ground_Base 358, Ground_Vent 2, Ground_Lane 15, Ground_RootNode 8, Ground_Heartwood 1, all visible=True); heartwood disc (119,139,60) and root-node ring (100,96,51) do render (as a 3×3-tile panel + disc around (619,345)).
- Pre-existing, not QA-induced: step 5's own `evidence/ac9-wave1-2.5d.png` (1152×712) shows the same defect (base invisible, grid overflowing, vents off-screen).
- Evidence:
  - `PROGRESS/shared/M3a-003-25d-view-conversion/evidence/TC-10.log` (QA-CAM/QA-GRID/QA-MAGENTA/QA-SHOT lines)
  - `PROGRESS/shared/M3a-003-25d-view-conversion/evidence/TC-10.pil.log` (per-criterion pixel diffs)
  - `PROGRESS/shared/M3a-003-25d-view-conversion/evidence/TC-10.wave1.ref.png` / `.a.png` (magenta base probe) / `.b.png`
  - `PROGRESS/shared/M3a-003-25d-view-conversion/evidence/TC-10-magenta.log`
  - `PROGRESS/stories/M3a-003-25d-view-conversion/evidence/ac9-wave1-2.5d.png` (step-5 capture, same defect)
- Suggested fix direction (for step 5, not applied here): make `ViewMath` ortho math use Godot's full-height `size` convention (or halve `FitCamera.Size`), and give `Ground_Base` an albedo visibly distinct from the environment clear color (lane tint alpha likewise too low to read at ≥8 diff).