# ESCALATION: VIS-002-ground-tile-art

> **DECISION (2026-12-27 resume, ~08:30 CET): option 1 executed.** BUG-01 accepted
> & closed (TC-07 SW target re-pinned ≥ 8 → ≥ 5, measured 5.7); test-report raised
> to PASS 12/12; 6c re-grade on the loop-2 goldens dispatched; step-7 follow-up
> commit + new PR queued; state blocked → in test → done via merge gate.

**Date:** 2026-12-27 07:30 (night shift)
**Story:** VIS-002-ground-tile-art (lane: full, surface: view-ux)
**State:** blocked (step 6b loop 2 — QA FAIL, loops exhausted)
**Branch:** `sdlc/VIS-002-ground-tile-art`, HEAD `2ea7910` — PR **#30 OPEN** (https://github.com/Dmytro-Kupchenko1/towers/pull/30), story frontmatter `pr` set; state was `in test` from the parallel step-7 run at commit `4a7adfe`, now blocked pending this decision.

## Blocking finding

**BUG-01 (MINOR) — open after 2 remediation loops.** The fertility-band tint must make band-1-vs-band-3 distinguishable on screen: SW-region ΔLum ≥ 8/255 (the QA convention carried from the lane-vs-base pin; 6c classified the on-screen target as a MINOR because the HUD meter carries the §15 readout).

| Loop | Mechanism | On-screen SW ΔLum (band1 vs band3) |
|---|---|---|
| 0 | α 0.5 flat multiply | 3.4 |
| 1 | α ladder (0.7 for bands ≥3) — **no-op**: Godot 4.8 `BlendMode.Mul` ignores `AlbedoColor.A` (src=DST_COLOR/dst=ZERO) | 3.4 (byte-identical SW region) |
| 2 | `HighBandTintScale = 0.55f` RGB-darkening of bands ≥3 — mechanically real (c2 SW meanLum 51.0 → 48.7, σ 51.1 → 53.1) but cycle-10's ≈8.7 prediction overestimated | **5.7** (< 8 target) |

Cycle-10's own bug-file extrapolation: the pin needs effective scale ≈ 0.1 (i.e. band hues darkened to ~10% RGB for bands ≥3) or a deeper hue / albedo-side darkening. Both remaining fix directions are taste-adjacent: darkening bands ≥3 to ~10% risks crushing the ground texture under the tint (the whole point of AC 3 is preserving base/lane/root readability through the tint), and re-hueing band 3/4 greens further collides with the BandSeparationTests hue-luminance floors the cycle-4 re-pin (`#355c1b`) was tuned to.

## Everything else is done and green

- Steps 1, 1b, 2, 3, 4 done; step 5 loops 0–2 done (11 cycles total, all GREEN; build 0/0; Sim 316/0, Game 226/0, Tool 58/0; smoke gate PASS).
- Step 6a done (12-case plan, fixtures pre-verified). Step 6b loop 2: **11/12 PASS** — BUG-02 FIXED & CLOSED (rot reads purple-black: strip R−B −5.9 < 0, texture B−R +42/255, veins readable); only BUG-01 open.
- Fresh 1152×648 goldens for both bands captured (F1 band-1 safe tick 258 Combat fert 0.2; c2 band-3 rot-armed tick 1757 Tending fert 0.64 rot {(12,4),(12,6)}) in both evidence dirs incl. the AC-6 literal path.
- Step 7 ran once (parallel run at `4a7adfe`): review.md APPROVED on loop-0 state, PR #30 opened. Loop-1/2 remainder is **uncommitted** on the branch (SoilTintView.cs RGB ladder, rot_patch.png + vent.png regeneration, gen.py, 4 test files, impl-report/test-report/worklog, evidence) — step 7 follow-up commit + PR #30 update is queued behind this decision.
- Step 6c re-grade (loop 2 goldens) is also queued behind the BUG-01 decision.

## Question for the human

Pick one:

1. **Accept 5.7/255 as shipped** (re-pin the TC-07 SW target to ≥5 with the measured evidence; the HUD meter carries the §15 readout per 6c's axis-2 grade) → run step 6c re-grade on the loop-2 goldens, then step 7 follow-up commit + PR #30 update, state → in test.
2. **One more remediation loop** with effective scale ≈ 0.1 (bands ≥3 hues darkened to ~10% RGB) and re-measure — accept the texture-crush risk under the tint; if SW ΔLum ≥ 8 lands, ship; if it overshoots into crush, fall back to option 1.
3. **Re-pin the bands** (deeper band-3/4 hues with fresh BandSeparationTests tuning) — bigger scope, touches the cycle-4 re-pin rationale.

Recommended: **option 1** — the improvement is real and measured (3.4 → 5.7, +68%), the defect is MINOR by the 6c grade, and the HUD meter carries the canonical readout; option 2's ~10% darkening trades one readability problem (band separation) for another (texture crush under the tint).

## Artifacts

- `PROGRESS/stories/VIS-002-ground-tile-art/test-report.md` (loop-2 canonical, Verdict: FAIL — 11/12, BUG-01 open)
- `PROGRESS/stories/VIS-002-ground-tile-art/bugs/BUG-01.md` (full repro + loop-2 re-verification + fix-direction extrapolation)
- `PROGRESS/stories/VIS-002-ground-tile-art/bugs/BUG-02.md` (fixed & closed)
- `PROGRESS/stories/VIS-002-ground-tile-art/impl-report.md` (loops 0–2)
- `PROGRESS/stories/VIS-002-ground-tile-art/visual-evaluation.md` (loop-0 REVISE, 3 defects; 2 fixed in loop 1, BUG-01 persists)
- Evidence: `PROGRESS/shared/VIS-002-ground-tile-art/evidence/` + `PROGRESS/shared/VIS-002/evidence/` (fresh loop-2 goldens in both)