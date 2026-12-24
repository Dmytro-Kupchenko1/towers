---
story-key: M3a-003-25d-view-conversion
step: 1
subject: PROGRESS/stories/M3a-003-25d-view-conversion/story.md
subject-revision: 381be7a + 414ef2a9
produced-at: 2026-12-24 15:02
---

# Story Plan: M3a-003-25d-view-conversion

## Restated story

Convert the Heartwood presentation from the current flat top-down Node2D view
(`GridRenderer._Draw` colored rects, `Camera2D` with a zoom-fit hack,
`gl_compatibility` renderer) to the 2.5D presentation specified in the ARCHITECTURE
header and §4.1: a 3D scene framed by an angled orthographic-ish `Camera3D`, the
24×16 tile grid rendered as meshes/`MultiMesh`, and entities rendered as billboarded
sprites anchored to tile centers. This story also answers ARCHITECTURE §10 Open
Questions #1 (tile resolution & camera pitch) and #2 (sprite format), records the
decisions in `PROGRESS/knowledge/`, and switches `project.godot` off
`gl_compatibility`. The simulation is untouched — pure view-layer change; the
determinism contract is unaffected.

## Acceptance criteria

1. **§10 decisions recorded** in a new `PROGRESS/knowledge/` entry (lands at story
   completion; drafted here, appended by the implement/review step) covering all four
   decisions: **(D1)** tile footprint stays **64 px** (`ViewMath.TileSizePx` unchanged
   — preserves the M0-003 interpolation pin and the M1-004 96×96 sprite-cell
   convention); **(D2)** camera = **orthographic `Camera3D`, 60° pitch / 0° yaw**,
   ortho size fit-to-viewport computed on the first `_Process` frame (M0-003 bug-3
   deferred-fit pattern), replacing the Camera2D zoom hack; **(D3)** sprite format =
   **billboarded `Sprite3D` (YBillboard)**, 96×96 cells, bottom-center anchored at the
   tile center, 1 world unit = 1 legacy px; **(D4)** renderer = **`forward_plus`**
   (desktop target; §4.1 GPUParticles/decals available; headless CI is renderer-neutral
   — dummy rasterizer — verified by the boot gate). Rationale cites ARCH header + §4.1
   and GDD §12 (painterly warm-amber vs ash-gray; no camera mandate — 2.5D is an ARCH
   decision).
2. **Renderer switched:** `project.godot` `renderer/rendering_method` = `forward_plus`
   (no longer `gl_compatibility`); project boots headless with no `SCRIPT ERROR`.
3. **Boot is a 3D scene:** `Boot.tscn` root becomes `Node3D` (and `Boot.cs` matches);
   `Camera2D` and its `_Process` zoom-fit code removed; an orthographic `Camera3D` at
   the D2 angle frames the **full 24×16 grid** (projected grid bounds fit inside the
   viewport with margin; fit recomputed on resize, deferred past `_Ready`).
4. **Tile ground is mesh:** tiles render via `MultiMeshInstance3D` (single MultiMesh,
   per-instance color or UV distinguishing lane / vent / root-node / heartwood);
   `GridFeatureLayout` stays the pure, tested core — `GridFeatureLayoutTests` unchanged
   and green. Soil tint (M3a-002) and rot decals (M3a-002) port to the 3D ground
   (per-instance tint or overlay plane) preserving `HudModel`/`RotDecalLayout` pure
   cores and their boundary pins.
5. **Entities are billboarded sprites:** organisms, enemies, corpses, projectiles render
   as `Sprite3D` (D3 anchoring) through the existing `SpriteRegistry`/`SpriteTextures`
   guarded-load path (null on miss → placeholder quad, headless-safe). Existing assets
   (`res/sprites/frames/bulb_s0|stalk_s0|maw_s0`, `res/sprites/enemies/cinderling|husk`)
   load as real sprites; anything missing (M3a-005 scope) stays placeholder but the
   pipeline accepts real sprites with no view changes. `ViewSync`/`ViewPool` patterns
   preserved (pure cores untouched by the Node2D→Node3D swap).
6. **ViewMath updated for the 3D projection:** grid→world mapping becomes XZ-plane
   3D (tile (x,y) → world (x·64, 0, y·64)-style); interpolation formula
   `TileCenter + dir × clamp(Progress + speed·Dt·Alpha, 0, 1)` preserved with a
   recomputed, pinned 3D expected value; mouse→tile picking stays **exact** via
   ground-plane ray intersection (camera ray through mouse → intersect y=0 plane →
   floor to tile), with the plane-intersection math in pure zero-Godot `ViewMath`
   (testable headlessly). `ViewMathTests` + `ClickToPlantTests` updated/green for all
   24×16 tiles.
