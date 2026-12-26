# BUG-10: soil still reads ember-warm fog-on — R−G = 16.0 ≥ 8 at (581,234); the warm fog re-adds the R bias the olive band-1 hue removed

- Severity: MAJOR
- Test case: TC-07 (e)  (loop-2 BUG-07 soil component, still failing fog-on)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes (SoilHues[1] "#8b5a2b" → "#7d7a30" olive R−G 3, warm FogLightColor
  (0.80,0.58,0.34) energy 1.0 density 0.00004, ambient R 0.75 / key R 0.90);
  GUI shot frame 150 (seed 1234), fog ON `TC-06.day.png` + fog-off control
  `TC-06b.day-nofog.png`. Soil probe (581,234) 5×5 per plan.
- Expected (plan TC-07 e): soil baseline (581,234) R − G < 8 fog ON (impl-report
  expects ≈ 4–6 after the band-1 hue change + thin fog; loop-2 FAIL was 43.0).
  Fog-off control as the albedo floor.
- Actual (fog ON): soil (581,234) 5×5 = (113,97,39) **R−G = 16.0 ≥ 8** — soil
  still reads ember-warm (loop-2: 43.0 → the olive hue helped, 43 → 16, but did
  not cross the bar). Fog-off control: (98,91,32) **R−G = 7.1 < 8 PASS** — the
  rig+albedo floor is fine; the warm fog is what pushes it over. Single pixel
  (581,234): fog-on (113,97,39) R−G 16, fog-off (98,91,32) R−G 7 — same story.
- Root cause: the fog-on soil pixel is a blend of (a) the lit soil top, which
  carries a warm-rig R bias (fog-off R−G ≈ 7 already), (b) the 0.5-alpha olive
  band-1 tint (R−G 3 — neutral now), and (c) the warm fog haze FogLightColor
  (0.80,0.58,0.34) (R−G ≈ 0.22/255-encoded bias per unit fog) at ~7–9% at this
  depth. (c) adds ≈ +9 R−G on top of (a)+(b)'s ≈ 7. The impl-report's expected
  ≈ 4–6 assumed the fog contribution would be ≈ 0–2; at energy 1.0 / density
  4e-5 it is still ≈ +9 because the fog colour itself is strongly R-biased.
  Marker hues are fixed (heartwood G−R +25 fog-on / +33 fog-off, root +11 / +21 —
  all PASS), so this is purely the soil-vs-fog term.
- Fix direction (implementer): cool the fog colour's R bias (e.g. FogLightColor
  toward (0.70,0.58,0.36)-ish while keeping R>G>B for the warm-fog pin), and/or
  thin the fog further at soil depth, and/or push band-1 hue slightly G-dominant
  (R−G < 0) so the 0.5-alpha blend cancels the rig's +7. Keep heartwood/root
  G−R margins (they have 5–8 points of slack) and the far−near fog delta ≥ 2
  (currently 3.6 — thinning further eats into it; TC-06 c is the binding
  constraint). Record the fog-on soil R−G exact value.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log (e measurements),
  TC-06-07.pil.txt, TC-06.day.png, TC-06b.day-nofog.png.