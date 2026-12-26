# BUG-09: vent_east base contact ring still fails — fog-on +39.8 BRIGHTER than soil, fog-off +0.6 (needs ≤ −2); ring probes land on the grid-edge gap

- Severity: MAJOR
- Test case: TC-07 (d2)  (loop-1 BUG-02 ring component / loop-2 BUG-06, still
  failing after the L6 fix)
- Repro: branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted story
  changes (VentColor (0.22,0.12,0.08), SSAO 20/3.0, SeamGap 8f); GUI shot frame
  150 (seed 1234), fog ON `TC-06.day.png` + fog-off control
  `TC-06b.day-nofog.png`. vent_east is tile (23,8) — the LAST grid column
  (grid is 24×16, heartwood.json). Ring probes per plan: east (1039,387),
  west (1003,387); soil baseline (780,386) 5×5.
- Expected (plan TC-07 d2): east ring (1039,387) 3×3 mean luminance ≤ soil
  (780,386) 5×5 mean − 2 fog ON (impl-report expects ≈ 88–96 vs 98.7 after the
  VentColor darken); fog-off control ≈ 66–72 vs 74.8 (−2 floor).
- Actual (fog ON): east ring (1039,387) 3×3 = (165,133,74) lum **135.5** vs soil
  (780,386) 5×5 lum **95.7** → **+39.8 BRIGHTER** (loop-2 FAIL +62.3 — improved
  but still fails ≤ −2 = 93.7). West ring (1003,387) also 135.5 (reference).
  Fog-off control: east ring lum **88.7** vs soil **88.2** → **+0.6** (loop-2
  −0.3; needs ≤ −2 = 86.2). Pixel dump of row y=387: the vent tile top itself
  renders (117–118, 95, 36) lum ≈ 95.6 ≈ soil (the darken works — vent R−G = 22.7
  passes TC-07 a), but x ≥ 1040 is (165,133,74) → (184,144,94) = background: the
  ring points sit on the vent tile's EAST EDGE, which is the GRID EDGE (x=23 is
  the last column) — the SeamGap there opens onto the bright background void, not
  onto soil. There is no soil to the east of vent_east for a contact ring to sit
  on. Fog-off: the edge gap reads (88.7) vs soil (88.2) — the dark background
  (72,46,21) through the gap nearly cancels, still no −2 contact darkening.
- Root cause: two stacked problems. (1) Probe geometry: the plan's ring points
  (loop-1 BUG-02 evidence) are on the grid-edge gap, where the "contact ring"
  is really background-through-void — fog-on it is +40 brighter than any soil,
  fog-off it is neutral. (2) Substance: even accounting for that, SSAO 20/3.0
  produces no measurable contact darkening anywhere around the vent base — the
  vent tile top is coplanar with its soil neighbours (markers are albedo variants,
  not lifted meshes), and the only crease is the SeamGap, which at the grid edge
  reveals sky. The vent_north vent (12,0) has soil on all sides and was not
  probed — a fair ring test needs a vent with soil around it (vent_north) or a
  ring point on the vent tile's own top face near a seam.
- Fix direction (implementer): make the vent-base contact ring read ≤ soil − 2:
  e.g. darken the grid-edge void (same lever as BUG-08), or give markers a real
  lifted base with an SSAO-readable contact crease, or re-probe on vent_north's
  soil-surrounded base. Keep vent R−G ≥ 8 (currently 22.7/24.2 PASS). Record both
  frames.
- Evidence: PROGRESS/shared/VIS-003/evidence/TC-07.log (d2 measurements + pixel
  dump), TC-06-07.pil.txt, TC-06.day.png, TC-06b.day-nofog.png.