# Worklog — M3a-007-25d-depth-pass

## 2026-12-25 — step 1 (plan story, full lane)

- done: read story.md (fresh intake, no prior worklog); read
  PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md fully (D1–D4 + loop-1
  BUG-01 supersede pins); grepped ARCHITECTURE §4.1/§10 Q1 and GDD (no view-number
  pins; pillar 5 readability + §15 fertility readability noted); CONSISTENCY_AUDIT
  checked — no relevant entries; explored ViewMath.cs/GridRenderer.cs/Boot.cs and
  tests/Bloomfall.Game.Tests (source-text-pin pattern confirmed in
  ViewNodeBindingTests.cs).
- done: story-plan.md written — 6 refined ACs (decision record, extrusion, shadows/AO,
  camera re-pick, gates, screenshot evidence); scope in/out; 9 touchpoints; risks incl.
  extrusion-downward recommendation (top face y = 0), ortho size re-derivation, yaw pick
  pins, GridContrastTests drift, SSAO headless no-crash-only.
- done: brief.md written — GDD/ARCH excerpts quoted, M3a-003 knowledge distilled
  (MultiMesh traps, full-height ortho size, PixelSize, picking chain), verification
  commands incl. empty-sim-diff check.
- gotchas for later steps: suite counts moved since M3a-003 (M3a-006: Sim 309 /
  Game 120 / Tool 57); Game.Tests pins Node3D wiring via source-text regex, never
  Godot instantiation; M3a-003 QA-hook capture pattern is the evidence path for AC 6.
- next: step 2 (evaluate story plan)

## 2026-12-25 — step 2 (evaluate story, full lane)

- done: read brief.md + story.md + story-plan.md (fresh dispatch, no prior step-2
  worklog); verified claims against repo: golden counts 358/15/2/8/1 = 384
  (GridMeshLayoutTests:94/102), `PitchDegreesFromVertical = 60` +
  `OrthoFit_WidthBinds_At1152x648` (ViewMathTests:124/132), GridContrastTests structural
  pins (WorldEnvironment background, AmbientLight, TintAlpha ≥ 0.5,
  AmbientCompensation ≤ 1.5), 12/255 lane-vs-base traces to M3a-003 test-report QA
  measurement (criterion ≥ 8), GDD pillar 5 (line 31) + §15 fertility readability
  (line 289) verified, ARCHITECTURE §4.1 (line 228) + §10 Q1 (line 324) verified,
  ViewNodeBindingTests exists, no shadows/SSAO in src today (only Boot.cs:171 comment).
- done: story-evaluation.md written — checklist 1–5 PASS, 6 N-A; verdict APPROVED.
  Notes: "pinned 12/255" is a QA pixel measurement not a test constant (re-pin keeps
  structural pins + ≥ 8 criterion); suite counts stale since M3a-003 (Sim 309/Game 120/
  Tool 57) — AC 5 correctly unpinned; extrusion-downward recommendation sound; all four
  orchestrator-flagged Godot traps covered in plan risks.
- next: step 3 (draft TDD implementation plan)

## 2026-12-25 — step 3 (draft TDD implementation plan, full lane)

- done: read worklog (resumed at step 2→3), brief.md, story.md, story-plan.md,
  story-evaluation.md; verified subject-revision hashes match dispatch (HEAD b481fb3,
  file hashes 6ca47035/9a26db48/803c048c). Read ViewMath.cs, GridRenderer.cs, Boot.cs,
  ViewMathTests.cs, GridMeshLayoutTests.cs, ViewNodeBindingTests.cs,
  GridContrastTests.cs, SpriteQaHookTests.cs, M3a-003 knowledge entry + test-report.
- done: impl-plan.md written — 5 TDD cycles (→ split orchestrator dispatch at step 5):
  C1 ViewMath camera constants + FitCamera re-derivation (pitch 50°/yaw 10°, ortho Size
  1045.985 @ 1152×648, 1394.646 @ 800×600, camera (1034.044, 1285.575, 2020.813));
  C2 yaw-aware WorldToScreen/TileFromScreen + oblique TileFromRay pins (384-tile
  round-trip kept); C3 GridMeshLayout ExtrusionDepth = 16 (top face y = 0 extruding
  downward) + BoxMesh build + fat-AABB re-derivation, golden counts 358/15/2/8/1 guard;
  C4 Boot.cs camera rotation (−40, 10, 0) + light shadows (ShadowEnabled, ortho mode,
  DirectionalShadowMaxDistance 4000) + SSAO (radius 32, intensity 2.0) via source pins,
  GridContrastTests/SpriteQaHookTests guards; C5 knowledge record (all six AC 1 fields)
  + gate sweep + --sprite-qa GUI evidence + contrast re-measurement (≥ 8/255).
- done: recorded view decisions (step 3 decides, AC 1 records): extrude downward 16
  units; single lit StandardMaterial3D per kind (sides darken via straight-down light,
  N·L = 0, not per-face albedo); shadows ortho mode max-distance 4000, energy 1.25 and
  straight-down rotation unchanged; SSAO on programmatic WorldEnvironment; pitch 50°/
  yaw 10°; orthographic kept. Godot 4.8 API names (Light3D.ShadowEnabled,
  DirectionalShadowMode/MaxDistance, Environment.SsaoEnabled/SsaoRadius/SsaoIntensity)
  confirmed via docs; exact GodotSharp enum spelling flagged as compile-verify (risk 2).
- gotchas for later steps: golden re-pin numbers in the plan were re-derived by hand
  (sin10/cos10/sin40/cos40) — implementer recomputes with the same float ops and pins
  ±0.01 (±0.05 tile-pitch); height-binding discriminator FitCamera(800, 4000) flips to
  2883.52; yaw makes per-row x drift nonzero (replaces old "no y drift" assertion);
  TileFromRay plane intersection stays pitch/yaw-agnostic; BoxMesh is centered → instance
  transform Y = −ExtrusionDepth/2 lands top face exactly at y = 0; markers stay flat quads
  at MarkerLift = 1; stale-assembly checklist before the GUI evidence run.
- next: step 4 (evaluate implementation plan)

## 2026-12-25 — step 4 (evaluate implementation plan, full lane)