7. **HUD layers over the 3D world:** M3a-002 `Hud` (CanvasLayer) and DreamModal (Control)
   keep working unchanged over the Node3D world (CanvasLayer is screen-space);
   `HudLabelTests`/`HudModelTests`/`OverlayHudTests` green.
8. **Headless gates pass:** local `--headless` boot logs `Bloomfall sim tick`;
   `--scripted-loop` logs `Bloomfall scripted loop — wave 2 active` (M3a-001 gate);
   CI `godot-boot` job (both headless steps, no `SCRIPT ERROR`) green with
   `forward_plus`.
9. **Screenshot evidence:** a GUI run of the same Heartwood wave-1 march renders in
   2.5D — grid visible at the angled camera, Cinderlings visible as sprites (M0-003
   bug-1 lesson: a node that draws nothing is invisible; verify with pixels, not just
   logs), HUD readable over the world. Evidence stored under the story dir /
   `PROGRESS/shared/`.
10. **No regressions:** `dotnet build BLOOMFALL.sln` green; all three test suites green;
    `git diff` shows **no changes under `src/Bloomfall.Sim`** (sim untouched).

## Scope

**In:** `project.godot` renderer switch; Boot.tscn/Boot.cs Node2D→Node3D; Camera3D +
viewport-fit; GridRenderer → MultiMesh ground (feature distinction preserved);
entity views → billboarded Sprite3D; soil tint + rot decals ported to 3D; ViewMath 3D
mapping + exact ray→tile picking; HUD/DreamModal layering check; §10 Q1/Q2 decision +
knowledge entry; test-pin updates.

**Out:** sprite production/coverage completion (M3a-005); soil-tint/hud logic redesign
(M3a-002 logic ports as-is); audio (§12 AudioDirector, M7); The Crown z-axis grid
(post-MVP); Godot editor scene-authoring beyond the Boot.tscn root swap; sim changes of
any kind.

## Touchpoints

