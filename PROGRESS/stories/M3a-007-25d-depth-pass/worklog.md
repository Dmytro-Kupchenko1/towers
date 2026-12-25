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