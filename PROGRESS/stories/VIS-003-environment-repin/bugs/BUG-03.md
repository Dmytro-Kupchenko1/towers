# BUG-03: G-dominant Heartwood/RootNode markers render R-dominant yellow — hue-order separation fails

- Severity: MAJOR
- Test case: TC-07 (e)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes; GUI shot frame 150 (seed 1234), fog on and fog-off control.
- Expected (plan TC-07 e): heartwood (592,339) 5×5 mean G > R + 6; root (560,309)
  G > R + 3 (albedos Heartwood (0.45,0.65,0.30), RootNode (0.30,0.42,0.25) are
  G-dominant per GridRenderer.cs lines 111-112).
- Actual: heartwood (592,339): shipped (104,105,93) G−R = **+1** (fail); nofog
  (150,140,54) G−R = **−10** (fail). Root (560,309): shipped (95,94,92) G−R =
  **+1** (fail); nofog (128,104,41) G−R = **−24** (fail). Both markers render
  R-dominant yellow-brown on screen despite G-dominant albedos: the warm rig's
  light is R-biased (ambient (0.85,0.62,0.38) R/G≈1.37, key (1.0,0.80,0.55)
  R/G=1.25) and AgX yellow-shifts saturated warms, flipping the albedo's
  G/R≈1.4 dominance. Root luminance ≥ soil+5 passes (104.6 vs 75.0 nofog) and
  soil baseline R−G = 1.0 < 8 passes, so vent R-domination and soil-not-ember hold;
  the G-dom pair (heartwood/root ring) does not read as green against soil.
- Fix direction (implementer): either cool/de-saturate the key+ambient R bias for
  the G-dominant markers' sake, lift marker saturation, or re-pin the criterion to
  luminance+chroma separation that survives AgX; as shipped the plan's hue ordering
  for heartwood/root is false on screen.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log, TC-06.day.png,
  TC-06b.day-nofog.png, TC-07.vent.png.
## Loop-2 re-verification (QA loop 2 of 2, branch @ 03610e5 + uncommitted fix)

**Status: UNFIXED on the shipped (fog-on) frame.** The fix lifted the marker
albedos (Heartwood → (0.32,0.66,0.28) G/R 2.06, RootNode → (0.24,0.45,0.26)
G/R 1.88) and removed the cool fog wash, but TC-07 (e) still fails shipped:

- heartwood (592,339) fog-on (149,147,65) **G−R = −2.0** (< +6; loop-1 +1).
  Fog-off control (131,141,50) **G−R = +10 PASSES** — the albedo lift works
  without fog (loop-1 nofog was −10), but the warm FogLight energy 2.0 haze +
  AgX yellow-shift flip it back negative on the shipped frame.
- root (560,309) fog-on (143,122,58) **G−R = −21.0** (< +3; loop-1 +1);
  fog-off (119,108,42) **G−R = −11 FAILS too** — RootNode's G/R 1.88 never wins
  against the warm R-biased rig + AgX even fog-off (loop-1 nofog −24).
- soil (581,234) fog-on **R−G = 43.0 ≥ 8** — soil now renders ember-warm,
  hue-identical to vent_north (R−G 41.4); loop-1's soil R−G = 1.0 was a
  cool-fog-wash artifact, not a rig property. The "soil is not ember" half of
  the separation is gone.
- root lum 121.8 ≥ soil+5 PASS; vent R−G north 41.4 / east 68.4 both ≥ 8 PASS.

→ BUG-07. The hue-order separation for heartwood/root is still false on screen.
Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log, TC-06.day.png,
TC-06b.day-nofog.png, TC-07.vent.png.
