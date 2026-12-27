---
story-key: VIS-002-ground-tile-art
step: 3
subject: PROGRESS/stories/VIS-002-ground-tile-art/story.md + PROGRESS/stories/VIS-002-ground-tile-art/story-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/story-evaluation.md + PROGRESS/stories/VIS-002-ground-tile-art/ux-spec.md
subject-revision: 1972911 + f6022522 + c96a3ce4 + 77c4fd4d + af715995
produced-at: 2026-12-27 00:31
---

# Implementation Plan: VIS-002-ground-tile-art

## Approach summary

Six tests-first TDD cycles. The pure-core logic (variant assignment, band
separation math) lands as headless xunit tests in `tests/Bloomfall.Game.Tests`
(ViewMath/GridMeshLayout pattern — no Node3D instantiation); the Godot-side
work (textures, shader, MultiMesh wiring, tint blend mode, rot texture) is
text-pinned in the SceneBindingTests/GridContrastTests style plus build +
headless smoke verification. Existing `GridContrastTests` albedo consts stay
**unchanged** (textures are additive over them) so the BUG-02/04/06/07/08/09
pins stay green; the two deliberate re-pin paths (TintAlpha const, SoilHues
green cluster) are scheduled as contingencies inside their cycles, per AC 3's
explicit allowance.

**Variation mechanism (AC 2 — recorded choice):** tileable **128 px** textures
(one per ground kind) + a spatial shader with a `uv_offset` uniform; the pure
core assigns each tile to one of 4 variant buckets (quadrant offsets
(0,0)/(0.5,0)/(0,0.5)/(0.5,0.5) — wrap sampling keeps every window seamless);
`GridRenderer.Setup` builds one MultiMesh per kind×variant with a per-variant
material. Instance-color jitter excluded (M3a-007: ignored in Transform3D
draws). Markers (Vent/RootNode/Heartwood quads) get textures without variant
sets (few instances each: 2+8+1).

## Criterion → test map

