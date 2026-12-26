# BUG-05: SeamGap crease darkens only 1.8/255 < 2 at tile seams — still not readable at 64 px scale

- Severity: MAJOR
- Test case: TC-07 (d)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes (SeamGap = 4f BoxMesh inset, SSAO 16/2.0); GUI frame 150 (seed 1234),
  fog ON shipped frame.
- Expected (plan TC-07 d): 3×3 patch at row 14/15 seam (547,502) mean luminance
  ≤ mean of tile-center luminances (551,490)/(544,515) − 2 (loop-1 FAIL
  baseline: delta 0.0 both frames, coplanar tops).
- Actual: seam 3×3 (547,502) = (131.7,89.0,42.0) lum 94.7 vs tile-centre mean
  lum 96.5 → delta **1.8** (< 2). Reproduced at a second seam (620,510): same
  1.8. A third probe (700,502) reads 0.0. The seam row renders (131,88,41) vs
  top face (133,91,44) — the 4-unit gap (~1.6 px on screen at this ortho scale:
  y-pitch 25.10 px per 64 units) shows the extruded box sides / fog-filled void,
  which under the warm rig + fog is barely darker than the lit top face. SSAO
  16/2.0 adds no measurable darkening on top (loop-1's column scan found zero;
  loop-2's seam row is uniformly (131,88,41) across the gap width).
- Root cause: the geometric gap is real but too shallow in screen space (4 world
  units ≈ 1.6 px vertically) and the "void" it reveals is not dark — it is
  ambient-lit box sides plus warm fog haze at ~9% depth. The crease needs either
  a wider gap (SeamGap 4f → 8f+), a darker void beneath (ground plane / void
  color), or SSAO strong enough to darken the gap walls at radius 16.
- Fix direction (implementer): widen SeamGap and/or darken what the gap reveals;
  verify the seam row reads ≥ 2/255 darker than tile centers at BOTH row seams
  and at least one column seam. Loop-1 baseline 0.0 → current 1.8 is progress
  but still under the bar.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log (seam measurements +
  multi-seam probes), TC-06.day.png.