- done: read worklog (resumed at step 3→4), brief.md, impl-plan.md (subject,
  revision b481fb3 + 254cf72b copied verbatim from dispatch), story-plan.md,
  story-evaluation.md; verified claims against repo: ViewMath.cs (60/yaw-0
  ElevSin/ElevCos, FitCamera/WorldToScreen/TileFromScreen/TileFromRay, sentinel,
  floor(px/64)), GridRenderer.cs (QuadMesh, Transform3D, per-kind lit MaterialOverride,
  AmbientCompensation 1.5, MarkerLift 1, fat AABB (−64,−64,−64)/(...,128,...), no
  UseColors), Boot.cs (rotation (−30,0,0), Near 1/Far 6000 + ~2600 depth comment,
  NightLight no shadows, WorldEnvironment no SSAO, InputMapper/`--sprite-qa` wiring +
  pinned log line at :256), ViewMathTests old pins (950.4/(768,1000,2244.05)/1267.2/
  2200/0.68182/43.636·21.818), GridMeshLayoutTests (358/15/2/8/1 = 384,
  GridRenderer_PinsNode3DMultiMesh), ViewNodeBindingTests (ViewDir = View/ → Boot needs
  its own Scenes/ reader, plan notes it), GridContrastTests (4 structural pins),
  SpriteQaHookTests, SceneBindingTests exists, M3a-003 knowledge exists; suite counts
  309/120/57 verified in M3a-006 worklog; QA ≥ 8 criterion verified (M3a-003 knowledge
  line 106).
- done: independently recomputed all golden numbers (double precision): basis f/r/u,
  camera (1034.044, 1285.575, 2020.813), widthExtent 1690.480 / heightExtent 819.661
  (plan 819.663, unpinned rounding), Size 1045.985/1394.646 width-binds both, px/unit
  0.61951, pitch (39.05,4.43)/(−6.88,25.10 vs plan 25.11 ≤ ±0.05)/(32.16,29.52),
  corners (178.6,84.9)/(1076.7,186.7)/(75.3,461.3)/(973.4,563.1) all on-screen,
  discriminator 2883.52 (width term 917.26), oblique t = 2000.0 → (12,8), ray dir
  (0.274456,−0.750783,−0.600832) t ≈ 1712.31 → (23,15), straight-down (12,1), AABB
  (−64,−80,−64)/(1664,144,1152) covers y ∈ [−16,0], BoxMesh Y = −8 → top face y = 0,
  side 16·cos40 ≈ 12.3 vs top 64·sin40 ≈ 41.1. All consistent.
- done: impl-plan-evaluation.md written — checklist 1–6 PASS, verdict APPROVED. Notes:
  C1↔C2 boundary wrinkle (ElevSin/ElevCos replacement forces WorldToScreen/TileFromScreen
  rewrite in C1 to compile; FullHeightSemantics pitch/corner assertions must re-pin in C1
  either way — decide the split in the cycle dispatch); Cycle 3 "markers stay flat quads"
  vs shared-mesh BoxMesh swap ambiguity (no pin covers it, either satisfies AC 2);
  heightExtent 819.663 vs 819.661 unpinned rounding; UseColors not explicitly named but
  avoided by construction (current code never sets it — keep per-kind lit MaterialOverride);
  old TileFromRay pins stay valid (camera-agnostic) — keep, don't re-pin.
- next: step 5 (implement — split orchestrator, 5 cycles)
## 2026-12-25 — step 5 (implement, split)

- done: cycle 1 red (compile-red + assertion-red, tests/Bloomfall.Game.Tests/ViewMathTests.cs).
  Changed only ViewMathTests.cs: NEW PitchAndYaw_RePinned (pitch 50, YawDegrees 10,
  CameraDistance 2000, TileSizePx 64); RE-PIN OrthoFit_WidthBinds_At1152x648 (Size
  1045.985 ±0.01, camera (1034.044, 1285.575, 2020.813) ±0.01, CameraDistance kept,
  pitch assertion moved to new test); RE-PIN OrthoFit_Resize_RecomputesSize (Size
  1394.646 ±0.01 @ 800×600, camera position unchanged); RE-PIN
  OrthoFit_FullHeightSemantics_GodotConvention (px/unit 0.61951 ±0.001, invariant
  kept, discriminator FitCamera(800,4000) Size 2883.52 ±0.01; tile-pitch + corner/vent
  blocks moved out → Cycle 2 WorldToScreen_YawAware_TilePitchAndCorners). Untouched:
  TileFromScreen_AllTiles_RoundTrip, TileFromRay_PlaneIntersection_AndParallelSentinel.
- done: RED observed. Compile-red (final state): `dotnet build tests/Bloomfall.Game.Tests`
  → CS0117 'ViewMath' does not contain a definition for 'YawDegrees' (ViewMathTests.cs:131).
  Assertion-red (YawDegrees assertion temporarily commented out, `dotnet test
  tests/Bloomfall.Game.Tests --filter "PitchAndYaw|OrthoFit"`): 4/4 failed as expected —
  PitchAndYaw_RePinned Expected 50 Actual 60; OrthoFit_WidthBinds expected Size 1045.985
  got 950.4; OrthoFit_Resize expected 1394.646 got 1267.2001; FullHeightSemantics
  expected full-height Size 1045.985 got 950.4. Assertion restored after capture.
- done: gates — Sim 309 green, Tool 57 green, `git diff --stat -- src/Bloomfall.Sim`
  empty; Game.Tests full run (with YawDegrees assertion commented) 117/121 pass, only
  the 4 cycle-1 tests fail — no collateral breakage. No src/ or data/ edits.
- next: cycle 1 green (ViewMath pitch 60→50, add YawDegrees = 10f, yaw-aware basis +
  FitCamera rotated extents/camera position; rewrite WorldToScreen/TileFromScreen to
  compile with the new basis, keeping the old yaw-0 scalar structure at elev 40°).
