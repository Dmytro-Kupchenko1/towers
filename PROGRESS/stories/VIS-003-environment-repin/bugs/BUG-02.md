# BUG-02: SSAO 12/1.5 is invisible — zero contact darkening at tile seams or marker bases

- Severity: MAJOR
- Test case: TC-07 (d)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes; GUI shot frame 150 (seed 1234), fog on and fog-off control.
- Expected (plan TC-07 d): 3×3 patch at row 14/15 seam (547,502) mean luminance ≤
  mean of tile-center luminances (551,490)/(544,515) − 2 — "visible at 64 px tile
  scale (old radius 32 was invisible)".
- Actual: seam delta **0.0** in BOTH frames (shipped fog-on and nofog control).
  Column scan x=544, y=495..525 is perfectly uniform (108,70,27 nofog) — no seam
  darkening anywhere on tile tops. Around the lifted vent_east marker (spans
  x∈[1006,1036], y∈[377,395]) the soil ring shows only the keyLight's directional
  shadow on the west side ((1003,387)=(104,62,18), lum 67.7 vs soil 75.0); the
  east side ((1039,387)=(112,69,27), lum 75.0) is NOT darkened — no contact AO
  ring. Grid outer rim shows no AO falloff either.
- Root cause: all tile tops are coplanar (uniform BoxMesh extrusion, top face
  y=0, no gaps between tiles) → an interior row seam has no crease for SSAO to
  darken; radius 12 vs 32 changes nothing on a flat plane. The only AO-able
  geometry is the lifted markers/vents, and the measured ring is dominated by the
  directional shadow, not contact AO.
- Fix direction (implementer): give tiles a real seam/height variation (VIS-002
  territory) or verify SSAO against geometry that actually creases; as shipped,
  AC 2's "SSAO visible at 64 px tile scale" is unmet and the re-tune is cosmetic.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log, TC-06.day.png,
  TC-06b.day-nofog.png.
## Loop-2 re-verification (QA loop 2 of 2, branch @ 03610e5 + uncommitted fix)

**Status: UNFIXED.** The fix added SeamGap = 4f (BoxMesh inset) and raised SSAO
12/1.5 → 16/2.0, but both of BUG-02's criteria still fail on the shipped frame:

- (d) seam delta: seam 3×3 (547,502) lum 94.7 vs tile-centre mean lum 96.5 →
  **delta 1.8 < 2** (loop-1 FAIL baseline 0.0; reproduced 1.8 at a second seam
  (620,510), 0.0 at (700,502)). The 4-unit gap (~1.6 px on screen) reveals box
  sides / fog void (131,88,41) that are barely darker than the lit top face
  (133,91,44). SSAO 16/2.0 adds no measurable darkening on top. → BUG-05.
- (d2) vent_east base ring: east (1039,387) fog-on lum 161.0 vs soil 98.7 →
  **62.3/255 brighter** (need ≤ soil−2); fog-off control delta only −0.3 (no
  contact AO). Loop-1 baseline was exact equality (75.0 vs 75.0). → BUG-06.

AC 2's "SSAO visible at 64 px tile scale" remains unmet; the re-tune is still
cosmetic. Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log, TC-06.day.png,
TC-06b.day-nofog.png.
