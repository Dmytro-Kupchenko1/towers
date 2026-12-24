# Brief: M3a-003-25d-view-conversion

## Story

Convert the flat top-down Node2D view (`GridRenderer._Draw` rects, `Camera2D` zoom
hack, `gl_compatibility`) to the ARCH-specified 2.5D presentation: 3D scene, angled
orthographic `Camera3D` over the 24×16 Heartwood grid, tiles as MultiMesh meshes,
entities as billboarded sprites. Also resolves ARCH §10 Open Questions #1/#2 and
records the decisions in `PROGRESS/knowledge/`. Pure view-layer work; sim untouched.
Full raw story: `PROGRESS/stories/M3a-003-25d-view-conversion/story.md`.

## Acceptance criteria

1. §10 decisions recorded in a knowledge entry (lands at story completion): D1 tile
   footprint stays 64 px; D2 orthographic Camera3D, 60° pitch / 0° yaw, ortho size
   fit-to-viewport deferred to first `_Process`; D3 sprites = YBillboard `Sprite3D`,
   96×96 cells, bottom-center anchored at tile center, 1 world unit = 1 legacy px;
   D4 renderer `forward_plus` (headless CI renderer-neutral).
2. `project.godot` renderer = `forward_plus`; headless boot with no `SCRIPT ERROR`.
3. Boot.tscn/Boot.cs root = Node3D; Camera2D + zoom hack removed; Camera3D frames the
   full 24×16 grid with margin; fit deferred past `_Ready` (M0-003 bug 3).
4. Tiles via `MultiMeshInstance3D` with lane/vent/root-node/heartwood distinction;
   `GridFeatureLayout` pure core unchanged (`GridFeatureLayoutTests` green); soil tint +
   rot decals ported to 3D preserving pure cores and boundary pins.
5. Entities render as billboarded Sprite3D via `SpriteRegistry`/`SpriteTextures`
   guarded load (null → placeholder quad); existing 5 sprites load real;
   `ViewSync`/`ViewPool` patterns preserved.
6. `ViewMath` 3D XZ mapping; interpolation formula preserved with recomputed pinned
   value; mouse→tile exact via camera ray → y=0 plane intersection, math pure in
   `ViewMath`; `ViewMathTests`/`ClickToPlantTests` green for all 384 tiles.
7. HUD (CanvasLayer) + DreamModal (Control) layer over the 3D world unchanged;
   `Hud*` tests green.
8. Local headless boot (`Bloomfall sim tick`) + `--scripted-loop` (`wave 2 active`)
   pass; CI `godot-boot` green with forward_plus.
9. GUI screenshot: same Heartwood wave-1 march in 2.5D, Cinderlings visible as
   sprites, HUD readable.
10. No regressions: build + all 3 test suites green; **no diff under `src/Bloomfall.Sim`**.

## GDD excerpts

- **§12 Style & Audio:** "Painterly, high-contrast. The tree and organisms are warm,
  saturated, almost too-alive; the Ashen is desaturated gray-ash with a single accent
  color (ember orange). Organisms visibly *breathe*… UI is grown, not drawn." VFX:
  "Growth is the star juice: everything sprouts, unfurls, wilts. Death animations turn
  enemies into visible compost piles." (§12 constrains palette/VFX only — it never
  mandates a camera; 2.5D is an ARCH decision.)
- **§15 top risk:** "*Fertility readability* → must be a giant visible soil-color
  meter, not a hidden number" — soil tint/rot decals must survive the 3D port.

## Architecture constraints

- **Header:** "Godot 4.x (.NET build), C#, **2.5D presentation over a 2D/2.5D grid
  simulation**, JSON/CSV data files."
- **§4.1 Scene & rendering:** "Godot 4.x, **3D scene at an angled orthographic-ish
  camera (2.5D): flat tile grid rendered via `MultiMesh`/instanced quads** with the
  painterly tile art; **entities as billboard sprites or 3D cutouts** from the
  `assets/` concept sheets." `ViewSync`: one node per sim entity, transform
  interpolated per frame; pooled views for projectiles/enemies/corpses. Soil is the
  star visual; corpse piles are visible mesh/sprite stacks. GPUParticles for growth
  VFX (spores, ash, ember-orange Feral veins).
- **§4.4 Input:** `InputMapper` produces `GameCommand`s (cursor world pos, tool
  select…) — picking must feed it the same tile semantics as today.
- **§10 Open Questions resolved here:** Q1 "Tile resolution & camera angle for 2.5D
  (e.g., 64px tiles at 60° pitch?)" → D1+D2. Q2 "billboard sprites vs. 3D cutouts vs.
  hand-drawn 2D-over-3D planes" → D3 (billboard Sprite3D; production sprites exist
  for bulb/stalk/maw/cinderling/husk; concept sheets in `assets/`).
- **Sim contracts (AGENTS.md):** determinism untouched; no Godot API in
  `Bloomfall.Sim`; numbers in `data/`; fixed 60 Hz tick; `RunState` serializable.

## Consistency notes

- **M0-003 view interpolation pin (must be recomputed, not deleted):** Tile=[12,1],
  Progress=0.5, Alpha=0.5, speed 3.0 → t=0.525 → (800, 129.6) px at 64 px/tile; the
  formula `TileCenter + dir × clamp(Progress + speed·Dt·Alpha, 0, 1)` stays, the 3D
  expected value is re-pinned in ViewMathTests.
