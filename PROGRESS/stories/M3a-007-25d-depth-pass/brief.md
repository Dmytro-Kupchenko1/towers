# Brief: M3a-007-25d-depth-pass

## Story

M3a-003 delivered engine-level 2.5D (Node3D root, ortho Camera3D at 30° above horizon,
flat 64px MultiMesh quads at y = 0, Y-billboard Sprite3D entities) but QA shows a flat
2D render: zero-thickness ground, ortho + shallow pitch + zero yaw, no shadows/SSAO.
This story builds the perceptual half — extruded tiles, live contact shadows/AO,
re-pitched/yawed camera — view-only, `Bloomfall.Sim` untouched. Full intake:
`PROGRESS/stories/M3a-007-25d-depth-pass/story.md`; plan: `story-plan.md`.

## Acceptance criteria

1. **Decision recorded** in `PROGRESS/knowledge/`: extrusion height (world units) +
   side-albedo shading; shadow setup (light energy, shadow extents); AO setup; camera
   pitch (deg from vertical) + yaw; ortho-vs-perspective choice.
2. **Tile extrusion:** extruded boxes with visible sides at the decided height; per-kind
   colors preserved (358/15/2/8/1 = 384 golden-map instances); top faces at y = 0;
   `GridMeshLayout`/`GridFeatureLayout` stay pure tested cores.
3. **Shadows/AO live:** `DirectionalLight3D` `ShadowEnabled = true` with extents
   covering the golden grid; SSAO (or equivalent) on `WorldEnvironment`.
4. **Camera re-pitched/yawed:** `ViewMath.PitchDegreesFromVertical`/`FitCamera` re-pinned;
   `WorldToScreen`/`TileFromScreen`/`TileFromRay` re-pinned; picking exact (corner pins
   (0,0)/(23,15) + oblique ray pins).
