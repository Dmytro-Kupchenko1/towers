# Brief: VIS-002-ground-tile-art

## Story

Painterly ground pass: the 24×16 Heartwood map renders as flat solid-albedo
extruded boxes (`View/GridRenderer.cs`) washed by one map-wide alpha-0.5 tint
quad (`View/SoilTintView.cs`), so everything reads as one muddy parallelogram.
Ship seamless painterly textures for the five ground kinds with per-tile
variation, a contrast-preserving band tint, and a textured rot decal — pure
view-layer work; sim/RunState/data untouched. Full story:
[story.md](story.md). Lane: full. depends-on: [] (VIS-003 env re-pin already
done/merged PR #26).

## Acceptance criteria

1. Seamless painterly albedo textures for the five ground kinds (Base, Lane,
   Vent, RootNode, Heartwood) under `src/Bloomfall.Game/res/sprites/ground/`
   (view assets, not `data/`), tileable 64 px source or 128 px, style-matched
   to entity sheets; loaded via guarded null-on-miss cache (SpriteTextures
   pattern).
2. Ground MultiMeshes use the textures with per-tile variation so 384 tiles
   don't read as one stamp; mechanism chosen + recorded (instance-color jitter
   excluded — ignored in Transform3D draws); assignment deterministic in a pure
   headless-testable core; Heartwood reads warm amber consistent with VIS-003.
3. Soil tint becomes multiply/overlay preserving band readability (§15): band
   hues still distinguishable; keep lane-vs-base ≥ 8/255 or deliberately re-pin
   `GridContrastTests` with worklog rationale; cached-band redraw gate kept.
4. Rot decals get an organic rot patch texture, still pooled quads at +3 lift;
   `RotDecalLayout.Projection` unchanged.
5. `GridMeshLayout.Build` behavior unchanged (existing tests green, no edits to
   layout logic); new variant logic tested headless in
   `tests/Bloomfall.Game.Tests` (ViewMath/GridMeshLayout pure pattern).
6. QA evidence: GUI screenshots at two fertility bands in
   `PROGRESS/shared/VIS-002/evidence/` (stale-assembly checklist).
7. `dotnet build BLOOMFALL.sln` + both test suites green.

## GDD excerpts

- §15 (MVP risks): "*Fertility readability* → must be a giant visible soil-color
  meter, not a hidden number." (line ~289)
- §7.1 (fertility gamble): "Fertility 0–60% is safe and boosts growth. Above
  60%, **Rot blooms** — toxic patches appear under corpses…" (line ~142)
- `data/fertility.json` bands: [0,0.2) ×1.0 safe · [0.2,0.4) ×1.25 safe ·
  [0.4,0.6) ×1.5 safe_optimal · [0.6,0.8) ×2.0 rot_bloom · [0.8,1.0] ×2.0
  nightmare_guard; `rot_bloom_threshold: 0.6`, `starting_fertility: 0.2`.
- Appendix B (line ~409): "Map: The Heartwood — inner trunk, **warm amber
  light**, one ring of 8 Root Nodes around the trunk, two open ground lanes
  converging on the Heartwood. Two Vents (North and East). Eternal Summer."
- §12 art direction (via VISUAL_UX_BIBLE §3): "painterly, high-contrast.
  Tree/organisms warm, saturated, almost too-alive… UI is grown, not drawn."
- Band hues are view constants, not GDD numbers: `HudModel.SoilHues =
  { "#b0a18c", "#6e7a30", "#5c4a1e", "#3e6b1f", "#1e7a3c" }` (M3a-002 Q5: GDD
  pins no colors).

## Architecture constraints

- ARCHITECTURE §2 (line ~228): "flat tile grid rendered via `MultiMesh`/
  instanced quads **with the painterly tile art**; entities as billboard
  sprites or 3D cutouts." — this story delivers the ground-art half.
- ARCHITECTURE §2 (line ~282): "Godot side: pooled views, MultiMesh for
  ground, no per-frame string lookups or allocations in `ViewSync`."
- ARCHITECTURE §9 (via M0-003/M3a-002 code pins): views are thin read-only
  projections over RunState, never write it; Godot API stays in view classes,
  pure logic in headless-testable cores.
- `Bloomfall.Sim` untouched; `RunState` untouched; numbers stay in `data/`.

## Consistency notes

