# Worklog — VIS-003-environment-repin

## 2026-12-25 — step 1 (plan story, full lane)

- done: fresh run — no prior worklog/brief; read story.md (state: new,
  depends-on: []); grepped GDD for the pinning text (Appendix B line 234
  "Eternal Summer — warm amber", §Maps line 409 "warm amber light", §Art line
  250 Ashen gray-ash + ember-orange accent, line 535 feral ember veins);
  ARCHITECTURE §10 view-as-projection + pillar 5 readability noted;
  CONSISTENCY_AUDIT checked — no lighting/env entries.
- done: code recon — Boot.cs `_Ready` environment block (navy bg
  (0.04,0.05,0.09), cool ambient (0.35,0.38,0.45), SSAO r32/i2.0, straight-down
  light energy 1.25, shadows orthogonal max-dist 4000); GridRenderer
  `AmbientCompensation = 1.5f` + marker colors; SoilTintView `TintAlpha = 0.5f`;
  GridContrastTests four structural source pins (text-pin pattern, RepoRoot()
  walk, no Godot instantiation).
- done: knowledge read-back (filtered by touchpoints, not whole corpus):
  m3a-003-25d-view-conversion (BUG-01 supersede pins, MultiMesh traps),
  m3a-007-25d-depth-pass (extrusion/shadows/SSAO/camera pins, "12/255" is a QA
  measurement not a constant), m3a-002-hud-fertility-soil (tint band mirroring).
- done: story-plan.md written — 6 refined ACs (env re-pin + decision record,
  angled key + fill + SSAO re-tune, AmbientCompensation resolution, deliberate
  contrast re-pin with measured rationale, GUI evidence, gates incl. empty sim
  diff + unchanged ViewMath camera pins); 6 risks incl. VIS-002 coordination.
- done: brief.md written — GDD/ARCH excerpts quoted, knowledge distilled,
  verification commands incl. headless `Bloomfall sim tick` contract.
- coordination note (Risk 1): VIS-002-ground-tile-art is `todo`, not a declared
  dependency, but rewrites the same GridRenderer/SoilTintView albedo layer —
  Heartwood amber is pinned here as the single warm anchor (GDD Appendix B);
  cool night reserved for later maps/Long Night; whoever lands second
  re-measures lane-vs-base contrast. Recorded in plan + brief.
- provenance note: dispatch-time subject-revision `03610e5 + 0a08aed3` copied
  verbatim per the supply rule; re-verified at plan time — HEAD still 03610e5,
  but story.md sha256 first-8 now computes 0ebf9e0c (story.md edited after
  dispatch). Header carries the dispatch values as instructed.
- gotchas for later steps: GUI runs need SyncData → build → editor restart/reload
  (stale assembly = #1 false-verdict cause); headless dummy rasterizer proves
  no-crash only — all visual claims need GUI screenshots; keep M3a-007 pins
  (fat AABB, shadow extents, ortho fit) intact while changing light direction;
  suite baseline at dispatch: Sim 309 / Game 129 / Tool 57 (M3a-007 counts).
- next: step 2 (evaluate story plan)

## 2026-12-25 — step 2 (evaluate story plan, full lane)

- done: read worklog, brief.md, story.md, story-plan.md; re-verified claims
  against the repo rather than trusting the brief: GDD quotes verbatim
  (Appendix B line 234, §Maps 409, §Art 250, feral line 535), Boot.cs env
  block (navy (0.04,0.05,0.09), cool ambient (0.35,0.38,0.45), SSAO r32/i2.0),
  GridRenderer `AmbientCompensation = 1.5f` line 137, the four
  GridContrastTests structural pins, ViewMath camera pins (1045.985/1394.646),
  CONSISTENCY_AUDIT has no lighting/env entries.
- done: story-evaluation.md written — checklist 1–5 PASS, item 6 N-A
  (no randomness/sim changes); verdict APPROVED. ACs confirmed individually
  testable and GDD-traceable (hue direction only, no invented numbers).
- note: GridContrastTests.cs header comment says "AmbientCompensation(3f)" but
  the const is 1.5f — stale comment flagged for the implementer in the
  evaluation notes.
- provenance: dispatch-time subject-revision `03610e5 + a55f57b8 + eb8c9a02`
  copied verbatim into the evaluation header per the supply rule.
- next: step 3 (draft TDD implementation plan)

## 2026-12-25 — step 3 (draft TDD implementation plan, full lane)

- done: read worklog (resumed at `next: step 3`), brief.md, story.md,
  story-plan.md, story-evaluation.md; then grounded in the real source:
  Boot.cs env block (lines 152–166) + NightLight rig (185–194), GridRenderer
  AmbientCompensation 1.5f (line 137) + comment block (127–136), SoilTintView
  TintAlpha 0.5f, all four GridContrastTests pins, ViewNodeBindingTests M3a-007
  pins (Boot_Light_ShadowsEnabled_ExtentsCoverGrid / Boot_Environment_SsaoEnabled
  / Boot_Camera_RotationUsesPitchAndYaw), GridMeshLayoutTests extrusion/AABB
  pins, ViewMath TileSizePx=64 / pitch 50 / yaw 10.
- done: GodotSharp 4.8 API spellings verified against the installed
  GodotSharp.xml (not guessed): `TonemapMode` property + nested enum
  `Environment.ToneMapper` (Aces/Agx/Filmic/Linear/Reinhardt — no *Enum
  suffix), `TonemapExposure`, glow `GlowEnabled/GlowIntensity/GlowStrength/
  GlowBloom`, fog `FogEnabled/FogModeEnum.Exponential/FogDensity/FogLightEnergy`
  (FogModeEnum DOES carry the suffix). Godot 4 has no TonemapEnabled prop —
  explicit tone map = non-Linear TonemapMode. Plan carries a spelling table +
  compile-verify instruction.
- done: impl-plan.md written — 3 TDD cycles (solo lane per the ≤3 rule):
  C1 warm env re-pin (new BootEnvironmentRepinTests.cs, 5 pins: warm BG R>B,
  warm ambient R>G>B, AgX + explicit exposure, glow band ≤0.6, fog band
  ≤0.002) → Boot.cs env block rewrite; C2 angled key (elevation 55° ∈
  [50,60] via rotation X = −55) + straight-down fill (≤0.5 energy, shadows
  off) + SSAO re-tune 12/1.5 (tile pitch 64 rationale) + ViewNodeBindingTests
  NightLight→KeyLight update; C3 AmbientCompensation 1.5→1.0 re-derivation +
  GridContrastTests re-pin (warm BG/ambient parses, comp ≤1.0, TintAlpha
  unchanged) + stale "(3f)" header comment fix.
- done: decision-record table in the plan (chosen values + rationale, GDD
  traces Appendix B/§Maps 409/§Art 250): solid warm BG (0.30,0.21,0.12) —
  solid-over-gradient choice recorded per AC 1; ambient (0.85,0.62,0.38);
  AgX exposure 1.0; glow 0.35/0.10; fog exp 0.0008/0.4; key 1.25 warm
  (1.0,0.80,0.55); fill 0.35; SSAO 12/1.5; budget derivation top faces ≈1.76
  vs old 2.44 (comp 1.0, no double-brightening, Risk 6).
- done: gates planned — Sim diff empty + ViewMath.cs diff empty + headless
  `Bloomfall sim tick` smoke at final cycle; suite-green-between-cycles checked
  per cycle (old pins survive the intermediate states); baseline Sim 309 /
  Game 129 / Tool 57 noted, counts not pinned.
- note: step-2 evaluation notes folded in — stale "(3f)" comment fix is a C3
  RED-phase task; old 12/255 navy-rig measurement explicitly not carried
  forward (6b re-measures ≥ 8/255 from new GUI evidence); shadow extents/AABB
  re-check for the new light angle is a C2 pin + 6b GUI confirmation.
- provenance: dispatch-time subject-revision `03610e5 + a55f57b8 + eb8c9a02 +
  92d553b2` copied verbatim into the impl-plan header per the supply rule;
  re-verified at plan time — HEAD still 03610e5, src/Bloomfall.Sim diff empty.
- next: step 4 (evaluate implementation plan)

## 2026-12-25 — step 4 (evaluate implementation plan, full lane)

- done: read worklog (resumed at `next: step 4`), brief.md, impl-plan.md,
  story-plan.md, story-evaluation.md; re-verified the plan's claims against
  the real source rather than trusting the brief: Boot.cs env block (lines
  152–166: navy BG (0.04,0.05,0.09), cool ambient (0.35,0.38,0.45), SSAO
  32/2.0) + NightLight rig (185–194, -90° straight-down, energy 1.25,
  Orthogonal, max distance 4000) + comment blocks (140–151, 174–184) all match
  the plan's line refs; GridRenderer `AmbientCompensation = 1.5f` line 137 +
  marker colors lines 108–112 (Tile 0.13/0.16/0.12, Lane 0.22/0.20/0.14, Vent
  0.55/0.25/0.20, RootNode 0.30/0.42/0.25, Heartwood 0.45/0.65/0.30);
  SoilTintView `TintAlpha = 0.5f` line 26; GridContrastTests four pins + stale
  "(3f)" header comment line 16 confirmed; ViewNodeBindingTests pin names
  (Boot_Light_ShadowsEnabled_ExtentsCoverGrid / Boot_Environment_SsaoEnabled /
  Boot_Camera_RotationUsesPitchAndYaw) confirmed, current SSAO pins are
  radius ≥ 32 + intensity 2.0 so the plan's [8,24]/1.5 re-pin is genuinely
  RED; ViewMath TileSizePx=64 / pitch 50 / yaw 10 confirmed; GDD traces
  re-grepped verbatim (lines 234, 250, 409, 535).
- done: impl-plan-evaluation.md written — checklist 1–6 all PASS (item 5
  determinism N-A: no randomness/sim changes); verdict APPROVED. Coverage of
  all 6 ACs verified via the plan's criterion→test map (AC 5 correctly routed
  to 6b); TDD ordering verified per cycle against current source (every RED
  claim checks out); cycle count 3 → solo lane consistent; ViewMath camera
  pins gated empty-diff + green; source-text pin pattern (no Godot
  instantiation) matches repo convention; lighting values traced to GDD
  Appendix B/§Maps 409/§Art 250 with recorded rationale, explicitly framed as
  view tuning not invented GDD numbers.
