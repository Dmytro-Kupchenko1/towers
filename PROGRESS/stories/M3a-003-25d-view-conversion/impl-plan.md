---
story-key: M3a-003-25d-view-conversion
step: 3
subject: PROGRESS/stories/M3a-003-25d-view-conversion/story.md + PROGRESS/stories/M3a-003-25d-view-conversion/story-plan.md + PROGRESS/stories/M3a-003-25d-view-conversion/story-evaluation.md
subject-revision: 381be7a + 47291b2c + 40e714f2 + 0288623c
produced-at: 2026-12-24 15:20
---

# Implementation Plan: M3a-003-25d-view-conversion

**Cycle count: 6** (≥4 → step 5 split orchestrator mode).

**Lane:** full. Branch: `sdlc/M3a-003-25d-view-conversion`. Sim untouched throughout
(AC 10 `git diff --stat -- src/Bloomfall.Sim` must be empty at every cycle).

## Verified current state (checked against HEAD 381be7a before pinning)

- `src/Bloomfall.Game/project.godot:25–26` — both `renderer/rendering_method` and
  `renderer/rendering_method.mobile` = `gl_compatibility`.
- `Scenes/Boot.tscn` — bare `Node2D` root, uid `uid://c7a7f78tftdew`, script
  binding `ExtResource("1_boot")` → `res://Scenes/Boot.cs`.
- `Scenes/Boot.cs` — `Boot : Node2D`; `Camera2D` at (768, 512) (line 116) + zoom-fit
  hack in `_Process` (lines 165–175, deferred via `_fitPending` — M0-003 bug-3
  pattern); `_UnhandledInput` mouse branch:
  `ViewMath.TileFromWorld(GetGlobalMousePosition())` (line 324); `--scripted-loop`
  hook (lines 152–160, 232–273) plants (11,8) and logs `Bloomfall scripted loop —
  wave 2 active`; tick log line `Bloomfall sim tick — tick=N`.
- `View/ViewMath.cs` — pure static: `TileSizePx = 64`, `TileCenter` → Vector2
  ((x+0.5)·64, (y+0.5)·64), `TileFromWorld` floor(px/64), `EnemyRenderPosition`
  Vector2 with `t = clamp(progress + speed·TickClock.Dt·alpha, 0, 1)`.
- `View/GridRenderer.cs` — `GridFeatureLayout` pure class (line 15) + `GridRenderer
  : Node2D` with `_Draw` colored rects (Tile/Lane/Vent/RootNode/Heartwood colors).
- `View/ViewSyncNode.cs` — `Node2D` wrapper over pure `ViewSync` core; creates
  `EnemyViewNode`/`OrganismViewNode`/`CorpsePileViewNode`/`ProjectileViewNode`
  (all `Node2D`, `_Draw`-based; organism/enemy nodes already draw the 96×96 sprite
  bottom-center via `DrawTexture(tex, (-48, -96))` with guarded `SpriteTextures.Get`
  + placeholder fallback). `ViewSync.cs`/`ViewPool.cs` pure cores; `EnemyView.Node`
  etc. typed `Node2D?` (null headless).
- `View/SoilTintView.cs` (Node2D, band-cached full-map tint quad, `HudModel.SoilTintFor`),
  `View/RotTileView.cs` (Node2D, `RotDecalLayout.Projection` decals) — M3a-002.
- `View/SpriteRegistry.cs`/`SpriteTextures.cs` — pure path math + guarded
  `ResourceLoader.Exists/Load` (null on miss). Sprites present:
  `res/sprites/frames/{bulb_s0,stalk_s0,maw_s0}.png`,
  `res/sprites/enemies/{cinderling,husk}.png`.
- `Ui/Hud.cs` — `Hud : CanvasLayer` (screen-space; layering over a 3D world needs no
  change); `Scenes/DreamModal.cs` — bare `Control` scene.
- `data/maps/heartwood.json` — grid 24×16; heartwood (12,8); vents (12,0), (23,8);
  root nodes ring: (11,7),(12,7),(13,7),(11,8),(13,8),(11,9),(12,9),(13,9);
  lane_north (12,1)→(12,6); lane_east (22,8)→(14,8). No lane/root/vent/heartwood
  overlaps in the golden map.
