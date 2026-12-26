---
story-key: VIS-003-environment-repin
step: 6b
subject: PROGRESS/stories/VIS-003-environment-repin/test-plan.md + PROGRESS/stories/VIS-003-environment-repin/impl-report.md
subject-revision: 03610e5 + 3f929a22 + 3b8c7828
produced-at: 2026-12-26 10:02
---

# Manual QA Report: VIS-003-environment-repin

## Verdict: PASS

**QA loop 3 (human-authorized Option A), REV 4 test plan.** All 8 test cases PASS on
the loop-3 rig: fog R−G cooled to 0.12 (FogLightColor (0.72,0.60,0.38), luminance
preserved ≈0.610), band-1 soil hue pushed G-dominant ("#6e7a30"), and the GroundVoid
slab + 96f margin installed. Every criterion clears the bar, including the two
previously-failing seams: **column seams now DARKEN (−4.5/−4.6/−3.3** vs loop-2-final
+35.1/+35.6/+31.7 bright void — BUG-08 FIXED), and **the vent_east contact ring is
below the soil floor both frames** (fog-on −5.3, fog-off −7.3 vs loop-2-final +39.8/
+0.6 — BUG-09 FIXED). The tightest projection landed with margin: soil R−G fog-on
**EXACT 3.0 < 8** (impl projected ≈4.4; measured even cooler). No new bugs filed.
BUG-01..BUG-10 all dispositioned FIXED.

## Environment (stale-assembly checklist, D1)

- Branch `sdlc/VIS-003-environment-repin` @ 03610e5 + uncommitted loop-3 working set
  (exact 7-file story set: Boot.cs, HudModel.cs, GridRenderer.cs, GridContrastTests.cs,
  SoilTintTests.cs, ViewNodeBindingTests.cs modified + BootEnvironmentRepinTests.cs
  new; `.local/`/`Library/` caches excluded per plan).
- `tools/SyncData` → `dotnet build BLOOMFALL.sln` 0 errors → Game Debug build 0 errors.
- Godot 4.8.stable.mono GUI runs, fresh session each (no editor reuse); seed 1234;
  fog-on frame is the shipped rig (FogEnabled = true), fog-off is a throwaway
  `FogEnabled = false` edit reverted after capture (grep-verified).
- QA shot hook applied fresh per D3 (incl. `StringComparison.Ordinal` fix), frame 150,
  viewport 1152×648 confirmed via QA-VIEWPORT; hook removed after capture, build
  re-verified 0 errors, tree back to story-only changes.