- **Sprite cell convention (M1-004):** 96×96 transparent cell, 4 px pad, bottom-center
  anchored at tile center; tile size 64 px; sprites deliberately overhang upward.
  Stems: frames stage-suffixed (`bulb_s0`), enemies unsuffixed (`cinderling`).
- **Fertility bands (M3a-002):** `[min, max)` first-match-wins; boundary pins
  0.39→×1.25 vs 0.40→×1.5; rot threshold 90 s from `data/fertility.json`. Port, don't
  re-tune.
- No new CONSISTENCY_AUDIT contradictions relevant to this story.

## Knowledge

- **M0-003 godot-grid-view:** Node2D/scene-tree code crashes headless xunit — keep
  math in pure cores (`ViewMath`/`ViewPool`), Godot nodes thin/build-verified. Runtime
  data path `res://res/data` (SyncData first). Editor strips tscn script bindings —
  diff tscn after editor saves. Viewport size is zero in `_Ready` under the editor —
  defer camera fit to first `_Process`. A node with no draw output is invisible —
  verify views with GUI screenshots. Stale assemblies: restart/reload editor after
  build.
- **M1-004 wave-one-playable-loop:** sprites resolve as static `res://` paths via
  `SpriteRegistry.PathFor` (pure string math) + `SpriteTextures` guarded
  `ResourceLoader.Exists/Load` (null on miss → placeholder, headless-safe). Cut
  pipeline: `tools/sprite_cut/cut.py` (python3+Pillow), 96×96 normalized PNGs.
  Click chain: `_UnhandledInput` → `GetGlobalMousePosition` → `ViewMath.TileFromWorld`.
  GUI QA clicks need CoreGraphics JXA injection, not AppleScript.
- **M3a-001 playable-loop-input:** `InputMapper` is the zero-Godot input seam emitting
  `GameCommand*` records; `Boot.cs` is the only Godot wiring; frame order from
  `frames.json` array order. `--scripted-loop` gate: plant (11,8) → wave 1 → Ready →
  "wave 2 active" log line.
- **M3a-002 hud-fertility-soil:** all HUD formatting in zero-Godot `HudModel`; Godot
  classes (`Hud`, `SoilTintView`, `RotTileView`) are thin projections; cached-label
  pattern (update on value change only). Godot Controls don't auto-size from parent —
  set `Size` explicitly (BUG-01). Band resolution mirrors `Sim.FertilityBands`.
- **CI (`.github/workflows/ci.yml`):** `godot-boot` runs headless linux x86_64, builds
  Debug (assembly loaded from `.godot/mono/temp/bin/Debug/` regardless of config),
  wall-clock capped runs (15 s boot / 60 s scripted-loop, exit 124 expected), greps
  `SCRIPT ERROR` + required log lines. Headless uses a dummy rasterizer → renderer
  method should be CI-neutral (verify, risk 1).

## Touchpoints

- `src/Bloomfall.Game/project.godot` — renderer switch (D4).
- `src/Bloomfall.Game/Scenes/Boot.tscn` — root Node2D → Node3D (keep script binding/uid).
- `src/Bloomfall.Game/Scenes/Boot.cs` — Camera3D + deferred fit, ray→tile picking,
  HUD/DreamModal layering; scripted-loop hook unchanged.
- `src/Bloomfall.Game/View/ViewMath.cs` — 3D XZ mapping + plane intersection (pure).
- `src/Bloomfall.Game/View/GridRenderer.cs` — MultiMesh ground; `GridFeatureLayout`
  pure core stays (line 15).
- `src/Bloomfall.Game/View/ViewSyncNode.cs`, `EnemyView.cs`, `OrganismView.cs`,
  `CorpsePileView.cs`, `ProjectileView.cs` — Node2D → Node3D/Sprite3D billboard views.
- `src/Bloomfall.Game/View/SoilTintView.cs`, `RotTileView.cs` — 3D port (pure
  `RotDecalLayout`/`HudModel` cores untouched).
- `src/Bloomfall.Game/View/SpriteRegistry.cs`, `SpriteTextures.cs` — unchanged.
- `src/Bloomfall.Game/Ui/Hud.cs` (CanvasLayer), `Scenes/DreamModal.cs` (Control) —
  unchanged, layering verified.
- `tests/Bloomfall.Game.Tests/` — update `ViewMathTests`, `ClickToPlantTests`,
  `SceneBindingTests`; all others must stay green.
- `PROGRESS/knowledge/` — new decision entry (AC 1, appended at completion).
- Read-only: `data/` (feature types, sprite stems), `assets/` concept sheets,
  `.github/workflows/ci.yml` (expected unchanged).

## Verification commands

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Game.Tests
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Tool.Tests
dotnet run --project tools/SyncData        # before any Godot run
# local headless smoke (macOS: no `timeout`; background-kill cap):
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . &
pid=$!; sleep 5; kill $pid
# scripted-loop gate (must log "Bloomfall scripted loop — wave 2 active"):
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop
# GUI evidence run: SyncData → dotnet build → restart/reload Godot editor (stale-assembly
# checklist) → run without --headless; capture screenshot of the wave-1 march (AC 9).
# Sim-untouched check: git diff --stat -- src/Bloomfall.Sim  (must be empty)
```