- Tests: `ViewMathTests.cs` pins (800, 129.6) interpolation (lines 41–55) and
  Vector2 mapping; `ClickToPlantTests.cs` pins the world-px click→plant chain;
  `SceneBindingTests.cs` parses tscn/cs as text (allowlist already contains
  `Node3D`); `ViewSyncTests`/`ViewSyncEntityTests` pin the pure `ViewSync` core
  (Vector2 `RenderPosition` + `ViewMath.EnemyRenderPosition`); `ViewPoolTests`,
  `SpriteRegistryTests`, `SoilTintTests`, `RotDecalTests`, `HudSnapshotTests`,
  `HudLabelTests`, `HudModelTests`, `BandMarkerTests`, `OverlayHudTests`,
  `ToolBeltHudTests`, `WavePreviewHudTests`, `InputMapperTests`,
  `GridFeatureLayoutTests`, `TestProjectSmokeTests` — all pure/no scene tree.
- `.github/workflows/ci.yml` godot-boot: ubuntu-latest, Debug build, 15 s boot /
  60 s scripted-loop wall-clock caps (exit 124 expected), `SCRIPT ERROR` grep,
  required log lines. Headless uses the dummy rasterizer (renderer-neutral — risk 1).

## Key design decisions pinned by this plan

1. **Pitch convention (resolves the D2 ambiguity):** "60° pitch" = 60° from
   vertical (nadir) → camera sits **30° above the horizon** → Godot
   `rotation_degrees = (-30, 0, 0)`, view direction (0, −sin30°, −cos30°) =
   (0, −0.5, −0.866). This matches the approved evaluation geometry: projected
   grid footprint = 1536 × (1024·sin30° = **512**) px (+ ~83 px sprite overhang),
   **width 1536 px binds** against the 1152×648 viewport (eval note 4).
2. **1 world unit = 1 legacy px (D3):** tile (x,y) → world (x·64+32, 0, y·64+32);
   96 px sprite cell = 96 world units; `Sprite3D.PixelsToUnits` stays 1.
3. **Bottom-center anchor (D3):** Sprite3D node at tile-center world position with
   `QuadOffset = (0, 48, 0)` (half cell up) → sprite occupies y ∈ [0, 96], centered
   on the tile. `BillboardMode = YBillboard`.
4. **Pure-core rule (M0-003):** every new math surface (3D mapping, ortho fit,
   world→screen, ray→tile) lives in zero-scene-tree `ViewMath`; Godot nodes are
   thin. `GetGlobalMousePosition()` is NOT used under Node3D (screen-px semantics
   unreliable); picking uses `GetViewport().GetMousePosition()` (screen px) + the
   pure `ViewMath.TileFromScreen` chain.
5. **Keep the Vector2 API:** `ViewMath.TileCenter`/`TileFromWorld`/
   `EnemyRenderPosition` (Vector2, tile-plane px) stay unchanged so
   `ViewSyncTests`/`ViewSyncEntityTests` (which pin `EnemyView.RenderPosition`
   Vector2 against `ViewMath.EnemyRenderPosition`) stay green byte-identical.
   New 3D API wraps it: `EnemyRenderPositionWorld(...) = WorldFromTilePx(...)`.
6. **Both renderer keys switch to `forward_plus`** (eval note 2 resolved by
   switching `renderer/rendering_method.mobile` too — no deliberate-choice
   ambiguity left for the knowledge entry).

## Criterion → test map