| AC | Test(s) | Kind |
|---|---|---|
| AC 1 — textures shipped, tileable, guarded cache | `GroundTextureTests.GroundKinds_FilesExist_AllKinds`; `GroundTextures_Tileable_WrappedEdges` (pure-C# PNG decode, SpriteCutoutTests decoder pattern); `GroundTextures_MeanAlbedo_NearKindAnchor`; `SpriteRegistry_GroundPaths`; `AssetImportGuardTests` (auto-covers new `res/sprites/ground/*.png`) | file/decode pins + existing guard |
| AC 2 — textured MultiMeshes, per-tile variation, deterministic pure core | `GridVariantTests.VariantFor_Deterministic`, `_AllGoldenTilesInRange`, `_UsesAllVariants` (no stamp look), `_EdgeTilesIncluded`; `GridRendererTextureTests.GridRenderer_UsesGroundTextures`, `_GroupsByVariant`, `_ShaderUvOffsetPin`; existing `GridContrastTests` (AmbientCompensation ≤ 1.0, albedo consts) stay green | pure-core + text pins |
| AC 3 — tint preserves band readability | `GridContrastTests.SoilTint_TintAlpha_AtLeastHalf` stays green (const kept); `SoilTintViewTexturePins.SoilTint_MultiplyBlendMode`, `_CachedBandGateKept`; `BandSeparationTests.BandHues_MultiplySeparable` (pure pairwise hue/luminance separation of `HudModel.SoilHues`, bands 1/3/4 cluster) + lane-vs-base ≥ 8/255 multiply simulation; contingency re-pin of `SoilHues` + `SoilTintTests.Band1_Hue_NotEmberWarm_BUG07` same cycle if separation fails | pure math + text pins |
| AC 4 — textured rot decals | `RotTileViewTexturePins.RotTileView_UsesRotTexture_Guarded`, `_RotLiftThreeKept`; existing `RotDecalTests.Projection_OneDecalPerTile` stays green (no logic edits) | text pins + existing pure |
| AC 5 — pure core unchanged | `GridMeshLayoutTests` / `GridFeatureLayoutTests` green with zero edits to layout logic | existing suite |
| AC 6 — QA evidence (two fertility bands) | step 6b manual QA (screenshots → `PROGRESS/shared/VIS-002/evidence/`, stale-assembly checklist) — not a step-3 cycle | manual |
| AC 7 — build + both suites green | verification block of every cycle (`dotnet build BLOOMFALL.sln` + both test suites at finish) | build/test |

## TDD cycles

### Cycle 1: Ground texture assets + registry/guarded cache (AC 1)

- **Failing tests** (new `tests/Bloomfall.Game.Tests/GroundTextureTests.cs`;
  decoder reused from `SpriteCutoutTests` — pure-C# 8-bit RGBA non-interlaced
  PNG decode, no Godot, no PIL):
  - `GroundKinds_FilesExist_AllKinds` — `src/Bloomfall.Game/res/sprites/ground/`
    contains `base.png`, `lane.png`, `vent.png`, `rootnode.png`,
    `heartwood.png`, `rot_patch.png`, each with a sibling `.import`.
  - `GroundTextures_Tileable_WrappedEdges` — decoded W,H ∈ {64,128}; seam
    proxy: mean |Δ| between edge column 0 ↔ column W−1 and row 0 ↔ row H−1
    below a pinned tolerance (a hard non-wrapping seam spikes the mean;
    tolerance calibrated against the authored textures, pinned as a const).
  - `GroundTextures_MeanAlbedo_NearKindAnchor` — per-kind mean RGB within
    tolerance of the GridRenderer anchors: Base ≈ #21291F, Lane ≈ #574229,
    Vent ≈ #381F14, RootNode ≈ #428C47, Heartwood ≈ #4DB842; rot patch
    purple-black (own anchor, e.g. mean R,G ≤ 0.25, R ≥ G).
  - `SpriteRegistry_GroundPaths` — `SpriteRegistry.PathForGround(kind)` ==
    `res://res/sprites/ground/{kind}.png` (pure string, SpriteRegistryTests
    pattern).
- **Minimal implementation:**
  - Author six tileable painterly PNGs (128 px) in-repo: procedural/hand-made
    via a small generator script under `tools/` (extend `tools/sprite_cut/`
    pattern or new `tools/ground_gen/`), style per `art_prompts/15_map_objects.md`
    + `art_prompts/19_fertility_gamble.md` (amber/moss/bark vs gray-ash, single
    ember-orange accent; rot = purple-black toxic patch with veins; Heartwood =
    warm amber anchor). Low-frequency/low-internal-contrast noise (ux-spec load
    flag: 96-px entity sprites must still pop).
  - `.import` files per `AssetImportGuardTests`: `importer="texture"`,
    `compress/mode=0`, `mipmaps/generate=false`, `process/fix_alpha_border=true`.
  - `SpriteRegistry.PathForGround(string kind)` path string.
  - New `GroundTextures` guarded cache in `View/` (SpriteTextures pattern:
    `ResourceLoader.Exists` → load → null-on-miss + cache; headless boot never
    crashes on a missing file).
- **Data changes:** none (`data/` untouched — view assets only).
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter GroundTexture`
  (red → green), `--filter AssetImportGuard` (green),
  `dotnet test tests/Bloomfall.Game.Tests` (suite green), `dotnet build BLOOMFALL.sln`.

### Cycle 2: Pure variant-assignment core (AC 2, AC 5)

- **Failing test** (new `tests/Bloomfall.Game.Tests/GridVariantTests.cs`; golden
  map via `MapGridLoader.Load(data/maps/heartwood.json)` +
  `GridRenderer.BuildLayout` — GridMeshLayoutTests pattern):
  - `VariantFor_Deterministic` — same tile → same variant across repeated calls
    (pure function, no RNG state; no unseeded `System.Random`).
  - `VariantFor_AllGoldenTilesInRange` — all 384 golden tiles (24×16) yield an
    index in `[0, VariantCount)`.
  - `VariantFor_UsesAllVariants` — the golden map exercises every variant bucket
    (the 384 tiles don't read as one stamp; also guards the mix from collapsing).
  - `VariantFor_EdgeTilesIncluded` — corners (0,0), (23,0), (0,15), (23,15) and
    edge tiles covered with in-range indices.
- **Minimal implementation:** pure static `GridMeshLayout.VariantFor(Vec2i tile,
  int variantCount)` in `View/GridRenderer.cs` (the pure-core file) — integer
  mix of tile coords, e.g. `(tile.X * 7 + tile.Y * 13 + tile.X * tile.Y * 3) %
  variantCount` (only `+ × %` — no transcendentals; tune the mix if
  `UsesAllVariants` shows poor spread). No Godot API, no RNG.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter GridVariant`
  (red → green); `GridMeshLayoutTests`/`GridFeatureLayoutTests` untouched and
  green; `dotnet test tests/Bloomfall.Game.Tests`; `dotnet build BLOOMFALL.sln`.

### Cycle 3: Textured variant MultiMeshes in GridRenderer (AC 2, AC 5)

- **Failing tests** (new `tests/Bloomfall.Game.Tests/GridRendererTextureTests.cs`;
  text-pin pattern — GridMeshLayoutTests/GridContrastTests source parse, no Godot
  instantiation):
  - `GridRenderer_UsesGroundTextures` — GridRenderer.cs consumes `GroundTextures`
    (guarded cache) and sets `AlbedoTexture`/shader texture on the kind materials;
    the six asset kinds are referenced.
  - `GridRenderer_GroupsByVariant` — Setup groups ground-kind cells by
    `VariantFor` into per-variant MultiMeshes (pins the pure-core consumption,
    `VariantFor(` appears in the builder).
  - `GridRenderer_ShaderUvOffsetPin` — `res/shaders/ground_uv.gdshader` exists
    with a `uv_offset` uniform and `UV + uv_offset` fragment sampling.
  - Existing pins stay green with **no edits**: `GridContrastTests` albedo consts
    (`TileColor`/`LaneColor`/`VentColor`/`RootNodeColor`/`HeartwoodColor`/
    `VoidColor` regex parses), `AmbientCompensation ≤ 1.0`, `SeamGap ≥ 8f` +
    `TileSizePx - SeamGap` consumption, void-slab pins.
- **Minimal implementation:**
  - `src/Bloomfall.Game/res/shaders/ground_uv.gdshader` — spatial shader:
    `uniform vec2 uv_offset`, `uniform sampler2D albedo_tex : source_color`,
    fragment `ALBEDO = texture(albedo_tex, UV + uv_offset).rgb`; lit (not
    Unshaded — M3a-007 trap: unshaded MaterialOverride on MultiMeshInstance3D
    draws nothing).
  - `GridRenderer.Setup` rework: Base/Lane extruded BoxMeshes → one MultiMesh per
    kind×variant (4 buckets via `VariantFor`), each with its own material
    (`uv_offset` = quadrant offset, 0 or 0.5 per axis; albedo texture = kind
    texture; AmbientCompensation applied as before, kept = 1.0). Marker kinds
    (Vent/RootNode/Heartwood) keep the flat lifted-quad build (lift/scale pins
    untouched) with `AlbedoTexture` set from `GroundTextures`. Void slab, fat
    custom AABB (min (−64,−80,−64) / size per kind), `TransformFormat =
    Transform3D`, `ExtrusionDepth = 16`, `SeamGap = 8` all unchanged. No
    per-frame rebuild (static Setup, ARCHITECTURE §2).
  - `MarkerFor` albedo consts untouched (text pins parse them).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter GridRendererTexture`
  (red → green); full `dotnet test tests/Bloomfall.Game.Tests` (GridMeshLayout/
  GridFeatureLayout/GridContrast/AssetImportGuard green);
  `dotnet build BLOOMfall.sln`; headless smoke: `cd src/Bloomfall.Game &&
  /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (kill after a
  few s; CI SCRIPT ERROR gate — guarded null-on-miss must survive missing files).

### Cycle 4: Soil tint multiply rework (AC 3)

- **Failing tests:**
  - New `tests/Bloomfall.Game.Tests/SoilTintViewTexturePins.cs` (text pins):
    - `SoilTint_MultiplyBlendMode` — SoilTintView.cs material uses Multiply
      transparency/blend (not a flat alpha wash); `TintAlpha = 0.5f` const kept.
    - `SoilTint_CachedBandGateKept` — `_lastBand` cached-band redraw gate still
      present (M3a-002 AC 5).
  - New `tests/Bloomfall.Game.Tests/BandSeparationTests.cs` (pure, `HudModel.SoilHues`):
    - `BandHues_MultiplySeparable` — the five band hues stay pairwise
      distinguishable under multiply-on-textured-ground: hue-angle/luminance
      separation pinned for the green-leaning cluster bands 1/3/4
      (#6e7a30/#3e6b1f/#1e7a3c — ux-spec's biggest readability flag), e.g.
      pairwise Rec.709 luminance spread ≥ pinned floor AND hue-angle distance
      ≥ pinned floor between adjacent bands.
    - `LaneVsBase_Multiply_DeltaAtLeastEight` — pure simulation: lane anchor
      (0.34,0.26,0.16) vs tile anchor (0.13,0.16,0.12) through a band-hue
      multiply at alpha 0.5 + sRGB encode → max-channel Δ ≥ 8/255 (the QA
      convention survives the rework, or the cycle takes the re-pin path).
  - Existing `GridContrastTests.SoilTint_TintAlpha_AtLeastHalf` stays green
    (const kept at 0.5f); `SoilTintTests` band-mapping tests stay green.
- **Minimal implementation:**
  - `SoilTintView.BuildQuad` material → `Transparency = Multiply` (Godot 4.8
    `BaseMaterial3D.TransparencyEnum.Multiply`), keep Unshaded + cull-disabled +
    `TintLift = 2` + map-wide quad geometry; `Refresh` keeps the cached-band gate
    and `TintAlpha` application. No tween (static readout; if a crossfade is
    added it is driven by `Boot._animTime` only — ux-spec envelope).
  - **Contingency (same cycle, worklog rationale required):** if
    `BandHues_MultiplySeparable` fails or GUI 6b shows bands 1/3/4
    indistinguishable, re-pin `HudModel.SoilHues` (separate the green cluster by
    luminance/hue shift, keep band-1 R−G ≤ 0 per BUG-10 or re-pin
    `SoilTintTests.Band1_Hue_NotEmberWarm_BUG07` deliberately) and/or re-pin the
    lane-vs-base convention in `GridContrastTests` with measured 6b evidence —
    AC 3 explicitly allows either path.
- **Data changes:** none (`data/fertility.json` bands untouched; hues are view
  constants per M3a-002 Q5).
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter "SoilTint|BandSeparation"`
  (new pins red → green); `--filter SoilTintTests` green; full Game suite green;
  `dotnet build BLOOMFALL.sln`.

### Cycle 5: Textured rot decals (AC 4)

- **Failing tests** (new `tests/Bloomfall.Game.Tests/RotTileViewTexturePins.cs`,
  text pins):
  - `RotTileView_UsesRotTexture_Guarded` — RotTileView.cs loads the rot patch
    through the guarded `GroundTextures` cache (null-on-miss falls back to the
    solid `RotColor` — headless/missing-file safety).
  - `RotTileView_RotLiftThreeKept` — `RotLift = 3f` const and pooled-quad build
    unchanged (plan Risk 8 z-layer).
  - Existing `RotDecalTests.Projection_OneDecalPerTile` +
    `RotDecals_SimDriven_AgedCorpsePile` stay green with no edits
    (`RotDecalLayout.Projection` dedup/order untouched).
- **Minimal implementation:** `RotTileView.Setup` — shared `_material` gets
  `AlbedoTexture = GroundTextures.Get("rot")` (guarded; keep `RotColor` as the
  fallback albedo when null); quad pooling, `DecalTransform`, `RotLift = 3`
  unchanged. No new motion (state-driven appear/disappear; any pop reuses the
  0.25 s stage-pop envelope if added — ux-spec).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter RotTileView|RotDecal`
  (red → green); full Game suite green; `dotnet build BLOOMFALL.sln`.

### Cycle 6: Full verification + comment drift + bible update (AC 7)

- **Failing test** (new pin in `tests/Bloomfall.Game.Tests/GridContrastTests.cs`
  or `SceneBindingTests.cs`):
  - `GridRenderer_AmbientComment_MatchesBoot` — parse Boot.cs
    `AmbientLightColor = new Color(...)` (evaluator-verified: (0.75,0.62,0.38))
    and pin GridRenderer.cs's VIS-003 comment to the same triple — kills the
    (0.85,0.62,0.38) comment drift so it can't become a third source of truth
    (code wins per AGENTS.md).
- **Minimal implementation:**
  - Fix the GridRenderer.cs VIS-003 comment: ambient (0.85,0.62,0.38) →
    (0.75,0.62,0.38) matching Boot.cs line ~251 (comment-only; no behavior).
  - Update `VISUAL_UX_BIBLE.md` §3 palette table: old solid albedos → the new
    textured anchors + `res/sprites/ground/` destinations (post-impl, code wins).
- **Data changes:** none.
- **Verify:** full sweep: `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Sim.Tests` (sim untouched — stays green);
  `dotnet test tests/Bloomfall.Game.Tests` (all suites green); headless smoke
  (`SyncData` first if res/ wiring changed, then Godot headless, SCRIPT ERROR
  gate). GUI two-band screenshots are step 6b (AC 6), not this cycle.

## Branch

`sdlc/VIS-002-ground-tile-art` (orchestrator/step-5 owns branch setup; story
frontmatter `branch` stays orchestrator domain).

## Verification commands

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests          # untouched sim — stays green
dotnet test tests/Bloomfall.Game.Tests         # all new + existing pins
# single test: add --filter <name>
dotnet run --project tools/SyncData            # before any Godot run/export
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .   # smoke; kill after a few s; no SCRIPT ERROR
# GUI (step 6b, AC 6): same without --headless after SyncData → build → editor
# restart / Build → Reload Current Project (stale-assembly checklist);
# screenshots → PROGRESS/shared/VIS-002/evidence/ at two fertility bands
```

## Out of scope for this task

- `Bloomfall.Sim` / `RunState` / `data/` JSON — zero changes (read-only view
  projections, ARCHITECTURE §9; fertility bands, rot bloom 0.6, map JSON untouched).
- GDD numbers, band thresholds, HUD meter geometry (`HudModel.MeterBand` consumed).
- Environment/lighting rig (VIS-003, done/merged PR #26) — consumed, not re-pinned.
- Entity sprites (VIS-001), HUD bark theme (VIS-005), juice/motion (VIS-004).
- New input surface (ground is passive; tile picking `ViewMath.TileFromScreen`
  untouched), tint crossfade animation (static band readout; none pinned).
- GUI screenshots / two-band evidence — step 6b manual QA.

## Risks / fallbacks

- **Tint-vs-contrast tension (AC 3):** the Multiply rework may still crush
  lane-vs-base below 8/255 on the shipped frame. Fallback: deliberate
  `GridContrastTests` re-pin with measured 6b evidence PNGs + worklog rationale
  (AC explicitly allows); `BandHues_MultiplySeparable` gives the pure-core
  leading indicator before GUI.
- **Bands 1/3/4 green cluster (ux-spec biggest flag):** if hue+luminance
  separation fails under multiply, re-pin `HudModel.SoilHues` in Cycle 4's
  contingency — keep band-1 R−G ≤ 0 (BUG-10) or update
  `SoilTintTests.Band1_Hue_NotEmberWarm_BUG07` deliberately same cycle. 6c
  grades the final result.
- **MultiMesh traps (M3a-007/BIBLE §2):** `UseColors` only while
  InstanceCount == 0; instance colors ignored in Transform3D draws (hence the
  shader-uv_offset route, not jitter); unshaded MaterialOverride on
  MultiMeshInstance3D draws nothing (Cycle 3 shader is lit); `TransformFormat`
  must be Transform3D; fat custom AABB per MultiMesh or frustum culls mid-map.
- **BoxMesh UV:** BoxMesh UVs are per-face 0–1 — the texture wraps onto side
  faces too (soil sides read fine; the top face is the readability surface).
  If sides read wrong, fallback: per-face UV via a second shader param or accept
  (6b/6c grade it).
- **Texture authoring without a concept sheet:** procedural in-repo generation
  (tools/ script), tileability verified headless (wrapped-edge proxy in Cycle 1);
  style matched to `res/sprites/enemies/`/`frames/` (96-px cells) and
  art_prompts/15+19. Heartwood amber verified in GUI evidence, not hex (lit
  albedo ≠ displayed color).
- **GridContrastTests const coupling:** `TintAlpha = <num>f` and all albedo
  consts stay parseable — textures are additive; any rename/removal updates the
  test the same cycle (Cycle 4 keeps TintAlpha; Cycle 3 keeps albedo consts).
- **AmbientCompensation:** kept at 1.0 (test pin ≤ 1.0); re-derivation against
  textured albedos happens only if GUI shows over/under-brightening, and any
  change stays ≤ 1.0 or re-pins the test same cycle (evaluator flag).
- **Stale assemblies:** GUI verification (6b) follows the standing checklist
  (SyncData → build → editor restart/reload → run).