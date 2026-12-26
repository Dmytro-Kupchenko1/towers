# BUG-04: lane_east fog-on contrast 5.0/255 < 8 — warm fog + AgX compression eat the lane margin

- Severity: MAJOR
- Test case: TC-06 (d)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes (QA loop 2 rig: fog density 0.00005, FogLightColor (0.80,0.58,0.34),
  FogLightEnergy 2.0); SyncData → build → GUI run frame 150 (seed 1234),
  fog ON and fog-off control.
- Expected (plan TC-06 d): max-channel diff lane_east (826,365) vs adjacent
  soil (780,386) ≥ 8/255 with fog ON. impl-report expected ≈ 8–9 (fog ≤ ~10%
  at lane depth caps the loss).
- Actual: fog ON lane_east (826,365) = (141,97,47) vs soil (780,386) =
  (136,93,46) → max-channel diff **5.0** (< 8). lane_north 19.6 passes.
  Fog-off control (TC-06b.day-nofog.png): lane_east (115,74,29) vs soil
  (107,70,28) → diff **exactly 8.0** — the rig alone barely holds the bar
  (loop-1's old rig measured 9.0 nofog; the BUG-03 R-cooling ambient 0.85→0.80
  / key 1.0→0.95 cost ~1.0 because Lane albedo (0.22,0.20,0.14) is R-dominant
  against G-lean soil (0.13,0.16,0.12)).
  Fog-on loss breakdown: ~9.3% fog at lane depth (world dist ~1963) scales the
  8.0 delta to ~7.3 by transmittance alone; the rest is AgX compression — the
  bright warm FogLightEnergy 2.0 haze raises scene luminance (soil lum 61.4
  nofog → 101.7 fog-on) into AgX's shoulder, compressing the R delta further
  to 5.0. Loop-1 values for reference: east 2.0 shipped (fog wash), 9.0 nofog.
- Root cause: the lane-vs-soil margin has no slack anywhere in the chain:
  R-cooled rig (8.0 nofog) × fog transmittance (→~7.3) × AgX shoulder at raised
  luminance (→5.0). The ≥ 8 bar needs either a brighter/more-contrasting Lane
  albedo (Lane (0.22,0.20,0.14) is the dimmest non-soil kind), lower
  FogLightEnergy/density, or a soil that is darker under the warm rig.
- Fix direction (implementer): lift Lane albedo contrast vs Tile soil (e.g.
  raise Lane G/R or luminance — lane_north's 19.6 passes only because its soil
  reference happens to render darker; the east lane's reference does not), or
  cut FogLightEnergy 2.0 → ~1.0 / density toward the 4e-5 band floor to keep
  scene luminance out of the AgX shoulder at lane depth. Re-measure BOTH lanes
  fog-on; keep fog-off ≥ 8 as the rig floor.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-06.log (fog-on + fog-off
  control measurements), TC-06.day.png, TC-06b.day-nofog.png.