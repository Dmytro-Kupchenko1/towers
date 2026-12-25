---
story-key: M3a-007-25d-depth-pass
step: 4
subject: PROGRESS/stories/M3a-007-25d-depth-pass/impl-plan.md
subject-revision: b481fb3 + 254cf72b
evaluated-at: 2026-12-25 12:54
---

# Implementation Plan Evaluation: M3a-007-25d-depth-pass

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 6 ACs map to ≥1 cycle: AC 1 → Cycle 5 knowledge entry with
   all six named fields; AC 2 → Cycle 3 (`ExtrusionDepth_Pinned16_QuarterTile`,
   `BoxGeometry_TopFaceAtZero_ExtrudesDownward`, `GridRenderer_ExtrudedBoxBuild` source
   pin, 358/15/2/8/1 golden guard) + GUI screenshot; AC 3 → Cycle 4 (`Boot_Light_
   ShadowsEnabled_ExtentsCoverGrid`, `Boot_Environment_SsaoEnabled`) + per-cycle headless
   smoke gate; AC 4 → Cycles 1–2 (constants/fit re-pins, yaw-aware WorldToScreen, 384-tile
   round-trip, oblique ray pins from the new camera); AC 5 → gates every cycle + Cycle 5
   sweep (build, 3 suites, smoke, empty `git diff --stat -- src/Bloomfall.Sim`); AC 6 →
   Cycle 5 evidence PNG via the `--sprite-qa` hook + contrast re-measurement ≥ 8/255.
2. **TDD ordering — PASS (with a boundary note).** Cycles 1–4 each state failing tests
   (with explicit RED causes, including compile-red for new constants/helpers) before the
   minimal implementation, and the shared gate block keeps the suite green between cycles.
   Cycle 5 is the evidence/knowledge closing cycle with no new xunit tests — acceptable
   (nothing to TDD; verification is the gate sweep + manual inspection, mirroring the
   M3a-003 cycle-6 GUI-fix precedent). Note for step 5: the C1↔C2 boundary is
   under-specified — see Notes 1–2.
3. **Realism — PASS.** Every referenced file exists and matches the plan's claims,
   verified against the repo: `ViewMath.cs` (PitchDegreesFromVertical = 60, CameraDistance
   2000, TileSizePx 64, FitMargin 1.1, yaw-0 `ElevSin/ElevCos` pair, FitCamera/
   WorldToScreen/TileFromScreen/TileFromRay with `(-99999,-99999)` sentinel, tile =
   floor(px/64)); `GridRenderer.cs` (QuadMesh, TransformFormat Transform3D, per-kind
   MultiMesh + lit StandardMaterial3D MaterialOverride, AmbientCompensation 1.5,
   MarkerLift 1, marker scales 0.8/0.6/0.9, fat AABB min (−64,−64,−64) size
   (W·64+128, 128, H·64+128)); `Boot.cs` (camera rotation (−30, 0, 0), Near = 1/Far = 6000
   with the "~2600 view-depth units" comment, NightLight (−90,0,0) energy 1.25 with NO
   shadow properties, programmatic WorldEnvironment with NO SSAO, InputMapper wiring);
   test files `ViewMathTests.cs` (old pins 950.4 / (768, 1000, 2244.05) / 1267.2 / 2200 /
   0.68182 / pitch 43.636·21.818 — all re-pin targets confirmed), `GridMeshLayoutTests.cs`
   (358/15/2/8/1 = 384 at lines 102–107, `GridRenderer_PinsNode3DMultiMesh` source pin),
   `ViewNodeBindingTests.cs` (ViewDir = `View/` — the plan correctly notes Boot.cs needs
   its own `Scenes/` reader per the GridContrastTests/SpriteQaHookTests `BootCsPath`
   pattern), `GridContrastTests.cs` (4 structural pins: WorldEnvironment+BackgroundColor,
   AmbientLight, TintAlpha ≥ 0.5, AmbientCompensation ≤ 1.5), `SpriteQaHookTests.cs`
   (pinned log line "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2" confirmed
   at Boot.cs:256), `SceneBindingTests.cs` exists, M3a-003 knowledge entry exists.
   Baseline suite counts Sim 309 / Game 120 / Tool 57 verified in the M3a-006 worklog;
   QA criterion lane-vs-base ≥ 8 confirmed in M3a-003 knowledge (line 106). Test commands
   match AGENTS.md exactly. **Golden numbers independently recomputed (double precision,
   pitch 50°/yaw 10°, elev 40°, D = 2000, margin 1.1) — all match:** basis
   f = (−0.133022, −0.642788, −0754407), r = (0.984808, 0, −0.173648),
   u = (−0.111619, 0.766044, −0.633022); camera (1034.044, 1285.575, 2020.813);
   widthExtent 1690.480, heightExtent 819.661 (plan 819.663 — rounding, unpinned);
   Size 1045.985 @ 1152×648 and 1394.646 @ 800×600 with width binding at both;
   px/unit 0.61951; tile pitch (39.05, 4.43), (−6.88, 25.10) (plan 25.11, within ±0.05),
   diagonal (32.16, 29.52); corners (178.6, 84.9), (1076.7, 186.7), (75.3, 461.3),
   (973.4, 563.1) all inside 1152×648; discriminator FitCamera(800, 4000) → widthExtent
   1482.439, heightExtent 2621.384, Size 2883.52 (width term 917.26); oblique pins
   t = 2000.0 → hit (768, 0, 512) → tile (12, 8); ray dir (0.274456, −0.750783,
   −0.600832), t ≈ 1712.31 → tile (23, 15); straight-down (800, 100, 96) → (12, 1);
   AABB min (−64, −80, −64) size (1664, 144, 1152) spans y ∈ [−80, +64], covering the
   boxes at [−16, 0]; BoxMesh-centered instance Y = −8 lands the top face exactly at
   y = 0; side projection 16·cos40° ≈ 12.3 vs top 64·sin40° ≈ 41.1.
