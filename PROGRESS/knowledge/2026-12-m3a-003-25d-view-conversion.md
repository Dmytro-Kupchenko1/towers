# Knowledge: M3a-003-25d-view-conversion

## 2026-12-24 — M3a-003-25d-view-conversion — 2.5D conversion decisions D1–D4 pinned
verified-on: 381be7a + branch sdlc/M3a-003-25d-view-conversion (cycles 1–6 work)
systems: game/view, game/scenes, game/ui, tests/game, project-config
The view layer converted from 2D Node2D/_Draw to a 2.5D Node3D stack without touching
`Bloomfall.Sim` (sim diff empty). Pinned decisions:
- **D1 tile footprint:** 64 px per tile (`ViewMath.TileSizePx`), 1 world unit = 1 legacy
  px. Tile centers are XZ-plane positions: `TileCenterWorld(tx, ty)` = (tx·64 + 32, 0,
  ty·64 + 32); `WorldFromTilePx` lifts the 2D tile-plane px formula to y = 0.
- **D2 camera:** orthographic `Camera3D`, pitch 60° **from vertical (nadir)** = camera
  30° above horizon → `RotationDegrees = (−30, 0, 0)` derived from
  `ViewMath.PitchDegreesFromVertical = 60` (`RotationDegrees.X = −(90 − 60)`). Ortho fit
  is deferred to the first `_Process` with a non-zero viewport (M0-003 bug 3 pattern):
  `ViewMath.FitCamera(gridWidthPx, gridHeightPx, viewportPx, margin = FitMargin = 1.1)`
  with `CameraDistance = 2000` → Size = max(w·margin/(2·aspect), h·sin(elev)·margin/2);
  width binds: **Size 475.2 @ 1152×648** (vs height-only 281.6), **633.6 @ 800×600**;
  CameraPosition = (w/2, D·sin30°, h/2 + D·cos30°) = (768, 1000, 2244.05) for the golden
  1536×1024 px grid. Godot's `Camera3D.Size` is the vertical half-extent — pinned in
  `ViewMathTests.OrthoFit_WidthBinds_At1152x648`.
- **D3 sprites:** `Sprite3D` children with `Billboard = BaseMaterial3D.BillboardModeEnum.FixedY`
  (== YBillboard), `PixelSize = ViewMath.SpriteCellPx = 96` (float, not Vector2I), child
  `Position = ViewMath.SpriteQuadOffset = (0, 48, 0)` for the bottom-center anchor at the
  tile center — GodotSharp 4.8 `Sprite3D` has **no `QuadOffset` property**; the anchor is
  the child offset. Entity views (enemies/organisms) are guarded `SpriteTextures.Get`
  with an unshaded `MeshInstance3D`/`QuadMesh` placeholder fallback (M0-003 bug-1 trap:
  placeholders must draw); corpse piles/projectiles are scaled placeholders
  (members scaling `MathF.Min(2f, 0.6f + 0.25f·Members)` preserved).
- **D4 renderer:** `project.godot` **both** keys `renderer/rendering_method` and
  `renderer/rendering_method.mobile` set to `forward_plus` (the mobile key was easy to
  miss — step 2 gotcha 2). forward_plus is renderer-neutral headless (dummy rasterizer):
  confirmed locally by the cycle-5 gates (headless boot + `--scripted-loop`); the CI
  `godot-boot` job runs on the step-7 PR (step 5 owns no commits).

## 2026-12-24 — M3a-003-25d-view-conversion — view-layer conversion mechanics and pins
verified-on: 381be7a + branch sdlc/M3a-003-25d-view-conversion (cycles 1–6 work)
systems: game/view, game/scenes, tests/game
- **Interpolation re-pin (M0-003 2D pin t=0.525 → (800, 129.6) px):** the 3D expected
  value is `(800, 0, 129.6)` — y = 0 because the tile plane is XZ; formula kept, not
  deleted (step 1 gotcha 4).
- **Picking chain:** `GetViewport().GetMousePosition()` (screen px) →
  `ViewMath.TileFromScreen(pos, fit)` → near-plane ray origin + `TileFromRay` plane
  intersection (`t = −origin.Y/dir.Y`, `floor(hit/64)`; `|dir.Y| < 1e-6` → sentinel
  `Vec2i(-99999, -99999)`). `GetGlobalMousePosition` is unreliable under Node3D — never
  use it for tile picking. Ray pins: (12,1) straight-down, (12,8) oblique from the
  pinned camera position.
- **Ground:** `GridMeshLayout` pure core (row-major index = y·Width + x, precedence
  Heartwood > Vent > RootNode > Lane > Base) + one `MultiMeshInstance3D` "GroundMesh"
  with **384 instances** (golden map: Base 358 / Lane 15 / Vent 2 / RootNode 8 /
  Heartwood 1), `MultiMesh.UseColors = true` (plural — `UseColor` is CS0117), property
  `MultiMeshInstance3D.Multimesh` (lowercase m), quad 64×64 flattened onto XZ via an
  explicit Basis Rx(−90°). Feature markers lifted 1 above ground and scaled
  (0.8/0.6/0.9); monotonic z-offsets ground 0 < markers 1 < soil tint 2 (`TintLift`) <
  rot decals 3 (`RotLift`) to avoid z-fighting (plan Risk 8). Soil tint / rot decals are
  `MeshInstance3D` quads at y = +2 / +3; the pure `HudModel`/`RotDecalLayout`/
  `GridFeatureLayout` cores were untouched.
