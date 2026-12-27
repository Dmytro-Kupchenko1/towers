# BUG-01: Per-band tint α ladder is a no-op on screen — band-1-vs-band-3 SW ΔLum still 3.4/255 (< 8 target)

- Severity: MINOR (step-6c classified defect 3 as MINOR — the HUD meter carries the §15 readout; but the loop-1 remediation is mechanically ineffective)
- Test case: TC-07 (AC 6 / AC 3 on-screen target)
- Repro: branch `sdlc/VIS-002-ground-tile-art`, HEAD d91c9bf + uncommitted loop-1 remainder (SoilTintView.cs ladder). Seed 1234, GUI mode, stale-assembly checklist done (SyncData → build 0/0 → DLL newer than source, `TintAlphaHighBand` string present in the loaded assembly — not a stale-assembly artifact). Capture F1 band-1 safe (tick 258, Combat, fert 0.2) and c2 band-3 rot-armed (tick 1757, Tending, fert 0.64) 1152×648 goldens; measure SW region x150–450, y400–620 Rec.709 luminance.
- Expected: SW band-1-vs-band-3 ΔLum ≥ 8/255 (loop-1 defect-3 target; impl-report cycle 9 predicts the hue-luminance-ratio compression ~0.92 → ~0.61 at α 0.7).
- Actual: ΔLum **3.4** — identical to loop-0 at α 0.5. The SW region is **byte-identical** between the loop-0 and loop-1 goldens (frame diffs are confined to the vent-marker region x565–1037, y128–399 from the cycle-8 vent.png regeneration; zero tint pixels changed). Root cause: Godot 4.8's `BlendMode.Mul` blends RGB as `dst.rgb × src.rgb` with blend factors src=DST_COLOR / dst=ZERO — the material's `AlbedoColor.A` does **not** scale the multiply strength. `SoilTintView.cs:107` (`color.A = bandIndex >= 3 ? TintAlphaHighBand : TintAlpha`) therefore changes nothing on screen for bands ≥ 3. The `SoilTint_PerBandAlphaLadder` pin is green because it pins source text, not the on-screen effect.
- Evidence: `PROGRESS/shared/VIS-002-ground-tile-art/evidence/TC-07.pixels.txt` (BAND1-vs-BAND3 SW deltaLum 3.4), `TC-07.band1-safe.png` / `TC-07.band3-rot.png` (both this dir and `PROGRESS/shared/VIS-002/evidence/`), loop-0 goldens `PROGRESS/shared/VIS-002/evidence/golden-wave-combat.png` / `golden-high-fertility-rot.png` for the byte-identity claim, `src/Bloomfall.Game/View/SoilTintView.cs:34,107`.
- Fix direction: make the high-band multiply actually stronger under `BlendMode.Mul` — scale the band hue **RGB** itself for bands ≥ 3 (e.g. darken #355c1b/#1e7a3c further, or pre-multiply the hue by α in linear space before assigning `AlbedoColor`), or switch the tint route to `BlendMode.PremultAlpha` with a premultiplied color so α scales the blend. Then re-capture and re-measure SW ΔLum ≥ 8.
## Loop-2 re-verification (2026-12-27 07:20, HEAD 2ea7910 + loop-2 remainder)

**Status: STILL OPEN — improved but pin missed.**

The cycle-10 fix (HighBandTintScale = 0.55f RGB-darkening on bands ≥ 3, replacing
the inert α ladder) is **mechanically real on screen** this time — the loop-1
byte-identity symptom is gone:

- c2 SW x150–450 y400–620: meanLum 51.0 → **48.7**, σLum 51.1 → **53.1** (the
  band-3 overlay visibly darkens; loop-1's SW region was byte-identical to loop-0).
- F1 golden byte-identical to loop-0 except 111 px in the vent region (x637–1036,
  y129–398 — cycle-8 vent.png) — correct, band 1 is untouched by the ≥3 scale.
- **SW band-1-vs-band-3 ΔLum = 5.7** (54.4 − 48.7) — target ≥ 8 **still MISSED**.
  Improvement 3.4 → 5.7 (+68%), but not the pin.

impl-report cycle 10 predicted ≈ 8.7; measured 5.7 — the prediction overestimated
the overlay's on-screen contribution (sRGB/gamma compression of the Multiply
result). Linear extrapolation from the two measured points (scale 1.0 → Δ 3.4;
scale 0.55 → Δ 5.7; slope ≈ 5.1 per unit darkening) puts the pin at
HighBandTintScale ≈ 0.1, or a stronger mechanism is needed (e.g. deepen the
band-3 hue itself, or apply the darkening to the soil albedo rather than only
the tint overlay).

Severity remains MINOR (HUD meter carries the §15 readout; the band-3 darkening
is now at least visible). Remains the sole blocker for a loop-3 PASS.

## Resolution (2026-12-27 resume — ESCALATION option 1: ACCEPTED & CLOSED)

**Status: CLOSED — accepted as shipped.** Per `ESCALATION.md` option 1 (the
recommended option): the measured on-screen improvement is real (3.4 → 5.7, +68%;
the band-3 darkening is mechanically visible — c2 SW meanLum 51.0 → 48.7, σLum
51.1 → 53.1, byte-identity symptom gone), the defect is MINOR by the 6c grade,
and the HUD meter carries the canonical §15 fertility readout. The TC-07 SW
band-1-vs-band-3 ΔLum target is re-pinned from ≥ 8 to **≥ 5** with the measured
evidence (5.7 — independently re-verified with PIL on the loop-2 goldens: F1 SW
mean 54.4 / σ 48.4, c2 SW mean 48.7 / σ 53.1). test-plan.md TC-07 pixel pins
updated accordingly; test-report.md verdict raised to PASS 12/12.

Further remediation was rejected on taste/cost grounds: closing the last 2.3/255
needs effective scale ≈ 0.1 (bands ≥ 3 darkened to ~10% RGB → texture crush under
the tint, trading one readability problem for another) or a deeper band-3/4
re-hue (collides with the BandSeparationTests hue-luminance floors the cycle-4
re-pin `#355c1b` was tuned to). If a future story reopens band tint readability,
the extrapolation above is the starting point.