- note (non-blocking, in evaluation): Vent albedo Rec.709 luminance ≈ 0.31,
  not the ≈ 0.35 the plan's glow rationale states — conclusion unchanged,
  corrected figure to be recorded in the worklog decision record; and
  KeyLight must be declared before FillLight in Boot.cs (or the pin anchors
  made name-specific) since the light pins anchor on the first
  `DirectionalLight3D … = new()` initializer block.
- provenance: dispatch-time subject-revision `03610e5 + 3f54123e` copied
  verbatim into the evaluation header per the supply rule.
- next: step 5 (implement story — solo lane, 3 cycles)
## 2026-12-25 — step 5 (implement, solo lane, 3 cycles)

- done: branch sdlc/VIS-003-environment-repin created off main @ 03610e5.
  Housekeeping: restored a stray uncommitted project.godot edit (Godot editor
  had dropped desktop renderer/rendering_method="forward_plus", breaking the
  M3a-003 pin ProjectConfigTests.Renderer_IsForwardPlus; no story owns it).
  Baseline Game.Tests 134/134 after restore (the step-1 worklog's 129 predates
  VIS-001's added tests).
- done: cycle 1 red (assertion-red, 5/5 BootEnvironmentRepinTests facts vs the
  navy rig) → green: Boot.cs env block rewritten — solid warm BG (0.30,0.21,0.12)
  (solid-over-gradient choice recorded per AC 1: no sky to sample, darker than
  lit soil), warm ambient (0.85,0.62,0.38), AgX + explicit exposure 1.0, glow
  strength 0.35/bloom 0.10, exponential fog density 0.0008/FogLightEnergy 0.4;
  SSAO untouched this cycle (32/2.0). Game.Tests 139/139, Sim.Tests 309/309.
- done: decision record — Vent Rec.709 luminance ≈ 0.31 (0.2126·0.55 +
  0.7152·0.25 + 0.0722·0.20; step-4 evaluation correction replaces the plan's
  ≈0.35, conclusion unchanged); top-face budget derivation: new rig ≈ ambient
  1.0×0.62G + key 1.25×0.82×0.80G ≈ 0.82 + fill 0.35×0.90 ≈ 0.32 ≈ 1.76×albedo
  vs old 1.5×(0.38+1.25) = 2.44 → comp 1.5→1.0 is a net ~27% dimmer warm re-pin,
  no double-brightening (applied in C3); Heartwood amber ambient/BG pinned as the
  single warm anchor for VIS-002 coordination (Risk 7).
- next: cycle 2 red
- done: cycle 2 red (assertion-red, 4/4: Boot_Light_AngledKey_Warm +
  Boot_Light_StraightDownFill new; Boot_Light_ShadowsEnabled_ExtentsCoverGrid +
  Boot_Environment_SsaoEnabled re-pinned) → green: Boot.cs NightLight →
  KeyLight (-55° elevation 55 ∈ [50,60], energy 1.25, warm (1.0,0.80,0.55),
  shadows on, Orthogonal, max distance 4000 — M3a-007 pins kept) declared
  FIRST, + FillLight (-90° straight down, energy 0.35 ≤ 0.5, shadows off);
  SSAO re-tuned 32/2.0 → 12/1.5 (tile-pitch rationale in comments). Game.Tests
  141/141, Sim.Tests 309/309.
- next: cycle 3 red
- done: cycle 3 red (assertion-red, 1/4 GridContrastTests — comp pin 1.5 > 1.0;
  warm-bg/warm-ambient/TintAlpha pins already green from C1/C2 as planned) →
  green: GridRenderer AmbientCompensation 1.5f → 1.0f + comment block rewritten
  for the warm rig (budget derivation in comments); marker colors/MarkerFor
  untouched. Game.Tests 141/141, Sim.Tests 309/309.
- next: full verification + smoke gate + impl-report.md
- done: full verification — build 0 errors; Sim.Tests 309/309, Game.Tests
  141/141 (baseline 134 + 7 new facts), Tool.Tests 58/58; smoke gate PASS
  (SyncData → Debug build → headless 8s kill exit 143 = expected still-running
  kill, `timeout` absent on this host; `Bloomfall sim tick` ×5, zero error
  markers); gates: src/Bloomfall.Sim diff empty, ViewMath.cs diff empty.
- done: impl-report.md written (provenance header: subject impl-plan.md,
  subject-revision 03610e5 + 3f54123e copied verbatim from dispatch).
- next: step 6a via orchestrator

## 2026-12-25 — step 6a (draft manual QA test plan)

- done: read worklog (resumed at `next: step 6a`), brief.md, story-plan.md,
  impl-report.md; grounded the plan in the real source rather than the reports:
  Boot.cs env block verified line-by-line (BG (0.30,0.21,0.12) solid, ambient
  (0.85,0.62,0.38)/1.0, Agx + TonemapExposure 1.0, glow 0.35/0.10, exp fog
  0.0008/0.4, SSAO 12/1.5, KeyLight −55°/1.25/shadows ortho 4000 declared
  FIRST + FillLight −90°/0.35/shadows off), GridContrastTests four pins
  (comp ≤ 1.0, warm-bg/warm-ambient parses, TintAlpha ≥ 0.5), heartwood.json
  (24×16 grid, vents (12,0)/(23,8), lanes), seed 1234 (Boot.cs:73–74), fact
  counts (BootEnvironmentRepinTests 7 / GridContrastTests 4 /
  ViewNodeBindingTests 9), SoilTintView/data/project.godot diffs empty.
- done: screen math computed from ViewMath formulas in python (Size 1045.985,
  cam (1034.044, 1285.575, 2020.813), pitch (39.05, 4.43)/(−6.88, 25.10) —
  matches the M3a-007 doc comment): vent_north (647,138), vent_east (1022,387),
  heartwood (592,339), lane_north (620,238) vs soil (581,234), lane_east
  (826,365) vs soil (780,386), root (560,309), fog far/near strips, south-edge
  side strip (544,522), row seam (547,502) for the SSAO check.
- done: test-plan.md written — 8 cases: TC-01..05 headless (env/light/comp/
  contrast source pins + value greps; gates 309/141/58 + `Bloomfall sim tick`
  contract + Sim/ViewMath/data empty diffs), TC-06 gui day-look (warm BG
  ordering, grid focal, fog far−near ≥ 2 luminance, lane-vs-base ≥ 8/255
  re-measured for BOTH lanes with values recorded — old 12/255 navy NOT carried
  forward, soil luminance band [40,200] as the double-brightening/AgX-mud
  boundary), TC-07 gui vent-glow crop (vent R>G+6 ordering, bloom ring, side
  shaping ≥ 6, SSAO seam darkening ≥ 2, marker separation), TC-08 regression
  blast-radius diff audit + keep-green pin set. Coverage map: all 6 ACs +
  regression; GUI cases best-effort with headless equivalents standing.
- note: evidence dir follows AC 5 (`PROGRESS/shared/VIS-003/evidence/`, new
  dir) over the generic shared/<story-key> convention — flagged in the plan.
  BACKLOG-005 harness not built → screenshots via the M3a-003-proven throwaway
  `--qa-shot` viewport hook (frame-150 SavePng), spelled out in the plan.
- provenance: dispatch-time subject-revision `03610e5 + eb8c9a02 + 3f54123e +
  27efdee7` copied verbatim into the test-plan header per the supply rule.
- next: step 6b (execute manual QA) via orchestrator

## 2026-12-25 22:06 — orchestrator (6a verify)
- done: step 6a artifact verified (header/subject-revision match dispatch); normalized header key `step: 6` → `step: 6a`; manifest updated.
- next: step 6b (execute manual QA) dispatched to sdlc-qa.

## 2026-12-25 21:52 — step 6b (execute manual QA)

- done: read worklog (resumed at `next: step 6b`), brief.md, test-plan.md,
  impl-report.md. Env: SyncData → build 0 errors → Game Debug build; Godot
  4.8.stable.mono; seed 1234; viewport 1152×648 confirmed via QA-VIEWPORT.
- done: TC-01..TC-05, TC-08 PASS (headless): BootEnvironmentRepinTests 7/7,
  ViewNodeBindingTests 9/9, GridContrastTests 4/4, ViewMathTests 16/16; env/rig/
  comp greps all per plan; suites 309/141/58; Sim/ViewMath/SoilTintView/
  project.godot/data diffs empty; headless boot contract (boot ×1, ticks ×5,
  0 error markers, exit 143); blast-radius changed set exact; keep-green set all
  Failed: 0. Deviations: vstest `~` filter syntax (D1), NightLight comment-only
  grep=1 (D2).
- done: TC-06/TC-07 GUI via throwaway --qa-shot hook (applied, then removed;
  Boot.cs diff story-only). FAIL ×3 bugs:
  BUG-01 fog wash — FogDensity 0.0008 at world depths ~1800-6000 = 76-99% fog
  toward default COOL FogLightColor (0.518,0.553,0.608): shipped bg (84,91,101)
  R-B=-17, fog delta 1.3<2, lane_east 2.0<8; fog-off control bg (72,46,21) R-B=51,
  lane_east 9.0 → rig fine, fog broken. Plan's "≈12% fog" comment computed
  transmittance, not fog amount.
  BUG-02 SSAO invisible — seam darkening 0.0 both frames (coplanar tile tops =
  no crease); no AO ring at lifted vent base (only keyLight directional shadow);
  AC 2 visibility claim unmet.
  BUG-03 marker hue flip — Heartwood/RootNode G-dominant albedos render R-dom
  yellow (heartwood G-R -10 nofog/+1 fog; root -24/+1) under warm rig + AgX;
  plan's G>R+6 / G>R+3 fail on screen.
- done: TC-06b.day-nofog.png fog-bisection control + TC-07.vent.png crop;
  evidence TC-01..08 logs + PNGs under PROGRESS/shared/VIS-003/evidence/.
- done: test-report.md written (provenance header: subject test-plan.md +
  impl-report.md, subject-revision 03610e5 + c01e3a4a + 27efdee7 copied
  verbatim from dispatch). Verdict FAIL — 3 bugs.
- next: orchestrator → re-dispatch step 5 (implement) with BUG-01..03, or
  escalate per max-2-loops rule.

## 2026-12-25 22:22 — orchestrator (6b verify + re-dispatch)
- done: step 6b artifact verified (FAIL, 3 bugs); normalized header `step: 6` → `step: 6b`; manifest: 6b done FAIL, step 5 re-dispatched (loops=1).
- next: step 5 re-dispatch to sdlc-implementer (solo) with bugs/BUG-01..03; then re-run 6a/6b as needed.

## 2026-12-25 — step 5 re-dispatch (QA loop 1: BUG-01..03 fixes, solo)

- done: read worklog (resumed at `next: step 5 re-dispatch`), brief.md,
  impl-plan.md, bugs/BUG-01..03.md, test-report.md + QA evidence (TC-06/TC-06b/
  TC-07 logs). Branch sdlc/VIS-003-environment-repin already exists with the
  uncommitted story changes — continued per resume protocol.
- done: cycle R1 red (assertion-red, 2/8 BootEnvironmentRepinTests:
  FogDensity 0.0008 outside re-derived band [4e-5, 8e-5]; no FogLightColor
  assignment) → green: Boot.cs fog re-derived for thousands-of-units depths —
  FogDensity 0.0008 → 0.00005 (fog ~9% at lane depth ~1920 — lane_east measures
  9.0/255 fog-off vs ≥ 8 threshold, so fog there must stay ≤ ~10%; near→far
  8.6%→12.1% depth cue), FogLightColor = warm amber (0.80,0.58,0.34) replacing
  Godot's default cool (0.518,0.553,0.608), FogLightEnergy 0.4 → 2.0 (bright
  warm haze: fog luminance ~1.2 scene-linear ≫ soil ~0.08 — the contrast that
  makes the far−near delta ≥ 2/255 measurable through AgX). New fact
  Boot_Environment_WarmFogLightColor pins R>G>B + energy ≥ 1.0. Game.Tests
  142/142 (141 + 1 new fact).
