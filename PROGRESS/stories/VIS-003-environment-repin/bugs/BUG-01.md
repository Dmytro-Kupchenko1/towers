# BUG-01: Exponential fog at 0.0008 density washes the whole warm rig to cool gray

- Severity: MAJOR
- Test case: TC-06 (a), (c), (d lane_east); TC-07 (a vent_north)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes; SyncData → `dotnet build` → GUI run `Godot . -- --qa-shot=<png>`
  (seed 1234, frame 150). Runtime env dump confirms fog=True/Exponential/0.0008/
  0.4 with FogLightColor = Godot default **(0.518, 0.553, 0.608)** (cool bluish-gray).
- Expected (plan TC-06): (a) background (5,5) R>G>B and R−B ≥ 12; (c) far-strip
  mean luminance − near-strip ≥ 2 and far R>G>B; (d) lane-vs-base ≥ 8/255 both lanes.
- Actual: shipped frame background (5,5) = **(84,91,101)** — cool, R−B = −17;
  far−near luminance delta **1.3** (< 2) and far strip not R>G>B; lane_east
  max-channel diff **2.0** (< 8; lane_north 14.6 passes). Fog-off control
  (TC-06b.day-nofog.png): background (72,46,21) warm R−B=51, lane_east diff 9.0 —
  the warm rig itself is correct; the fog is the wash.
- Root cause: world depth is in the thousands (camera ~2020 units out, grid span
  ~2600, far plane 6000). fog(d) = 1−exp(−0.0008·d) gives 76% at the near grid,
  88% at the far grid, **99.2% at the background** — everything is fog color, and
  the default fog color is cool blue-gray. The Boot.cs comment's "≈ 12% over the
  grid's ~2600 view-depth span" computed transmittance (e^−2.08 = 0.125), not fog
  amount (0.875); the density is ~10× too high for this scale, and FogLightColor
  was never set warm.
- Fix direction (implementer): drop FogDensity to ~1–2e-4 (partial fog across the
  grid span: ~30% near → ~60% far, delta ≥ 2 luminance, background still mostly
  warm) and/or set `FogLightColor` warm amber; verify background (5,5) R>G>B on a
  fresh GUI shot.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-06.log, TC-06.day.png,
  TC-06b.day-nofog.png, TC-06b.run.log (QA-ENVDUMP line).
## Loop-2 re-verification (QA loop 2 of 2, branch @ 03610e5 + uncommitted fix)

**Status: FIXED.** The fix (fog density 0.0008 → 0.00005, FogLightColor → warm
(0.80,0.58,0.34), FogLightEnergy 2.0) resolves all three of BUG-01's shipped-frame
measurements (TC-06, seed 1234, frame 150):

- (a) background (5,5) = (214,180,137), R>G>B, **R−B = 77 ≥ 12** PASS (loop-1
  FAIL: (84,91,101) R−B = −17).
- (c) far-strip lum 106.5 − near-strip lum 98.7 = **delta 7.8 ≥ 2** PASS, far
  (144,101,52) **R>G>B** PASS (loop-1 FAIL: delta 1.3, far (88,89,94) cool).
- (d) lane_north 19.6 PASS; the fog wash itself is gone.

Residual: lane_east fog-on diff is still 5.0 < 8, but that is now a *different*
cause (R-cooled rig margin + warm-fog transmittance + AgX shoulder), filed as
BUG-04 — not the cool fog wash of BUG-01. BUG-01's own criteria (a)/(c) pass.
Evidence: PROGRESS/shared/VIS-003/evidence/TC-06.log, TC-06.day.png.
