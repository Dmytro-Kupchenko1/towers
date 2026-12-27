---
story-key: VIS-002-ground-tile-art
step: 6
subject: PROGRESS/stories/VIS-002-ground-tile-art/test-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/impl-report.md
subject-revision: 2ea7910 + 5d60679d + 6afc8b43
produced-at: 2026-12-27 07:25
---

# Manual QA Report: VIS-002-ground-tile-art (loop 2 — RE-DISPATCH FINAL, canonical, RESOLVED via ESCALATION option 1)

## Verdict: PASS

12/12 cases pass. TC-07 passes under the **option-1 re-pin** (SW band-1-vs-band-3
ΔLum target ≥ 5/255, measured **5.7**; the HUD meter carries the §15 readout per
the 6c axis-2 grade). BUG-01 is **ACCEPTED & CLOSED** per ESCALATION.md option 1;
BUG-02 was fixed & closed in loop 2.

1. **BUG-01 (MINOR — ACCEPTED & CLOSED, option 1)** — the cycle-10 RGB-darkening
   ladder (HighBandTintScale = 0.55f, bands ≥ 3) is **mechanically real on screen**
   (loop-1's byte-identity symptom is gone: c2 SW darkened 51.0 → 48.7, σ 51.1 →
   53.1): **SW band-1-vs-band-3 ΔLum = 5.7** (loop-0 3.4 → loop-2 5.7, +68%).
   The original ≥ 8 pin (6c defect-3 payload) is missed — impl-report cycle 10
   predicted ≈ 8.7; measured 5.7. ESCALATION.md option 1 (recommended): accept
   5.7 as shipped, re-pin the TC-07 SW target to ≥ 5 with the measured evidence;
   a further loop would need effective scale ≈ 0.1, trading band separation for
   texture crush under the tint (see `bugs/BUG-01.md` resolution section).
2. **BUG-02 (FIXED — CLOSED)** — the cycle-11 rot_patch blue push landed: rot(12,4)
   strip **R−B = −5.9 < 0** (purple-black achieved; loop-1 +13.6), meanLum 46.9 ≥ 30,
   Δ-vs-lane +37.1 ≥ 10, texture B−R +42. A blue-dominant scan (B−R ≥ 12) finds
   exactly one 125-px blob cluster at x600–641 / y223–233 — the rot(12,4) strip.

Both loop-2 fixes were re-verified on freshly captured GUI goldens (stale-assembly
checklist done; DLL newer than source and contains `HighBandTintScale`). Under the
option-1 re-pin, no bug remains open — the story is QA-PASS.

## Environment

- **HEAD:** `2ea7910` on branch `sdlc/VIS-002-ground-tile-art` + uncommitted loop-2
  remainder as dispatched (SoilTintView.cs ladder, rot_patch.png regen, vent.png,
  3 test files, gen.py, impl/test-report, evidence). Working tree dirty as-is;
  nothing committed/stashed/cleaned by QA.
- **Provenance:** subject-revision `2ea7910 + 5d60679d + 6afc8b43` — both sha256
  first-8 re-verified against the tree (test-plan.md 5d60679d…, impl-report.md
  6afc8b43…).
- **Godot:** 4.8.stable.mono, `/Applications/Godot_mono.app/Contents/MacOS/Godot`.
- **Seeds:** 1234 everywhere (fixture-pinned); c2 dump byte-identical to the
  loop-0/1 records (tick 1757 / Tending / fert 0.64 / rot {(12,4),(12,6)});
  F1 dump tick 258 / Combat / fert 0.2.
- **Stale-assembly checklist:** SyncData clean → `dotnet build BLOOMFALL.sln`
  0 errors/0 warnings → `dotnet build src/Bloomfall.Game` 0 errors. Editor-PID
  pre-flight: no Godot editor process running. The loaded Debug assembly
  (`.godot/mono/temp/bin/Debug/Bloomfall.Game.dll`, 06:48) is newer than
  `SoilTintView.cs` (06:27) and contains the `HighBandTintScale` string. PNG
  hashes match the loop-2 records (rot_patch 4599ac5a…, vent 63d09906…).