| AC | Test(s) / gate |
|----|----------------|
| 1 — §10 decisions in knowledge entry | Knowledge file exists at story completion (Cycle 6, steps 5/7); D1–D4 constants pinned by Cycle 1 (`TileSizePx`=64, `PitchDegrees`=60-from-vertical, `SpriteCellPx`=96) and Cycle 5 (project.godot forward_plus) |
| 2 — renderer forward_plus, headless boot no SCRIPT ERROR | `ProjectConfigTests.cs` (Cycle 5, text pin) + local headless boot gate (Cycle 5) |
| 3 — Boot Node3D, Camera3D framing, zoom hack removed, deferred fit | `SceneBindingTests.Boot_Tscn_Root_IsNode3D` + `ViewMathTests.OrthoFit_*` pins (Cycle 1/2) |
| 4 — MultiMesh ground, GridFeatureLayout unchanged, tint/rot ported | `GridMeshLayoutTests.cs` (new, Cycle 3); `GridFeatureLayoutTests`/`SoilTintTests`/`RotDecalTests` unchanged-green |
| 5 — billboard Sprite3D entities, guarded load, ViewSync/ViewPool preserved | `ViewNodeBindingTests.cs` (new, Cycle 4); `ViewSyncTests`/`ViewSyncEntityTests`/`ViewPoolTests`/`SpriteRegistryTests` unchanged-green; 5 real sprites via existing on-disk walk + AC 9 screenshot |
| 6 — ViewMath 3D mapping, interpolation re-pin, exact picking all 384 tiles | `ViewMathTests` 3D pins + 384-tile round-trip (Cycle 1); `ClickToPlantTests` screen-px chain (Cycle 2) |
| 7 — HUD/DreamModal layer over 3D world | `Hud*` suite (incl. `HudSnapshotTests.cs`, eval note 7), `BandMarker*`, `OverlayHud*`, `ToolBeltHud*`, `WavePreviewHud*` unchanged-green; layering verified in AC 9 screenshot (Cycle 6) |
| 8 — headless gates + CI godot-boot green with forward_plus | Local boot + `--scripted-loop` gates (Cycle 5); CI `godot-boot` job on the PR (Cycle 6) |
| 9 — GUI screenshot: 2.5D wave-1 march, Cinderlings as sprites, HUD readable | Manual GUI run (Cycle 6; also step 6b QA) |
| 10 — no regressions, no sim diff | `dotnet build BLOOMFALL.sln` + all three xunit suites + `git diff --stat -- src/Bloomfall.Sim` empty (Cycle 6) |

## TDD cycles

### Cycle 1: ViewMath 3D pure core (mapping, ortho fit, ray picking, interpolation re-pin)

- **Failing tests** — `tests/Bloomfall.Game.Tests/ViewMathTests.cs`, new tests
  (compile-red: the 3D API does not exist yet):
  1. `TileCenterWorld_IsXzPlaneOneUnitPerPixel` — `TileCenterWorld((0,0)) ==
     (32, 0, 32)`; `((12,8)) == (800, 0, 544)` (Heartwood); `((23,15)) ==
     (1504, 0, 992)`; `TileSizePx == 64` (D1) — XZ plane, y = 0, 1 unit = 1 px (D3).
  2. `EnemyRenderPositionWorld_Pinned3DExtrapolation` — the M0-003 interpolation
     pin re-computed in 3D, formula preserved: tile [12,1] → next [12,2],
     progress 0.5, speed 3.0, alpha 0.5 → t = clamp(0.5 + 3.0·(1/60)·0.5, 0, 1)
     ≈ 0.525 → expected **(800, 0, 129.6)** ±0.01 (z = 1.5·64 + 0.525·64 =
     96 + 33.6). Worklog gotcha 4: re-pin, do not delete.
  3. `OrthoFit_WidthBinds_At1152x648` — `FitCamera(1536, 1024, (1152, 648),
     margin 1.1)` → `Size == 475.2` ±0.01 (width term 1536·1.1/(2·1152/648) =
     475.2 beats height term 1024·sin30°·1.1/2 = 281.6 — width is the binding
     constraint, eval note 4); `CameraPosition == (768, 1000, 512 + 2000·cos30°
     ≈ 2244.05)` ±0.01 (grid center + CameraDistance·(0, sin30°, cos30°),
     CameraDistance = 2000); pitch 30° above horizon encoded.
  4. `OrthoFit_Resize_RecomputesSize` — viewport (800, 600) → `Size == 633.6`
     ±0.01 (1689.6/(2·4/3)); camera position unchanged; `ViewportSize` carried
     on the fit.
  5. `TileFromScreen_AllTiles_RoundTrip` — for **all 384 tiles** of the golden
     24×16 grid at the (1152, 648) fit: `TileFromScreen(WorldToScreen(
     TileCenterWorld(t)), fit) == t`; explicit corner/edge spot checks:
     (0,0), (23,0), (0,15), (23,15), vent_north (12,0), vent_east (23,8),
     heartwood (12,8); plus sub-tile exactness: world point
     `TileCenterWorld(t) + (±30, 0, ±30)` (still inside the 64 px tile, half = 32)
     projects/unprojects back to `t` for every tile.
  6. `TileFromRay_PlaneIntersection_AndParallelSentinel` — straight-down ray
     origin (800, 100, 96), dir (0, −1, 0) → tile (12, 1); an oblique ray
     (e.g. origin (768, 1000, 2244.05), dir (0, −0.5, −0.866) → hits grid center
     → tile (12, 8)); parallel ray (dir.Y == 0) → sentinel `Vec2i(-99999, -99999)`.
  7. `SpriteCellConvention_Pinned` — `ViewMath.SpriteCellPx == 96` (D3/M1-004);
     bottom-center anchor offset `(0, 48, 0)` (half cell) exposed as a pure
     constant/helper the view nodes consume.