- No CONSISTENCY_AUDIT.md resolutions directly relevant.
- VISUAL_UX_BIBLE §3 palette table lists the OLD solid ground albedos (Base
  #21291F, Lane #574229, Vent #381F14, RootNode #428C47, Heartwood #4DB842);
  after this story lands, update the bible (code wins per AGENTS.md rule).

## Knowledge

Filtered by `systems:` tags matching touchpoints (game/view, game/ui, tests/game):

- `2026-12-m3a-002-hud-fertility-soil.md` — HudModel is the zero-Godot pure
  core (bands, `SoilTintFor`, meter geometry); SoilTintView/RotTileView are
  thin projections; 81 headless xunit tests, no scene tree. Cached-band tint
  gate: redraw only on band change.
- `2026-12-m3a-003-25d-view-conversion.md` — D1: 64 px tile = 1 world unit,
  `TileCenterWorld(tx,ty) = (tx·64+32, 0, ty·64+32)`; D2: ortho camera
  `RotationDegrees = (−30, 0, 0)` (pitch 60° from nadir).
- `2026-12-m3a-007-25d-depth-pass.md` — extrusion 16 downward
  (`GridMeshLayout.ExtrusionDepth = 16f`, boxes y ∈ [−16,0], `BoxCenterWorld`
  Y = −8); shadows/SSAO; `AmbientCompensation` re-derived against warm rig
  (currently 1.0 post-VIS-003).
- `2026-12-m0-003-godot-grid-view.md` — headless boot pattern: views must not
  crash without a scene tree; CI greps SCRIPT ERROR.

Godot 4.8 MultiMesh pins (VISUAL_UX_BIBLE §2 / GridRenderer comments):
`UseColors` only while `InstanceCount == 0`; instance colors ignored in
Transform3D draws; unshaded `MaterialOverride` on MultiMeshInstance3D draws
NOTHING; fat custom AABB min (−64,−80,−64) size (1664,144,1152) required;
`TransformFormat` defaults to Transform2D. Z-layers: ground [−16,0] < markers
+1 < tint +2 (`TintLift`, `TintAlpha = 0.5`) < rot +3 (`RotLift`).

## Touchpoints

- `src/Bloomfall.Game/res/sprites/ground/` — NEW textures (5 kinds + variants, rot patch).
- `src/Bloomfall.Game/View/GridRenderer.cs` — MultiMesh builder; pure
  `GridFeatureLayout`/`GridMeshLayout` core lives here; precedence
  Heartwood > Vent > RootNode > Lane > Base.
- `src/Bloomfall.Game/View/SoilTintView.cs` — tint quad; `TintAlpha = 0.5f`
  const is parsed by GridContrastTests; `TintLift = 2`.
- `src/Bloomfall.Game/View/RotTileView.cs` — pooled rot quads; `RotColor`
  solid → texture; `RotLift = 3`.
- `src/Bloomfall.Game/View/SpriteTextures.cs` / `SpriteRegistry.cs` — guarded
  cache + `res://res/sprites/...` path strings (extend for ground).
- `src/Bloomfall.Game/Ui/HudModel.cs` — `SoilHues`/`SoilTintFor` (consume;
  likely unchanged).
- `src/Bloomfall.Game/Scenes/Boot.cs` — wiring only if needed.
- `tests/Bloomfall.Game.Tests/` — GridMeshLayoutTests/GridFeatureLayoutTests
  (stay green), GridContrastTests (possible deliberate re-pin), new variant tests.
- `PROGRESS/shared/VIS-002/evidence/` — QA screenshots (step 6b).
- `VISUAL_UX_BIBLE.md` — §3 palette update post-impl.

## Verification commands

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
dotnet run --project tools/SyncData          # before any Godot run/export
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .   # smoke, kill after a few s
# GUI QA (step 6b): same command without --headless after SyncData → build →
# editor restart/Build → Reload Current Project (stale-assembly checklist);
# screenshots → PROGRESS/shared/VIS-002/evidence/
```
## Visual digest (step 1b — pins this story uses)

- Camera: ortho −40°/yaw 10°, Size 1045.985 @ 1152×648; 1 tile → ~39×25 px diamond (0.61951 px/unit).
- Z-layers: ground y ∈ [−16,0] (`ExtrusionDepth=16`) < markers +1 (0.8/0.6/0.9) < tint +2 (`TintLift`, `TintAlpha=0.5`) < rot +3 (`RotLift`); `SeamGap ≥ 8f`, SSAO 20/3.0.
- Kind albedos: Base #21291F, Lane #574229, Vent #381F14, RootNode #428C47, Heartwood #4DB842, Void #0B0D0A; `AmbientCompensation=1.0`.
- Contrast pins (GridContrastTests): lane-vs-base Δ ≥ 8/255; Lane R−Tile ≥ 0.20/G ≥ 0.09; VentR ∈ [0.18,0.26] & ≥1.5×Tile; Heartwood G/R ≥ 2.3, RootNode G/R ≥ 2.0; Void lum ≤ 0.5×Tile; TintAlpha ≥ 0.5.
- Band tints (`HudModel.SoilHues`, α 0.5, cached-band gate): #b0a18c/#6e7a30/#5c4a1e/#3e6b1f/#1e7a3c — bands 1/3/4 all green-leaning (6c flag).
- VIS-003 rig (consumed): warm amber bg (0.30,0.21,0.12), ambient (0.75,0.62,0.38) e1.0, AgX exp 1.0, warm fog 4e-5; Heartwood = amber anchor.
- MultiMesh pins: `UseColors` only while InstanceCount==0; instance colors ignored in Transform3D draws (jitter excluded); fat AABB (−64,−80,−64)/(1664,144,1152).
- Freeze: `_animTime` advances only in Combat; Tending freezes world motion; UI hover stays responsive (unscaled delta).
- Assets: style per art_prompts/15 + 19 (rot = purple-black patch w/ veins); import pins lossless/no-mipmaps/fix-alpha-border (AssetImportGuardTests).