- decision record (BUG-01 pin re-derivation): the plan's old band (0, 0.002]
  passed 0.0008 — the band was derived from transmittance, not fog amount, and
  ignored that world depth ≈ camera distance ~2020 (not grid-local 2600).
  New band [4e-5, 8e-5] is set by the lane-contrast constraint (lane_east
  fog-off 9.0 vs ≥ 8 → fog ≤ ~10% at lane depth) with 5e-5 chosen mid-band.
- next: cycle R2 red (BUG-02 SSAO)
- done: cycle R2 red (assertion-red ×2: ViewNodeBindingTests
  Boot_Environment_SsaoEnabled intensity pin 1.5→2.0; GridContrastTests new
  GridRenderer_GroundSeamGap_AtLeastTwo — no SeamGap const) → green: SSAO
  re-tune 12/1.5 → 16/2.0 (radius 16 = ¼ tile covers the seam gap + lifted-
  marker base ring; intensity 2.0 makes contact darkening read) + GridRenderer
  SeamGap = 4f — ground BoxMesh inset to (TileSizePx − SeamGap) per axis so
  adjacent tiles leave a real 4-unit crease/gap at every seam (QA TC-07:
  coplanar tops gave SSAO 0.0 darkening; the gap renders the darker ground
  void, giving measurable seam darkening even where SSAO is weak). Extrusion-
  16 / BoxCenterWorld / fat-AABB pins untouched (inset is X/Z only). Game.Tests
  142/142, GridMeshLayoutTests 8/8 still green.
- next: cycle R3 red (BUG-03 marker hue separation)
- done: cycle R3 red (assertion-red: GridContrastTests new
  GridRenderer_MarkerHue_SurvivesAgX — HeartwoodColor G/R = 1.44 < 1.8,
  RootNodeColor 1.40) → green: marker albedos lifted to G/R ≥ 1.8 —
  Heartwood (0.45,0.65,0.30) → (0.32,0.66,0.28) G/R = 2.06, RootNode
  (0.30,0.42,0.25) → (0.24,0.45,0.26) G/R = 1.88 (Rec.709 luminances kept:
  heartwood ≈ 0.56 vs 0.58, root ≈ 0.39 vs 0.38 — root-lum ≥ soil+5 and vent
  R-domination unaffected) + rig R-bias cooled: ambient (0.85,0.62,0.38) →
  (0.80,0.62,0.38) R/G 1.37 → 1.29, KeyLight (1.0,0.80,0.55) →
  (0.95,0.80,0.55) R/G 1.25 → 1.19; combined rig R/G ≈ 1.27 → 1.21. Lit
  G/R: heartwood ≈ 1.70, root ≈ 1.55 — survives the AgX flip (QA measured
  AgX factor ≈ 0.75–0.82 on the old albedos) → expected screen G−R ≈ +30–50
  heartwood (need > +6), ≈ +15–25 root (need > +3). Warm R>G>B pins still
  pass (BootEnvironmentRepinTests warm ambient/key, GridContrastTests warm
  pins). Game.Tests 144/144.
- decision record (BUG-03): the plan's hue-order criterion (G > R + 6/+3) is
  kept as the 6b measurement, but the albedos now carry the AgX margin
  instead of the rig alone — cooling the lights further would push the whole
  Heartwood toward non-amber (GDD Appendix B); marker saturation lift is the
  in-scope lever (dispatch fix direction). Pin: GridRenderer_MarkerHue_
  SurvivesAgX (G/R ≥ 1.8 both markers).
- next: full verification + smoke gate + impl-report.md overwrite
- done: full verification — dotnet build BLOOMFALL.sln 0 errors; Sim 309/309,
  Game 144/144 (141 + 3 new facts), Tool 58/58; SyncData → build src/Bloomfall.Game
  → headless smoke gate PASS (Bloomfall sim tick ×5, no SCRIPT ERROR, SIGTERM
  kill after 6 s). Boundary gates: Sim diff empty, ViewMath.cs diff empty.
  M3a-007 pins intact (extrusion 16/top y=0 — SeamGap is X/Z only; fat AABB;
  Ortho 4000; KeyLight first). impl-report.md overwritten with QA-loop-1
  provenance header (subject-revision 03610e5 + 3f54123e), bug-fix mapping,
  R1–R3 red/green evidence, decision records.
- next: step 6b re-run (TC-06/TC-07 re-measure per impl-report Open issues)

## 2026-12-25 22:19 — step 6a REV 2 (revise test plan after QA loop 1)

- done: read worklog (resumed at `next: step 6b re-run` — re-dispatched as
  6a revision), brief.md, test-plan.md (loop-1 version), impl-report.md
  (QA-loop-1 version), bugs/BUG-01..03.md, story-plan.md. Grounded the revision
  in the real source rather than the reports: Boot.cs verified line-by-line
  (BG (0.30,0.21,0.12) solid, ambient (0.80,0.62,0.38), Agx + exposure 1.0,
  glow 0.35/0.10, FogEnabled/FogMode exp/FogDensity 0.00005/FogLightColor
  (0.80,0.58,0.34)/FogLightEnergy 2.0, SSAO 16/2.0, KeyLight -55°/1.25/
  (0.95,0.80,0.55)/ortho 4000 declared FIRST + FillLight -90°/0.35/shadows
  off); GridRenderer SeamGap = 4f + BoxMesh `TileSizePx - SeamGap` inset,
  HeartwoodColor (0.32,0.66,0.28) G/R≈2.06, RootNodeColor (0.24,0.45,0.26)
  G/R≈1.88, AmbientCompensation 1.0f; pin counts verified —
  BootEnvironmentRepinTests 8 facts (incl. WarmFogLightColor + fog band
  [4e-5, 8e-5]), GridContrastTests 6 facts (incl. GroundSeamGap +
  MarkerHue_SurvivesAgX), ViewNodeBindingTests 9 (SSAO intensity == 2.0);
  Game.Tests 144 / Sim 309 / Tool 58; QA shot hook confirmed REMOVED from the
  tree (loop-1 cleanup) → plan says apply fresh; changed set exactly Boot.cs /
  GridRenderer.cs / GridContrastTests.cs / ViewNodeBindingTests.cs (M) +
  BootEnvironmentRepinTests.cs (??) — GridRenderer diff now also carries the
  SeamGap work, TC-08 step 2 verifies it against the actual diff.