- **Minimal implementation** — `src/Bloomfall.Game/View/ViewMath.cs` (pure, zero
  scene tree):
  - Constants: `PitchDegreesFromVertical = 60f` (elevation = 30° above horizon;
    Godot `rotation_degrees.X = -30`), `CameraDistance = 2000f`, `SpriteCellPx = 96`,
    `FitMargin = 1.1f`.
  - `TileCenterWorld(Vec2i) → Vector3((x+0.5)·64, 0, (y+0.5)·64)`;
    `WorldFromTilePx(Vector2 tilePx) → Vector3(tilePx.X, 0, tilePx.Y)`.
  - `EnemyRenderPositionWorld(tile, nextTile, progress, speed, alpha) →
    WorldFromTilePx(EnemyRenderPosition(...))` — existing Vector2 formula
    `TileCenter + dir × clamp(Progress + speed·Dt·Alpha, 0, 1)` untouched.
  - `sealed record OrthoFit(float Size, Vector3 CameraPosition, Vector2 ViewportSize)`;
    `FitCamera(int gridWidthPx, int gridHeightPx, Vector2 viewportPx, float margin
    = FitMargin)`: projected grid height = gridHeightPx·sin(90° − pitch) =
    1024·sin30° = 512; `Size = max(gridWidthPx·margin/(2·aspect),
    projectedHeight·margin/2)`; `CameraPosition = (gridWidthPx/2,
    CameraDistance·sin(elev), gridHeightPx/2 + CameraDistance·cos(elev))`.
  - `WorldToScreen(Vector3 world, OrthoFit fit) → Vector2` — yaw-0 camera basis:
    right = (1,0,0), up = (0, cos elev, −sin elev), forward = (0, −sin elev,
    −cos elev); ndc from screen px (y down); `screenX = vw/2 + (v·right)/(Size·
    aspect)·vw/2`, `screenY = vh/2 − (v·up)/Size·vh/2`, v = world − CameraPosition.
  - `TileFromScreen(Vector2 screenPx, OrthoFit fit) → Vec2i` — ortho unprojection:
    ndcX = 2·sx/vw − 1, ndcY = 1 − 2·sy/vh; ray origin = CameraPosition +
    right·(ndcX·Size·aspect) + up·(ndcY·Size), dir = forward; delegate to
    `TileFromRay`.
  - `TileFromRay(Vector3 origin, Vector3 dir) → Vec2i` — t = −origin.Y/dir.Y;
    hit = origin + t·dir; `Vec2i(floor(hit.X/64), floor(hit.Z/64))`; guard
    `|dir.Y| < 1e-6` → sentinel.
  - Existing `TileCenter`/`TileFromWorld`/`EnemyRenderPosition`/`TileSizePx`
    unchanged (keeps ViewSync/ViewSyncEntity/ClickToPlant Vector2 pins green).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter
  FullyQualifiedName~ViewMathTests` — RED (compile: 3D API missing) → GREEN; then
  `dotnet test tests/Bloomfall.Game.Tests` full suite green (no other test touched).

### Cycle 2: Boot Node3D + Camera3D deferred fit + screen-px picking chain

- **Failing tests:**
  - `tests/Bloomfall.Game.Tests/SceneBindingTests.cs` — new
    `Boot_Tscn_Root_IsNode3D`: Boot.tscn contains `[node name="Boot" type="Node3D"]`
    (text parse, no Godot instantiation); `Boot.cs` declares `partial class Boot :
    Node3D` (allowlist already contains Node3D — existing
    `EveryBoundCs_DeclaresPartialNodeBaseClass` stays green). Existing golden
    binding test (`Boot_Tscn_Pins_CurrentGoldenBinding`) unchanged — script binding
    + uid survive the root-type swap.
  - `tests/Bloomfall.Game.Tests/ClickToPlantTests.cs` — picking-chain update to the
    new screen-px path (golden fit: 24×16 grid, viewport (1152, 648)):
    - `ClickScreenPx_RootNode_PlantsBulbWithThorn` — screenPx = `ViewMath.
      WorldToScreen(ViewMath.TileCenterWorld((11,8)), fit)` → `TileFromScreen` ==
      (11,8) → `PlantOrganism(bulb, thorn)` ok; single organism at (11,8); sap 80
      (120 − 40). Same sim assertions as today.
    - `ClickScreenPx_OffRootNode_RejectsWithDetail` — screen px of tile (10,8)
      center → `TileFromScreen` == (10,8) → NotRootNode rejection.
    - `ClickScreenPx_OccupiedTile_RejectsWithDetail` — plant (13,8) twice →
      Occupied rejection with detail.
- **Minimal implementation:**
  - `src/Bloomfall.Game/Scenes/Boot.tscn` — root `[node name="Boot" type="Node3D"]`;
    keep uid `uid://c7a7f78tftdew` + `[ext_resource type="Script" path="res://Scenes/Boot.cs" id="1_boot"]`
    (M0-003 bug 2: diff tscn against git after any editor save).
  - `src/Bloomfall.Game/Scenes/Boot.cs` — `Boot : Node3D`; remove the `Camera2D`
    field/creation (line 116) and the zoom-fit `_Process` block (lines 165–175);
    add `Camera3D` built in `_Ready` (`Projection = Orthogonal`,
    `RotationDegrees = (-30, 0, 0)` from the pitch constant, `Size`/`Position` set
    by the deferred fit); keep the `_fitPending` deferred pattern (M0-003 bug 3):
    first `_Process` with non-zero viewport → `_fit = ViewMath.FitCamera(Width·64,
    Height·64, viewportSize)`, then set camera Size/Position; store `_fit` for
    picking. `_UnhandledInput` mouse branch: `Vec2i tile = ViewMath.TileFromScreen(
    GetViewport().GetMousePosition(), _fit)` (screen px + pure unprojection — not
    `GetGlobalMousePosition`). Everything else untouched: scripted-loop hook,
    mapper, HUD wiring, tick log, DreamModal/Hud children (CanvasLayer/Control
    attach fine under Node3D).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter
  "FullyQualifiedName~SceneBindingTests|FullyQualifiedName~ClickToPlantTests"` —
  RED (root still Node2D; screen-chain API absent) → GREEN; full suite green;
  `dotnet build BLOOMFALL.sln`.

### Cycle 3: Ground — GridMeshLayout pure core + MultiMeshInstance3D + tint/rot 3D port

- **Failing tests** — new `tests/Bloomfall.Game.Tests/GridMeshLayoutTests.cs`
  (compile-red: `GridMeshLayout` does not exist):
  - `Build_Produces384Cells_RowMajor` — golden heartwood layout → 384 cells,
    index = y·24 + x.
  - `FeatureKinds_GoldenPins` — Lane: (12,1), (12,6), (22,8), (14,8); Vent: (12,0),
    (23,8); RootNode: all 8 ring tiles (11,7),(12,7),(13,7),(11,8),(13,8),(11,9),
    (12,9),(13,9); Heartwood: (12,8); Base: (0,0).
  - `KindCounts_GoldenMap` — Base 358, Lane 15 (6 + 9), Vent 2, RootNode 8,
    Heartwood 1 (sums to 384).
  - `KindPrecedence_HeartwoodVentRootLaneBase` — synthetic `GridFeatureLayout`
    with an overlapping tile resolves Heartwood > Vent > RootNode > Lane > Base
    (golden map has no overlaps; precedence is defensive).
  - `GridRenderer_PinsNode3DMultiMesh` — source-text pin (SceneBindingTests
    pattern, no Godot instantiation) on `src/Bloomfall.Game/View/GridRenderer.cs`:
    declares `partial class GridRenderer : Node3D`, contains `MultiMeshInstance3D`,
    has no `_Draw` override.
  - Unchanged-green in the same run: `GridFeatureLayoutTests`, `SoilTintTests`,
    `RotDecalTests` (pure cores `GridFeatureLayout`/`HudModel`/`RotDecalLayout`
    untouched).
- **Minimal implementation:**
  - `src/Bloomfall.Game/View/GridRenderer.cs` — add pure `GridMeshLayout`:
    `enum TileFeatureKind { Base, Lane, Vent, RootNode, Heartwood }`,
    `record GridMeshCell(Vec2i Tile, TileFeatureKind Kind)`,
    `static IReadOnlyList<GridMeshCell> Build(GridFeatureLayout layout)` —
    row-major, precedence applied. `GridRenderer` → `Node3D`: `Setup` builds one
    `MultiMeshInstance3D` (384 instances, per-instance color from the existing
    Tile/Lane/Vent/RootNode/Heartwood constants, transform = `TileCenterWorld`
    at y = 0; feature markers distinguishable via color + a raised second layer
    or per-instance scale — implementer's choice, pinned only by the kind counts
    above); remove `_Draw` rects. Static — no per-frame rebuild.
  - `src/Bloomfall.Game/View/SoilTintView.cs` → `Node3D`: one large translucent
    quad (MeshInstance3D + QuadMesh 1536×1024 on XZ, y-offset above the ground
    MultiMesh, unshaded material) tinted via `HudModel.SoilTintFor` — band-cache
    redraw gate (AC 5 of M3a-002) preserved; `HudModel` untouched.
  - `src/Bloomfall.Game/View/RotTileView.cs` → `Node3D`: per-distinct-rot-tile
    quads via `RotDecalLayout.Projection` (untouched), y-offset above the tint.
  - `Scenes/Boot.cs` — child wiring order unchanged (ground → tint → rot →
    entities → HUD).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter
  "FullyQualifiedName~GridMeshLayoutTests|FullyQualifiedName~GridFeatureLayout|FullyQualifiedName~SoilTint|FullyQualifiedName~RotDecal"` —
  RED (compile) → GREEN; full suite green; `dotnet build BLOOMFALL.sln`.