- Loop-3 assembly fingerprints in source: GroundVoid slab greps all = 1
  (VoidMargin 96f, VoidColor (0.045,0.05,0.04), AddChild(slabNode), top y = −16.25);
  FogLightColor (0.72,0.60,0.38) = 1; "#6e7a30" value at HudModel.cs:164 (comment-only
  #7d7a30/#8b5a2b kept as history).

## Test cases

### TC-01 — Environment rig source pins: **PASS** (evidence/TC-01.log)

BootEnvironmentRepinTests **11/11** (incl. the new loop-3 pin
`Boot_FogLightColor_RCool_BUG10`: R−G = 0.12, B > G). All 12 env greps = 1: BG
(0.30,0.21,0.12), ambient (0.75,0.62,0.38), AgX, exposure 1.0f, Glow on/0.35/0.10,
fog density 0.00004, **FogLightColor (0.72,0.60,0.38)**, FogLightEnergy 1.0,
FogEnabled true. Stale tells absent: loop-2 fog color (0.80,0.58,0.34) = 0, loop-1
5e-5/2.0 = 0, 0.0008 comment-only (:160).

### TC-02 — Light rig + SSAO pins: **PASS** (evidence/TC-02.log)

ViewNodeBindingTests **9/9**. All 10 rig greps = 1: key −55°/1.25/(0.90,0.80,0.55),
fill −90°/0.35/ShadowEnabled false, DirectionalShadowMaxDistance 4000f, SSAO 20f/3.0f.
D2 carryover: NightLight comment-only (:236), `Name = "NightLight"` = 0. Loop-1 SSAO
16/2.0 + key R 0.95 absent.

### TC-03 — Grid renderer + hue pins: **PASS** (evidence/TC-03.log)

GridContrastTests **9/9** (incl. loop-3 VoidSlab pin). comp 1.0f=1/1.5f=0; SeamGap
8f=1/4f=0; all 4 marker albedos = 1; `TileSizePx - SeamGap` = 1. **All 6 slab greps
= 1** (GroundVoid = 1 → loop-3 assembly confirmed, not stale). Hue greps: "#6e7a30"
= 2 (value :164 + comment :158), "#7d7a30" = 1, "#8b5a2b" = 1 (both comment-only).

### TC-04 — Soil tint untouched + tightened pin: **PASS** (evidence/TC-04.log)

GridContrastTests header comment carries the 1.5f history + VIS-003 resolution note;
"(3f)" = 0; SoilTintView diff empty; SoilTintTests **4/4** incl. the tightened
`Band1_Hue_NotEmberWarm_BUG07` (R−G ≤ 0; "#6e7a30" R−G = −12 — G-dominant, the
loop-3 fix for the fog-on soil ember-warm).

### TC-05 — Full verification gates: **PASS** (evidence/TC-05.log, TC-05.boot.log)

Build 0 errors; **Sim 309/309, Game 151/151** (plan-expected totals confirmed), **Tool
58/58**. Story suite counts match the plan: BootEnvironmentRepinTests 11,
GridContrastTests 9, ViewNodeBindingTests 9, SoilTintTests 4 — all filters green.
Sim/ViewMath/data diffs empty; ViewMathTests 16/16. Headless boot:
"Bloomfall boot" ×1, "Bloomfall sim tick" ×5, 0 error markers, exit 143 (SIGTERM
backstop, engine ran clean).

### TC-06 — Day-light framing (GUI, fog ON + fog-off control): **PASS** (evidence/TC-06.day.png, TC-06b.day-nofog.png, TC-06-07.pil.txt)

Fog ON (shipped frame):
- (a) bg corner (5,5) = (171,147,102): R>G>B, **R−B = 69 ≥ 12** (loop-2-final 90;
  impl expected ~82. The R−B drop vs loop-2-final is the fog hue R-cooling
  0.80→0.72, not slab leakage — bg luminance is identical to loop-2-final; the
  96f slab margin keeps it out of the corner).
- (b) heartwood vs bg 5×5 diff = 47 ≥ 10 (loop-2-final 53).
- (c) far−near strip lum delta = **2.9 ≥ 2** (loop-2-final 3.6; impl expected ~3.6
  preserved by fog-luminance construction — measured slightly lower but passes with
  margin); far strip R>G>B = True.
- (d) lane_north vs soil = **29 ≥ 8** (loop-2-final 45) AND lane_east vs soil =
  **21 ≥ 8** (loop-2-final 19) — BUG-04 stays FIXED.
- (e) soil (581,234) lum = 94.5 ∈ [40,200] (loop-2-final 96.2 fog-on).

Fog-off control: bg R−B = 51 ≥ 12; lane_east diff = 25 ≥ 8 (loop-2-final 23);
soil lum 86.1. All pass.

### TC-07 — Marker readability + seams + contact ring (GUI, fog ON + fog-off control): **PASS** (evidence/TC-07.vent.png, TC-06-07.pil.txt)

- (a) vent ember R−G: north **13.4**, east **11.0** — both ≥ 8 (loop-2-final
  24.2/22.7; impl expected ~+23.5 — the fog R-cooling lowered it, but both clear
  the bar with margin).
- (b) bloom ring ≥ soil baseline +6: **171 px** (loop-2-final 181).
- (c) side/top shaping diff = 44 ≥ 6 (loop-2-final 45).
- (d) **all five seams ≤ −2** (loop-2-final column seams FAILED as bright void):
  - row seams preserved: (547,502) delta **−2.03** (exact-precision check; loop-2-final
    −2.6), (620,510) delta **−2.28** (loop-2-final −2.2848) — tight but holding.
  - column seams now DARK: (180,447) **−4.5**, (258,456) **−4.6**, (415,474) **−3.3**
    (loop-2-final +35.1/+35.6/+31.7 → **BUG-08 FIXED**). Impl predicted −25..−55;
    the slab patch measures ≈89 vs tile ≈93 — much shallower than predicted (the
    slab's dark top face is heavily fog-lifted at these depths) but every seam
    darkens with 1.3–2.6 margin over the bar.
- (d2) vent_east base-contact ring vs soil(780,386) floor: fog-on ring lum 88.2 vs
  soil 93.5 = **−5.3 ≤ −2** (loop-2-final FAILED +39.8 → **BUG-09 FIXED**; impl
  expected ring 40–55 — measured brighter than predicted but the criterion holds
  with 5.3 margin). Fog-off control: ring 78.7 vs soil 86.0 = **−7.3 PASS**
  (loop-2-final FAILED +0.6). West ring 89.6 (reference).
- (e) marker hue separation: heartwood G−R fog-on **+32** (loop-2-final +25; impl
  ~+29) / fog-off +39; root G−R fog-on **+21** (loop-2-final +11; impl ~+15) /
  fog-off +29 — all > +6/+3 bars. Root lum delta vs adjacent soil = +32.2 ≥ 5
  (loop-2-final +30.9). Soil R−G fog-on **EXACT 3.0 < 8** (loop-2-final FAILED
  16.0 → **BUG-10 FIXED**; impl projected ≈4.4 — measured even cooler, margin
  5.0 points). Soil fog-off R−G = −3.0 G-dominant floor (impl ~−0.4, still
  G-dominant ✓).

### TC-08 — Blast radius + keep-green: **PASS** (evidence/TC-08.log)

Changed set exactly the 7-file story set. GridRenderer diff carries BOTH SeamGap
(7 hits) and VoidSlab (7 hits) work; HudModel diff 6e7a30 2 hits. Empty-stat set:
SoilTintView / project.godot / Sim / ViewMath / data / res-data all untouched.
Keep-green filters all Failed: 0: ViewMath 16, GridMeshLayout 8, ProjectConfig 2,
SceneBinding 6, GridFeatureLayout 1, RotDecal 2, SoilTint 4.

## Bug dispositions

| Bug | Disposition | Evidence |
|---|---|---|
| BUG-01 cool fog wash | **FIXED** (re-verified) | TC-01 fog pins; TC-06 bg R−B 69 ≥ 12, far R>G>B |
| BUG-02 row seams bright | **FIXED** (via geometric slab + 8f SeamGap) | TC-07(d) row seams −2.03/−2.28 ≤ −2 |
| BUG-03 column seams bright void | **FIXED** (GroundVoid slab, loop 3) | TC-07(d) column seams −4.5/−4.6/−3.3 (was +35.1/+35.6/+31.7) |
| BUG-04 lane contrast regression | **FIXED** (re-verified) | TC-06(d) lane_north 29 / lane_east 21 ≥ 8 |
| BUG-05 ambient compensation over-bright | **FIXED** (comp 1.0f + slab; SSAO itself still weak but every criterion met) | TC-03/TC-05 gates; soil lum 94.5 in band |
| BUG-06 SSAO intensity | **FIXED by rig** (20f/3.0f pinned; visual AO subtle but seams/ring criteria hold) | TC-02 pins; TC-07(d)/(d2) |
| BUG-07 band-1 ember-warm soil | **FIXED** (G-dominant "#6e7a30", loop 3) | TC-04 tightened pin 4/4; TC-07(e) soil R−G 3.0 |
| BUG-08 column seams bright void (loop-2 filing) | **FIXED** (loop-3 slab) | TC-07(d) all three column seams ≤ −3.3 |
| BUG-09 vent_east contact ring above soil (loop-2 filing) | **FIXED** (loop-3 slab under ring) | TC-07(d2) −5.3 fog-on / −7.3 fog-off ≤ −2 |
| BUG-10 soil R−G ≥ 8 fog-on (loop-3 filing) | **FIXED** (fog R-cooling + G-dominant hue) | TC-07(e) EXACT 3.0 < 8 |

## Screenshots (AC 5)

- `PROGRESS/shared/VIS-003/evidence/TC-06.day.png` — full day-light frame, fog ON
  (shipped rig), frame 150, seed 1234, 1152×648.
- `PROGRESS/shared/VIS-003/evidence/TC-07.vent.png` — vent_north 96×96 crop, ember
  glow readable against soil.
- `PROGRESS/shared/VIS-003/evidence/TC-06b.day-nofog.png` — fog-off control frame.

## Notes for the orchestrator

- Ready for step 7 (review, commit, PR). The 7-file story set is uncommitted and
  QA-clean; the QA shot hook was removed and the tree is back to story-only changes.
- Borderline values to keep an eye on in review (all pass, thin margins): row seam
  (547,502) −2.03 vs −2 bar; vent R−G 13.4/11.0 vs 8 bar (impl predicted ~23.5 —
  the fog hue cooling consumed ~10 points of ember hue, still passing); far−near
  delta 2.9 vs 2 bar.
- The slab's measured seam darkening (≈ −4) is far shallower than the impl's
  predicted −25..−55 — the slab top face is fog-lifted at these depths. It passes,
  but if future changes push the soil band darker (SSAO up, ambient down), the
  −2 bar gets tighter, not looser.