- done: test-plan.md overwritten (REV 2) — TC-01..TC-08 structure and
  mechanical style kept; every stale rig value replaced (fog 0.0008→0.00005 +
  warm FogLightColor/energy 2.0 greps, ambient R 0.85→0.80, key R 1.0→0.95,
  SSAO 12/1.5→16/2.0, Game.Tests 141→144, fact counts 7→8 / 4→6). Loop-1
  failure measurements turned into pass criteria: new "Loop-1 failure
  measurements → loop-2 pass criteria" table (bg warm R−B ≥ 12 fog ON,
  far−near ≥ 2 + far R>G>B, lane_east ≥ 8 with impl-report's ≈8–9 margin note
  to record exact values, seam darkening ≥ 2 now geometric via SeamGap,
  vent-base contact ring (d2) with loop-1's 75.0-vs-75.0 equality as the FAIL
  baseline, heartwood G−R > +6 expects ≈ +30–50 / root > +3 expects ≈ +15–25,
  root lum ≥ soil+5, vent R−G ≥ 8, soil R−G < 8); TC-06 keeps the fog-off
  control frame (TC-06b) as rig-vs-fog bisection; screen math unchanged
  (ViewMath diff empty) + vent_east ring points (1003,387)/(1039,387) added
  from BUG-02 evidence; stale-assembly checklist gains the "pre-fix rig values
  = stale assembly until proven otherwise" tell.
- note: evidence dir already holds loop-1 files — plan records they will be
  overwritten/supplemented by the re-run (loop-1 values preserved in
  test-report.md + bugs/), and loop-2 logs should quote loop-1 values beside
  each re-measurement.
- provenance: dispatch-time subject `story-plan.md + impl-plan.md +
  impl-report.md`, subject-revision `03610e5 + eb8c9a02 + 3f54123e +
  6955d642` copied verbatim into the REV 2 header per the supply rule.
- next: step 6b re-run (TC-06/TC-07 re-measure per impl-report Open issues +
  this REV 2 plan)

## 2026-12-25 22:25 — step 6b re-run (QA loop 2, REV 2 plan)

- done: read worklog (resumed at `next: step 6b re-run`), brief.md, test-plan.md
  (REV 2), impl-report.md (QA-loop-1), bugs/BUG-01..03.md. Source re-verified
  against the plan's current-rig block (fog 0.00005/(0.80,0.58,0.34)/2.0, SSAO
  16/2.0, ambient R 0.80, key R 0.95, SeamGap 4f, marker albedos lifted) — no
  stale pre-fix rig values in the tree. Env: SyncData run, dotnet build 0 errors
  (sln + Game Debug), Godot 4.8.stable.mono, seed 1234.
- done: TC-01 PASS — BootEnvironmentRepinTests 8/8 (`~` filter, loop-1 deviation
  D1), all 11 env greps = 1 (BG/ambient/AgX/exposure/glow/fog density 0.00005/
  warm FogLightColor/energy 2.0), BGMode.Color = 1; 0.0008 hit is comment-only.
- next: TC-02
- done: TC-02 PASS — ViewNodeBindingTests 9/9; 10 rig greps = 1 (key -55°/1.25/
  (0.95,0.80,0.55) R-cooled, FillLight -90°/0.35/shadows off, ortho 4000, SSAO
  16/2.0 — 1.5 loop-1 FAIL value absent); NightLight grep = 1 comment-only
  (loop-1 deviation D2).
- done: TC-03 PASS — GridContrastTests 6/6; comp 1.0f=1 / 1.5f=0; SeamGap=4f=1;
  Heartwood (0.32,0.66,0.28) G/R=2.06 + RootNode (0.24,0.45,0.26) G/R=1.88
  greps = 1; TileSizePx - SeamGap consumption = 1.
- done: TC-04 PASS — header comment now (1.5f)+VIS-003 note, '(3f)' = 0,
  SoilTintView diff empty (TintAlpha 0.5 untouched).
- done: TC-05 PASS — build 0 errors; Sim 309/309, Game 144/144 (141+3 loop-1
  facts), Tool 58/58; Sim/ViewMath/data diffs empty; ViewMathTests 16/16;
  headless boot: boot×1, sim tick×5, 0 error markers, exit 143 (SIGTERM).
- next: TC-08 (headless regression) then TC-06/TC-07 GUI
- done: TC-08 PASS — changed set exactly Boot.cs/GridRenderer.cs/GridContrastTests.cs/
  ViewNodeBindingTests.cs (M) + BootEnvironmentRepinTests.cs (??); GridRenderer
  diff carries SeamGap work (6 hits); SoilTintView/project.godot/Sim/ViewMath/
  data/res-data diffs empty; all 7 keep-green filters Failed: 0 (ViewMath 16,
  GridMeshLayout 8, ProjectConfig 2, SceneBinding 6, GridFeatureLayout 1,
  SoilTint 3, RotDecal 2).
- done: TC-06 GUI — QA hook applied fresh (StringComparison.Ordinal fix for the
  plan's `null` arg), frame 150, viewport 1152×648 confirmed. Fog ON: (a) bg
  (214,180,137) R−B=77 PASS (loop-1 −17); (b) focal diff 72 PASS; (c) far−near
  delta 7.8 PASS, far (144,101,52) R>G>B PASS (loop-1 1.3/cool); (e) soil lum
  101.7 in band PASS. (d) FAIL: lane_north 19.6 PASS but lane_east 5.0 < 8
  (loop-1: east 2.0 shipped / 9.0 nofog). Fog-off control TC-06b: bg R−B=51
  PASS, lane_east nofog exactly 8.0 PASS — rig alone barely holds; warm fog
  (9.3% at lane depth) + AgX compression at raised luminance (soil 61.4→101.7)
  eat the margin to 5.0. → BUG-04. BUG-01's three measurements (bg warm,
  depth cue, far ordering) all pass — fog wash itself fixed.
- done: TC-07 GUI — (a) vent_north R−G=41.4 / vent_east 68.4 PASS; (b) bloom
  ring 181 px PASS; (c) plan point (544,522) diff 1 (on top face — loop-1
  documented it 8px high); true side strip (544,530) diff 35 PASS (loop-1 15);
  (d) FAIL: seam delta 1.8 < 2 (loop-1 0.0 — SeamGap improved but still short;
  gap renders box sides/fog void (131,88,41) vs top (133,91,44)); (d2) FAIL:
  vent_east east ring (1039,387) lum 161.0 vs soil baseline 98.7 — 62/255
  BRIGHTER (glow/fog band (196,156,107)), no contact AO (loop-1: 75.0 vs 75.0
  equality; nofog control delta only −0.3); (e) FAIL shipped frame: heartwood
  G−R=−2.0 (< +6; fog-off control +10 PASSES — warm FogLightEnergy 2.0 haze
  flips it), root G−R=−21.0 (< +3; fog-off −11 also fails — albedo lift never
  wins), soil R−G=43.0 ≥ 8 (soil ember-warm, hue-identical to vent; loop-1's
  1.0 was cool-fog-wash artifact). root lum 121.8 ≥ soil+5 PASS. → BUG-05/06/07.
  QA hook removed after capture; tree back to story-only changed set, build 0
  errors.
- done: bugs filed BUG-04 (lane_east fog-on contrast), BUG-05 (SeamGap seam
  1.8<2), BUG-06 (vent-base contact ring inverted), BUG-07 (marker hue flip
  unfixed on shipped frame). BUG-01 marked FIXED (its 3 measurements pass);
  BUG-02/03 marked UNFIXED (criteria still fail, see BUG-05/06/07).
- done: test-report.md overwritten (provenance header: subject test-plan.md +
  impl-report.md, subject-revision 03610e5 + f5a7ac51 + 6955d642 copied
  verbatim from dispatch). Verdict FAIL — 4 new bugs, 2 of loop-1's 3 unfixed.
- next: orchestrator → re-dispatch step 5 (implement) with BUG-04..07, or
  escalate per max-2-loops rule (this was loop 1 of 2 re-runs).

## QA loop 2 — step 5 solo resume (2026-12-25)

- done: L4 (BUG-04) RED→GREEN — GridContrastTests.GridRenderer_LaneContrast_OverTile
  (Lane R−Tile R ≥ 0.20, G−Tile G ≥ 0.09) + BootEnvironmentRepinTests.Boot_Environment_FogThin_ForLaneContrast
  (FogLightEnergy == 1.0, FogDensity == 0.00004) RED 2/2; GREEN: LaneColor
  (0.22,0.20,0.14)→(0.34,0.26,0.16), fog energy 2.0→1.0, density 5e-5→4e-5.
  Game suite 146/146. Rationale: lane_east fog-on diff 5.0 < 8 — rig alone
  8.0 fog-off × 0.91 fog transmittance × AgX shoulder (lum 61.4→101.7) eats
  the margin; linear lane−soil R diff 0.16→0.373. Expected on-screen margins:
  fog-on lane diff ≈ 9–12 ≥ 8, fog-off floor ≈ 12–13 ≥ 8; TC-06c far−near
  delta ≈ 3.5 ≥ 2 (fog-off 0.6 + halved fog), bg R−B unchanged (~77).
- next: L5 (BUG-05) seam gap
- done: L5 (BUG-05) RED→GREEN — GridContrastTests pin renamed
  GroundSeamGap_AtLeastTwo→AtLeastEight (≥ 8f + TileSizePx−SeamGap consumption),
  RED 1/1; GREEN: SeamGap 4f→8f. Rationale: loop-2 seam delta 1.8 < 2 — the
  4-unit gap is ≈ 1.6 px on screen, the 3×3 patch mixes top-face pixels and the
  revealed void (ambient-lit box sides + fog haze) is barely darker than the lit
  top. 8f ≈ 3.1 px → patch mostly void. Expected on-screen margin: seam delta
  ≈ 4–10 ≥ 2 at row seams + column seam (gap walls N·L ≈ 0.57 + SSAO 20/3.0
  contact darkening, L6). BoxMesh 56×16×56; AABB/BoxCenterWorld pins untouched.