- `src/Bloomfall.Game/project.godot` — renderer method switch (D4).
- `src/Bloomfall.Game/Scenes/Boot.tscn` — root `Node2D` → `Node3D` (keep script binding + uid; M0-003 bug-2 lesson: diff tscn after any editor save).
- `src/Bloomfall.Game/Scenes/Boot.cs` — Node3D wiring: Camera3D + deferred ortho-fit, mouse ray→tile picking, HUD/DreamModal layering, `--scripted-loop` hook unchanged.
- `src/Bloomfall.Game/View/ViewMath.cs` — 3D grid→world mapping, ground-plane intersection, updated pins (pure).
- `src/Bloomfall.Game/View/GridRenderer.cs` — `_Draw` rects → `MultiMeshInstance3D`; `GridFeatureLayout` (pure, line 15) stays.
- `src/Bloomfall.Game/View/ViewSyncNode.cs`, `EnemyView.cs`, `OrganismView.cs`, `CorpsePileView.cs`, `ProjectileView.cs` — Node2D `_Draw` → Node3D/Sprite3D billboard views.
- `src/Bloomfall.Game/View/SoilTintView.cs`, `RotTileView.cs` (+ `RotDecalLayout.cs` pure) — port decals/tint to the 3D ground.
- `src/Bloomfall.Game/View/SpriteRegistry.cs`, `SpriteTextures.cs` — unchanged (res:// path math + guarded load already accept real sprites).
- `src/Bloomfall.Game/Ui/Hud.cs` — CanvasLayer unchanged; verify layering over 3D.
- `src/Bloomfall.Game/Scenes/DreamModal.cs` — untouched Control; verify it still attaches.
- `tests/Bloomfall.Game.Tests/` — `ViewMathTests.cs`, `ClickToPlantTests.cs`, `SceneBindingTests.cs` updates; `GridFeatureLayoutTests.cs`/`ViewSync*`/`Hud*` must stay green.
- `PROGRESS/knowledge/` — new decision entry (AC 1; appended at story completion, not by this step).
- Read-only refs: `data/` JSON (feature types, sprite stems), `assets/` concept sheets (D3 rationale), `.github/workflows/ci.yml` (godot-boot gates — expected unchanged).

## Dependencies & constraints

- **depends-on M1-004-wave-one-playable-loop: `state: done`** ✓ (production sprites cut: cinderling, husk, bulb_s0, stalk_s0, maw_s0 under `src/Bloomfall.Game/res/sprites/`). M3a-001 (scripted-loop gate) and M3a-002 (HUD CanvasLayer) also `done` ✓. Ordering is the orchestrator's job.
- **ARCH header + §4.1:** "Godot 4.x, 3D scene at an angled orthographic-ish camera (2.5D): flat tile grid rendered via `MultiMesh`/instanced quads with the painterly tile art; entities as billboard sprites or 3D cutouts"; `ViewSync` interpolation + pooled views; soil is the star visual; GPUParticles growth VFX.
- **ARCH §10 Q1/Q2** — resolved by AC 1 (D1–D4), recorded in knowledge.
- **GDD §12:** painterly, high-contrast; organisms warm/saturated, Ashen desaturated gray-ash + ember orange accent; "Growth is the star juice". Constrains the palette only — never mandates a camera.
- **ARCH §4.4:** `InputMapper` produces `GameCommand`s from cursor world pos — picking must feed the mapper the same tile semantics as today (M3a-001 knowledge: mapper is the zero-Godot seam; Boot is the only wiring).
- **Sim contracts (AGENTS.md):** determinism untouched (view-only); no Godot API in `Bloomfall.Sim`; numbers live in `data/` (tile px is a view constant, not game data).
- **Headless/xunit rule (M0-003):** Node2D/scene-tree code crashes headless xunit — all new math (projection, ray-plane intersect, fit sizing) goes in pure zero-Godot classes; Godot nodes stay thin, build-verified.
- **Data path:** runtime data is `res://res/data` — SyncData before any Godot run (M0-003).
- **Stale-assembly checklist:** SyncData → `dotnet build` → restart/reload editor → run (AGENTS.md AC 3).

## Risks & open questions

1. **forward_plus headless on CI (ubuntu-latest, no GPU):** headless Godot uses a dummy
   rasterizer so the renderer method should be CI-neutral, but this must be confirmed by
   the local headless smoke + scripted-loop before merging; fallback is `mobile`
   (same decision record, D4 amended) if forward_plus headless misbehaves.
2. **Ortho-fit geometry:** projected grid at 60° pitch is ~1536 × (1024·cos60° ≈ 512 +
   sprite overhang) px against a 1152×648 viewport — fit must handle both axes and
   resize; pin the fit math in pure ViewMath tests.
3. **Mouse picking through an ortho camera:** `GetGlobalMousePosition` is screen px;
   use camera ray unprojection + y=0 plane intersection. Keep the intersection math pure
   and pin it for corner/edge tiles (exactness AC 6).
4. **Editor tscn script-binding strip (M0-003 bug 2):** after any editor session, diff
   `Boot.tscn` against git; boot log line is the canary.
5. **Invisible-view trap (M0-003 bug 1):** Sprite3D with a missing texture renders
   nothing — the guarded-load placeholder-quad fallback must remain; GUI screenshot is
   the AC 9 evidence.
6. **Soil tint / rot decals port:** current Node2D tint overlay logic (M3a-002, boundary
   pins 0.39→×1.25 vs 0.40→×1.5) must survive the 3D conversion without re-tuning; keep
   `HudModel`/`RotDecalLayout` pure cores untouched.
7. **DreamModal attachment:** it's a bare Control scene; confirm it still works as a
   child of the Node3D boot (likely via a CanvasLayer) — untouched per scope, but
   verified in AC 7.
8. **Provenance nit:** dispatch passed story.md sha256-first-8 `414ef2a9`; recomputation
   at plan time yields `04c62166` (HEAD 381be7a matches). Dispatch value copied verbatim
   per supply rule; orchestrator should reconcile if it re-verifies.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Game.Tests` (xunit, headless, zero scene tree — M0-003 pattern).
- **Update:** `ViewMathTests.cs` — new 3D grid→world pins (recomputed interpolation
  expected value), ground-plane ray→tile intersection pins for all 24×16 tiles incl.
  corners/edges; `ClickToPlantTests.cs` — picking chain still resolves the same tiles;
  `SceneBindingTests.cs` — Boot root type now Node3D.
- **Keep green unchanged:** `GridFeatureLayoutTests.cs`, `ViewSyncTests.cs`,
  `ViewSyncEntityTests.cs`, `ViewPoolTests.cs`, `SpriteRegistryTests.cs`, all `Hud*`/
  `BandMarker*`/`SoilTint*`/`RotDecal*`/`OverlayHud*`/`ToolBeltHud*`/`WavePreviewHud*`
  tests (pure cores must not move).
- **No sim tests change** (sim untouched — AC 10 diff check).
- **Manual/headless:** SyncData → build → local `--headless` boot + `--scripted-loop`
  gates; GUI run + screenshot for AC 9 (stale-assembly checklist first).