### Cycle 4: Entity views — Node3D + YBillboard Sprite3D (D3)

- **Failing tests** — new `tests/Bloomfall.Game.Tests/ViewNodeBindingTests.cs`
  (source-text pins, SceneBindingTests pattern; compile-green but assertions red —
  views are still Node2D `_Draw`):
  - `ViewSyncNode_IsNode3D` — `ViewSyncNode.cs` declares `partial class
    ViewSyncNode : Node3D`.
  - `EnemyViewNode_YBillboardSprite3D` — `EnemyViewNode : Node3D`, constructs
    `Sprite3D` with `BillboardMode.YBillboard`, texture from `SpriteTextures.Get(
    "enemy", SpriteKey, 0)`, placeholder fallback when texture is null.
  - `OrganismViewNode_YBillboardSprite3D` — same shape with `SpriteTextures.Get(
    "frame", FrameId, GrowthStage)`.
  - `CorpsePileViewNode_Node3D_MembersScaledPlaceholder` — `: Node3D`, members
    scaling preserved (cap 2.0, `0.6 + 0.25·Members`), placeholder mesh (no pile
    sprite cut in M1 — M3a-005 boundary).
  - `ProjectileViewNode_Node3D_Placeholder` — `: Node3D` + placeholder mesh.
  - `Sprite3D_BottomCenterAnchor_Pinned` — entity view nodes anchor at
    `TileCenterWorld` with the `QuadOffset (0, 48, 0)` half-cell offset (96 px
    cell bottom-center, D3) and `PixelsToUnits` left at 1 (1 unit = 1 px).
  - Unchanged-green in the same run: `ViewSyncTests`, `ViewSyncEntityTests`,
    `ViewPoolTests`, `SpriteRegistryTests` (pure cores untouched; `EnemyView.Node`
    type swap Node2D→Node3D is wrapper-level — no test touches `.Node`).
