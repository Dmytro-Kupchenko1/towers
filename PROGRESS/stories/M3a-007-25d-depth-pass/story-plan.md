---
story-key: M3a-007-25d-depth-pass
step: 1
subject: story.md
subject-revision: b481fb3 + 6ca47035
produced-at: 2026-12-25 12:19
---

# Story Plan: M3a-007-25d-depth-pass

## Restated story

As a player, I want the Heartwood board to read as genuine 2.5D — tiles with visible
thickness, entities casting contact shadows, and an angled camera with real depth cues —
so the scene stops reading as a squashed top-down map with stickers on it.

M3a-003 (PR #20) delivered the engine-level 2.5D stack (Node3D root, ortho `Camera3D`
at 30° above horizon / yaw 0, flat 64px MultiMesh quads at y = 0, Y-billboard
`Sprite3D` entities), but QA evidence (`ac9-wave1-2.5d.png`) shows a flat 2D render.
Three view-layer root causes: (1) zero-thickness ground plane (only +1/+2/+3 lifts
against 64-unit tiles), (2) ortho + shallow pitch + zero yaw — only depth cue is
`sin(30°) = 0.5` foreshortening, (3) no lighting depth cues — one straight-down
`DirectionalLight3D` (energy 1.25), flat ambient, no shadows/SSAO/fog. This story is
the perceptual half: extruded tiles, live shadows/AO, re-pitched/yawed camera.
View-only; `Bloomfall.Sim` untouched.

## Acceptance criteria

Each AC is individually verifiable via `dotnet test`, the headless smoke gate, or an
explicit manual check.

1. **Decision recorded.** A knowledge entry exists in `PROGRESS/knowledge/` stating:
   tile extrusion height (world units) and side-albedo shading scheme; shadow setup
   (`DirectionalLight3D` energy, shadow extents/map size); AO setup (SSAO parameters
   or equivalent); camera pitch (degrees from vertical) and yaw; ortho-vs-perspective
   choice. Verified: file exists with all six fields named.
2. **Tile extrusion.** Ground tiles render as extruded boxes with visible sides at the
   decided height; per-kind colors preserved (Base/Lane/Vent/RootNode/Heartwood; golden
   map instance counts 358/15/2/8/1 = 384 unchanged); top faces remain at y = 0 so the
   picking/marching plane and sprite anchors are untouched. Verified: `GridMeshLayout`
   stays a pure zero-Godot core with new extrusion math covered by
   `GridMeshLayoutTests` (no Node3D in tests); `GroundTransform`/MultiMesh build emits
   box geometry (source pin + GUI screenshot).
3. **Shadows and AO live.** `DirectionalLight3D` has `ShadowEnabled = true` with shadow
   extents covering the golden 1536×1024 grid (sprite/marker contact shadows land on the
   ground); SSAO (or equivalent) is enabled on the programmatic `WorldEnvironment`.
   Verified: source-text pins in `ViewNodeBindingTests` (Boot.cs / GridRenderer.cs —
   SceneBindingTests pattern, no Godot instantiation headless) + headless smoke gate
   proves the dummy rasterizer does not crash.
4. **Camera re-pitched/yawed, picking exact.** `ViewMath.PitchDegreesFromVertical` and
   `FitCamera` re-pinned for the decided angle (incl. ortho `size` full-height
   convention and re-derived camera position); `Boot` camera `RotationDegrees` updated;
   `WorldToScreen`/`TileFromScreen`/`TileFromRay` re-pinned in `ViewMathTests` with
   corner pins (0,0) and (23,15) plus oblique ray pins from the new camera position —
   tile picking stays exact on the y = 0 plane. Verified: `dotnet test
   tests/Bloomfall.Game.Tests` (ViewMathTests).
5. **Gates green.** Headless smoke gate passes (`cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`, shadows/AO must not crash the
   dummy rasterizer); CI `godot-boot` green; `dotnet test` green for Sim/Game/Tool
   suites; `git diff` against `src/Bloomfall.Sim` empty (determinism contract
   unaffected). Verified: commands in brief.md § Verification.