- next: L6 (BUG-06) vent base contact ring
- done: L6 (BUG-06) RED→GREEN — ViewNodeBindingTests SSAO pin: radius == 20.0
  (band [8,24] kept), intensity == 3.0 (was 2.0); new GridContrastTests
  GridRenderer_VentDarkened_ContactRing (VentColor R ∈ [0.18,0.26] ∧ ≥ 1.5×
  TileColor R). RED 2/2; GREEN: SsaoRadius 16→20, SsaoIntensity 2.0→3.0,
  VentColor (0.55,0.25,0.20)→(0.22,0.12,0.08). Rationale: loop-2 ring 161.0
  vs soil 98.7 fog-on (+62.3 — glow/fog haze on the bright vent), fog-off
  −0.3 (no contact AO). New vent linear R 0.445, Rec.709 lum ≈ 0.138 ≤ soil
  0.148, below glow bloom band. Expected on-screen margins: ring ≤ soil−2
  fog-on ≈ 88–96 vs 98.7; fog-off ≈ 66–72 vs 74.8 (−2 floor); vent R−G
  encoded ≈ +20 ≥ 8 (TC-07 a). Game suite 147/147.
- next: L7 (BUG-07) marker hues + soil band-1 hue
- done: L7 (BUG-07) RED→GREEN — pins: GridContrastTests MarkerHue tightened
  Heartwood G/R ≥ 2.3, RootNode ≥ 2.0; new BootEnvironmentRepinTests
  Boot_Lights_RCooled_BUG07 (ambient == (0.75,0.62,0.38), key == (0.90,0.80,0.55),
  warm direction kept); new SoilTintTests Band1_Hue_NotEmberWarm (band-1 hue
  sRGB R−G ≤ 12). RED 3/3; GREEN: HeartwoodColor (0.32,0.66,0.28)→(0.30,0.72,0.26)
  G/R 2.4, RootNodeColor (0.24,0.45,0.26)→(0.26,0.55,0.28) G/R 2.12, ambient R
  0.80→0.75 (R/G 1.21), key R 0.95→0.90 (R/G 1.13), SoilHues[1] "#8b5a2b"→
  "#7d7a30" (R−G 49→3). Rationale: loop-2 heartwood G−R = −2 fog-on (fog-off
  +10), root −21/−11 (fails even fog-off — warm band-1 tint R bias +24 encoded),
  soil R−G = 43. Expected on-screen margins: heartwood fog-on G−R ≈ +8–9 ≥ +6,
  root ≈ +7–9 ≥ +3 (fog-off floors ≈ +13–14/+12–16), soil R−G ≈ 4–6 < 8;
  root lum ≥ soil+5 kept (albedo lum 0.39→0.44). Game suite 149/149.
- next: full verification + smoke gate + impl-report
- done: full verification — build 0 errors/0 warnings; Sim 309/309, Game
  149/149 (144 + 5 new facts), Tool 58/58; SyncData + Godot 4.8 headless smoke
  PASS (boot + `Bloomfall sim tick` ×5, no SCRIPT ERROR); boundary gates: Sim +
  ViewMath diffs vs main empty; M3a-007 pins intact (extrusion 16, AABB
  (−64,−80,−64)/(1664,144,1152), ortho 4000, pitch 50°/yaw 10°, KeyLight first).
  impl-report.md overwritten for loop 2 (BUG-04..07 + BUG-02/03 disposition,
  expected on-screen margins, decision records 1–5). Not committed — step 7.
- next: step 6b loop-3 GUI re-measure (TC-06/TC-07, frame 150 seed 1234)

## 2026-12-25 23:53 — step 6a REV 3 (revise test plan after QA loop 2)