- **Minimal implementation:**
  - `src/Bloomfall.Game/View/ViewSyncNode.cs` — `Node2D` → `Node3D`; node
    creation/position sets: enemies `Position = ViewMath.WorldFromTilePx(view.
    RenderPosition)` (RenderPosition stays Vector2 tile-plane px — pure core and
    its tests untouched); organisms/piles `ViewMath.TileCenterWorld(tile)`;
    projectiles: same Travelled math in Vector3 (`from = TileCenterWorld(origin)`,
    `to` = target enemy world position, px distance).
  - `EnemyViewNode`/`OrganismViewNode` — `Node3D` + child `Sprite3D`
    (`BillboardMode.YBillboard`, `QuadOffset = (0, 48, 0)`, texture via the
    existing guarded `SpriteTextures.Get`; null → placeholder `MeshInstance3D`
    quad with the current fallback colors, unshaded — M0-003 bug-1 invisible-view
    trap: the placeholder must draw).
  - `CorpsePileViewNode`/`ProjectileViewNode` — `Node3D` + placeholder
    `MeshInstance3D` (mound scaled by Members as today; 8 px projectile dot).
  - `EnemyView.cs`/`OrganismView.cs`/`CorpsePileView.cs`/`ProjectileView.cs` —
    `Node2D? Node` → `Node3D? Node` (only field-type change; pooling/passthrough
    untouched).
  - `SpriteRegistry.cs`/`SpriteTextures.cs` untouched — guarded load already
    accepts real sprites (the 5 committed PNGs); M3a-005 needs no view changes.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter
  "FullyQualifiedName~ViewNodeBinding|FullyQualifiedName~ViewSync|FullyQualifiedName~ViewPool|FullyQualifiedName~SpriteRegistry"` —
  RED → GREEN; full suite green; `dotnet build BLOOMFALL.sln`.

### Cycle 5: Renderer switch + local headless gates (AC 2, AC 8 local half)

- **Failing tests** — new `tests/Bloomfall.Game.Tests/ProjectConfigTests.cs`
  (text pin on `src/Bloomfall.Game/project.godot`, red):
  - `Renderer_IsForwardPlus` — file contains
    `renderer/rendering_method="forward_plus"` AND
    `renderer/rendering_method.mobile="forward_plus"` (both keys switched — eval
    note 2; no deliberate-choice ambiguity).
  - `Renderer_NoGlCompatibilityLeft` — no `gl_compatibility` remains.
- **Minimal implementation:** `src/Bloomfall.Game/project.godot` lines 25–26 →
  `forward_plus` (both keys). No C# change expected.
- **Then run the local gates (no new code — AC 8 confirmation, risk 1):**
  1. `dotnet run --project tools/SyncData` (runtime data path `res://res/data`).
  2. `dotnet build BLOOMFALL.sln`.
  3. Headless boot (macOS: no `timeout`; background-kill cap):
     `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . & pid=$!; sleep 5; kill $pid`
     — expect `Bloomfall boot` + `Bloomfall sim tick` lines, no `SCRIPT ERROR`.
  4. Scripted loop: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop`
     (wall-clock cap like CI) — expect `Bloomfall scripted loop — wave 2 active`,
     no FAILED terminal.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter
  FullyQualifiedName~ProjectConfigTests` — RED → GREEN; full suite green; both
  local headless gates pass (forward_plus under the local dummy rasterizer = the
  CI-neutrality confirmation; fallback below).