4. **Boundaries — PASS.** `Bloomfall.Sim` untouched (empty `git diff --stat --
   src/Bloomfall.Sim` gate every cycle + Cycle 5 sweep); extrusion depth 16, pitch 50/yaw
   10, shadow/SSAO params are view tuning in ViewMath/GridMeshLayout/Boot + the knowledge
   record — not `data/` and not GDD pins (M3a-003 precedent: energy 1.0 → 1.25 explicitly
   view tuning); `ViewMath`/`GridMeshLayout` stay zero-Node3D pure cores (Vector3/Vector2
   structs only, as today); Node3D wiring tested via source-text pins only; Boot's
   InputMapper/scripted-loop/`--sprite-qa` wiring explicitly untouched (M3a-001
   constraint). No Godot references enter Sim.
5. **Determinism — PASS.** View-only change: no RNG, no `System.Random`, no Rng stream
   changes; `RunState` untouched and stays serializable; the sim-diff gate enforces it.
6. **Size — PASS.** One coherent change on `sdlc/M3a-007-25d-depth-pass`: 3 source files
   + 3–4 test files + knowledge entry + evidence PNG; 5 cycles → split-mode orchestrator
   dispatch (≥ 4 cycles), cycles individually runnable with RED confirmed before GREEN.

## Godot 4.8 trap coverage (dispatch checklist)

- **Extrusion downward from y = 0 top:** Cycle 3 — BoxMesh centered, instance origin
  Y = −ExtrusionDepth/2 → top face exactly y = 0; keeps every existing y = 0 pin
  (picking plane, SpriteQuadOffset, tint/rot +2/+3). ✓
- **Ortho size FULL-height re-derivation:** Cycle 1 — full-height convention kept,
  Size 1045.985/1394.646 re-pinned, height-binding discriminator flips to 2883.52,
  `OrthoFit_FullHeightSemantics_GodotConvention` re-pinned not deleted (risk 3). ✓
- **Fat custom AABB re-derivation:** Cycle 3 + risk 7 — new AABB (−64, −80, −64)/(1664,
  144, 1152) covers y ∈ [−16, 0] plus margin; verified arithmetically above. ✓
- **UseColors / TransformFormat / Unshaded MaterialOverride:** TransformFormat Transform3D
  pinned in the Cycle 3 source pin; Unshaded trap avoided by the single lit
  StandardMaterial3D-per-kind decision (recorded-decisions table). UseColors is not
  explicitly named but remains avoided by construction — current GridRenderer.cs never
  sets UseColors (colors are ignored in Transform3D format; the per-kind lit-material
  workaround is documented at GridRenderer.cs:96–104) and the plan preserves that
  structure. ✓ (see Note 4)