- done: read worklog (resumed at `next: step 6b loop-3` — re-dispatched as 6a
  revision), brief.md, test-plan.md (REV 2), impl-report.md (loop-2 version),
  bugs/BUG-04..07.md, test-report.md (loop-2). Grounded the revision in the real
  source, not the reports: Boot.cs verified line-by-line (ambient (0.75,0.62,
  0.38), FogDensity 0.00004 + FogLightColor (0.80,0.58,0.34) + FogLightEnergy
  1.0, SSAO 20f/3.0f, KeyLight (0.90,0.80,0.55)/−55°/1.25 FIRST + FillLight
  −90°/0.35/shadows off); GridRenderer SeamGap = 8f + TileSizePx−SeamGap inset,
  Lane (0.34,0.26,0.16), Vent (0.22,0.12,0.08), Heartwood (0.30,0.72,0.26)
  G/R 2.4, RootNode (0.26,0.55,0.28) G/R 2.12, comp 1.0f; HudModel SoilHues[1]
  "#7d7a30" (#8b5a2b comment-only); pin counts verified — BootEnvironmentRepinTests
  **10** (+FogThin_ForLaneContrast exact energy 1.0/density 4e-5, +Lights_RCooled
  _BUG07 exact ambient/key), GridContrastTests **8** (+LaneContrast_OverTile
  0.20/0.09, +VentDarkened_ContactRing [0.18,0.26]∧≥1.5×Tile, SeamGap pin
  renamed AtLeastEight, MarkerHue tightened 2.3/2.0), ViewNodeBindingTests 9
  (SSAO radius == 20.0, intensity == 3.0), SoilTintTests **4** (+Band1_Hue_
  NotEmberWarm_BUG07 R−G ≤ 12); Game.Tests 149 = 141+3+5 ✓; QA shot hook
  REMOVED from tree (grep `_qaFrames` empty) → plan says apply fresh with the
  D3 StringComparison.Ordinal fix; changed set now includes HudModel.cs (M) +
  SoilTintTests.cs (M) — TC-08 updated to the 7-file set; NightLight grep = 1
  comment-only (Boot.cs:228, D2 carryover).
- done: test-plan.md overwritten (REV 3) — TC-01..TC-08 structure and mechanical
  style kept; every stale rig value replaced (fog 0.00005→0.00004 + energy
  2.0→1.0 greps/pins, SSAO 16/2.0→20/3.0, ambient R 0.80→0.75, key R 0.95→0.90,
  SeamGap 4f→8f, Lane/Vent/Heartwood/RootNode albedo greps, band-1 hue
  #8b5a2b→#7d7a30 grep, Game.Tests 144→149, fact counts 8→10 / 6→8 / SoilTint
  3→4). Loop-2 failure measurements turned into loop-3 pass criteria table:
  TC-06d lane_east AND lane_north fog-on ≥ 8 (loop-2: 5.0 / 19.6, fog-off floor
  exactly 8.0; impl expects east ≈ 9–12, fog-off ≈ 12–13, record exact values —
  tightest bar), TC-06c far−near ≥ 2 with far R>G>B (expects ≈ 4 after fog
  halving; loop-2 measured 7.8), TC-07d seam delta ≥ 2 at row seam (547,502) +
  second row (620,510) + column seam (loop-2: 1.8/1.8/0.0; SeamGap 8f ≈ 3.1 px
  → expects ≈ 4–10), TC-07d2 vent_east east ring ≤ soil − 2 fog-on (loop-2:
  161.0 vs 98.7 = +62.3 brighter, fog-off −0.3; expects ≈ 88–96 vs 98.7,
  fog-off ≈ 66–72 vs 74.8), TC-07e heartwood G−R > +6 (loop-2 −2/+10 fog-off;
  expects ≈ +8–9), root > +3 (loop-2 −21/−11; expects ≈ +7–9), soil R−G < 8
  (loop-2 43.0; expects ≈ 4–6 — record exact), root lum ≥ soil+5 kept; vent
  R−G criterion aligned to ≥ 8 (impl-report encoded ≈ +20 after VentColor
  darken); TC-07b bloom ring flagged as shrunken-but-recorded (dark vent),
  TC-07c side-shaping point fixed to the true strip (544,530) per loop-2 D4;
  TC-06b fog-off control kept (rig-vs-fog bisection, loop-1 method).
- note: stale-assembly tell updated to the loop-1 rig value set (fog 0.00005 /
  energy 2.0 / SSAO 16/2.0 / ambient R 0.80 / key R 0.95 / SeamGap 4f / old
  albedos / #8b5a2b) plus the loop-0 set; evidence dir holds loop-2 files that
  will be overwritten, loop-2 values preserved in test-report.md + bugs/.
- provenance: dispatch-time subject `story-plan.md + impl-plan.md +
  impl-report.md`, subject-revision `03610e5 + eb8c9a02 + 3f54123e +
  72ed3813` copied verbatim into the REV 3 header per the supply rule.
- next: step 6b loop-3 re-run (TC-06/TC-07 re-measure per impl-report Open
  issues + this REV 3 plan, frame 150 seed 1234)

## 2026-12-26 00:00 — step 6b loop-3 re-run (QA loop 2 final, REV 3 plan)

- done: read worklog (resumed at `next: step 6b loop-3`), brief.md, test-plan.md
  (REV 3), impl-report.md (loop-2), bugs/BUG-01..07.md. Env: SyncData → build 0
  errors (sln + Game Debug) → Godot 4.8.stable.mono, seed 1234, viewport
  1152×648 confirmed via QA-VIEWPORT on both GUI frames.
- done: TC-01 PASS — BootEnvironmentRepinTests 10/10; all 12 env greps = 1
  (BG/ambient R 0.75/AgX/exposure/glow/fog density 0.00004/warm FogLightColor/
  energy 1.0/BGMode.Color); loop-1 fog values (5e-5/2.0) absent, 0.0008
  comment-only (Boot.cs:160).
- done: TC-02 PASS — ViewNodeBindingTests 9/9; 10 rig greps = 1 (key -55°/1.25/
  (0.90,0.80,0.55), fill -90°/0.35/shadows off, ortho 4000, SSAO 20/3.0); D2
  carryover NightLight comment-only (Boot.cs:228), Name = "NightLight" = 0;
  loop-1 rig values (16/2.0, key R 0.95) absent.
- done: TC-03 PASS — GridContrastTests 8/8; comp 1.0f=1/1.5f=0; SeamGap 8f=1;
  all 4 marker albedo greps = 1; TileSizePx - SeamGap = 1; "#7d7a30" = 2
  (deviation D6: value at HudModel.cs:158 + explanatory comment at :154 — plan
  expected 1); "#8b5a2b" = 1 comment-only (:152).
- done: TC-04 PASS — header comment (1.5f)+VIS-003 note, '(3f)' = 0, SoilTintView
  diff empty, SoilTintTests 4/4 incl. Band1_Hue_NotEmberWarm_BUG07.
- done: TC-05 PASS — build 0 errors; Sim 309/309, Game 149/149 (141+3+5), Tool
  58/58; Sim/ViewMath/data diffs empty; ViewMathTests 16/16; headless boot:
  boot×1, sim tick×5, 0 error markers, exit 143.
- done: TC-08 PASS — changed set exactly the 7-file set (HudModel.cs +
  SoilTintTests.cs in loop 2 as planned); GridRenderer diff SeamGap 6 hits,
  HudModel diff 7d7a30 2 hits; SoilTintView/project.godot/Sim/ViewMath/data/
  res-data diffs empty; all 7 keep-green filters Failed: 0 (ViewMath 16,
  GridMeshLayout 8, ProjectConfig 2, SceneBinding 6, GridFeatureLayout 1,
  RotDecal 2, SoilTint 4).
- done: TC-06 GUI PASS — QA hook applied fresh (D3 Ordinal fix), frame 150 both
  frames, hook removed after + FogEnabled reverted, tree back to story-only.
  Fog ON: (a) bg (184,144,94) R−B=90 PASS (loop-2 77); (b) focal diff 53 PASS
  (loop-2 72); (c) far−near delta 3.6 PASS + far R>G>B PASS (loop-2 7.8; impl
  expected ≈4 — matches fog halving); (d) lane_north 45 PASS (loop-2 19.6),
  lane_east fog-on **19 PASS** (loop-2 FAIL 5.0; impl expected 9–12 — beats it);
  fog-off control lane_east **23 PASS** (loop-2 exactly 8.0; impl expected
  12–13); (e) soil lum 96.2 in band PASS (loop-2 101.7/61.4; fog-off ctl 88.2).
  BUG-04 FIXED.
- done: TC-07 GUI FAIL ×3: (a) PASS vent R−G north 24.2 / east 22.7 (impl
  expected ≈+20 — matches); (b) PASS bloom ring 181 px; (c) PASS side shaping 45
  (loop-2 35); (d) row seams PASS (−2.6 / −2.9, loop-2 FAIL 1.8) but COLUMN seams
  ALL FAIL BRIGHTER: +35.1/+35.6/+31.7 at (180,447)/(258,456)/(415,474) — the 8f
  x-gap reveals the bright background void through the slot (±X walls get zero
  key; light travels purely in YZ) → BUG-08; (d2) FAIL: ring E fog-on 135.5 vs
  soil 95.7 = +39.8 (loop-2 +62.3), fog-off 88.7 vs 88.2 = +0.6 (loop-2 −0.3) —
  ring points sit on the grid-edge gap (vent_east is tile (23,8), LAST column)
  and SSAO 20/3.0 gives no contact darkening anywhere at the vent base → BUG-09;
  (e) heartwood G−R fog-on +25 PASS (loop-2 −2) / fog-off +33, root +11 PASS
  (loop-2 −21) / fog-off +21, root lum delta +30.9 PASS — but soil R−G fog-on
  **16.0 ≥ 8 FAIL** (loop-2 43.0; impl expected 4–6; fog-off 7.1 PASS — the warm
  fog (0.80,0.58,0.34) re-adds ≈+9 R bias the olive band-1 hue removed) → BUG-10.
- done: bugs filed BUG-08 (column seam bright void), BUG-09 (vent ring inverted
  + grid-edge probe), BUG-10 (soil ember-warm fog-on). Dispositions: BUG-01
  FIXED (re-verified), BUG-04 FIXED; BUG-02/05 still open by measurement (row
  seams pass −2.6/−2.9, column seams fail → BUG-08); BUG-03/07 partially fixed
  (marker hues pass, soil R−G fails → BUG-10); BUG-06 still fails (→ BUG-09).
- done: test-report.md overwritten (provenance header: subject test-plan.md +
  impl-report.md, subject-revision 03610e5 + 95034391 + 72ed3813 copied verbatim
  from dispatch). Verdict FAIL — 3 new bugs. This was the FINAL allowed re-run
  (loop 2 of max 2) → orchestrator escalates or merges with recorded bugs.
- next: orchestrator — max-2-loops rule reached; escalate per pipeline rules.

## 2026-12-26 06:14 — orchestrator (6b final verify + escalation)
- done: final QA report reconstructed by orchestrator (D7) after two QA-agent
  dispatch timeouts lost the overwrite; verified against the run's own evidence
  (TC-01..08.log, TC-06-07.pil.txt, BUG-08..10.md, worklog entry). Header
  subject-revision 03610e5 + 95034391 + 72ed3813 matches dispatch.
- done: manifest updated — 6b done FAIL (loops=2, FINAL re-run). Step 5 used both
  allowed loops; BUG-01/04 FIXED, BUG-02/03/05/06/07 partial, BUG-08/09/10 open.
- next: escalate per max-2-loops rule — sdlc-escalate + storyboard set blocked.

## 2026-12-26 06:16 — orchestrator (escalation)
- done: ESCALATION.md written (Option A recommended: one more step-5 loop with the
  dark-void-plane lever + fog R-bias cooling, else Option B re-pin and ship);
  story state set to `blocked` via StoryBoard (pre-escalation state: in progress).
- next: human decision on the blocking question; on answer, resume at step 5
  (Option A) or step 7 (Option B/C) and restore state.

## 2026-12-26 06:20 — orchestrator (resume: human answer Option A)
- done: human chose Option A — one more step-5 loop (dark void plane for
  BUG-08/09 + fog R-bias cooling for BUG-10, far−near bar re-pin authorized as
  fallback), then one final QA re-run; if QA fails again, Option B (accept +
  re-pin + ship). State restored blocked → in progress; manifest step 5
  in-progress loops=3 (human override of max-2-loops).
- next: step 5 loop 3 dispatched to sdlc-implementer (solo).

## 2026-12-26 — step 5 loop 3 (solo, human Option A): cycle L8 (BUG-08 + BUG-09)
- done: RED — GridContrastTests.GridRenderer_VoidSlab_DarkUnderGrid added (VoidColor
  Rec.709 lum ≤ 0.5× TileColor; VoidMargin ∈ [64,200]; slab BoxMesh consumes
  `gridW + 2f * VoidMargin`; AddChild(slabNode); Position below ExtrusionDepth).
  Failed as expected: "GridRenderer.cs missing VoidColor".
- done: GREEN — GridRenderer.cs: VoidMargin = 96f, VoidColor = (0.045,0.05,0.04)
  (Rec.709 lum ≈ 0.048 ≈ 0.32× Tile 0.151); Setup adds one GroundVoid BoxMesh slab
  (grid + 2×96 margin × ExtrusionDepth thick), top face y = −16.25 (0.25 below the
  box bottoms, no z-fight, SSAO 20/3.0 creases the edges). Geometry reasoning: the
  8f x-slot leaks ~59% of rays out the extrusion bottom (yaw-10° x drift ≈ 3.3 over
  the 16-unit descent < slot width 8) — they now land on the slab instead of sky →
  column seam patch ≈ 40–70 vs tile centres ≈ 95 (delta ≈ −25..−55 ≤ −2); vent_east
  ring probes (tile (23,8) = last column; grid-edge gap + off-grid void) land on the
  slab ≈ 40–55 fog-on (≤ soil − 2 = 93.7) / ≈ 28–35 fog-off (≤ 86.2). Row seams
  untouched: every z-slot ray hits the south tile's key-lit north face within descent
  ≤ 6.8 < slab depth → −2.6/−2.9 stays passing. VoidMargin 96 keeps the screen-corner
  bg rays (ground footprint ≈ (−351,−260) per QA calibration) off the slab → bg (5,5)
  stays warm (TC-06 a).
- done: GridContrastTests 9/9 (loop-2 8/8 + new slab fact).
- next: cycle L9 (BUG-10) — cool FogLightColor R bias + G-dominant band-1 hue.

## 2026-12-26 — step 5 loop 3 (solo, human Option A): cycle L9 (BUG-10)
- done: RED — SoilTintTests.Band1_Hue_NotEmberWarm_BUG07 pin tightened
  sRGB R−G ≤ 12 → ≤ 0 (G-dominant): "#7d7a30" (R−G = 3) fails as expected.
  BootEnvironmentRepinTests.Boot_FogLightColor_RCool_BUG10 added pinning
  FogLightColor == (0.72,0.60,0.38) + R>G>B: current (0.80,0.58,0.34) fails.
- done: GREEN — Boot.cs FogLightColor (0.80,0.58,0.34) → (0.72,0.60,0.38)
  (R−G 0.22 → 0.12, Rec.709 lum ≈ 0.609 ≈ unchanged vs 0.610 → far−near fog
  delta 3.6 ≥ 2 and far R>G>B survive without thinning; density/energy pins
  untouched). HudModel.cs SoilHues[1] "#7d7a30" → "#6e7a30" (olive-green,
  sRGB R−G = −12). Expected: soil R−G fog-on ≈ 16.0 − 4.1 (fog bias) − 7.5
  (tint contribution +1.5 → −6) ≈ 4.4 < 8; heartwood G−R ≈ +29 ≥ +6, root
  ≈ +15 ≥ +3, vent R−G ≈ 23.5 ≥ 8, lanes ≈ 19/45 ≥ 8 (fog luminance
  unchanged), bg R−B ≈ 82 ≥ 12. No far−near re-pin fallback needed — fog
  thinning not used, so the 3.6 delta is preserved by construction.
- done: SoilTintTests 4/4 + BootEnvironmentRepinTests 11/11 (loop-2 10/10 +
  new fog-cool fact) = 15/15.
- next: finish — full verification (build + 3 suites + SyncData + headless
  smoke), boundary gates, impl-report.md overwrite.

## 2026-12-26 — step 5 loop 3 (solo, human Option A): finish
- done: full verification — `dotnet build BLOOMFALL.sln` 0 errors (9 pre-existing
  warnings); Sim 309/309, Game 151/151 (149 baseline + L8 slab fact + L9 fog-cool
  fact), Tool 58/58; SyncData ran clean.
- done: boundary gates — `git diff --stat -- src/Bloomfall.Sim` empty,
  `git diff --stat -- src/Bloomfall.Game/View/ViewMath.cs` empty; changed set is
  the same 7-file story set (Boot.cs, HudModel.cs, GridRenderer.cs M;
  GridContrastTests.cs, SoilTintTests.cs, ViewNodeBindingTests.cs M;
  BootEnvironmentRepinTests.cs ??). PROGRESS/INDEX.md + story.md mods are the
  orchestrator's storyboard state transitions, not step 5.
- done: Godot headless smoke — exit 143 (SIGTERM), `Bloomfall boot` ×1,
  `Bloomfall sim tick` ×5, zero error markers (SCRIPT ERROR / Invalid set index /
  null instance / Cannot instantiate). GUI not run — final QA re-run owns it
  (D3 hook pattern).
- done: impl-report.md overwritten with loop-3 content (provenance header
  subject impl-plan.md, subject-revision 03610e5 + 3f54123e). No commit —
  step 7 owns it.
- next: step 6b final QA re-run (loop 3 of human Option A) — expect column seams
  ≤ tile-centre − 2, vent_east ring ≤ soil − 2, soil R−G fog-on ≈ 4.4 < 8,
  far−near delta ≈ 3.6 preserved (fog luminance unchanged by design).

## 2026-12-26 09:35 — orchestrator (loop 3 verify)
- done: step 5 loop 3 artifact verified (header provenance 03610e5 + 3f54123e
  matches dispatch); GroundVoid slab + fog R-bias cooling + band-1 hue #6e7a30;
  Game 151/151, Sim 309, Tool 58, smoke PASS; Sim/ViewMath diffs empty.
- done: manifest — step 5 done loops=3 (human Option A override), 6a in-progress
  (REV 4 re-pin), 6b pending loops=3 (final QA re-run after 6a).
- next: step 6a REV 4 dispatched to sdlc-planner.

## 2026-12-26 09:40 — step 6a REV 4 (revise test plan after QA loop 2 final — FINAL re-run plan)

- done: read worklog (resumed at `next: step 6a REV 4`), brief.md, test-plan.md
  (REV 3), impl-report.md (loop-3), bugs/BUG-08..10.md, test-report.md (loop-2
  final). Grounded the revision in the real source, not the reports: GridRenderer
  verified line-by-line — VoidMargin = 96f, VoidColor (0.045,0.05,0.04), GroundVoid
  BoxMesh slab `gridW + 2f * VoidMargin` × ExtrusionDepth, Position top face
  y = −16.25 (`ExtrusionDepth - 0.25f`), AddChild(slabNode); SeamGap 8f + marker
  albedos unchanged from loop 2 (all greps = 1); Boot.cs FogLightColor
  (0.72,0.60,0.38) line 209, density 0.00004 / energy 1.0 UNCHANGED, ambient
  (0.75,0.62,0.38), SSAO 20/3.0, key (0.90,0.80,0.55); HudModel SoilHues[1]
  "#6e7a30" value at :164 (comments keep #8b5a2b :152 / #7d7a30 :154). Pin counts
  verified — BootEnvironmentRepinTests **11** (+Boot_FogLightColor_RCool_BUG10:
  FogLightColor == (0.72,0.60,0.38) exact + R>G>B), GridContrastTests **9**
  (+GridRenderer_VoidSlab_DarkUnderGrid: VoidColor lum ≤ 0.5× Tile, VoidMargin ∈
  [64,200], gridW + 2f*VoidMargin consumed, AddChild(slabNode), Position below
  ExtrusionDepth), ViewNodeBindingTests 9, SoilTintTests 4 (Band1 pin tightened
  R−G ≤ 0 — "#6e7a30" R−G = −12 passes, "#7d7a30" R−G = 3 fails); Game.Tests
  151 = 141+3+5+2 ✓; changed set still the same 7-file story set (loop 3 adds no
  new files); QA shot hook REMOVED from tree → plan says apply fresh with the D3
  Ordinal fix.
- done: test-plan.md overwritten (REV 4 — FINAL QA re-run plan) — TC-01..TC-08
  structure and mechanical style kept; every stale rig value replaced (FogLight-
  Color (0.80,0.58,0.34)→(0.72,0.60,0.38) greps/pins, density 4e-5/energy 1.0
  marked UNCHANGED, "#7d7a30"→"#6e7a30" grep (D6-style count 2: value + comment),
  new slab greps VoidMargin 96f / VoidColor (0.045,0.05,0.04) / gridW + 2f*Void-
  Margin / AddChild(slabNode) / ExtrusionDepth - 0.25f (top y = −16.25) / Ground-
  Void name, Game.Tests 149→151, fact counts 10→11 / 8→9). Loop-2-final failures
  became the pass-criteria table: BUG-08 → TC-07 (d) all FIVE seam probes ≤
  tile-centre − 2 (column seams expect delta ≈ −25..−55 vs loop-2-final
  +35.1/+35.6/+31.7; row seams −2.6/−2.9 preserved by construction — slab
  invisible through z-slots), BUG-09 → TC-07 (d2) ring ≤ soil − 2 BOTH frames
  (fog-on ≈ 40–55 vs ≈ 95.7, fog-off ≈ 28–35 vs ≈ 86.2; probes now reveal the
  slab since it extends 96 past the grid edge), BUG-10 → TC-07 (e) soil R−G < 8
  with impl's ≈ 4.4 projection flagged as the tightest margin (≈ 3.5 points, NOT
  a GUI measurement — record exact value; if ≥ 8 the implementer's fallback
  levers — fog R−G → 0.08 or more G-dominant hue — are the next round, not a QA
  re-pin); heartwood G−R ≈ +29 / root ≈ +15 (margins widen), root lum ≥ soil+5
  and vent R−G ≥ 8 preserved. TC-06 keeps everything passing: bg R−B ≥ 12 with
  the NEW check that the 96-margin slab doesn't leak into bg corner rays
  (footprint ≈ (−351,−260); expected ≈ 82 vs loop-2-final 90), far−near ≥ 2
  preserved by construction at constant fog luminance (≈ 3.6; the authorized
  re-pin fallback NOT used), lanes ≥ 8 both (≈ 19/45 preserved), soil lum band;
  TC-06b fog-off bisection kept. Stale-assembly tells updated: loop-2-final set
  (fog (0.80,0.58,0.34), NO GroundVoid slab, "#7d7a30" assignment, 149 facts) +
  loop-1 + loop-0 sets. Evidence dir: loop-2-final files overwritten/supplemented,
  values preserved in test-report.md + bugs/; final-run logs quote loop-2-final
  values beside each re-measurement. TC-08: changed set unchanged (7 files),
  GridRenderer diff must carry BOTH SeamGap and VoidSlab work; untracked
  .local//Library cache dirs excluded from the audit.
- provenance: dispatch-time subject `story-plan.md + impl-plan.md +
  impl-report.md`, subject-revision `03610e5 + eb8c9a02 + 3f54123e +
  3b8c7828` copied verbatim into the REV 4 header per the supply rule.
- next: step 6b final QA re-run (loop 3 of human Option A) — expect column seams
  ≈ −25..−55, vent_east ring ≤ soil − 2 both frames, soil R−G fog-on ≈ 4.4 < 8
  (record exact), far−near ≈ 3.6 preserved, bg R−B ≈ 82.

## 2026-12-26 09:46 — orchestrator (6a REV 4 verify)
- done: REV 4 test-plan.md verified (header subject-revision matches dispatch;
  live-source re-verification of void slab / fog colour / #6e7a30 / pin counts
  BootEnvironmentRepinTests 11, GridContrastTests 9, Game 151).
- done: manifest — 6a done, 6b in-progress loops=3 (final QA re-run, human
  Option A round).
- next: step 6b final QA re-run dispatched to sdlc-qa.

## 2026-12-26 — step 6b final QA re-run (loop 3, human Option A, REV 4 plan)

- done: read worklog (resumed at `next: step 6b final QA re-run`), brief.md,
  test-plan.md (REV 4), impl-report.md (loop-3), test-report.md (loop-2-final).
  Env: SyncData → dotnet build sln 0 errors → Game Debug build 0 errors; Godot
  4.8.stable.mono; seed 1234. Loop-3 rig verified in source: FogLightColor
  (0.72,0.60,0.38), GroundVoid slab (VoidMargin 96f / VoidColor (0.045,0.05,
  0.04) / AddChild(slabNode) / top y = −16.25), "#6e7a30" value at HudModel.cs:164.
- done: TC-01 PASS — BootEnvironmentRepinTests 11/11 (incl. loop-3
  Boot_FogLightColor_RCool_BUG10); 12 env greps = 1; loop-2-final fog color
  (0.80,0.58,0.34) absent; loop-1 fog 5e-5/2.0 absent as assignments; 0.0008
  comment-only (:160).
- done: TC-02 PASS — ViewNodeBindingTests 9/9; 10 rig greps = 1 (key -55°/1.25/
  (0.90,0.80,0.55), fill -90°/0.35/shadows off, ortho 4000, SSAO 20/3.0); D2
  carryover NightLight comment-only (:236), Name = "NightLight" = 0; loop-1 SSAO
  16/2.0 + key R 0.95 absent.
- done: TC-03 PASS — GridContrastTests 9/9 (incl. loop-3 VoidSlab pin); comp
  1.0f=1/1.5f=0; SeamGap 8f=1/4f=0; 4 marker albedos = 1; TileSizePx - SeamGap
  = 1; ALL 6 slab greps = 1 (GroundVoid = 1 → loop-3 assembly confirmed, not
  stale); "#6e7a30" = 2 (value :164 + comment :158), "#7d7a30" = 1 / "#8b5a2b" = 1
  comment-only (:154/:152).
- done: TC-04 PASS — header comment (1.5f) + VIS-003 note, '(3f)' = 0, SoilTintView
  diff empty, SoilTintTests 4/4 incl. tightened Band1_Hue_NotEmberWarm_BUG07
  (R−G ≤ 0; "#6e7a30" R−G = −12).
- done: TC-05 PASS — build 0 errors; Sim 309/309, Game 151/151 (141+3+5+2), Tool
  58/58; Sim/ViewMath/data diffs empty; ViewMathTests 16/16; headless boot:
  boot×1, sim tick×5, 0 error markers, exit 143 (SIGTERM).
- next: TC-08 (headless regression) then TC-06/TC-07 GUI
- done: TC-08 PASS — changed set exactly the 7-file story set (6 M + BootEnv
  ??; .local//Library caches excluded per plan); GridRenderer diff carries BOTH
  SeamGap (7 hits) and VoidSlab (7 hits) work; HudModel diff 6e7a30 2 hits;
  SoilTintView/project.godot/Sim/ViewMath/data/res-data diffs empty; all 7
  keep-green filters Failed: 0 (ViewMath 16, GridMeshLayout 8, ProjectConfig 2,
  SceneBinding 6, GridFeatureLayout 1, RotDecal 2, SoilTint 4).
- done: TC-06 GUI PASS — QA hook applied fresh (D3 Ordinal fix), frame 150 both
  frames, viewport 1152×648 confirmed (QA-VIEWPORT), hook removed after +
  FogEnabled reverted true, tree back to story-only, build 0 errors. Fog ON:
  (a) bg (171,147,102) R>G>B R−B=69 PASS (loop-2-final 90; impl expected ~82 —
  bg lum 148.9 IDENTICAL to loop-2-final, no slab leak into corner; the R−B drop
  is the fog hue cooling 0.80→0.72 R, not slab); (b) focal diff 47 PASS (l2f 53);
  (c) far−near delta 2.9 PASS + far R>G>B PASS (l2f 3.6; impl expected ~3.6 —
  slightly lower but ≥ 2, no re-pin needed); (d) lane_north 29 PASS (l2f 45) AND
  lane_east 21 PASS (l2f 19) — both ≥ 8; fog-off control: bg R−B 51 PASS,
  lane_east 25 PASS (l2f 23); (e) soil lum 94.5 in band PASS (l2f 96.2/88.2).
  BUG-01/BUG-04 stay FIXED (re-verified).
- done: TC-07 GUI PASS — (a) vent R−G north 13.4 / east 11.0 PASS ≥ 8 (l2f
  24.2/22.7; impl expected ~23.5 — lower but both clear the bar); (b) bloom ring
  171 px PASS (l2f 181); (c) side shaping 44 PASS (l2f 45); (d) ALL FIVE seams
  PASS ≤ −2: row seams (547,502) −2.03 (exact precision check; l2f −2.6) /
  (620,510) −2.28 (l2f −2.2848) AND column seams (180,447) −4.5 / (258,456) −4.6
  / (415,474) −3.3 (l2f FAIL +35.1/+35.6/+31.7 → BUG-08 FIXED; impl expected
  −25..−55 — slab patch measures ≈ 89 vs tile ≈ 93, much shallower than predicted
  but ≤ −2 with 1.3–2.6 margin); (d2) ring E fog-on 88.2 vs soil 93.5 = −5.3
  PASS ≤ −2 (l2f FAIL +39.8 → BUG-09 FIXED; impl expected 40–55 — measured
  brighter than predicted but criterion holds with 5.3 margin), fog-off control
  78.7 vs 86.0 = −7.3 PASS (l2f FAIL +0.6); west ring 89.6 reference; (e)
  heartwood G−R fog-on +32 PASS (l2f +25; impl ~+29) / fog-off +39, root +21
  PASS (l2f +11; impl ~+15) / fog-off +29, root lum delta +32.2 PASS (l2f +30.9);
  soil R−G fog-on **EXACT 3.0 < 8 PASS** (l2f FAIL 16.0 → BUG-10 FIXED; impl
  projected 4.4, measured 3.0 — margin 5.0 points over the bar); soil fog-off
  R−G −3.0 G-dominant floor (impl ~−0.4, still G-dominant ✓).
- done: test-report.md overwritten (provenance header: subject test-plan.md +
  impl-report.md, subject-revision 03610e5 + 3f929a22 + 3b8c7828 copied verbatim
  from dispatch). Verdict PASS — all 8 cases; BUG-01..10 dispositions: all FIXED
  (BUG-02/05 via geometric slab+SeamGap, SSAO itself still weak but every
  criterion met). Screenshots AC 5: TC-06.day.png (day-light look) +
  TC-07.vent.png (vent ember glow crop) in PROGRESS/shared/VIS-003/evidence/.
- next: orchestrator → step 7 (review, commit, PR) — final QA round complete.

## 2026-12-26 10:05 — orchestrator (6b PASS verify + step 7 dispatch)
- done: final QA report verified — header matches dispatch (subject-revision
  03610e5 + 3f929a22 + 3b8c7828), `## Verdict: PASS`, 8/8 cases, BUG-01..10 all
  FIXED (BUG-08 column seams −4.5/−4.6/−3.3; BUG-09 ring −5.3/−7.3; BUG-10 soil
  R−G EXACT 3.0 < 8), 17 evidence files, no new bugs. Thin margins flagged for
  step 7: row seam −2.03 vs −2 bar, vent R−G 13.4/11.0 vs 8, far−near 2.9 vs 2.
- done: state in progress → code review; manifest 6b done PASS loops=3, step 7
  in-progress (subject-revision 03610e5 + 3f54123e + 3b8c7828 + eada69e7).
- next: step 7 dispatched to sdlc-reviewer (commit + PR; human merges daytime).

## 2026-12-26 10:08 — step 7 (review, commit, PR)

- done: read worklog (resumed at `next: step 7`), brief.md, impl-report.md
  (loop-3), test-report.md (final PASS), ESCALATION.md (resolved — human
  Option A), story-plan ACs via brief; diff reviewed line-by-line — 7-file
  story set matches impl-report exactly (Boot.cs warm rig incl. FogLightColor
  (0.72,0.60,0.38) + SSAO 20/3.0 + KeyLight-first; GridRenderer comp 1.0f +
  SeamGap 8f + albedos + GroundVoid slab y=−16.25/margin 96; HudModel
  "#6e7a30"; tests re-pinned + BootEnvironmentRepinTests 11 facts).
- done: fresh verification — build 0 errors; Sim 309/309, Game 151/151, Tool
  58/58; boundary gates: Sim/ViewMath/SoilTintView/project.godot/data diffs
  EMPTY (project.godot stray-edit restore confirmed — file back to committed
  state, matches QA TC-08); headless smoke gate PASS (boot ×1, sim tick ×5,
  0 error markers).
- done: review.md written (provenance header subject-revision `03610e5 +
  3f54123e + 3b8c7828 + eada69e7` copied verbatim from dispatch). Verdict
  APPROVED. Findings: MINOR ×2 (impl-report produced-at non-standard; QA thin
  margins row seam −2.03 / vent R−G 13.4/11.0 / far−near 2.9 — all recorded),
  NIT ×1 (slab extends ~32u past fat AABB on X/Z — renders fine per QA GUI).
- done: commits — e582212 feat(game) 7-file story set; 00b394a docs(progress)
  story artifacts + evidence + INDEX.md/story.md state transitions as-is.
  .local//Library caches excluded.
- done: PR #26 opened (https://github.com/Dmytro-Kupchenko1/towers/pull/26,
  base main). CI checked once: build-test/data-sync/godot-boot pending — not
  blocking. NOT merged — human merges daytime; `done` set only after merge.
- next: none (step 7 complete) — orchestrator: state `code review` → `in test`
  (awaiting CI + human merge), then `done` after merge confirmation.

## 2026-12-26 10:10 — orchestrator (step 7 verify + close-out)
- done: review.md verified (header provenance matches dispatch; Verdict APPROVED;
  findings 2 MINOR + 1 NIT non-blocking; commits e582212/00b394a/91ea33f pushed;
  PR #26 opened, CI pending, not merged).
- done: manifest — all steps 1–7 done; head 91ea33f; pr recorded; state
  code review → in test (awaiting CI + human merge; done only after merge).
- next: human — review/merge PR #26 in daytime; on merge confirmation set state done.

## 2026-12-26 10:34 — orchestrator (merge close-out)
- done: PR #26 confirmed MERGED (merge commit 33157ef, 2026-12-26T09:33Z);
  story state in test → done via StoryBoard; manifest updated (state done).
- next: none — story complete. Knowledge: GroundVoid slab lever + fog R-bias
  cooling at constant luminance are the reusable view-layer patterns for VIS-002.