### Cycle 6: Full regression, CI gate, evidence, knowledge entry (AC 1/7/9/10)

No new xunit tests — regression/evidence cycle; RED = any failing gate or missing
evidence.

- `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`;
  `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Tool.Tests`
  — all green (AC 10).
- `git diff --stat -- src/Bloomfall.Sim` — **empty** (AC 10; re-check at every
  cycle, not just here).
- Push `sdlc/M3a-003-25d-view-conversion` → CI `godot-boot` job (both headless
  steps) green with forward_plus on ubuntu-latest (AC 8; dummy rasterizer — if it
  fails, apply the fallback below and re-run).
- **GUI screenshot (AC 9 + AC 7 layering):** stale-assembly checklist first —
  SyncData → `dotnet build` → restart/reload the Godot editor (or Build → Reload
  Current Project) → run without `--headless`. Capture the Heartwood wave-1 march:
  grid visible through the 30°-above-horizon ortho camera, Cinderlings visible as
  billboard sprites (not invisible nodes), HUD readable over the 3D world,
  DreamModal attaches if a dream is pending. Evidence under the story dir /
  `PROGRESS/shared/`. GUI clicks if needed: CoreGraphics JXA injection, not
  AppleScript (M1-004 knowledge). Diff `Boot.tscn` against git after any editor
  save (M0-003 bug 2).