- **GodotSharp 4.8 API notes:** `Sprite3D.Billboard` typed `BaseMaterial3D.BillboardModeEnum`
  (Disabled/Enabled/FixedY/Particles; FixedY == YBillboard), `Sprite3D.Axis` typed
  `Vector3.Axis`, `Sprite3D.PixelSize` is float; `GeometryInstance3D.MaterialOverride`
  typed `Material`; `BaseMaterial3D.ShadingModeEnum.Unshaded`, `TransparencyEnum.Alpha`,
  `CullModeEnum.Disabled` all exist; `Camera3D.ProjectionType.Orthogonal` is a nested
  enum; `MathF` has no `DegToRad` — use a `MathF.PI / 180f` const.
- **Scene binding:** `Boot.tscn` root swapped Node2D → Node3D (uid + script binding kept
  byte-identical); `Boot : Node3D`, `GridRenderer : Node3D` (no `_Draw` — CanvasItem-only),
  view records `Node3D? Node`. Child wiring order unchanged: ground → tint → rot →
  entities → HUD → DreamModal.
- **Suite counts at cycle 6:** Bloomfall.Game.Tests 102/102 (88 base + 7 ViewMath + 1
  SceneBinding + 5 GridMeshLayout + 6 ViewNodeBinding + 2 ProjectConfig, Click_* were
  name conversions), Bloomfall.Sim.Tests 284/284, Bloomfall.Tool.Tests 57/57.

## 2026-12-24 — M3a-003-25d-view-conversion — loop-1 (BUG-01) corrections to the pins above

verified-on: 381be7a + branch sdlc/M3a-003-25d-view-conversion (loop-1 work, QA re-verified)
systems: game/view, game/scenes, tests/game
The cycle-6 sections above predate the QA FAIL re-dispatch (bugs/BUG-01.md, MAJOR);
these facts supersede them:
- **D2 ortho `size` convention (BUG-01 root cause):** Godot 4.8 `Camera3D` orthographic
  `size` is the **FULL** viewport height in world units, not half. `ViewMath.FitCamera`
  → `Size = max(gridW·margin/aspect, projectedH·margin)` (full-height): golden fit
  **Size 950.4 @ 1152×648** (width term 1536·1.1/(16/9) beats height term 512·1.1 = 563.2),
  **1267.2 @ 800×600**, tall-grid discriminator `FitCamera(800,4000)` == 2200. Camera
  position unchanged (768, 1000, 2244.05); screen mapping numbers unchanged (pitch
  43.636/21.818 px per tile). The old half-height math rendered at 2× the pick pitch
  (648/475.2 = 1.3635 px/unit vs 0.6818), pushed tile (0,0) off-screen at (−461,−23)
  and both vents off-screen. `WorldToScreen`/`TileFromScreen` use explicit half-extents
  `halfW = Size·aspect/2`, `halfH = Size/2`. Pin: `OrthoFit_FullHeightSemantics_GodotConvention`.
- **D3 PixelSize:** `Sprite3D.PixelSize` is WORLD UNITS PER TEXEL, not the cell pixel
  count — `PixelSize = ViewMath.SpriteCellPx / (float)texture.GetSize().X` (= 1 for a
  96 px texture). Setting `PixelSize = 96` made each 96×96 sprite a 9216-unit blob
  (cycle-6 root cause of the screen-filling gray blob that hid the north map half).
- **Ground mesh shape:** one `MultiMeshInstance3D` **per feature kind** (`Ground_Base`
  358 / `Ground_Lane` 15 / `Ground_Vent` 2 / `Ground_RootNode` 8 / `Ground_Heartwood` 1),
  kind color baked into a **lit** `StandardMaterial3D` albedo × `AmbientCompensation = 1.5`
  (α pinned 1). Godot 4.8 traps: `TransformFormat` defaults to Transform2D; `UseColors`
  only while `InstanceCount == 0`; instance colors ignored in Transform3D draw; Unshaded
  `MaterialOverride` on a MultiMeshInstance3D draws NOTHING. Flat instances need a fat
  custom AABB (y-thickness 128) or the pitched ortho frustum culls them mid-map;
  camera `Near = 1`, `Far = 6000` in Boot.
- **Lighting (BUG-01 part 2):** before loop 1 NO WorldEnvironment existed anywhere, so
  the lit Ground_Base albedo rendered pixel-identical to the engine default clear color.
  `Boot._Ready` now builds a programmatic `WorldEnvironment` — `BackgroundMode =
  BGMode.Color`, `BackgroundColor = (0.04, 0.05, 0.09)` (dark night ≈ (10,13,23)),
  `AmbientLightSource = AmbientSource.Color`, `AmbientLightEnergy = 1.0`,
  `AmbientLightColor = (0.35,0.38,0.45)` — plus a straight-down `DirectionalLight3D`
  (energy **1.25**, tuned up from 1.0 for QA margin; view tuning, not a GDD pin).
  `SoilTintView.TintAlpha` **0.35 → 0.5** (QA measured lane-vs-base diff 6 < 8 at 0.35).
  Pins: `tests/Bloomfall.Game.Tests/GridContrastTests.cs` (4 text pins).
- **Suite counts at story completion:** Bloomfall.Game.Tests **107/107** (= 102 + 1
  FullHeightSemantics + 4 GridContrastTests), Sim 284/284, Tool 57/57.