6. **Screenshot evidence.** The same Heartwood wave-1 march renders as readable 2.5D:
   visible tile sides, contact shadows, angled grid — not a squashed top-down field.
   Verified: evidence PNG under the story directory (M3a-003 QA-hook capture pattern),
   manually inspected.

## Scope

**In:**
- `GridRenderer.cs`: per-kind ground MultiMeshes switch from flat quads to extruded
  boxes (box primitive or scaled box mesh); custom AABB re-derived for the new height
  (the fat-AABB trap applies); side-albedo shading per the recorded decision.
- `ViewMath.cs`: `PitchDegreesFromVertical` (and a new yaw constant if yaw > 0),
  `FitCamera` ortho-fit re-derived for the new elevation, `WorldToScreen` /
  `TileFromScreen` / `TileFromRay` re-pinned; pure math only.
- `Boot.cs`: camera `RotationDegrees` (pitch/yaw), camera position re-fit,
  `DirectionalLight3D` re-aimed + `ShadowEnabled` + shadow extents, `WorldEnvironment`
  SSAO enablement; light energy retune allowed (view tuning, not a GDD pin — M3a-003
  precedent: 1.0 → 1.25).
- Tests: `ViewMathTests`, `GridMeshLayoutTests`, `ViewNodeBindingTests` re-pin/extend;
  `GridContrastTests` re-pinned if lighting changes shift the measured base-vs-lane diff.
- New knowledge entry recording the decisions (AC 1).
- Screenshot evidence capture (AC 6).

**Out:**
- `Bloomfall.Sim` (any change), determinism, `data/` JSON content.
- Picking/marching/`ViewSync` plane changes — stay on y = 0; entity anchors and
  `SpriteQuadOffset` unchanged.
- Sprite art pipeline (M3a-005 placeholder sprites stay; this story must not block or
  depend on the art pipeline).
- HUD / `DreamModal` (CanvasItem overlays untouched).
- New renderer (`project.godot` stays `forward_plus` both keys).

## Touchpoints

| Path | Purpose |
|---|---|
| `src/Bloomfall.Game/View/ViewMath.cs` | Pure angle/fit/pick math — re-pin pitch/yaw, FitCamera, screen mapping |
| `src/Bloomfall.Game/View/GridRenderer.cs` | `GridMeshLayout` pure core + ground MultiMesh build → extruded boxes, AABB re-derivation |
| `src/Bloomfall.Game/Scenes/Boot.cs` | Camera rotation/fit, DirectionalLight3D shadows, WorldEnvironment SSAO |
| `tests/Bloomfall.Game.Tests/ViewMathTests.cs` | Angle/fit/pick re-pins (corner + oblique ray pins) |
| `tests/Bloomfall.Game.Tests/GridMeshLayoutTests.cs` | Pure extrusion-geometry tests |
| `tests/Bloomfall.Game.Tests/ViewNodeBindingTests.cs` | Source-text pins: ShadowEnabled, SSAO, light energy |
| `tests/Bloomfall.Game.Tests/GridContrastTests.cs` | Re-pin if lighting/shadows shift contrast |
| `PROGRESS/knowledge/` (new entry) | Decision record (AC 1) |
| `PROGRESS/stories/M3a-007-25d-depth-pass/evidence/` | Screenshot evidence (AC 6) |

## Dependencies & constraints