- **AC 1 knowledge entry:** write
  `PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md` recording D1–D4 +
  the pinned conventions: pitch 60° from vertical = 30° above horizon (rotation
  X = −30), ortho fit constants (CameraDistance 2000, margin 1.1, width-binding at
  1152×648), 1 unit = 1 px, 96 px cell bottom-center (QuadOffset (0,48,0)), both
  renderer keys forward_plus. Lands at story completion (steps 5/7, eval note 6).

## Branch

`sdlc/M3a-003-25d-view-conversion` (off main @ 381be7a).

## Out of scope for this task

- Sprite production/coverage completion (M3a-005) — placeholders kept where
  sprites are missing; the pipeline accepts real sprites with no view changes.
- Soil-tint/HUD logic redesign (M3a-002 logic ports as-is; boundary pins
  0.39→×1.25 / 0.40→×1.5 and the 90 s rot threshold untouched, no re-tuning).
- Audio (§12 AudioDirector, M7), The Crown z-axis grid (post-MVP), production tile
  art (placeholder colors kept), Godot editor scene-authoring beyond the Boot.tscn
  root swap, sim changes of any kind.

## Risks / fallbacks

1. **forward_plus headless neutrality (risk 1):** local dummy-rasterizer gates in
   Cycle 5 confirm; CI godot-boot confirms in Cycle 6. Fallback: `mobile` renderer
   with D4 amended in the knowledge entry (both keys stay consistent).
2. **Pitch-convention ambiguity:** pinned in Cycle 1 — 60° from vertical (matches
   the approved eval geometry: 1536×512 projected, width binds). If GUI framing
   looks wrong, tune the margin/fit constants (pure, re-pinnable), not the
   convention.
3. **Editor strips tscn script bindings (M0-003 bug 2):** SceneBindingTests golden
   pin + `Boot.tscn` diff after every editor save; boot log line is the canary.
4. **Invisible-view trap (M0-003 bug 1):** Sprite3D with missing texture renders
   nothing — placeholder-mesh fallbacks stay; the AC 9 screenshot is the evidence.
5. **Sprite3D anchor/billboard quirks** (QuadOffset sign, PixelsToUnits,
   BillboardMode enum values): pinned by ViewNodeBindingTests text pins + the GUI
   screenshot; correct within Cycle 4.
6. **`GetGlobalMousePosition` unreliable under Node3D:** picking uses
   `GetViewport().GetMousePosition()` + pure `ViewMath.TileFromScreen` (testable
   headlessly for all 384 tiles).
7. **Stale assemblies:** SyncData → build → editor restart/reload checklist
   enforced before every Godot run (AGENTS.md AC 3).
8. **Z-fighting on the 3D ground:** tint quad and rot decals get explicit y-offsets
   above the ground MultiMesh (ground y=0, tint +ε, rot +2ε); draw order by
   AddChild order preserved.