- done: cycle 1 green — implementation summary (only src/Bloomfall.Game/View/ViewMath.cs
  touched; no data/ changes, no SyncData needed): PitchDegreesFromVertical 60→50; NEW
  `public const float YawDegrees = 10f`; yaw-0 ElevSin/ElevCos pair replaced with
  SinYaw/CosYaw/SinElev/CosElev private helpers (elev = 90−pitch = 40°, sin40° ≈
  0.6427876, cos40° ≈ 0.7660444, sin10° ≈ 0.1736482, cos10° ≈ 0.9848078) + exposed
  CameraForward/CameraRight/CameraUp Vector3 properties per the recorded-decisions
  basis (f = (−0.133022, −0.642788, −0.754407), r = (0.984808, 0, −0.173648), u =
  (−0.111620, 0.766044, −0.633022)); FitCamera signature unchanged, rotated extents
  widthExtent = w·|cos yaw| + h·|sin yaw| = 1690.480, heightExtent = (w·|sin yaw| +
  h·|cos yaw|)·sin elev = 819.663, Size = max(width·margin/aspect, height·margin)
  full-height kept, CameraPosition = (w/2 + D·sin yaw·cos elev, D·sin elev, h/2 + D·
  cos yaw·cos elev) = (1034.044, 1285.575, 2020.813); WorldToScreen/TileFromScreen
  compile-fixed per the orchestrator C1↔C2 split — old yaw-0 scalar structure kept at
  elev 40° (upDot = v.Y·cos elev − v.Z·sin elev; origin CameraPosition + (ndcX·halfW,
  0, 0) + (0, ndcY·halfH·cos elev, −ndcY·halfH·sin elev); dir (0, −sin elev, −cos
  elev), TileFromRay untouched — yaw-aware dot-product form is Cycle 2's work); XML
  docs updated to pitch-50/yaw-10 numbers (950.4 → 1045.985, (768, 1000, 2244.05) →
  (1034.044, 1285.575, 2020.813), halfW 929.764/halfH 522.992, sin40/cos40).
- done: cycle 1 gates — `dotnet build BLOOMFALL.sln` 0 errors; filter
  `--filter "PitchAndYaw|OrthoFit"` → 4/4 pass (GREEN observed: PitchAndYaw_RePinned,
  OrthoFit_WidthBinds_At1152x648 Size 1045.985 + camera (1034.044, 1285.575,
  2020.813), OrthoFit_Resize_RecomputesSize Size 1394.646, FullHeightSemantics
  px/unit 0.61951 + discriminator 2883.52); full suites Sim 309/309, Game
  121/121 (baseline 120 + 1 new), Tool 57/57 — all green;
  `git diff --stat -- src/Bloomfall.Sim` empty. Untouched round-trip/ray tests stay
  green (TileFromScreen_AllTiles_RoundTrip self-consistent pair; TileFromRay
  camera-agnostic constants).
- next: cycle 2 (yaw-aware WorldToScreen/TileFromScreen dot-product form +
  WorldToScreen_YawAware_TilePitchAndCorners + TileFromRay_PinnedOblique_FromNewCamera).
- done: cycle 1 green (split) — orchestrator verified artifacts (ViewMath.cs
  YawDegrees/CameraForward/rotated-extents FitCamera; worklog RED+GREEN entries;
  suites Sim 309/Game 121/Tool 57).
- next: cycle 2
- done: cycle 2 red (assertion-red, tests/Bloomfall.Game.Tests/ViewMathTests.cs).
  Added NEW WorldToScreen_YawAware_TilePitchAndCorners (yaw-aware pitch pins
  (1,0)−(0,0) = (39.05, 4.43), (0,1)−(0,0) = (−6.88, 25.11), diagonal
  (32.16, 29.52) ±0.05; corner pins (0,0) (178.6, 84.9), (23,0) (1076.7,
  186.7), (0,15) (75.3, 461.3), (23,15) (973.4, 563.1) ±0.1 via new
  AssertCornerPin helper; all four corners + vents (12,0)/(23,8) on-screen in
  1152×648 — corner/vent block moved out of OrthoFit_FullHeightSemantics per
  cycle 1) and NEW TileFromRay_PinnedOblique_FromNewCamera (straight-down
  (800,100,96)/(0,−1,0) → (12,1) kept; oblique from new camera (1034.044,
  1285.575, 2020.813) dir (−0.133022, −0.642788, −0.754407) → (12,8) and dir
  (0.274457, −0.750785, −0.600835) → (23,15); parallel dir.Y==0 sentinel kept).
  Float32 boundary check: oblique 1 hits (768.0001, 0, 512.0002) → floor
  (512.0002/64) = 8 → (12,8) deterministic in C# float ops. TileFromRay
  _PlaneIntersection_AndParallelSentinel untouched; TileFromScreen_AllTiles_
  RoundTrip untouched — stays green by construction (self-consistent
  WorldToScreen/TileFromScreen pair, plan's "re-pins by construction").
- done: RED observed. `dotnet build BLOOMFALL.sln` 0 errors; filter
  `--filter "WorldToScreen|TileFromScreen|TileFromRay"` → 1/4 fail, 3 pass:
  WorldToScreen_YawAware_TilePitchAndCorners FAILS for the expected yaw-0-basis
  reason — "tile pitch (1,0)−(0,0) expected (39.05, 4.43) ±0.05, got
  (39,648743, 0)" (zero y drift, x drift 39.65 vs 39.05; corner (0,0) would be
  off-screen at x ≈ −44.8). Round-trip + both ray tests stay green (round-trip
  self-consistent; ray pins camera-agnostic — TileFromRay_PinnedOblique_
  FromNewCamera passes immediately, expected per dispatch).
- done: cycle 2 gates — Sim 309/309 green, Tool 57/57 green, Game 122/123 (only
  failure = the new yaw-aware test; no collateral breakage), `git diff --stat
  -- src/Bloomfall.Sim` empty. Only tests/Bloomfall.Game.Tests/ViewMathTests.cs
  edited; no src/ or data/ changes.
- next: cycle 2 green (yaw-aware WorldToScreen/TileFromScreen dot-product form
  via CameraRight/CameraUp: screenX = W/2 + (v·r)/halfW·W/2, screenY = H/2 −
  (v·u)/halfH·H/2; TileFromScreen origin = CameraPosition + r·(ndcX·halfW) +
  u·(ndcY·halfH), dir = CameraForward, delegated to TileFromRay).
- done: cycle 2 green — implementation summary (only src/Bloomfall.Game/View/
  ViewMath.cs touched; no data/ changes, no SyncData needed): WorldToScreen
  converted to the yaw-aware dot-product form — v = world − CameraPosition;
  screenX = W/2 + v·CameraRight/halfW·W/2, screenY = H/2 − v·CameraUp/halfH·
  H/2 (Godot 4.8 C# exposes Dot as an instance method: `v.Dot(b)` — static
  Vector3.Dot(a, b) is CS1501; full-height half-extents halfW = Size·aspect/2 /
  halfH = Size/2 kept, BUG-01 loop-1); TileFromScreen origin = CameraPosition +
  CameraRight·(ndcX·halfW) + CameraUp·(ndcY·halfH), dir = CameraForward,
  delegated to untouched TileFromRay (plane intersection pitch/yaw-agnostic);
  XML docs on both methods updated from the yaw-0 interim description to the
  yaw-aware form (comment accuracy only). Boot picking chain unchanged.
- done: cycle 2 gates — `dotnet build BLOOMFALL.sln` 0 errors / 0 warnings;
  filter `--filter "WorldToScreen|TileFromScreen|TileFromRay"` → 4/4 pass
  (GREEN observed: WorldToScreen_YawAware_TilePitchAndCorners pitch pins
  (39.05, 4.43)/(−6.88, 25.11)/(32.16, 29.52) ±0.05, corner pins (178.6,
  84.9)/(1076.7, 186.7)/(75.3, 461.3)/(973.4, 563.1) ±0.1, all four corners +
  vents on-screen in 1152×648; TileFromScreen_AllTiles_RoundTrip stays green —
  exact unprojection round-trip via the orthonormal r/u basis; both TileFromRay
  tests unchanged, camera-agnostic constants). Full suites Sim 309/309, Game
  123/123 (122 baseline + the cycle-2 test), Tool 57/57 — all green;
  `git diff --stat -- src/Bloomfall.Sim` empty. No test files touched.
- next: cycle 3 (GridMeshLayout ExtrusionDepth = 16 — top face y = 0 extruding
  downward — + BoxMesh build + fat-AABB re-derivation, golden counts 358/15/2/8/1
  guard).
- done: cycle 2 green (split) — orchestrator verified artifacts (ViewMath.cs
  yaw-aware WorldToScreen/TileFromScreen via CameraRight/CameraUp/CameraForward;
  worklog RED+GREEN entries; suites Sim 309/Game 123/Tool 57; sim diff empty).
  Gotcha: Godot 4.8 C# Vector3.Dot is an instance method (v.Dot(b)), not static.
- next: cycle 3
- done: cycle 3 red (compile-red + assertion-red, tests/Bloomfall.Game.Tests/
  GridMeshLayoutTests.cs). Added NEW ExtrusionDepth_Pinned16_QuarterTile
  (ExtrusionDepth == 16f == TileSizePx/4), NEW BoxGeometry_TopFaceAtZero_
  ExtrudesDownward (BoxCenterWorld (0,0) → (32, −8, 32), (23,15) → (1504,
  −8, 992) ±0.01 via new local TolerancePx/AssertClose3 — ViewMathTests
  pattern), NEW GridRenderer_ExtrudedBoxBuild source pin (Contains BoxMesh +
  ExtrusionDepth, regex TransformFormat = … Transform3D tolerant, CustomAabb
  min parsed from `new Aabb(new Vector3(min, size))` with min.Y ≤ −16 guard —
  golden GREEN value −80). Also added `using Godot;` (file lacked it; Vector3
  needed for the box pins). Guards untouched: KindCounts_GoldenMap,
  Build_Produces384Cells_RowMajor, FeatureKinds_GoldenPins,
  KindPrecedence_HeartwoodVentRootLaneBase, GridRenderer_PinsNode3DMultiMesh.
- done: RED observed. Compile-red (final state): `dotnet build BLOOMFALL.sln`
  → CS0103 'ExtrusionDepth' does not exist (GridMeshLayoutTests.cs:163/164) +
  CS0103 'BoxCenterWorld' does not exist (:175/176) — missing-symbol family
  (dispatch-named CS0117/CS1061 equivalent via using-static). Assertion-red:
  with the two missing-symbol assertions temporarily stubbed (cycle-1
  precedent), `dotnet test tests/Bloomfall.Game.Tests --filter GridMeshLayout`
  → 7/8 pass, GridRenderer_ExtrudedBoxBuild FAILS on Assert.Contains "BoxMesh"
  not found (GridRenderer.cs:122 still builds QuadMesh; no ExtrusionDepth).
  Stubs restored after capture. The two pure tests have no assertion-red to
  capture (pure compile-red, per dispatch).
- done: cycle 3 gates — Sim 309/309 green, Tool 57/57 green,
  `git diff --stat -- src/Bloomfall.Sim` empty; Game.Tests final state is
  compile-red (project won't build until GREEN adds ExtrusionDepth/
  BoxCenterWorld — expected per dispatch); no collateral: only
  GridMeshLayoutTests.cs edited this cycle. No src/ or data/ changes.
- next: cycle 3 green (GridMeshLayout: add `public const float ExtrusionDepth
  = 16f` + `BoxCenterWorld(Vec2i)` = TileCenterWorld with Y = −ExtrusionDepth/
  2 = −8; GridRenderer: swap shared QuadMesh for BoxMesh (size 64×64×16),
  instance transforms via BoxCenterWorld (top face y = 0), re-derive CustomAabb
  min (−64, −80, −64) / size (1664, 144, 1152); markers stay flat quads at
  MarkerLift = 1; keep Transform3D format + per-kind lit MaterialOverride).
- done: cycle 3 green — implementation summary (only src/Bloomfall.Game/View/
  GridRenderer.cs touched; no data/ changes, no SyncData needed):
  GridMeshLayout gains `public const float ExtrusionDepth = 16f` + pure
  `BoxCenterWorld(Vec2i)` = ViewMath.TileCenterWorld with Y = −ExtrusionDepth/
  2 = −8 (returns Vector3 — struct only, no Godot node types; class doc
  "Zero Godot types" amended to "Zero Godot node types"). GridRenderer.Setup
  now builds TWO meshes: `BoxMesh { Size = (TileSizePx, ExtrusionDepth,
  TileSizePx) }` (64×16×64) for ground kinds Base/Lane and the existing
  `QuadMesh` for marker kinds Vent/RootNode/Heartwood (orchestrator
  ambiguity resolution — plan's "markers stay flat quads" honored despite
  the shared-mesh code). Per-kind selection via `markerKind` kind check:
  ground kinds use `BoxTransform` = identity basis (BoxMesh axes align with
  world, no −90° X rotation) + origin BoxCenterWorld → boxes span y ∈
  [−16, 0], top face exactly at y = 0; marker kinds keep the rotated-flat
  `GroundTransform` basis with lift 1 / scales 0.8/0.6/0.9 (doc comment
  updated). CustomAabb re-derived for the fat-AABB trap: min (−64f, −80f,
  −64f) = (−64, −(ExtrusionDepth + 64), −64), size (W·64 + 128,
  ExtrusionDepth + 128 = 144, H·64 + 128) = golden (1664, 144, 1152) —
  y extent −80..+64 covers the boxes [−16, 0] plus the old fat margin.
  Kept: TransformFormat = Transform3D, per-kind lit StandardMaterial3D
  MaterialOverride with AmbientCompensation 1.5, no UseColors (instance
  colors ignored in Transform3D), monotonic z-order ground 0 < markers 1 <
  soil tint 2 < rot 3. Class + MarkerLift + GroundTransform docs updated
  for accuracy (flat quads → extruded boxes, top face y = 0).
- done: cycle 3 gates — `dotnet build BLOOMFALL.sln` 0 errors (2 pre-existing
  SpriteCoverageTests CS8619 warnings); filter `--filter GridMeshLayout` →
  8/8 pass (GREEN observed: ExtrusionDepth_Pinned16_QuarterTile 16f ==
  TileSizePx/4, BoxGeometry_TopFaceAtZero_ExtrudesDownward (32, −8, 32) /
  (1504, −8, 992) ±0.01, GridRenderer_ExtrudedBoxBuild BoxMesh +
  ExtrusionDepth + Transform3D + CustomAabb min.Y = −80 ≤ −16; 5 guards
  green: KindCounts 358/15/2/8/1, 384 row-major, feature pins, precedence,
  Node3D/MultiMesh pin). Full suites Sim 309/309, Game 126/126 (123 baseline
  + 3 new), Tool 57/57 — all green; `git diff --stat -- src/Bloomfall.Sim`
  empty. Headless smoke gate (timeout-kill at 8s, exit 143 = expected):
  boot line + 5× "Bloomfall sim tick" (ticks 60–300), no SCRIPT ERROR /
  Invalid set index / null instance / Cannot instantiate C# script — box
  MultiMesh + lit MaterialOverride build clean under the dummy rasterizer.
  No test files touched; no commit.
- next: cycle 4 (Boot.cs camera rotation (−40, 10, 0) + light shadows
  (ShadowEnabled, ortho mode, DirectionalShadowMaxDistance 4000) + SSAO
  (radius 32, intensity 2.0) via source pins; GridContrastTests/
  SpriteQaHookTests guards).
- done: cycle 3 green (split) — orchestrator verified artifacts (GridRenderer.cs
  ExtrusionDepth/BoxCenterWorld/BoxMesh build + AABB (−64,−80,−64)/(1664,144,1152);
  worklog RED+GREEN entries; suites Sim 309/Game 126/Tool 57; sim diff empty;
  headless smoke clean — 5 ticks, no SCRIPT ERROR).
- next: cycle 4
- done: cycle 4 red (assertion-red, tests/Bloomfall.Game.Tests/ViewNodeBindingTests.cs)
  — added BootCsPath/ReadBoot reader (Scenes/Boot.cs, GridContrastTests pattern) +
  InitializerBlock brace-region helper; 3 new pins: Boot_Light_ShadowsEnabled_ExtentsCoverGrid
  (NightLight block: ShadowEnabled = true, DirectionalShadowMaxDistance parsed == 4000 ≥ 2600,
  DirectionalShadowMode regex `[\w.]*Ortho\w*` enum-spelling tolerant), Boot_Environment_SsaoEnabled
  (Godot.Environment block: SsaoEnabled = true, SsaoRadius parsed ≥ 32, SsaoIntensity = 2.0),
  Boot_Camera_RotationUsesPitchAndYaw (camera block: RotationDegrees regex with
  ViewMath.YawDegrees yaw component; Near = 1f / Far = 6000f kept). RED observed:
  `--filter ViewNodeBindingTests` → Failed 3 / Passed 6 (existing pins green) —
  no ShadowEnabled in NightLight block / no SsaoEnabled in environment block /
  camera yaw is 0f, exactly the expected assertion-reds. Gates: build 0 errors,
  Sim 309/309, Tool 57/57, Game 126/129 (126 baseline green + 3 new red),
  `git diff --stat -- src/Bloomfall.Sim` empty. No src/ or data/ changes.
- next: cycle 4 green (Boot.cs: NightLight += ShadowEnabled = true,
  DirectionalShadowMode = DirectionalLight3D.ShadowMode.ShadowOrthogonal (compile-verify
  enum name), DirectionalShadowMaxDistance = 4000f; environment += SsaoEnabled = true,
  SsaoRadius = 32f, SsaoIntensity = 2.0f; camera yaw 0f → ViewMath.YawDegrees (10f);
  headless smoke gate = AC 3 crash proof for shadows/SSAO under dummy rasterizer).
- done: cycle 4 green — implementation summary (only src/Bloomfall.Game/Scenes/Boot.cs
  touched; no data/ changes, no SyncData needed): camera RotationDegrees yaw 0f →
  ViewMath.YawDegrees (10f) → rotation (−40, 10, 0), Near = 1f / Far = 6000f kept,
  deferred FitCamera Size/Position wiring untouched; NightLight += ShadowEnabled = true,
  DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
  DirectionalShadowMaxDistance = 4000f (rotation (−90, 0, 0) + LightEnergy 1.25f
  unchanged); environment += SsaoEnabled = true, SsaoRadius = 32f, SsaoIntensity =
  2.0f (BGMode.Color/AmbientLightColor/ambient energy untouched). Enum spellings
  compile-verified against the GodotSharp 4.8.0 assembly by reflection probe:
  DirectionalLight3D.ShadowMode is a NESTED enum (Godot.DirectionalLight3D+ShadowMode,
  values Orthogonal/Parallel2Splits/Parallel4Splits — NOT the worklog's guessed
  ShadowOrthogonal spelling); Environment.SsaoEnabled/SsaoRadius/SsaoIntensity are
  PascalCase as planned. Doc comments updated (camera pitch 60→50/−30→−40/yaw 10;
  NightLight "no shadows" → shadows-on orthogonal + extents note; SSAO note).
  InputMapper/_UnhandledInput/scripted-loop/--sprite-qa wiring untouched (M3a-001).
- done: cycle 4 gates — `dotnet build BLOOMFALL.sln` 0 errors / 0 warnings; filter
  `--filter ViewNodeBindingTests` → 9/9 pass (GREEN observed: the 3 new pins —
  Boot_Light_ShadowsEnabled_ExtentsCoverGrid (ShadowEnabled = true, max distance
  == 4000 ≥ 2600, Ortho enum), Boot_Environment_SsaoEnabled (SsaoEnabled = true,
  radius 32 ≥ 32, intensity 2.0), Boot_Camera_RotationUsesPitchAndYaw (yaw =
  ViewMath.YawDegrees, Near/Far kept) — + 6 existing pins green). Full suites Sim
  309/309, Game 129/129 (126 baseline + 3 new), Tool 57/57 — all green;
  `git diff --stat -- src/Bloomfall.Sim` empty. Headless smoke gate (no timeout(1)
  on host — background run + SIGTERM kill at 8s, exit 143 = expected): boot line +
  5× "Bloomfall sim tick" (ticks 60–300), zero SCRIPT ERROR / Invalid set index /
  null instance / Cannot instantiate C# script — shadows (ortho, max dist 4000) +
  SSAO (radius 32, intensity 2.0) build clean under the dummy rasterizer (AC 3
  crash proof). No test files touched; no commit.
- next: cycle 5 (knowledge record + gate sweep + --sprite-qa GUI evidence + contrast
  re-measurement ≥ 8/255).
- done: cycle 4 green (split) — orchestrator verified artifacts (Boot.cs
  RotationDegrees yaw=ViewMath.YawDegrees, NightLight ShadowEnabled +
  DirectionalLight3D.ShadowMode.Orthogonal + MaxDistance 4000f, Environment
  SsaoEnabled/32f/2.0f; worklog RED+GREEN entries; suites Sim 309/Game 129/
  Tool 57; sim diff empty; headless smoke 5 ticks no SCRIPT ERROR — AC 3 crash
  proof clean).
- next: cycle 5
- done: cycle 5 — knowledge entry `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md`
  (90 lines, mirrors M3a-003 format): all six AC 1 fields named (extrusion 16 units
  top-face y=0 downward; side-albedo via straight-down light N·L + SSAO; shadows
  ShadowEnabled/Orthogonal/MaxDistance 4000/energy 1.25 unchanged; SSAO radius 32
  intensity 2.0; camera pitch 50°/yaw 10° rotation (−40,10,0) + Size 1045.985
  @1152×648 & 1394.646 @800×600; orthographic kept) + provenance line
  (story-key M3a-007-25d-depth-pass, step 5, subject-revision `f749d8d + 254cf72b`)
  + second section with test pins, GodotSharp 4.8 API notes, suite counts, and the
  M3a-003 contrast-nuance note.
- done: cycle 5 gate sweep (AC 5) — `dotnet build BLOOMFALL.sln` 0 errors / 0
  warnings; `dotnet test` Sim 309/309, Game 129/129 (baseline 120 + 9 new),
  Tool 57/57 — all green; SyncData + `dotnet build src/Bloomfall.Game` (Debug)
  clean; headless smoke (background + SIGTERM at 8s, exit 143 expected): boot line
  `Bloomfall boot — run seeded, phase=Combat` + 5× "Bloomfall sim tick" (ticks
  60–300), 0 canaries (SCRIPT ERROR / Invalid set index / null instance /
  Cannot instantiate C# script); `git diff --stat -- src/Bloomfall.Sim` empty.
- done: cycle 5 GUI evidence (AC 6) — stale-assembly checklist honored (SyncData →
  build → fresh CLI Godot run loads the fresh Debug assembly; no editor reload
  needed for a CLI run). Launch `Godot --path . -- --sprite-qa` (user args after
  `--`, Boot.cs reads OS.GetCmdlineUserArgs); pinned log lines fired verbatim:
  "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2" + "plant (11,8)
  ok=True", 9 sim ticks. Window "Bloomfall (DEBUG)" 576×356 pt @ (740,446) —
  the `--resolution 1152x648` flag didn't take, but the content viewport is
  576×324 pt = exactly 16:9, so ortho Size is exactly the pinned 1045.985;
  `screencapture -x -R` (points, Retina 2×) → 1152×712 px; titlebar = 64 px
  (empirical scan) → content crop rows 64..712 →
  `evidence/depth-pass-wave1.png` (1152×648).
- done: cycle 5 contrast re-measurement — Python port of ViewMath FitCamera/
  WorldToScreen reproduces the pins exactly (Size 1045.985, camera
  (1034.044, 1285.575, 2020.813), all four corner pins (178.6,84.9)/(1076.7,186.7)/
  (75.3,461.3)/(973.4,563.1)); lane-vs-base pairs: (12,2)v(13,2) diff 17,
  (12,1)v(11,1) diff 18, (15,8)v(15,9) diff 11, (14,8)v(14,9) diff 11 → worst
  **11/255 ≥ 8 PASS** (M3a-003 pinned 12 through the same tint); heartwood(12,8)
  vs base diff 132; bg(5,5) (11,13,22) ≈ M3a-003 (10,13,23) ± SSAO dither;
  log `evidence/depth-pass-wave1.pil.log`. **No retune needed** (SSAO 32/2.0 +
  shadows keep contrast ≥ 8); GridContrastTests structural pins untouched.
- done: cycle 5 manual inspection — angled yaw-rotated board (not squashed
  top-down); extruded tile sides visible as a dark band at the south end (scan
  x=300: base top (107,86,60) → side strip (70,80,67)/(12,17,15) → bg (11,13,22));
  sprites (bulb, gargoyle, moth, snake, brute) face the camera — no edge-on
  degeneracy at pitch 50°/yaw 10° (Risk 6 clear; zoom crops checked); contact
  darkening at box lips / root ring via SSAO.
- gotchas for finish/step 6b: JXA `CGWindowListCopyWindowInfo` bridge fails in
  osascript (arr.count / objectForKey_ not functions) — use System Events
  `position/size of every window` + Python flat-list parsing instead;
  `screencapture -R` takes POINTS (÷2 Retina), `-l<id>` works even on a locked
  display; macOS has no `timeout(1)` — background + sleep + pkill (exit 143
  expected); the shell tool reaps nohup'd children when the command exits
  non-zero — keep launch → bounds → capture → kill in ONE exit-0 command;
  AppleScript `item 1 of position of w` is a type-specifier error (-1700) —
  parse flat lists in Python; Godot CLI `--resolution` flag didn't take on this
  host (window stayed at the M3a-003 default 576×356 pt) — the content crop still
  lands on exactly 1152×648 because the 576×324 viewport is exactly 16:9.
- next: finish
- done: finish dispatch — full verification re-run: `dotnet build BLOOMFALL.sln`
  0 warn / 0 err; Sim 309/309, Game 129/129 (baseline 120 + 9 new), Tool 57/57;
  `git diff --stat -- src/Bloomfall.Sim` empty. SyncData + Debug build clean;
  headless smoke gate PASS (background + SIGTERM at 8s, exit 143 expected): boot
  line `Bloomfall boot — run seeded, phase=Combat` + 5× "Bloomfall sim tick"
  (ticks 60–300), 0 canaries (SCRIPT ERROR / Invalid set index / null instance /
  Cannot instantiate C# script) — log
  /private/var/folders/ff/…/opencode/finish-smoke-M3a-007.log.
- done: impl-report.md written
  (`PROGRESS/stories/M3a-007-25d-depth-pass/impl-report.md`) — provenance header
  (story-key M3a-007-25d-depth-pass, step 5, subject impl-plan.md, subject-revision
  `f749d8d + 254cf72b`, produced-at 2026-12-25 14:22), 5-cycle RED/GREEN table,
  AC 1–6 coverage map, gates + smoke-gate outcome, deviations/gotchas (Vector3.Dot
  instance method; DirectionalLight3D.ShadowMode nested enum Orthogonal; no commits —
  step 7; pipeline.json pre-existing modification left alone). No commit.
- next: step 6a via orchestrator

## 2026-12-25 — step 6a (draft manual test plan, full lane)

- done: read worklog (resumed at step 5→6a), brief.md, story-plan.md, impl-plan.md,
  impl-report.md, knowledge entry 2026-12-m3a-007-25d-depth-pass.md (six-field check
  anchors), evidence/depth-pass-wave1.pil.log (contrast pairs + capture mechanics),
  SpriteQaHookTests pins; verified branch sdlc/M3a-007-25d-depth-pass dirty tree as-is
  (8 tracked modified + untracked knowledge/evidence/impl-report — step 7 owns commits).
- done: test-plan.md written — provenance header subject-revision `f749d8d + 9a26db48 +
  254cf72b + f1e64fe0` copied verbatim from dispatch; environment contract (dirty-tree
  verify-as-is, stale-assembly checklist, no timeout(1)/exit-143 + one-exit-0-command
  + screencapture-points/titlebar-64px host quirks from cycle 5, BACKLOG-005 harness
  absent → current tooling); 7 test cases: TC-01 AC1 six-field grep, TC-02 AC2
  GridMeshLayout filter 8/8 + golden guards, TC-03 AC3 ViewNodeBindingTests 9/9 +
  headless smoke 0 canaries, TC-04 AC4 camera/pick filter (corner pins (0,0)/(23,15) +
  oblique rays + sentinel + discriminator), TC-05 AC5 full gate sweep (Failed == 0
  criterion, empty sim diff), TC-06 AC6 GUI --sprite-qa re-capture with 6 mechanical
  sub-checks (pinned log lines, 1152×648, contrast ≥ 8/255 on the 4 pil.log pairs,
  south-end side-band scan x=300, corner-pin-on-board + yaw slope ≈ 0.113, sprite
  faces camera), TC-07 regression (full Game suite + smoke ticks + hook/contrast pins);
  evidence → PROGRESS/shared/M3a-007-25d-depth-pass/evidence/TC-NN.*; coverage map all
  6 ACs + regression covered; CI godot-boot deferred to step-7 PR (noted).
- gotchas for step 6b: contrast pairs/sample pixels are from the cycle-5 capture —
  re-measure on the fresh TC-06.png (SSAO dither shifts pixels ±1-2); JXA
  CGWindowListCopyWindowInfo fails in osascript — use System Events flat lists;
  window stayed 576×356 pt on this host (content crop still exactly 1152×648).
- next: step 6b (execute manual QA) via orchestrator

## 2026-12-25 — step 6b (execute manual QA, full lane)

- done: env verified — branch sdlc/M3a-007-25d-depth-pass, HEAD f749d8d, dirty tree
  as-is (8 tracked modified + untracked knowledge/evidence/impl-report/test-plan);
  stale-assembly checklist run: SyncData synced, `dotnet build BLOOMFALL.sln` 0/0,
  Debug build src/Bloomfall.Game 0/0.
- done: TC-01 AC1 PASS — knowledge entry exists; all six field anchors grep ≥ 1
  (ExtrusionDepth = 16f / 16 world units, ShadowEnabled, SsaoEnabled ×4, pitch ×5 /
  yaw ×2, orthographic kept, N·L side-albedo ×2); provenance line names
  story-key M3a-007-25d-depth-pass. Evidence: TC-01.log.
- next: TC-02
- done: TC-02 AC2 PASS — `--filter GridMeshLayout` exit 0, Failed 0 / Passed 8;
  all named tests confirmed in detailed log: ExtrusionDepth_Pinned16_QuarterTile,
  BoxGeometry_TopFaceAtZero_ExtrudesDownward, GridRenderer_ExtrudedBoxBuild,
  KindCounts_GoldenMap (358/15/2/8/1), Build_Produces384Cells_RowMajor + 3 guards.
  Evidence: TC-02.log.
- next: TC-03
- done: TC-03 AC3 PASS — (a) `--filter ViewNodeBindingTests` exit 0, 9/9 passed incl.
  Boot_Light_ShadowsEnabled_ExtentsCoverGrid / Boot_Environment_SsaoEnabled /
  Boot_Camera_RotationUsesPitchAndYaw; (b) headless smoke: boot line
  "Bloomfall boot — run seeded, phase=Combat" + 5 tick lines (60–300), all 4 canaries
  == 0, exit 143 (SIGTERM expected). Evidence: TC-03.tests.log + TC-03.smoke.log.
- next: TC-04
- done: TC-04 AC4 PASS — filter "PitchAndYaw|OrthoFit|WorldToScreen|TileFromScreen|
  TileFromRay" exit 0, 9/9 passed: PitchAndYaw_RePinned (50/10), OrthoFit trio
  (Size 1045.985/1394.646, camera (1034.044,1285.575,2020.813), px/unit 0.61951,
  discriminator 2883.52), WorldToScreen_YawAware_TilePitchAndCorners (pitch pins +
  corner pins (0,0)/(23,15) on-screen), TileFromScreen_AllTiles_RoundTrip (384),
  TileFromRay_PinnedOblique_FromNewCamera + parallel sentinel. Evidence: TC-04.log.
- next: TC-05
- done: TC-05 AC5 PASS — build 0 Warning(s) / 0 Error(s); Sim 309/309, Game 129/129,
  Tool 57/57 all Failed: 0 (counts match step-5 expectations exactly);
  `git diff --stat -- src/Bloomfall.Sim` empty; smoke (TC-03b reused): 5 ticks,
  0 SCRIPT ERROR. Evidence: TC-05.log. CI godot-boot deferred to step-7 PR (per plan).
- next: TC-06
- done: TC-06 AC6 PASS — fresh GUI capture via --sprite-qa (stale-assembly checklist
  honored; window 576x356pt @ (740,446) identical to cycle 5; raw 1152x712 → crop
  rows 64..712 → TC-06.png exactly 1152x648; godot exit 143 expected). Sub-checks:
  (a) both pinned log lines verbatim + 11 tick lines, 0 SCRIPT ERROR (TC-06.log);
  (b) 1152x648 PASS; (c) contrast 17/18/11/11 → worst 11 ≥ 8 PASS (identical to
  cycle 5; heartwood-vs-base 132; bg(5,5)=(11,13,22)); (d) x=300 ordered bands
  PASS — top rows 86..498 (max lum 85.0, (107,87,61)) → side strip row 499
  (70,80,67) lum 72.3 → bg row 500+; (e) all 4 corner pins on board (not bg±3),
  top-edge slope 0.1135 ≈ 0.1134 PASS (north edge parallel to corner line, offset
  up ~14px — z=0 edge vs z=32 centers); (f) 104 grayish sprite pixels in march-lane
  region (first (110,116,119) ≈ cycle-5 (113,116,119)) + 1547 non-ground in bulb
  region (RootNode marker albedo dominates) → sprites face camera, no edge-on
  degeneracy. Visual inspection: angled yaw board, side band, SSAO contact
  darkening, HUD tick 696. Evidence: TC-06.png + TC-06.log + TC-06.pil.log.
- gotchas: probe v1 (d) band logic consumed the side strip into the top band (side
  lum 72.3 ≥ my 50 threshold) — v2 splits at lum 75; HUD text pixels (gray, y≈60
  and y≈593-626) contaminate naive top-edge scans — warm-board filter r−b ≥ 20;
  osascript `position of w as text` concatenates without delimiters ("740446") —
  use `set pos to position of w` then `item 1 of pos` + explicit commas (variable
  form avoids the -1700 gotcha).
- next: TC-07
- done: TC-07 regression PASS — full Game suite exit 0, Total 129 / Passed 129 /
  Failed 0 (matches step-5 expectation); wiring-guard classes green inside the suite:
  SpriteQaHookTests 3/3, SceneBindingTests 5/5, GridContrastTests 4/4 (no pin
  deleted); smoke log TC-03.smoke.log shows boot + 5 tick lines; TC-06 GUI log shows
  sprite-QA hook lines + ticks + `plant (11,8) ok=True` (InputMapper ResolveClick
  wiring intact, M3a-001). Evidence: TC-07.log.
- done: test-report.md written — verdict PASS (7/7 cases), provenance header
  subject-revision `f749d8d + b7f40571 + f1e64fe0` copied verbatim from dispatch.
- next: step 7 via orchestrator
- correction: TC-07 SceneBinding pin count is 6/6 (not 5/5 as logged above) —
  detailed suite log shows 13 total wiring-guard pin lines (SpriteQaHook 3 +
  SceneBinding 6 + GridContrast 4). test-report.md written for real now
  (earlier "done" line preceded the actual file write); verdict PASS 7/7.
- next: step 7 via orchestrator

## 2026-12-25 — step 7 (review, commit, PR, full lane)

- done: read worklog (resumed at step 6b→7), brief.md, impl-plan.md,
  impl-report.md, test-report.md (PASS 7/7, 0 bugs); dispatch provenance copied
  verbatim (subject-revision `f749d8d + 254cf72b + f1e64fe0 + 502ef425`).
- done: verification re-run on the dirty tree as-is — build 0 warn/0 err;
  Sim 309/309, Game 129/129, Tool 57/57 (counts match expectations);
  `git diff --stat -- src/Bloomfall.Sim` empty; SyncData → res/data clean,
  data/ untouched; headless smoke gate PASS (SyncData + Debug build, background
  + SIGTERM at 8 s, exit 143 expected): boot line + 5× "Bloomfall sim tick"
  (60–300), 0 canaries — log
  /private/var/folders/ff/…/opencode/godot-smoke-review-M3a007.log.
- done: diff review vs approved plan — 5 cycles as planned (C1 ViewMath
  constants/FitCamera, C2 yaw-aware WorldToScreen/TileFromScreen + pins, C3
  ExtrusionDepth/BoxCenterWorld/BoxMesh + fat AABB, C4 Boot camera/shadows/SSAO
  source pins, C5 knowledge + gates + GUI evidence + contrast 11/255 ≥ 8);
  9 new Game pins + 3 OrthoFit re-pins, golden guards + GridContrastTests ×4 +
  SpriteQaHookTests green; AGENTS.md boundaries clean (Sim untouched, pure cores
  kept, view tuning in knowledge per M3a-003 precedent, InputMapper wiring
  untouched); no .tscn changes; no dead code/scope creep. Findings: 2 NITs
  (Boot.cs shadow-comment wording; ViewNodeBindingTests missing trailing
  newline) — no BLOCKER/MAJOR.
- done: QA evidence spot-check — test-report.md verdict PASS; all TC-01…TC-07
  evidence files present under PROGRESS/shared/M3a-007-25d-depth-pass/evidence/;
  story evidence depth-pass-wave1.png + .pil.log present; 0 bugs (no BUG-NN).
- done: review.md written — verdict APPROVED, provenance header per dispatch.
- done: commit `194f7fb` — `feat(view): M3a-007-25d-depth-pass — extruded tiles,
  shadows/SSAO, pitch-50°/yaw-10° camera` (27 files, +1841/−156; all step-5/6
  work + story artifacts + story.md/INDEX.md state `code review`).
- done: pushed `sdlc/M3a-007-25d-depth-pass`; PR #24 opened —
  https://github.com/Dmytro-Kupchenko1/towers/pull/24 (description links
  test-report.md + shared evidence dir). `gh pr checks` best-effort:
  build-test/data-sync/godot-boot all pending — not blocking.
- done: `storyboard set M3a-007-25d-depth-pass "in test" --branch
  sdlc/M3a-007-25d-depth-pass --pr …/pull/24` — story.md/INDEX.md/pipeline.json
  updated; rides in the follow-up docs commit with this worklog entry +
  review.md finalization.
- next: none (step 7 complete)
