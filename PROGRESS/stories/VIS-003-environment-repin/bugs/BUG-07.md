# BUG-07: marker hue flip unfixed on the shipped frame — heartwood/root render R-dominant under warm fog, soil is ember-warm

- Severity: MAJOR
- Test case: TC-07 (e)  (loop-1 BUG-03, still unfixed on the shipped frame)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes (Heartwood albedo (0.32,0.66,0.28), RootNode (0.24,0.45,0.26), warm
  FogLightColor (0.80,0.58,0.34) energy 2.0, ambient R 0.80 / key R 0.95);
  GUI shot frame 150 (seed 1234), fog ON shipped frame + fog-off control.
- Expected (plan TC-07 e): heartwood (592,339) 5×5 mean G > R + 6; root (560,309)
  G > R + 3; soil baseline (581,234) R − G < 8 (soil must not read ember-warm).
  impl-report expected heartwood ≈ +30–50, root ≈ +15–25.
- Actual (fog ON shipped): heartwood (592,339) = (149,147,65) **G−R = −2.0**
  (< +6; loop-1 shipped was +1). Root (560,309) = (143,122,58) **G−R = −21.0**
  (< +3; loop-1 shipped +1). Soil (581,234) = (139,96,48) **R−G = 43.0 ≥ 8** —
  soil renders ember-warm, hue-identical to vent_north (125,83,43) R−G = 41.4;
  loop-1's soil R−G = 1.0 was a cool-fog-wash artifact, not a rig property.
  Fog-off control (TC-06b.day-nofog.png): heartwood (131,141,50) **G−R = +10**
  (PASSES > +6 — the albedo lift works without fog; loop-1 nofog was −10),
  root (119,108,42) **G−R = −11** (FAILS > +3 even fog-off; loop-1 nofog −24).
  Root luminance 121.8 ≥ soil (521,305) 100.5 + 5 PASSES (delta 21.3). Vent
  R−G: north 41.4, east 68.4, both ≥ 8 PASS.
- Root cause: the albedo lift (Heartwood G/R 2.06, RootNode G/R 1.88) is present
  and flips heartwood G-dominant fog-off, but two effects eat it on the shipped
  frame: (1) the warm FogLightColor (0.80,0.58,0.34) at energy 2.0 paints a warm
  haze over the whole grid (~9% at marker depth) that AgX yellow-shifts, flipping
  heartwood back to R−2; (2) RootNode's G/R 1.88 never wins against the warm
  R-biased ambient (0.80/0.62) + key (0.95) + AgX compression even fog-off
  (−11), so the root marker is unrecoverable without cooling the rig or lifting
  its saturation further. Meanwhile the same warm fog makes the SOIL ember-warm
  (R−G 43), destroying the "soil is not ember" half of the hue separation.
- Fix direction (implementer): cool/de-saturate the key+ambient R bias and/or cut
  FogLight energy so the G-dominant albedos survive AgX on the fog-on frame; lift
  RootNode saturation (G/R 1.88 → ~2.5+) so it wins fog-off too; verify soil
  R−G < 8 on the shipped frame. Re-measure all three (heartwood, root, soil) fog
  ON, with the fog-off control as the albedo floor.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log (e measurements +
  fog-off bisection), TC-06.day.png, TC-06b.day-nofog.png, TC-07.vent.png.