- **Camera Near/Far:** Cycle 4 pins `Near = 1f` / `Far = 6000f` kept; Boot.cs:132–135
  confirms the ~2600 view-depth span behind `DirectionalShadowMaxDistance = 4000`. ✓
- **Headless smoke / dummy rasterizer:** gate every cycle; risk 1 covers silent SSAO
  no-op headless (GUI evidence carries AC 3/6) and per-property crash isolation. ✓
- **GodotSharp enum spelling** (`ShadowMode` vs `ShadowModeEnum`, `SsaoEnabled/
  SsaoRadius/SsaoIntensity`): risk 2 flags compile-verify with regex tolerance — correct
  hedge given the Godot nested-enum inconsistency precedent (M3a-003 verified BGMode/
  AmbientSource by compiling). ✓

## Hard boundaries (dispatch checklist)

- `Bloomfall.Sim` untouched: gated every cycle. ✓
- Picking/marching/`ViewSync` stay on y = 0: out-of-scope section + Cycle 2 keeps
  `TileFromRay` plane intersection pitch/yaw-agnostic; Boot's
  `GetMousePosition → TileFromScreen → TileFromRay` chain unchanged. ✓
- HUD/`DreamModal` untouched: out-of-scope section; no touchpoint. ✓

## Notes for step 5 (non-blocking)

1. **C1↔C2 boundary wrinkle.** Cycle 1 replaces the yaw-0 `ElevSin/ElevCos` pair, but
   `WorldToScreen`/`TileFromScreen` (ViewMath.cs:134–165) consume it today — they must be
   rewritten in Cycle 1 to compile, or `ElevSin/ElevCos` kept (recomputed at elev 40°)
   until Cycle 2. Either way, `OrthoFit_FullHeightSemantics_GodotConvention`'s hardcoded
   pitch/corner assertions (43.636/21.818, corners (74.2, 160.4)/(1077.8, 487.6)) must be
   re-pinned in Cycle 1: to yaw-0-at-new-fit values ((1,0)−(0,0) = (39.649, 0),
   (0,1)−(0,0) = (0, 25.485)) if the basis stays yaw-0 through C1, or straight to the
   yaw-aware values ((39.05, 4.43), (−6.88, 25.10), (32.16, 29.52); corners
   (178.6, 84.9)/(973.4, 563.1)) if rewritten in C1. Cycle 2's RED story ("WorldToScreen
   still uses the yaw-0 basis") only holds under the former reading; the green-between-
   cycles gate forces consistency either way. Decide the split explicitly in the cycle
   dispatch and record it in the impl-report.
2. **Cycle 3 marker wording.** "Markers UNCHANGED: Vent/RootNode/Heartwood stay flat quads
   at MarkerLift = 1" conflicts slightly with the single `QuadMesh → BoxMesh` swap — those
   three kinds are built by the same per-kind MultiMesh loop today (shared `quad` mesh,
   GridRenderer.cs:122–147). The implementer either keeps a second quad mesh for the
   marker kinds or accepts scaled/lifted box instances; no pin covers it and either
   satisfies AC 2. Pick one, keep the lift/scale/z-order pins, record the choice.
3. **heightExtent 819.663 (plan) vs 819.661 (double-precision recompute)** — float32
   recompute may differ in the last digit; it is not pinned by any test (width binds at
   both viewports by ~144 units), and the ±0.01 tolerance applies to the pinned values
   (Size/camera/pitch/corners), all of which verify.
4. **UseColors:** do not introduce `UseColors`/`SetInstanceColor` — colors are ignored in
   Transform3D format (GridRenderer.cs:100–101); keep the per-kind lit `MaterialOverride`
   structure the plan preserves.
5. **Old TileFromRay pins stay valid:** `TileFromRay` is camera-agnostic, so the existing
   straight-down (12, 1), oblique-from-(768, 1000, 2244.05) → (12, 8), and parallel
   sentinel pins in `TileFromRay_PlaneIntersection_AndParallelSentinel` remain green after
   the re-pick — keep them; the new `TileFromRay_PinnedOblique_FromNewCamera` adds the
   new-camera pins on top.
6. **Stale-assembly checklist** (SyncData → build → editor reload → run) is correctly
   embedded in Cycle 5's GUI evidence path (standing AC 3 item).