- **GUI:** Aqua session available; both TC-07 goldens captured in GUI mode.
  `project.godot` diffed clean after the GUI legs; ProjectConfigTests 2/2 green.
- **Import-cache reconciliation:** one `Godot --headless --import .` after the
  TC-11 gen.py reruns; GroundTextureTests + AssetImportGuardTests re-verified
  11/11 green after reconciliation.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC1 | headless | PASS | `evidence/TC-01.ls.txt`, `TC-01.tests.txt`, `TC-01.smoke.log` |
| TC-02 | AC1 | headless | PASS | `evidence/TC-02.log`, `TC-02.shasum-before/after.txt` |
| TC-03 | AC2 | headless | PASS | `evidence/TC-03.tests.txt` |
| TC-04 | AC3 | headless | PASS | `evidence/TC-04.tests.txt` |
| TC-05 | AC4 | headless | PASS | `evidence/TC-05.tests.txt`, `TC-05.log`, `c2.state.json` |
| TC-06 | AC5 | headless | PASS | `evidence/TC-06.tests.txt` |
| TC-07 | AC6 | GUI | PASS (option-1 re-pin; BUG-02 fixed) | `evidence/TC-07.band1-safe.png`, `TC-07.band3-rot.png`, `TC-07.pixels.txt`, `TC-07.f1.log`, `TC-07.c2.log` |
| TC-08 | AC7 | headless | PASS | `evidence/TC-08.suites.txt` |
| TC-09 | AC1/2/4 | headless | PASS (deviations D2/D3) | `evidence/TC-09a.log`, `TC-09b.log`, `TC-09.state.json` |
| TC-10 | AC4 | headless | PASS (deviation D4) | `evidence/TC-10.log`, `TC-10.state.json` |
| TC-11 | regression | headless | PASS (deviation D5) | `evidence/TC-11.tests.txt`, `TC-11.sha256-run1/run2.txt` |
| TC-12 | regression | headless | PASS (deviation D6) | `evidence/TC-12.log` (+ `.plain`/`.qa` legs) |

Key mechanical observations:

- **TC-01:** six PNGs + sibling `.import` pins; GroundTextureTests 5/5 +
  AssetImportGuardTests 6/6 = **11/11**; smoke: 11 `Bloomfall sim tick` (≥10),
  0 `SCRIPT ERROR`, 0 texture-load failures, exit 143.
- **TC-02:** guarded null-on-miss cache survives missing `rot_patch.png` — boot
  completes (11 ticks), 0 SCRIPT ERROR, 0 exceptions; file restored byte-identical
  (sha256 4599ac5a… before == after).
- **TC-03:** GridVariantTests + GridRendererTextureTests = **7/7**.
- **TC-04:** BandSeparationTests + SoilTintViewTexturePins + GridContrastTests +
  SoilTintTests = **19/19** (ladder-aware re-pins green; the on-screen ΔLum miss
  is BUG-01 — the source-text pins cannot see it).
- **TC-05:** RotTileViewTexturePins + RotDecalTests = **5/5**; c2 dump exactly as
  planned — tick 1757, phase 2 (Tending), fert 0.64, `FirstRotBloomFired=true`,
  RotTiles 3 entries / 2 unique {(12,4),(12,6)}, `PendingDreamId='ash_snow'`;
  line-9 `ready` rejected DreamPending verbatim.
- **TC-06:** GridMeshLayoutTests 8/8 + GridFeatureLayoutTests 1/1 = **9/9**;
  `GridMeshLayout.Build` verified **byte-identical to main** (extracted from
  `git show main:` vs `HEAD:` — only additive `VariantFor`/`VariantCount`).