5. **Gates green:** headless smoke gate passes (shadows/AO don't crash dummy rasterizer);
   CI godot-boot green; Sim/Game/Tool suites green; sim diff empty.
6. **Screenshot evidence:** Heartwood wave-1 march renders as readable 2.5D (visible tile
   sides, contact shadows, angled grid — not squashed top-down).

## GDD excerpts

No GDD numbers pin this story directly. Relevant GDD context:

- Pillar 5 (§ intro): "**Readable chaos.** Mutation is wild, but the UI always shows what
  an organism *wants* to become." — readability is a pillar; 2.5D depth cues serve it.
- §15 risk list: "*Fertility readability* → must be a giant visible soil-color meter" —
  soil tint (y = +2) and rot decals (y = +3) must stay readable above extruded tiles.

All view tuning numbers (extrusion height, light energy, SSAO params, pitch/yaw) are
**view decisions recorded in knowledge**, not GDD/data pins — M3a-003 precedent: light
energy 1.0 → 1.25 was explicitly "view tuning, not a GDD pin".

## Architecture constraints

- **ARCHITECTURE §4.1:** "Godot 4.x, 3D scene at an angled orthographic-ish camera
  (2.5D): flat tile grid rendered via `MultiMesh`/instanced quads with the painterly tile
  art; entities as billboard sprites or 3D cutouts" — mechanism (MultiMesh/instanced)
  stays; "flat" is superseded by extrusion. "`ViewSync`: one node per sim entity,
  transform interpolated per frame" — unchanged, stays on y = 0.
- **ARCHITECTURE §10 Q1 (open question):** "**Tile resolution & camera angle** for 2.5D
  (e.g., 64px tiles at 60° pitch?) — decides sprite scale and the Crown's verticality
  readability." This story resolves the camera-angle half; record the resolution in
  knowledge (AC 1).
- **AGENTS.md hard boundaries:** `Bloomfall.Sim` net8.0 zero-Godot (untouched here);
  `Bloomfall.Game` net10.0 thin shell; determinism contract unaffected (view-only).
- **Pure-core pattern:** ViewMath/GridMeshLayout zero Godot types; Node3D scene code
  crashes headless xunit → bindings tested via source-text pins (ViewNodeBindingTests /
  SceneBindingTests pattern).

## Consistency notes

None relevant — CONSISTENCY_AUDIT.md resolutions are sim-side (Leacher drain, Feral HP,
Lantern radius, Spore Thief); no camera/view/depth entries.

## Knowledge

- **`2026-12-m3a-003-25d-view-conversion.md`** (read fully — primary inheritance):
  D1 tile footprint 64px, `TileCenterWorld` on XZ at y = 0; D2 ortho camera, pitch 60°
  from vertical, `FitCamera` full-height `size` convention (BUG-01: golden fit Size
  950.4 @ 1152×648, 1267.2 @ 800×600; camera pos (768, 1000, 2244.05)); D3 YBillboard
  Sprite3D, `PixelSize` = world-units-per-texel; D4 `forward_plus` both project.godot
  keys, renderer-neutral headless. Traps: TransformFormat defaults Transform2D;
  `UseColors` only while `InstanceCount == 0`; Unshaded MaterialOverride on
  MultiMeshInstance3D draws nothing; fat custom AABB (y-thickness 128) for flat
  instances; lit StandardMaterial3D albedo × AmbientCompensation 1.5; programmatic
  WorldEnvironment (BGMode.Color, ambient 0.35/0.38/0.45 @ 1.0); light energy 1.25;
  TintAlpha 0.5; picking chain `GetMousePosition` → `TileFromScreen` → `TileFromRay`
  (never `GetGlobalMousePosition`); monotonic z-offsets ground 0 < markers 1 < tint 2 <
  rot 3; suite counts at completion: Game 107/107, Sim 284/284, Tool 57/57.
- **`2026-12-m3a-002-hud-fertility-soil.md`** (tag match game/view): HudModel pure core —
  untouched by this story, listed only to confirm no HUD coupling.
- **`2026-12-m3a-001-playable-loop-input.md`** (tag match game/scenes): InputMapper pure
  seam; `Boot.cs` is the only Godot-side wiring — Boot.cs edits must not break the
  InputMapper wiring.

## Touchpoints

- `src/Bloomfall.Game/View/ViewMath.cs` — pure angle/fit/pick math; re-pin pitch/yaw,
  FitCamera, WorldToScreen/TileFromScreen/TileFromRay.
- `src/Bloomfall.Game/View/GridRenderer.cs` — GridMeshLayout pure core + per-kind ground
  MultiMesh build → extruded boxes; AABB re-derivation.
- `src/Bloomfall.Game/Scenes/Boot.cs` — camera rotation/position, DirectionalLight3D
  shadows, WorldEnvironment SSAO; keep InputMapper wiring intact.
- `tests/Bloomfall.Game.Tests/ViewMathTests.cs` — angle/fit/pick re-pins.
- `tests/Bloomfall.Game.Tests/GridMeshLayoutTests.cs` — pure extrusion tests.
- `tests/Bloomfall.Game.Tests/ViewNodeBindingTests.cs` — source pins: ShadowEnabled, SSAO.
- `tests/Bloomfall.Game.Tests/GridContrastTests.cs` — re-pin if lighting shifts contrast.
- `PROGRESS/knowledge/` — new decision-record entry (AC 1).
- `PROGRESS/stories/M3a-007-25d-depth-pass/evidence/` — screenshot (AC 6).

## Verification commands

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
dotnet test tests/Bloomfall.Tool.Tests
git diff --stat -- src/Bloomfall.Sim        # must be empty
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .   # smoke gate; kill after a few seconds
dotnet run --project tools/SyncData          # before any Godot GUI run
# GUI evidence run (manual): SyncData → dotnet build → restart/reload Godot editor →
# run GUI, capture Heartwood wave-1 screenshot (M3a-003 QA-hook pattern).
```