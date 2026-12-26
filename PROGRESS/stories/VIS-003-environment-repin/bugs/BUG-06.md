# BUG-06: vent_east base contact ring inverted — east ring 62/255 BRIGHTER than soil, no contact AO

- Severity: MAJOR
- Test case: TC-07 (d2)  (loop-1 BUG-02's vent-base criterion, still unfixed)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes (SeamGap = 4f, SSAO 16/2.0, warm FogLight energy 2.0); GUI shot frame
  150 (seed 1234), fog ON shipped frame + fog-off control.
- Expected (plan TC-07 d2): 3×3 patch at the vent_east east-side ring (1039,387)
  mean luminance ≤ soil baseline (780,386) − 2 — a contact-AO ring darkening the
  vent base. Loop-1 FAIL baseline: east exactly equal to soil (75.0 vs 75.0).
- Actual (fog ON shipped): east ring (1039,387) 3×3 = (196,156,107) lum **161.0**
  vs soil (780,386) 5×5 lum **98.7** → east is **62.3/255 BRIGHTER** (need ≤ 96.7).
  The (196,156,107) band is the vent ember-glow / warm-fog haze (same colour
  family as the background (214,180,137)), not a dark contact ring.
  Fog-off control (TC-06b.day-nofog.png): east (1039,387) 3×3 = (112,69,27)
  lum **75.1** vs soil (780,386) lum **74.8** → delta **−0.3** (east ~0.3/255
  darker — essentially equal, i.e. SSAO 16/2.0 produces no measurable contact
  darkening even without fog). West ring (1003,387) fog-on recorded for
  reference (keyLight shadow side).
- Root cause: two compounding effects. (1) SSAO radius 16 / strength 2.0 still
  yields ~0.3/255 at the vent base — the lifted vent marker (scale 0.8, lift 1f)
  sits above a flat soil plane with no crease for AO to catch, so the "contact
  ring" is dominated by the directional key shadow, not contact AO. (2) With fog
  ON, the warm FogLight energy 2.0 + ember glow paint the east ring with the
  bright (196,156,107) haze band, inverting the criterion from "equal" (loop-1)
  to "62 brighter" (loop-2). The ring must read DARKER than soil; it reads
  brighter.
- Fix direction (implementer): give the vent base a real contact crease — deepen
  SSAO at marker bases (raise strength or add a dedicated base-occlusion decal),
  or darken the soil ring under each vent so the glow band lands on a darker
  baseline. Re-measure fog-on: east (1039,387) ≤ soil (780,386) − 2. Keep the
  fog-off control ≥ −2 as the AO floor.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log (d2 measurements +
  fog-off bisection), TC-06.day.png, TC-06b.day-nofog.png.