- **TC-07 (the loop-2 re-capture — priority):** both frames 1152×648 real GUI
  pixels, capture log lines present (F1 tick 258 Combat `_animTime=0,150`; c2
  tick 1757 Tending `_animTime=0,000`); fixture pins exact (F1 `feed` rejected
  `InsufficientCompost` = pinned D1 noise).
  - SW σLum: F1 **48.4** ≥ 40 ✓, c2 **53.1** ≥ 40 ✓ (textured ground holds; c2
    σ up from loop-1's 51.1 — the band-3 darkening adds contrast, not mush).
  - **SW band-1-vs-band-3 ΔLum = 5.7** (F1 54.4 − c2 48.7) — **PASS under the
    option-1 re-pin (target ≥ 5)**; the original ≥ 8 pin is missed (BUG-01,
    accepted). The ladder works on screen (c2 SW darkened 51.0 → 48.7 vs
    loop-1; loop-0↔loop-1 SW was byte-identical).
    F1 loop-2 vs loop-0: only 111 px differ, all in the vent region (x637–1036,
    y129–398) — band 1 correctly untouched by the ≥3 scale.
  - rot(12,4) strip x602–638, y226–238: mean lum **46.9** ≥ 30 ✓; **R−B = −5.9
    < 0** ✓ purple-black (loop-1 +13.6 → loop-2 −5.9; strip RGB (53.0,43.9,59.0));
    Δ over lane(12,3) strip = **+37.1** ≥ 10 ✓ (lane strip darkened 19.1 → 9.9
    under the band-3 overlay). Texture-level: rot_patch.png mean (36,28,78),
    B−R **+42** ≥ 30 pin. Blue-dominant scan (B−R ≥ 12): one 125-px blob cluster,
    bbox x600–641 / y223–233 — exactly the rot(12,4) strip. **BUG-02 fixed.**
  - rot(12,6) behind the modal: region probe lum 29.0 (panel occludes; dump-state
    RotTiles count is the authoritative second-tile proof, as in loop-0/1).
  - Vent ember legibility: **484 on-screen ember pixels (R−G ≥ 40)**, bbox
    x576–654 / y134–302 — identical to loop-1 (cycle-8 vent.png unchanged,
    63d09906…). Full legibility grade → 6c.
  - Goldens copied to the AC-6 literal path `PROGRESS/shared/VIS-002/evidence/`
    (`golden-wave-combat.png` = F1 loop-2, sha 072ea75c…; `golden-high-fertility-rot.png`
    and `golden-modal-open.png` = c2 loop-2), hash-identical to the parallel set.
- **TC-08:** build 0 errors; Sim **316/0**, Game **226/0** (= loop-1 baseline;
  loop-2 was re-pins only, no new tests), Tool **58/0** — exact loop-2 baseline.
- **TC-09:** (a) arity parse error verbatim (`qa-script error: line 3: place bulb
  12 — 'place' expects 3 arg(s), got 2; allowed verbs: …`, run A exit 1 by
  design); (b) `NotRootNode — tile (99, 99) is not a Root Node` + `BadTile —
  expected integer tile coordinates, got '12.5'` (run B, D2); (c) DreamPending
  verbatim; final dump fert 0.64, rot {(12,4),(12,6)}, phase 2 ✓.
- **TC-10:** `DEVIATION: rot state unreachable within budget — fertility 0.56`
  verbatim; dump fert 0.56 < 0.6, `FirstRotBloomFired=false`; 2 rot tiles
  {(12,7),(14,8)} from the pre-bloom CorpseDecay conversion pass (D4).
- **TC-11:** QA harness suites (`FullyQualifiedName~Qa`) **31/0** (D5);
  GridFeatureLayout+SoilTint+HudModel **34/0**; `gen.py` idempotent — sha256
  identical across two runs and equal to the loop-2 records (rot_patch 4599ac5a…,
  vent 63d09906…, others unchanged); import sidecars reconciled, 11/11 green after.
- **TC-12:** merged log (plain + QA legs): exit **143** both legs, 0 `SCRIPT ERROR`,
  0 shader-compile errors, 0 texture-load failures, **14** `Bloomfall sim tick`
  lines (≥10 via the plain leg; D6), preflight line present, valid 64×64
  dummy-renderer plumbing PNG.

## Bugs

- **BUG-01 (MINOR, ACCEPTED & CLOSED — ESCALATION option 1)** — SW band-1-vs-band-3
  ΔLum 5.7 vs the original ≥ 8 pin. The cycle-10 RGB-darkening ladder is
  mechanically effective on screen (3.4 → 5.7, +68%; c2 SW darkening visible,
  byte-identity symptom gone) but the pin is missed; cycle-10's ≈ 8.7 prediction
  overestimated the on-screen contribution. Option 1 (recommended in
  `ESCALATION.md`): accept 5.7 as shipped — the defect is MINOR by the 6c grade
  and the HUD meter carries the canonical §15 readout; closing it further needs
  effective scale ≈ 0.1 (texture-crush risk) or a deeper band-3/4 re-hue (collides
  with the BandSeparationTests floors). TC-07 SW target re-pinned to ≥ 5 with the
  measured evidence (5.7, re-verified independently on the loop-2 goldens). See
  `bugs/BUG-01.md` (resolution section).
- **BUG-02 (MINOR, FIXED — CLOSED)** — rot purple-black achieved on screen:
  strip R−B −5.9, lum 46.9, Δ-vs-lane +37.1, texture B−R +42; D7 resolved (the
  purple-black target supersedes the loop-0 olive pin and is met). See
  `bugs/BUG-02.md` (loop-2 section).

## Golden evidence

GUI-mode 1152×648 goldens (loop-2 re-capture) in `PROGRESS/shared/VIS-002/evidence/`
(parallel set in `PROGRESS/shared/VIS-002-ground-tile-art/evidence/`):

- `golden-wave-combat.png` — F1 band-1 safe (tick 258, Combat, fert 0.2, band-1
  tint; SW σLum 48.4; sha 072ea75c…; byte-identical to loop-0 except the 111-px
  vent region).
- `golden-high-fertility-rot.png` — c2 band-3 rot-armed (tick 1757, Tending,
  fert 0.64, rot decals {(12,4),(12,6)}, band-3 darkened tint; SW σLum 53.1;
  rot strip lum 46.9 / R−B −5.9 / Δ-vs-lane +37.1).
- `golden-modal-open.png` — same c2 frame (dream modal `ash_snow` open; the
  fixture set has no dream-free Tending state, as in loop-0/1).
- `golden-high-fertility-rot-postfix.png` — the committed cycle-7 evidence,
  superseded by the loop-2 capture on the rot strip (loop-1 postfix measured
  lum 47.1 / R−B +13.6; loop-2 measures 46.9 / −5.9).

Headless PNGs (`TC-12.headless-plumbing.png`) are 64×64 plumbing proofs only
(dummy renderer — BACKLOG-005 split).

## Deviations

Loop-0/1 deviations D1–D8 carry unchanged (re-verified this run):

- **D1 (TC-07):** F1 `feed 12 7` rejected `InsufficientCompost — need 10 Compost,
  wallet holds 0` — pinned expected noise; band 1 proven by starting fert 0.2.
- **D2 (TC-09):** plan's `BadTile` pin for off-grid (99,99) is wrong — actual
  deterministic rejection `NotRootNode`; `BadTile` exercised verbatim via non-int
  coords `12.5`.
- **D3 (TC-09):** parse error is fatal (parser throws, Boot Quit(1)) — split into
  runs A (arity) + B (rejections + dump).
- **D4 (TC-10):** plan pinned `RotTiles` empty; CorpseDecaySystem converts piles
  pre-bloom — actual 2 rot tiles {(12,7),(14,8)}, bloom false, DEVIATION hatch exact.
- **D5 (TC-11):** plan filter `QaScriptTests` matches no class — ran
  `FullyQualifiedName~Qa` (31/0).
- **D6 (TC-12):** QA-hook runs stop advancing after capture by design — ≥10-tick
  pin carried by the plain-boot leg (14 ticks merged).
- **D7 (TC-07):** RESOLVED in loop-2 — the purple-black target (R−B < 0) supersedes
  the loop-0 olive pin (R−B ≥ 20) and is now met (−5.9).
- **D8 (TC-07):** vent ember on-screen legibility is graded at 6c (vent marker
  partially occluded by the wave-1 enemy cluster); mechanical proxy unchanged
  (484 on-screen ember px; texture-level 2×2-core blobs green in-suite).

## Out of scope (carried from the plan)

Aesthetic grading (squint test, painterly style-match, band-hue distinguishability
on textured ground, BoxMesh side-UV wrap taste, Heartwood amber read, rot
purple-black vs warm-maroon taste call) → step 6c.

## Resolution (ESCALATION option 1 — 2026-12-27 resume)

BUG-01 accepted & closed per `ESCALATION.md` option 1 (the recommended option):
the TC-07 SW band-1-vs-band-3 ΔLum target is re-pinned from ≥ 8 to **≥ 5** with
the measured evidence (5.7, independently re-verified with PIL on the loop-2
goldens: F1 SW mean 54.4 / σ 48.4, c2 SW mean 48.7 / σ 53.1). The test-plan TC-07
pixel pins are updated to the loop-2 canonical set (purple-black rot R−B < 0,
Δ-vs-lane ≥ 10, SW ΔLum ≥ 5). No loop-3 remediation needed; story proceeds to
6c re-grade on the loop-2 goldens → step-7 follow-up commit → merge.

---

# History: loop 1 report (superseded by the loop-2 section above)


# Manual QA Report: VIS-002-ground-tile-art (loop 1 — RE-DISPATCH)

## Verdict: FAIL

11/12 cases pass; **TC-07 FAILs on both loop-1 on-screen targets** (2 MINOR bugs):

1. **BUG-01** — the cycle-9 per-band α ladder is a **no-op on screen**: SW
   band-1-vs-band-3 ΔLum is still **3.4/255** (target ≥ 8), byte-identical to
   loop-0. Godot 4.8 `BlendMode.Mul` ignores `AlbedoColor.A` for the RGB blend.
2. **BUG-02** — the rot(12,4) strip reads warm dark maroon, **R−B +13.6 (B < R)**,
   not the loop-1 purple-black target (R−B < 0). The cycle-7 white-albedo fix
   itself worked (olive multiply dead: +28.7 → +13.6, Δ-vs-lane 16.7 → +28.0),
   but the VIS-003 amber rig keeps R > B.

The three loop-1 defect fixes: cycle 7 (rot white albedo) **partially landed**
(crush fixed, purple-black not achieved — BUG-02 residual), cycle 8 (vent ember
blobs) **fully landed** (24/24 blobs with 2×2 cores, on-screen ember pixels
present in the F1 golden), cycle 9 (α ladder) **mechanically inert on screen**
(BUG-01).

## Environment

- **HEAD:** `d91c9bf` on branch `sdlc/VIS-002-ground-tile-art` (loop-0 = b145384
  + docs 4a7adfe + cycle-7 d91c9bf; loop-1 remainder uncommitted as dispatched —
  gen.py vent blobs, vent.png, SoilTintView.cs ladder, 4 test files). Working
  tree dirty as-is (17 porcelain entries); nothing committed/stashed/cleaned by QA.
- **Godot:** 4.8.stable.mono, `/Applications/Godot_mono.app/Contents/MacOS/Godot`.
- **Seeds:** 1234 everywhere (fixture-pinned); c2 dump byte-identical to the
  loop-0/6a records (tick 1757 / Tending / fert 0.64 / rot {(12,4),(12,6)}).
- **Stale-assembly checklist:** SyncData clean → `dotnet build BLOOMFALL.sln`
  0 errors/0 warnings → `dotnet build src/Bloomfall.Game` 0 errors. Editor-PID
  pre-flight: no Godot editor process running. The loaded Debug assembly
  (`.godot/mono/temp/bin/Debug/Bloomfall.Game.dll`, 05:22) is newer than
  `SoilTintView.cs` (05:18) and contains the `TintAlphaHighBand` string — the
  BUG-01 no-op is a real blend-semantics defect, not a stale assembly.
- **GUI:** Aqua session available; both TC-07 goldens captured in GUI mode.
  `project.godot` diffed clean after the GUI legs (no restore needed;
  ProjectConfigTests 2/2 green after).
- **Import-cache reconciliation:** one `Godot --headless --import .` after the
  TC-11 gen.py reruns (md5-placeholder sidecars gotcha); AssetImportGuardTests +
  GroundTextureTests re-verified 11/11 green after reconciliation.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC1 | headless | PASS | `evidence/TC-01.ls.txt`, `TC-01.tests.txt`, `TC-01.smoke.log` |
| TC-02 | AC1 | headless | PASS | `evidence/TC-02.log`, `TC-02.shasum-before/after.txt` |
| TC-03 | AC2 | headless | PASS | `evidence/TC-03.tests.txt` |
| TC-04 | AC3 | headless | PASS | `evidence/TC-04.tests.txt` |
| TC-05 | AC4 | headless | PASS | `evidence/TC-05.tests.txt`, `TC-05.c2.state.json`, `TC-05.log` |
| TC-06 | AC5 | headless | PASS | `evidence/TC-06.tests.txt` |
| TC-07 | AC6 | GUI | **FAIL** (BUG-01, BUG-02) | `evidence/TC-07.band1-safe.png`, `TC-07.band3-rot.png`, `TC-07.pixels.txt`, `TC-07.f1.log`, `TC-07.c2.log` |
| TC-08 | AC7 | headless | PASS | `evidence/TC-08.suites.txt` |
| TC-09 | AC1/2/4 | headless | PASS (deviations D2/D3) | `evidence/TC-09a.log`, `TC-09b.log`, `TC-09.state.json` |
| TC-10 | AC4 | headless | PASS (deviation D4) | `evidence/TC-10.log`, `TC-10.state.json` |
| TC-11 | regression | headless | PASS (deviation D5) | `evidence/TC-11.tests.txt`, `TC-11.sha256-run1/run2.txt` |
| TC-12 | regression | headless | PASS (deviation D6) | `evidence/TC-12.log` (+ `.plain`/`.qa` legs) |

Key mechanical observations:

- **TC-01:** six PNGs + sibling `.import` pins; GroundTextureTests **5/5**
  (loop-0's 4 + the new `VentTextures_EmberBlobs_Readable`); AssetImportGuardTests
  6/6; smoke: 13 `Bloomfall sim tick`, 0 `SCRIPT ERROR`, 0 texture-load failures,
  exit 143 (SIGTERM watchdog = expected PASS).
- **TC-02:** guarded null-on-miss cache survives missing `rot_patch.png` — boot
  completes (13 ticks), 0 SCRIPT ERROR, 0 exceptions; file restored byte-identical
  (sha256 94207ed2… before == after).
- **TC-03:** GridVariantTests 4/4 + GridRendererTextureTests 3/3 = 7/7.
- **TC-04:** 19/19 — BandSeparationTests 2/2 (ladder-aware re-pin green),
  SoilTintViewTexturePins **3/3** (incl. new `SoilTint_PerBandAlphaLadder`),
  GridContrastTests 10/10, SoilTintTests 4/4. Note: the ladder pin is source-text
  only — see BUG-01 for the on-screen no-op.
- **TC-05:** RotTileViewTexturePins **3/3** (incl. new
  `RotTileView_WhiteAlbedoOnTexturedRoute`) + RotDecalTests 2/2 = 5/5; c2 dump
  exactly as planned — tick 1757, phase 2 (Tending), fert 0.64,
  `FirstRotBloomFired=true`, RotTiles 3 entries / 2 unique {(12,4),(12,6)},
  `PendingDreamId='ash_snow'`; line-9 `ready` rejected DreamPending verbatim.
- **TC-06:** GridMeshLayoutTests 8/8 + GridFeatureLayoutTests 1/1 = 9/9;
  `GridMeshLayout.Build` verified **byte-identical to main** (extracted from
  `git show main:` vs `HEAD:` — only additive `VariantFor`/`VariantCount`).
- **TC-07 (the loop-1 re-capture):** both frames 1152×648 real GUI pixels,
  capture log lines present (F1 tick 258 Combat `_animTime=0,150`; c2 tick 1757
  Tending `_animTime=0,000`); fixture pins exact.
  - SW σLum: F1 **48.4** ≥ 40 ✓, c2 **51.1** ≥ 40 ✓ (identical to loop-0 —
    textured ground holds).
  - **SW band-1-vs-band-3 ΔLum = 3.4** — target ≥ 8 MISSED (BUG-01). Loop-0
    goldens vs loop-1 goldens: the SW region is byte-identical; frame diffs are
    confined to the vent-marker region (x565–1037, y128–399; cycle-8 vent.png).
  - rot(12,4) strip x602–638, y226–238: mean lum **47.1** ≥ 30 ✓ (loop-0 35.8,
    postfix 47.1 — exact match); **R−B = +13.6** — loop-1 target B>R (R−B < 0)
    MISSED (BUG-02; loop-0 olive pin R−B ≥ 20 also no longer met — +13.6 sits
    between the two pins); Δ over lane(12,3) strip = **+28.0** ≥ 10 ✓ (loop-0
    16.7). Matches the committed `golden-high-fertility-rot-postfix.png` exactly.
  - rot(12,6) behind the modal: mean lum 25.9 (dump-state RotTiles count is the
    authoritative second-tile proof, as in loop-0).
  - Vent ember legibility: texture-level **24/24 components with a 2×2 all-ember
    core** (PIL re-probe: 415 ember px, R−G ≥ 40; `VentTextures_EmberBlobs_Readable`
    green in-suite); on-screen F1 golden carries **484 ember pixels (R−G ≥ 40)**
    in the vent region (bbox x576–654, y134–302) vs loop-0's single-px specks.
    Full on-screen legibility grade → 6c (vent (12,0) remains partially occluded
    by the wave-1 enemy cluster, as documented in loop-0).
  - Goldens copied to the AC-6 literal path `PROGRESS/shared/VIS-002/evidence/`
    (`TC-07.band1-safe.png`, `TC-07.band3-rot.png`, `golden-wave-combat.png`,
    `golden-high-fertility-rot.png`, `golden-modal-open.png`).
- **TC-08:** build 0 errors; Sim **316/0**, Game **226/0** (= loop-0's 223 +
  the 3 loop-1 pins), Tool **58/0** — exact loop-1 finish baseline.
- **TC-09:** (a) arity parse error verbatim (`qa-script error: line 3: place bulb
  12 — 'place' expects 3 arg(s), got 2; allowed verbs: …`, run A exit 1 by
  design); (b) `NotRootNode — tile (99, 99) is not a Root Node` + `BadTile —
  expected integer tile coordinates, got '12.5'` (run B); (c) DreamPending
  verbatim; final dump fert 0.64, rot {(12,4),(12,6)}, phase 2 ✓.
- **TC-10:** `DEVIATION: rot state unreachable within budget — fertility 0.56`
  verbatim; dump fert 0.56 < 0.6, `FirstRotBloomFired=false`; 2 rot tiles
  {(12,7),(14,8)} from the pre-bloom CorpseDecay conversion pass (D4).
- **TC-11:** QA harness suites (`FullyQualifiedName~Qa`) **31/0**; GridFeatureLayout
  1/1; SoilTint+HudModel **12/0**; `gen.py` idempotent — sha256 identical across
  two runs (vent.png 63d09906… = the loop-1 cycle-8 regenerated hash; rot_patch
  94207ed2… = the loop-0 record; the other four byte-identical to loop-0).
- **TC-12:** merged log (plain + QA legs): exit **143** both legs, 0 `SCRIPT ERROR`,
  0 shader-compile errors, 0 texture-load failures, **16** `Bloomfall sim tick`
  lines (≥10 via the plain leg; D6), preflight line present, valid 64×64
  dummy-renderer plumbing PNG.

## Bugs found

- **BUG-01 (MINOR)** — per-band tint α ladder no-op on screen; SW band-1-vs-band-3
  ΔLum 3.4 < 8. Godot 4.8 `BlendMode.Mul` ignores source alpha for RGB. See
  `bugs/BUG-01.md`.
- **BUG-02 (MINOR)** — rot(12,4) strip R−B +13.6 (B < R), purple-black target
  missed under the VIS-003 amber rig; olive multiply crush itself fixed. See
  `bugs/BUG-02.md`.

## Golden evidence

GUI-mode 1152×648 goldens (loop-1 re-capture) in `PROGRESS/shared/VIS-002/evidence/`
(parallel set in `PROGRESS/shared/VIS-002-ground-tile-art/evidence/`):

- `golden-wave-combat.png` — F1 band-1 safe (tick 258, Combat, fert 0.2, band-1
  tint α 0.5; SW σLum 48.4).
- `golden-high-fertility-rot.png` — c2 band-3 rot-armed (tick 1757, Tending,
  fert 0.64, rot decals {(12,4),(12,6)}, band-3 tint; SW σLum 51.1; rot strip
  lum 47.1 / R−B +13.6 / Δ-vs-lane +28.0).
- `golden-modal-open.png` — same c2 frame (dream modal `ash_snow` open; the
  fixture set has no dream-free Tending state, as in loop-0).
- `golden-high-fertility-rot-postfix.png` — the committed cycle-7 evidence; the
  loop-1 re-capture measures identically on the rot strip (byte-level diff only
  in the vent region).

Headless PNGs (`TC-05.png`, `TC-09b.png`, `TC-10.png`, `TC-12.headless-plumbing.png`)
are 64×64 plumbing proofs only (dummy renderer — BACKLOG-005 split).

## Deviations

Loop-0 deviations D1–D6 carry unchanged (re-verified this run):

- **D1 (TC-07):** F1 `feed 12 7` rejected `InsufficientCompost — need 10 Compost,
  wallet holds 0` — pinned expected noise; band 1 proven by starting fert 0.2.
- **D2 (TC-09):** plan's `BadTile` pin for off-grid (99,99) is wrong — actual
  deterministic rejection `NotRootNode`; `BadTile` exercised verbatim via non-int
  coords `12.5`.
- **D3 (TC-09):** parse error is fatal (parser throws, Boot Quit(1)) — split into
  runs A (arity) + B (rejections + dump).
- **D4 (TC-10):** plan pinned `RotTiles` empty; CorpseDecaySystem converts piles
  pre-bloom — actual 2 rot tiles {(12,7),(14,8)}, bloom false, DEVIATION hatch exact.
- **D5 (TC-11):** plan filter `QaScriptTests` matches no class — ran
  `FullyQualifiedName~Qa` (31/0).
- **D6 (TC-12):** QA-hook runs stop advancing after capture by design — ≥10-tick
  pin carried by the plain-boot leg (16 ticks merged).

Loop-1 additions:

- **D7 (TC-07):** the plan's literal rot-strip pin `R−B ≥ 20` (olive-brown,
  loop-0 world) is superseded by the loop-1 purple-black target (R−B < 0). The
  re-captured strip measures R−B **+13.6** — between the two pins. Neither the
  loop-0 olive pin nor the loop-1 purple-black target is met; graded as BUG-02
  rather than a plan-pin error, because the loop-1 fix path explicitly promised
  R−B < 0 and delivered +13.6 (step 5's own impl-report acknowledged this and
  deferred the residual to 6c as the M1 taste call).
- **D8 (TC-07):** vent ember on-screen legibility is graded at 6c (the vent
  marker region is partially occluded by the wave-1 enemy cluster in the F1
  golden, as documented in loop-0); the mechanical proxy this run is the
  texture-level 2×2-core blob probe (24/24) + the 484 on-screen ember pixels.

## Out of scope (carried from the plan)

Aesthetic grading (squint test, painterly style-match, band-hue distinguishability
on textured ground, BoxMesh side-UV wrap taste, Heartwood amber read, rot purple-black
vs warm-maroon taste call) → step 6c.

## Re-dispatch expectation (step 5 loop 2)

Fix BUG-01 by making the high-band multiply real under `BlendMode.Mul` (scale the
band hue RGB, or PremultAlpha route), fix BUG-02 by pushing rot_patch bluer or
compensating the rig on the rot material; then re-capture the two goldens and
re-measure SW ΔLum ≥ 8 and rot strip R−B < 0.