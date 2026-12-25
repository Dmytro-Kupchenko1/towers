# BUG-02: SoilTint quad washes the new dark outline ring past the strict L≤40 pin — TC-06(f) fails even when sprites render

- Severity: MINOR
- Test case: TC-06 sub-check (f) (AC 3 GUI half / AC 6)
- Repro: same GUI forensic runs as BUG-01. With `Ground_Lane` hidden but the
  SoilTint quad (full-map, y=+2, alpha 0.5) present — `TC-06.v6_nolane_only.png`
  (est_tick ≈ 426) — ventE sprites ARE visible (husk body washed to
  (162,134,111), bulb body (205,172,104)) but the strict ring count is 0:
  the (16,14,20) ring (L ≈ 15) blended 50/50 with the warm ground lands at
  L ≈ 40–45, just past the ≤ 40 pin. Bulb strict ring = 4 px. Only with BOTH
  layers hidden (tick474) does the ring pass strict (husk 783, bulb 638).
- Expected (mechanical, test-plan TC-06(f)): ≥ 10 mask px with luminance ≤ 40
  per window — the ring is opaque over ground lum ≈ 85–107 and should read
  inside the mask.
- Actual: strict L≤40 ring fails wherever the shipped tint is present; the
  real screencapture `TC-06.png` also shows 0 strict ring px and 0 loose
  (L≤70 purple-ish) px in the bulb window.
- Note: the tint quad is pre-existing M3a-003 view code (outside this story's
  blast radius); the interaction is new because this story introduced the dark
  ring. Two mechanical fixes, either suffices: raise the TC-06(f) pin to L ≤ 48
  (plan change, step 7 discretion), or reduce/offset the tint so ring pixels
  stay ≤ 40 (view change). QA verified, did not fix.
- Evidence: `.../TC-06.v6_nolane_only.png`, `.../TC-06.v6.log`,
  `.../TC-06.gui-tick474_notint_nolane.png`, `.../TC-06.png`, `.../TC-06.pil.log`.

## Resolution (QA re-run, 2026-12-25 20:26) — FIXED, VERIFIED

- Fix (step 5, QA-FAIL loop 1): same `ViewSpriteMaterial` change as BUG-01 —
  `RenderPriority = 10` sorts the sprite quads AFTER the priority-0 SoilTint quad
  in the transparent pass, so ring pixels blend over the tint+ground composite and
  keep their own luminance. Neither (a) raising the pin nor (b) reducing the tint
  was needed; the strict L≤40 TC-06(f) pin lives in the QA probe and is untouched.
- Verification (TC-06R): strict L≤40 rings in every window with the shipped tint
  present — cinderling 749, husk 758, ash_moth 749, burrower 771, corruptor 749,
  spore_thief 758, soloist 749, bulb 561, clusters 1310/842 (all ≥ 10 threshold;
  pre-fix these were 0 wherever the tint was present).
  Evidence: `PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/TC-06R.pil.log`.
- Status: CLOSED — fixed-verified in QA re-run 2026-12-25.