- **depends-on:** M3a-003-25d-view-conversion — `state: done` (PR #20 merged). OK.
- **ARCHITECTURE §4.1:** "3D scene at an angled orthographic-ish camera (2.5D): flat
  tile grid rendered via `MultiMesh`/instanced quads" — this story supersedes "flat"
  with extruded boxes; the MultiMesh/instanced-quad mechanism stays.
- **ARCHITECTURE §10 Q1** (open question): "Tile resolution & camera angle for 2.5D
  (e.g., 64px tiles at 60° pitch?)" — this story resolves the camera-angle half; the
  resolution is recorded in knowledge per AC 1.
- **Determinism contract:** `Bloomfall.Sim` untouched; seeded Rng streams, 60 Hz tick,
  `RunState` serializability all unaffected (view-only change).
- **Pure-core pattern:** `ViewMath` / `GridMeshLayout` stay zero-Godot-types; Node3D
  scene-tree code crashes headless xunit — test bindings via source-text pins
  (ViewNodeBindingTests/SceneBindingTests pattern).
- **Godot 4.8 MultiMesh traps (M3a-003 knowledge, loop-1 supersede):**
  `TransformFormat` defaults to Transform2D (set Transform3D explicitly); `UseColors`
  only while `InstanceCount == 0`; instance colors ignored in Transform3D draw;
  Unshaded `MaterialOverride` on MultiMeshInstance3D draws nothing; flat instances need
  a fat custom AABB (y-thickness 128) or the pitched frustum culls them mid-map —
  re-derive for the new height; `Camera3D` ortho `size` is FULL viewport height;
  `Sprite3D.PixelSize` is world-units-per-texel.
- **Headless safety:** forward_plus is renderer-neutral headless (dummy rasterizer,
  D4); shadows/SSAO must boot without crashing (AC 5 gate).
- **No GDD numbers invented:** extrusion height, light energy, SSAO params are view
  tuning decisions (M3a-003 precedent), recorded in knowledge, not `data/`.

## Risks & open questions

1. **SSAO under the headless dummy rasterizer:** must not crash; if SSAO silently no-ops
   headless, GUI evidence carries the AC — the smoke gate only proves no crash.
2. **Extrusion direction:** recommend top face at y = 0 extruding downward (keeps every
   existing y = 0 pin: picking plane, `SpriteQuadOffset`, tint/rot lifts +2/+3);
   extruding upward would lift the visual ground off the sim plane. Decide in step 3.
3. **Ortho `size` re-derivation:** projected grid height changes with the new elevation
   (`sin(elev)` term in FitCamera); width may or may not still bind — re-pin
   `OrthoFit_WidthBinds_At1152x648` and the full-height semantics test.
4. **Yaw complicates the pick ray:** `TileFromRay` plane intersection is pitch/yaw
   agnostic (only `dir.Y` matters), but `TileFromScreen`'s screen-axis mapping changes;
   oblique ray pins must be recomputed from the new camera position.
5. **GridContrastTests drift:** shadows/AO/light retune can shift the measured
   base-vs-lane diff (currently pinned 12/255); re-pin, don't delete.
6. **Sprite billboards vs. new pitch:** `BillboardModeEnum.FixedY` (YBillboard) still
   faces an ortho camera at any pitch/yaw — verify no sprite edge-on degeneracy at the
   decided angle in the GUI run.
7. **Screenshot capture path:** reuse the M3a-003 QA-hook pattern (`SpriteQaHookTests` /
   scripted capture) — confirm the hook still works after Boot.cs lighting changes.
8. **No known CONSISTENCY_AUDIT conflicts** (audit is sim-side only).

## Suggested test strategy

- **Test project:** `tests/Bloomfall.Game.Tests` (xunit, headless, no Godot
  instantiation — source-text pins for Node3D wiring per the established pattern).
- **Pure math (RED-first):** `ViewMathTests` — new `PitchDegreesFromVertical`/yaw
  constants, `FitCamera` size/position at both pinned viewports (1152×648, 800×600),
  `WorldToScreen`, `TileFromScreen` corner pins (0,0)/(23,15), `TileFromRay` straight-down
  + oblique pins from the new camera position.
- **Pure core:** `GridMeshLayoutTests` — extrusion height constant, box transform
  geometry (top at y = 0, sides visible), per-kind counts 358/15/2/8/1 preserved.
- **Source pins:** `ViewNodeBindingTests` — `ShadowEnabled = true`, SSAO on
  `WorldEnvironment`, light energy/rotations in `Boot.cs`; `GridContrastTests` re-pin.
- **Gates:** `dotnet build BLOOMFALL.sln`; `dotnet test` × 3 suites; headless Godot smoke
  run; GUI run for screenshot evidence (SyncData → build → editor reload checklist).
- **Sim diff:** `git diff --stat -- src/Bloomfall.Sim` must be empty.