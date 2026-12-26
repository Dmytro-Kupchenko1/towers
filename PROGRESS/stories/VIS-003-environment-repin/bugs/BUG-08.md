# BUG-08: column seams render as BRIGHT background void (+32..+36), not a dark crease — SeamGap 8f darkening only works on row seams

- Severity: MAJOR
- Test case: TC-07 (d)  (loop-1 BUG-02 / loop-2 BUG-05, still failing on the
  column-seam component)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes (SeamGap 8f, SSAO 20/3.0, BoxMesh 56×16×56 inset); GUI shot frame 150
  (seed 1234), fog ON shipped frame `TC-06.day.png` + fog-off control
  `TC-06b.day-nofog.png`. Column seam probes in plain soil row 14 (map data:
  tiles (2,14)/(3,14), (5,14)/(6,14), (8,14)/(9,14) are all soil — no lane/vent/
  root in row 14): screen px (180,447), (258,456), (415,474); row-seam probes
  (547,502) and (620,510) per plan.
- Expected (plan TC-07 d): 3×3 seam patch mean luminance ≤ tile-centre mean − 2
  at row seam (547,502) AND second row seam (620,510) AND ≥ 1 column seam.
  impl-report expects delta ≈ 4–10 at all of them ("gap walls N·L ≈ 0.57 + SSAO
  20/3.0 contact darkening").
- Actual (fog ON): row seam (547,502) 3×3 lum 92.0 vs tile-centre mean 94.6 →
  **−2.6 PASS** (barely; loop-2 FAIL 1.8). Second row seam (620,510) lum 91.6 vs
  94.5 → **−2.9 PASS** (loop-2 FAIL 1.8). Column seams ALL FAIL, and in the
  wrong direction: (180,447) seam (158,128,69) lum 130.4 vs sides (111,97,38)/
  (111,96,38) lum ≈ 95 → **+35.1 BRIGHTER**; (258,456) **+35.6**; (415,474)
  **+31.7** (loop-2 column baseline 0.0). The seam patch colour (158,128,69) is
  the fog-dimmed background (bg (5,5) = (184,144,94)) seen THROUGH the vertical
  x-gap: an 8-unit-wide vertical slot at 40° camera elevation exposes the void
  below the 16-unit extrusion, i.e. the warm background, not a dark crease. The
  ±X-facing gap walls get ZERO key (the key light travels purely in the YZ plane,
  rotation X only — N·L = 0 for both x-walls), so the only bright thing visible
  through the slot is the background. Row seams work because the horizontal
  y-slot exposes the +Z-facing wall of the north tile (key N·L ≈ 0.57 — distinctly
  dimmer than the lit top) plus a sliver of void and SSAO 20/3.0 contact
  darkening, netting slightly darker (−2.6/−2.9).
- Root cause: the impl-report's "gap walls N·L ≈ 0.57" expectation applies to the
  +Z-facing (row-seam) walls only. For column seams the visible content is
  background-through-void, which is BRIGHTER than the lit soil top (lum ≈ 95 vs
  ≈ 130 fog-on). SSAO 20/3.0 cannot darken what is sky. SeamGap 8f widened the
  hole enough to see the sky through it.
- Fix direction (implementer): make the column-seam void read dark — e.g. a dark
  ground/void plane under the grid (or extend the box extrusion / add a filler
  quad) so the gap reveals a dark surface instead of the background; or darken
  the background's contribution at grid depth; or shrink the effective x-gap
  while keeping the y-gap. Whatever is chosen must make ≥ 1 column seam probe
  ≤ tile-centre − 2 fog-on. Row seams currently pass by only 0.6–0.9 margin —
  keep them passing after the fix.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log (d measurements),
  TC-06-07.pil.txt, TC-06.day.png, TC-06b.day-nofog.png.