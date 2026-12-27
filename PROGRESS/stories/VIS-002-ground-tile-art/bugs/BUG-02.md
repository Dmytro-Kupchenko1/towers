# BUG-02: Rot decal strip reads warm dark maroon, not purple-black — R−B +13.6 (B < R), loop-1 target R−B < 0 missed

- Severity: MINOR (6c M1 taste call already escalated: "warm-toxic rot vs forced purple-black under the rig"; the olive multiply crush IS fixed — this is the residual)
- Test case: TC-07 (AC 4 / loop-1 defect 1 on-screen target)
- Repro: branch `sdlc/VIS-002-ground-tile-art`, HEAD d91c9bf (cycle-7 white-albedo fix committed) + uncommitted loop-1 remainder. Seed 1234, GUI mode, c2 fixture (tick 1757, Tending, fert 0.64, rot {(12,4),(12,6)}). Measure rot(12,4) top strip x602–638, y226–238 on the re-captured c2 golden.
- Expected: purple-black reading — **B > R** (loop-1 defect-1 fix path, impl-report: "re-capture + strip R−B < 0"; dispatch expectation "B>R after the white-albedo fix").
- Actual: R−B **+13.6** (strip mean RGB 57.8 / 44.1 / 44.3 — B is 0.2 below G, 13.5 below R). The cycle-7 white-albedo fix demonstrably worked: the olive `RotColor (0.38,0.32,0.14)` multiply is dead (loop-0 R−B +28.7 → +13.6; strip lum 35.8 → 47.1; Δ over the adjacent lane strip 16.7 → **+28.0** — the decal is clearly readable, matching the committed `golden-high-fertility-rot-postfix.png` measurement exactly). But full purple-black (B>R) is not achieved: the VIS-003 warm amber rig (ambient 0.75/0.62/0.38) + AgX keeps R>B, and the rot_patch texture's own purple bias (mean B−R = +8/255, texture (48,34,56)) is too weak to survive it. Veins are texture-level real (15% of pixels B−R ≥ 12, coherent strands, cycle-5 ART probe) but at 39×25 px the strip reads as a warm maroon patch.
- Evidence: `PROGRESS/shared/VIS-002-ground-tile-art/evidence/TC-07.pixels.txt` (rot strip line), `TC-07.band3-rot.png` (this dir + `PROGRESS/shared/VIS-002/evidence/`), `PROGRESS/shared/VIS-002/evidence/golden-high-fertility-rot-postfix.png` (committed cycle-7 evidence, same +13.6), `src/Bloomfall.Game/res/sprites/ground/rot_patch.png` (mean 0.188/0.133/0.220).
- Fix direction: push the rot_patch texture hue bluer (target texture mean B−R ≥ +30/255 so it survives the rig + AgX), or compensate the rig on the rot decal material (cool the albedo / add a blue lift). Re-capture c2 and re-measure R−B < 0.
## Loop-2 re-verification (2026-12-27 07:20, HEAD 2ea7910 + loop-2 remainder)

**Status: FIXED — closed.**

The cycle-11 rot_patch blue push landed on screen (rot_patch.png regenerated,
sha256 4599ac5a…; texture mean RGB (36,28,78), B−R **+42/255** ≥ 30 pin):

- c2 rot(12,4) strip x602–638, y226–238: meanLum **46.9** ≥ 30 ✓;
  **R−B = −5.9 < 0** ✓ — purple-black reading achieved (loop-1 +13.6 → loop-2
  −5.9; strip mean RGB (53.0,43.9,59.0), B is the dominant channel).
- Δ over lane(12,3) strip = **+37.1** ≥ 10 ✓ (loop-1 +28.0; the lane strip itself
  darkened 19.1 → 9.9 under the band-3 overlay, widening the gap).
- Blue-dominant pixel scan (B−R ≥ 12) finds exactly one blob cluster,
  125 px, bbox x600–641 / y223–233 — precisely the rot(12,4) strip region,
  confirming the decal (not a stray highlight) carries the purple reading.
- rot(12,6) sits behind the modal panel as before; dump-state RotTiles
  {(12,4),(12,6)} remains the authoritative second-tile proof (tick 1757 dump).
- D7 resolved: the loop-2 purple-black target (R−B < 0) supersedes the loop-0
  olive pin (R−B ≥ 20) and IS now met — no longer "between the two pins".

On-screen legibility grade → 6c as usual; mechanical pins all green.
