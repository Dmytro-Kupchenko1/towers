---
story-key: M3a-007-25d-depth-pass
step: 3
subject: PROGRESS/stories/M3a-007-25d-depth-pass/story.md + PROGRESS/stories/M3a-007-25d-depth-pass/story-plan.md + PROGRESS/stories/M3a-007-25d-depth-pass/story-evaluation.md
subject-revision: b481fb3 + 6ca47035 + 9a26db48 + 803c048c
produced-at: 2026-12-25 12:36
---

# Implementation Plan: M3a-007-25d-depth-pass

## Recorded view decisions (step 3 decides; AC 1 records them in knowledge)

These are the pins every cycle below builds on. All are view tuning (M3a-003
precedent: light energy 1.0 → 1.25 was explicitly "view tuning, not a GDD
pin") — none live in `data/`.

| Decision | Value | Rationale |
|---|---|---|
| Extrusion | **top face at y = 0, extrude DOWNWARD**, `ExtrusionDepth = 16f` world units (¼ of the 64 px tile) | Keeps every existing y = 0 pin (picking plane, `SpriteQuadOffset`, tint/rot +2/+3 lifts); story-plan Risk 2 recommendation, evaluator-approved. At elevation 40° a 16-unit box shows sides projecting ≈ 16·cos40° ≈ 12.3 world units on screen vs the tile top's 64·sin40° ≈ 41.2 — readable, not chunky. |
| Side-albedo shading | One lit `StandardMaterial3D` per kind (albedo × `AmbientCompensation = 1.5`, unchanged); sides darken via **lighting**, not per-face albedo: straight-down light gives top faces N·L = 1, vertical sides N·L = 0 → ambient-only fill; SSAO adds contact darkening | No per-face material needed (single `MaterialOverride` per kind MultiMesh — Unshaded MaterialOverride draws nothing trap stays avoided); geometry normals do the shading. |
| Shadows | `ShadowEnabled = true`; `DirectionalShadowMode = SHADOW_ORTHOGONAL` (cheapest, whole-scene); `DirectionalShadowMaxDistance = 4000f` (default 100 is far too small — grid spans ~2600 view-depth units; `Near = 1`/`Far = 6000` unchanged); light energy 1.25 and rotation (−90°, 0°, 0°) straight-down **unchanged** | Godot 4.8 directional shadows have no explicit extents property — coverage comes from `DirectionalShadowMaxDistance` + camera frustum. Straight-down light keeps top-face lane-vs-base contrast identical to M3a-003's 12/255 measurement and casts sprite contact shadows straight onto the ground. |
| AO | `Environment.SsaoEnabled = true`; `SsaoRadius = 32f` (half a tile — world unit = 1 legacy px, so the default 1.0 is negligible at this scale); `SsaoIntensity = 2.0` (default, set explicitly) | SSAO only acts on ambient light; conservative per Godot docs. |
| Camera pitch/yaw | `PitchDegreesFromVertical: 60 → 50` (elevation 40° above horizon); new `YawDegrees = 10`; `RotationDegrees = (−(90 − 50), 10, 0) = (−40, 10, 0)` | Story's suggested range (45–55° from vertical, yaw 0–15°). Yaw breaks the zero-yaw screen-axis symmetry (x drift per tile row ≠ 0) — handled in the pure basis math below. |
| Ortho vs perspective | **Orthographic kept** | Keeps the full-grid ortho fit (`Size` = full viewport height convention, BUG-01 loop-1) and the exact ortho unprojection picking chain (`TileFromScreen` half-extents); perspective would invalidate both. |

### Golden re-pin numbers (pitch 50°/yaw 10°, elev 40°, D = 2000, grid 1536×1024, margin 1.1)

sin10° = 0.1736482, cos10° = 0.9848078, sin40° = 0.6427876, cos40° = 0.7660444.

- Camera basis (pure, yaw-aware — replaces the yaw-0 `ElevSin/ElevCos` pair):
  - forward f = (−sin yaw·cos elev, −sin elev, −cos yaw·cos elev) = (−0.133022, −0.642788, −0.754407)
  - right r = (cos yaw, 0, −sin yaw) = (0.984808, 0, −0.173648)
  - up u = (−sin yaw·sin elev, cos elev, −cos yaw·sin elev) = (−0.111620, 0.766044, −0.633022)
  - (yaw 0 reduces to the current pinned basis: f = (0, −0.5, −0.866), r = (1,0,0), u = (0, 0.866, −0.5) at elev 30°.)
- CameraPosition = center + D·(sin yaw·cos elev, sin elev, cos yaw·cos elev) = **(1034.044, 1285.575, 2020.813)**.
- Rotated grid extents: widthExtent = 1536·cos10° + 1024·sin10° = 1690.480; heightExtent = (1536·sin10° + 1024·cos10°)·sin40° = 819.663.
- **Size @ 1152×648 = 1045.985** (width term 1690.480·1.1/(16/9) = 1045.985 beats height term 819.663·1.1 = 901.629 — width still binds).
- **Size @ 800×600 = 1394.646** (width term 1690.480·1.1/(4/3); height term 901.629 — width still binds).
- px/unit @ 1152×648 = 648/1045.985 = **0.61951** (full-height semantics: viewport px span `Size` world units == ViewMath horizontal px/unit).
- Tile pitch on screen @ 1152×648 (halfW = 929.764, halfH = 522.992):
  - (1,0)−(0,0) = **(39.05, 4.43) px** (yaw → nonzero y drift; replaces the "yaw 0 → no y drift" assertion)
  - (0,1)−(0,0) = **(−6.88, 25.11) px** (yaw → nonzero x drift per row)
  - diagonal (1,1)−(0,0) = **(32.16, 29.52) px**
- Corners on-screen @ 1152×648: (0,0) ≈ (178.6, 84.9); (23,0) ≈ (1076.7, 186.7); (0,15) ≈ (75.3, 461.3); (23,15) ≈ (973.4, 563.1) — all inside 1152×648.
- Height-binding discriminator: `FitCamera(800, 4000, 1152×648)` → widthExtent = 1482.439, heightExtent = 2621.38 → height term 2883.52 binds (width term 917.26) → **Size = 2883.52** (old pin 2200 re-pins).
- Oblique `TileFromRay` pins: from camera position (1034.044, 1285.575, 2020.813) along f = (−0.133022, −0.642788, −0.754407): t = 1285.575/0.642788 = 2000.0 → hit (768.0, 0, 512.0) → tile **(12, 8)** (grid center). Ray from camera position toward tile (23,15) center (1504, 0, 992): dir ≈ (0.274457, −0.750785, −0.600835), t ≈ 1712.31 → hit (1504, 0, 992) → tile **(23, 15)**.

Implementer pins the exact float-computed values (compute once with the same
float ops; tolerance ±0.01 like existing pins; ±0.05 for the tile-pitch
assertions like the current pitch pins).

## Criterion → test map

| AC | Test(s) / verification |
|---|---|
| AC 1 decision recorded | Cycle 5: `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` exists with all six named fields (extrusion height + side-albedo scheme, shadow setup, AO setup, pitch/yaw, ortho-vs-perspective). Existence/field check — not an xunit pin. |
| AC 2 tile extrusion | `GridMeshLayoutTests`: `ExtrusionDepth_Pinned16_QuarterTile` (new), `BoxGeometry_TopFaceAtZero_ExtrudesDownward` (new), `GridRenderer_ExtrudedBoxBuild` (source pin, new); `KindCounts_GoldenMap` 358/15/2/8/1 = 384 stays green as guard; GUI screenshot (AC 6). |
| AC 3 shadows/AO live | `ViewNodeBindingTests`: `Boot_Light_ShadowsEnabled_ExtentsCoverGrid` (new), `Boot_Environment_SsaoEnabled` (new); headless smoke gate proves dummy rasterizer no-crash; `GridContrastTests` 4 structural pins stay green. |
| AC 4 camera re-pitched/yawed, picking exact | `ViewMathTests`: `PitchAndYaw_RePinned` (new), `OrthoFit_WidthBinds_At1152x648` (re-pin), `OrthoFit_Resize_RecomputesSize` (re-pin), `OrthoFit_FullHeightSemantics_GodotConvention` (re-pin), `WorldToScreen_YawAware_TilePitchAndCorners` (new), `TileFromScreen_AllTiles_RoundTrip` (corner pins (0,0)/(23,15) + vents + heartwood + ±30 px sub-tile exactness — stays, re-pins by construction), `TileFromRay_PinnedOblique_FromNewCamera` (new; straight-down + two oblique pins). |
| AC 5 gates green | Cycle 5 gate commands: `dotnet build BLOOMFALL.sln`; `dotnet test` × 3 suites (baseline Sim 309 / Game 120 / Tool 57 per M3a-006 worklog + new tests — counts not pinned); headless smoke `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (kill after a few seconds; CI `godot-boot` greps "Bloomfall sim tick" / no SCRIPT ERROR); `git diff --stat -- src/Bloomfall.Sim` empty. |
| AC 6 screenshot evidence | Cycle 5: evidence PNG under `PROGRESS/stories/M3a-007-25d-depth-pass/evidence/` via the M3a-003 `--sprite-qa` QA-hook pattern (confirm hook log line still fires after Boot.cs lighting changes); manual inspection: visible tile sides, contact shadows, angled grid; lane-vs-base contrast re-measured ≥ 8/255 (evaluator nuance — see Cycle 5). |

## TDD cycles

**Cycle count: 5** → step 5 dispatch mode is **split orchestrator** (≥ 4 cycles;
sdlc-implement split mode with test-implementer RED / code-implementer GREEN).

**Gates every cycle** (suite stays green between cycles):

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
dotnet test tests/Bloomfall.Tool.Tests
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .   # kill after a few seconds
git diff --stat -- src/Bloomfall.Sim   # must be empty
```

### Cycle 1: ViewMath camera constants + FitCamera re-derivation (pure math)

- **Failing tests** (`tests/Bloomfall.Game.Tests/ViewMathTests.cs`):
  - NEW `PitchAndYaw_RePinned`: `PitchDegreesFromVertical == 50f`, `YawDegrees == 10f` (new constant), `CameraDistance == 2000f` (unchanged), `TileSizePx == 64f` (unchanged). RED: constants are 60/no yaw.
  - RE-PIN `OrthoFit_WidthBinds_At1152x648`: `Size == 1045.985 ±0.01`, `CameraPosition == (1034.044, 1285.575, 2020.813) ±0.01`, viewport carried. RED: old Size 950.4 / position (768, 1000, 2244.05).
  - RE-PIN `OrthoFit_Resize_RecomputesSize`: `Size == 1394.646 ±0.01` @ 800×600, camera position unchanged. RED: old 1267.2.
  - RE-PIN `OrthoFit_FullHeightSemantics_GodotConvention`: px/unit `0.61951 ±0.001` (648/1045.985); Godot px/unit == ViewMath px/unit invariant kept; height-binding discriminator `FitCamera(800, 4000, 1152×648)` → `Size == 2883.52 ±0.01` (full-height semantics kept). RED: old 0.68182 / 2200.
- **Minimal implementation** (`src/Bloomfall.Game/View/ViewMath.cs`):
  - `PitchDegreesFromVertical` 60 → 50; add `public const float YawDegrees = 10f`.
  - Replace the yaw-0 `ElevSin/ElevCos` pair with yaw-aware basis helpers (private is fine; expose `CameraForward`/`CameraRight`/`CameraUp` as `Vector3` properties for Cycle 2 tests): elev = 90° − pitch; f/r/u per the recorded-decisions table.
  - `FitCamera`: rotated extents `widthExtent = w·|cos yaw| + h·|sin yaw|`, `heightExtent = (w·|sin yaw| + h·|cos yaw|)·sin(elev)`; `Size = max(widthExtent·margin/aspect, heightExtent·margin)` (full-height convention kept); `CameraPosition = (w/2 + D·sin yaw·cos elev, D·sin elev, h/2 + D·cos yaw·cos elev)`. Signature unchanged.
- **Data changes:** none.
- **Verify:** gates above; `dotnet test tests/Bloomfall.Game.Tests --filter OrthoFit` red → green; full suite green.

### Cycle 2: ViewMath screen mapping + picking re-pins (pure math)

- **Failing tests** (`tests/Bloomfall.Game.Tests/ViewMathTests.cs`):
  - NEW `WorldToScreen_YawAware_TilePitchAndCorners`: tile pitch (1,0)−(0,0) = (39.05, 4.43) ±0.05; (0,1)−(0,0) = (−6.88, 25.11) ±0.05 (yaw → x drift ≠ 0); diagonal (32.16, 29.52) ±0.05; corners (0,0) ≈ (178.6, 84.9) and (23,15) ≈ (973.4, 563.1) inside 1152×648; vents (12,0)/(23,8) on-screen. RED: Cycle 1 changed FitCamera but WorldToScreen still uses the yaw-0 basis → wrong pitch/corners.
  - RE-PIN (stays, re-pins by construction) `TileFromScreen_AllTiles_RoundTrip`: all 384 tiles round-trip at the new fit; explicit corner pins (0,0)/(23,0)/(0,15)/(23,15), vents, heartwood (12,8); ±30 px sub-tile exactness kept. RED until Cycle 2 implementation (old yaw-0 unprojection vs new fit).
  - NEW `TileFromRay_PinnedOblique_FromNewCamera`: straight-down (800, 100, 96) dir (0,−1,0) → (12, 1) (kept); oblique from camera position (1034.044, 1285.575, 2020.813) dir (−0.133022, −0.642788, −0.754407) → (12, 8); ray from camera position dir (0.274457, −0.750785, −0.600835) → (23, 15); parallel sentinel (dir.Y == 0 → (−99999, −99999)) kept. RED: camera-position/dir constants are new.
- **Minimal implementation** (`src/Bloomfall.Game/View/ViewMath.cs`):
  - `WorldToScreen`: v = world − CameraPosition; screenX via v·CameraRight / halfW, screenY via v·CameraUp / halfH; halfW = Size·aspect/2, halfH = Size/2 (full-height convention kept).
  - `TileFromScreen`: ndc from screen px; origin = CameraPosition + CameraRight·(ndcX·halfW) + CameraUp·(ndcY·halfH); dir = CameraForward; delegate to `TileFromRay` (unchanged — plane intersection is pitch/yaw-agnostic, only dir.Y matters).
- **Data changes:** none.
- **Verify:** gates; `--filter TileFromScreen|TileFromRay|WorldToScreen` red → green; full suite green. Boot's picking chain (`GetMousePosition → TileFromScreen → TileFromRay`) is unchanged — no Boot edit this cycle.

### Cycle 3: GridMeshLayout extrusion pure core + GridRenderer box build

- **Failing tests** (`tests/Bloomfall.Game.Tests/GridMeshLayoutTests.cs`):
  - NEW `ExtrusionDepth_Pinned16_QuarterTile`: `GridMeshLayout.ExtrusionDepth == 16f`. RED: constant doesn't exist (compile-red).
  - NEW `BoxGeometry_TopFaceAtZero_ExtrudesDownward`: pure helper `GridMeshLayout.BoxCenterWorld(Vec2i)` → box center half-depth below the top face: (0,0) → (32, −8, 32); (23,15) → (1504, −8, 992); i.e. top face y = 0, bottom y = −16. RED: helper doesn't exist (compile-red).
  - NEW source pin `GridRenderer_ExtrudedBoxBuild` (SceneBindingTests pattern — text parse, no Godot instantiation): `GridRenderer.cs` contains `BoxMesh` and `ExtrusionDepth` (QuadMesh ground build replaced); `TransformFormat ... Transform3D` kept; `CustomAabb` min.Y ≤ −16 (covers the extruded y extent [−16, 0]). RED: GridRenderer still builds `QuadMesh`.
  - GUARDS (stay green, no edit): `KindCounts_GoldenMap` (358/15/2/8/1 = 384), `Build_Produces384Cells_RowMajor`, `FeatureKinds_GoldenPins`, `KindPrecedence_HeartwoodVentRootLaneBase`, `GridRenderer_PinsNode3DMultiMesh` (Node3D base, MultiMeshInstance3D, no _Draw).
- **Minimal implementation**:
  - `src/Bloomfall.Game/View/GridRenderer.cs` — `GridMeshLayout` (pure static class): add `public const float ExtrusionDepth = 16f;` + pure `BoxCenterWorld(Vec2i tile)` (Vector3, zero Godot node types); `GridRenderer.Setup`: swap `QuadMesh` → `BoxMesh { Size = new Vector3(ViewMath.TileSizePx, GridMeshLayout.ExtrusionDepth, ViewMath.TileSizePx) }`; per-kind MultiMesh instance transforms: identity basis, origin = `TileCenterWorld(tile)` with `Y = −ExtrusionDepth/2` (BoxMesh is centered → top face lands exactly at y = 0); `GroundTransform` becomes the box transform (no −90° X rotation needed — BoxMesh axes align with world).
  - Markers UNCHANGED: Vent/RootNode/Heartwood stay flat quads at `MarkerLift = 1` with scales 0.8/0.6/0.9; monotonic z-order ground 0 < markers 1 < soil tint 2 < rot 3 kept.
  - `CustomAabb` re-derivation (fat-AABB trap): min (−64, −(ExtrusionDepth + 64), −64) = (−64, −80, −64), size (W·64 + 128, ExtrusionDepth + 128, H·64 + 128) = (1664, 144, 1152) for golden — y extent −80..+64 covers the boxes at [−16, 0] plus the old fat margin.
- **Data changes:** none.
- **Verify:** gates; `--filter GridMeshLayout` red → green; headless smoke (box MultiMesh + lit material under dummy rasterizer); full suite green.

### Cycle 4: Boot camera rotation + light shadows + environment SSAO (source pins)

- **Failing tests** (`tests/Bloomfall.Game.Tests/ViewNodeBindingTests.cs` — add a Boot.cs reader following the GridContrastTests/SpriteQaHookTests `BootCsPath` pattern; Boot lives in `Scenes/`, not `View/`):
  - NEW `Boot_Light_ShadowsEnabled_ExtentsCoverGrid`: Boot.cs NightLight block contains `ShadowEnabled = true`, `DirectionalShadowMaxDistance` ≥ 2600 (pin `== 4000f`), `DirectionalShadowMode` set to orthogonal (regex tolerant of the GodotSharp enum name — compile-verify). RED: Boot.cs has no shadow properties today.
  - NEW `Boot_Environment_SsaoEnabled`: Boot.cs environment block contains `SsaoEnabled = true` and `SsaoRadius` ≥ 32. RED: no SSAO properties today.
  - NEW `Boot_Camera_RotationUsesPitchAndYaw`: `RotationDegrees = new Vector3(-(90f - ViewMath.PitchDegreesFromVertical), ViewMath.YawDegrees, 0f)` (whitespace-tolerant regex); `Near = 1f` / `Far = 6000f` kept. RED: yaw component is `0f`.
  - GUARDS (stay green, no edit): all 4 `GridContrastTests` structural pins (WorldEnvironment + explicit BackgroundColor, AmbientLight present, `TintAlpha ≥ 0.5`, `AmbientCompensation ≤ 1.5`); all `SpriteQaHookTests` pins (hook detection line, 7 enemy ids, feed calls, pinned log line).
- **Minimal implementation** (`src/Bloomfall.Game/Scenes/Boot.cs`):
  - Camera: `RotationDegrees = new Vector3(-(90f - ViewMath.PitchDegreesFromVertical), ViewMath.YawDegrees, 0f)` → (−40, 10, 0). Near/Far unchanged. Size/Position still come from the deferred `FitCamera` in `_Process` (unchanged wiring).
  - NightLight: add `ShadowEnabled = true`, `DirectionalShadowMode = <orthogonal enum — compile-verify name, M3a-003 precedent>`, `DirectionalShadowMaxDistance = 4000f`. Rotation (−90, 0, 0) straight-down and `LightEnergy = 1.25f` unchanged.
  - Environment: add `SsaoEnabled = true`, `SsaoRadius = 32f`, `SsaoIntensity = 2.0f`. Existing BGMode.Color/AmbientLightColor/ambient energy untouched.
  - InputMapper wiring (`_mapper` construction, `_UnhandledInput`, scripted loop, `--sprite-qa` hook) untouched — M3a-001 constraint.
- **Data changes:** none.
- **Verify:** gates; `--filter ViewNodeBindingTests` red → green; headless smoke gate is the AC 3 crash proof (shadows/SSAO must not crash the dummy rasterizer); full suite green.

### Cycle 5: knowledge record + full gates + GUI screenshot evidence (AC 1/5/6)

No new xunit tests — this cycle is the decision record, the gate sweep, and the manual evidence.

- **Knowledge entry** `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` with all six AC 1 fields named:
  1. Extrusion height: 16 world units, top face y = 0 extruding downward (quarter-tile); box geometry via `BoxMesh` + centered instance transforms.
  2. Side-albedo shading: single lit `StandardMaterial3D` per kind (albedo × AmbientCompensation 1.5 unchanged); sides darken via straight-down light (top N·L = 1, sides N·L = 0 → ambient-only) + SSAO contact darkening.
  3. Shadow setup: `ShadowEnabled = true`, `SHADOW_ORTHOGONAL`, `DirectionalShadowMaxDistance = 4000`, energy 1.25 unchanged, straight-down rotation unchanged.
  4. AO setup: `SsaoEnabled = true`, `SsaoRadius = 32` (half tile), `SsaoIntensity = 2.0`.
  5. Camera: pitch 50° from vertical (elevation 40°), yaw 10°; `RotationDegrees = (−40, 10, 0)`; ortho Size re-derived (1045.985 @ 1152×648, 1394.646 @ 800×600).
  6. Ortho-vs-perspective: **orthographic kept** (full-grid fit + exact ortho unprojection picking).
- **Gate sweep (AC 5):** `dotnet build BLOOMFALL.sln`; `dotnet test` × 3 suites green (baseline Sim 309 / Game 120 / Tool 57 per M3a-006 worklog, plus new tests — counts not pinned); headless smoke `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (kill after a few seconds; grep boot line, no SCRIPT ERROR — mirrors CI `godot-boot`); `git diff --stat -- src/Bloomfall.Sim` empty.
- **GUI evidence (AC 6), stale-assembly checklist:** `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` → restart/reload the Godot editor (Build → Reload Current Project) → run GUI with `--sprite-qa` (M3a-003 QA-hook pattern; confirm the pinned log line "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2" still fires after the Boot.cs lighting changes) → let the wave-1 march run → capture the Heartwood scene → `PROGRESS/stories/M3a-007-25d-depth-pass/evidence/depth-pass-wave1.png`.
- **Manual inspection:** visible tile sides (extrusion), contact shadows under sprites/markers, angled grid with yaw (not squashed top-down); no sprite edge-on degeneracy at pitch 50°/yaw 10° (YBillboard/FixedY should still face the ortho camera — plan Risk 6).
- **Contrast re-verification (evaluator nuance):** the M3a-003 "pinned 12/255" lane-vs-base figure is a QA *pixel measurement* (criterion ≥ 8/255 any channel), not an xunit constant. Re-measure from the evidence PNG by sampling lane vs base tile pixels (M3a-003 QA-hook pixel path); structural pins (`GridContrastTests` 4 + `TintAlpha ≥ 0.5` + `AmbientCompensation ≤ 1.5`) stay untouched. If shadows/AO/SSAO shift the measurement below 8, retune (ambient energy, TintAlpha, SSAO intensity) and re-measure — do not delete pins.

## Branch

`sdlc/M3a-007-25d-depth-pass` (orchestrator owns branch setup; step 5 owns commits).

## Out of scope for this task

- `Bloomfall.Sim` (any change), determinism contract, `data/` JSON content.
- Picking/marching/`ViewSync` plane changes — stay on y = 0; entity anchors and `SpriteQuadOffset` unchanged.
- Marker geometry: Vent/RootNode/Heartwood flat quads at `MarkerLift = 1` with scales 0.8/0.6/0.9 stay.
- Sprite art pipeline (M3a-005 placeholder sprites stay; this story must not block or depend on it).
- HUD / `DreamModal` (CanvasItem overlays untouched).
- `project.godot` (stays `forward_plus` both keys; no contact-shadow project setting — SSAO on the programmatic `WorldEnvironment` is the AC 3 "or equivalent").
- `SoilTintView` / `RotTileView` code (z-order lifts +2/+3 kept; only contrast re-measurement if lighting shifts it).

## Risks / fallbacks

1. **SSAO/shadows under the headless dummy rasterizer:** forward_plus is renderer-neutral headless (M3a-003 D4), so no-crash is expected; the smoke gate only proves no crash. If SSAO silently no-ops headless, the GUI evidence carries AC 3/6. If a specific property crashes headless, isolate it (SsaoEnabled vs ShadowEnabled vs DirectionalShadowMode), keep the source pins, and retune around the crasher.
2. **GodotSharp 4.8 API names not compile-verified here:** `DirectionalLight3D` shadow-mode enum name (`ShadowModeEnum` vs `ShadowMode` — Godot nested enums are inconsistent: `Camera3D.ProjectionType` has no suffix, `BaseMaterial3D.BillboardModeEnum` does) and `Environment.SsaoEnabled`/`SsaoRadius`/`SsaoIntensity` (snake_case → PascalCase) — verify by compiling (M3a-003 precedent: "Godot 4.8 API names verified by compiling"); adjust Cycle 4 regexes to the real names.
3. **Ortho `size` re-derivation:** width still binds at both pinned viewports (1045.985 / 1394.646); the tall-grid discriminator flips to height-binding (2883.52). Full-height semantics pin (`OrthoFit_FullHeightSemantics_GodotConvention`) is re-pinned, not deleted.
4. **Yaw complicates picking:** `TileFromRay` plane intersection is pitch/yaw-agnostic (only `dir.Y` matters); `TileFromScreen`'s origin uses the yaw basis; the 384-tile round-trip test covers every tile at the new fit. `GetMousePosition` (never `GetGlobalMousePosition`) chain unchanged.
5. **GridContrastTests drift:** structural pins kept per evaluator; the 12/255 figure is a QA pixel measurement (criterion ≥ 8) re-measured in Cycle 5 via the QA-hook path — re-pin the measurement, don't delete the pins.
6. **Sprite billboards at the new angle:** `BillboardMode.FixedY` (YBillboard) still faces an ortho camera at any pitch/yaw; verify no edge-on degeneracy in the GUI run (Risk 6 of the story plan).
7. **Fat-AABB re-derivation:** boxes span y ∈ [−16, 0]; the custom AABB must cover that extent plus margin (min (−64, −80, −64), size (1664, 144, 1152) golden) or the pitched frustum culls mid-map (M3a-003 trap).
8. **Stale assembly (standing AC 3 item):** SyncData → build → editor reload/restart before the GUI evidence run — the #1 cause of false GUI verdicts.
9. **No known CONSISTENCY_AUDIT conflicts** (audit is sim-side only; M3a-003 precedent).