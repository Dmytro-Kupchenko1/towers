---
story-key: VIS-002-ground-tile-art
step: 1b
subject: PROGRESS/stories/VIS-002-ground-tile-art/story.md + PROGRESS/stories/VIS-002-ground-tile-art/story-plan.md
subject-revision: 1972911 + f6022522 + c96a3ce4
produced-at: 2026-12-27 00:18
---

# UX Spec: VIS-002-ground-tile-art

Painterly ground pass: textured MultiMesh ground for the five kinds with
per-tile variation, contrast-preserving band tint, textured rot decals. Pure
view-layer; sim/RunState/data untouched. Camera is the pinned golden ortho
(bible §1): **one 64-px tile projects to a ~39×25 px diamond** (px/unit
0.61951, ortho Size 1045.985 @ 1152×648) — every ground element must survive
that budget.

## Readability budget

Element → projected size → contrast → separation mechanism. Z-layers pinned
(bible §2): ground boxes y ∈ [−16, 0] < markers +1 < tint +2 (`TintLift`) <
rot +3 (`RotLift`); `ExtrusionDepth = 16`, `SeamGap ≥ 8f` (≈ 3.1 px on screen),
`AmbientCompensation = 1.0` (GridRenderer.cs / GridContrastTests).

| Element | Projected size | Contrast anchor | Separation mechanism |
|---|---|---|---|
| Base soil texture | ~39×25 px/tile, 384 tiles | albedo ≈ #21291F (0.13,0.16,0.12); lane-vs-base Δ ≥ 8/255 any channel (GridContrastTests) | texture value/hue shift within the anchor band + geometric seam crease (SeamGap ≥ 8f + SSAO radius 20/intensity 3.0) |
| Lane texture | ~39×25 px | Lane albedo (0.34,0.26,0.16); pins: R−Tile R ≥ 0.20, G−Tile G ≥ 0.09 (BUG-04); expected fog-on lane−base ≈ 9–12/255 | R-dominant lane vs G-lean soil hue + brighter value; texture must keep that R-dominance, not flatten to grey |
| Vent marker (+1, scale 0.8) | ~31×20 px quad | albedo (0.22,0.12,0.08); pins: VentR ∈ [0.18,0.26] and ≥ 1.5× TileR (BUG-06); contact ring ≤ soil − 2 | lifted quad + ember-orange accent (lit R−G ≈ +20 encoded ≥ 8, TC-07a) + darkened body vs soil |
| Root Node marker (+1, scale 0.6) | ~23×15 px disc | albedo (0.26,0.55,0.28); pin: G/R ≥ 2.0 (BUG-07, fog-on root G−R ≥ +3) | disc silhouette + G-dominant green vs R-dominant lane/base |
| Heartwood marker (+1, scale 0.9) | ~35×22 px disc | albedo (0.30,0.72,0.26); pin: G/R ≥ 2.3 (BUG-07, fog-on G−R ≥ +6); warm amber anchor (GDD App. B) | largest disc silhouette + G-dominant + warm-amber identity under VIS-003 rig |
| Soil tint (map-wide quad, +2) | full 24×16 footprint | band hues `HudModel.SoilHues` = #b0a18c / #6e7a30 / #5c4a1e / #3e6b1f / #1e7a3c; `TintAlpha ≥ 0.5` const pin | **the §15 meter itself**: each band's hue must stay distinguishable after the multiply/overlay rework; bands 1/3/4 are all green-leaning (#6e7a30/#3e6b1f/#1e7a3c) — separation must come from hue + luminance, flagged for 6c |
| Rot decal (+3, pooled quad) | ~39×25 px patch | current solid `RotColor` (0.38,0.32,0.14); art target: purple-black toxic soil with veins (art_prompts/15) | purple-black hue vs every green/brown band tint + ground kind; texture veins give it internal structure at 39×25 px |
| Per-tile variation | per-tile | variation amplitude must not erode kind contrast or the seam crease | UV offset/flip shader or 4 variant MultiMesh sets (instance-color jitter excluded — M3a-007: ignored in Transform3D draws); deterministic pure-core assignment |

Contrast conventions carried forward (do not regress): lane-vs-base ≥ 8/255
any channel; seam crease ≥ 2/255 (BUG-02/05); vent contact ring ≤ soil − 2
(BUG-06); heartwood fog-on G−R ≥ +6, root ≥ +3 (BUG-07). The AC allows a
deliberate `GridContrastTests` re-pin with measured GUI evidence — if the
multiply/overlay tint crushes lane-vs-base below 8, re-pin with the two-band
evidence PNGs, rationale in worklog.

## Input affordances

This story adds **no new input surface** — ground is a read-only state
projection (ARCHITECTURE §9). What it must not break:

- **Tile picking** (`ViewMath.TileFromScreen` → `TileFromRay`, bible §1) is
  unchanged; ground art is purely visual. No hover state for bare ground
  tiles beyond what exists today.
- **Existing click targets on ground** (belt-tool placement onto Base tiles,
  Root Node build slots) keep their current affordances; the new textures must
  not make Base vs Lane vs Vent placement legality harder to read — the kind
  separation above is the affordance.
- **Diegetic rejection cues** for rejected `InputMapper` commands on ground
  (planting on Lane/Vent/Heartwood tiles, blocked Root Node slots): Sap flash +
  subtle shake (bible §6), unchanged by this story. Constraint: the rot texture
  (+3 lift) and busy ground texture must not visually swallow the shake — the
  cue sits above ground layers, so it survives; 6b verifies with a rejected
  command on a rot tile.
- **Band tint is a state readout, not a control**: no hover, no click. Its
  legibility is graded under Readability budget (band hue table).

## Motion & freeze envelope

Ground is **static by design** — built once at setup, no per-frame rebuild
(GridRenderer; ARCHITECTURE §2 "no per-frame string lookups or allocations in
ViewSync"). Pinned envelope:

| Effect | Duration/curve | Tending behavior |
|---|---|---|
| Ground texture / variants | none — static albedo, no idle motion | frozen trivially (no motion exists) |
| Band tint change | state readout via cached-band gate: redraw **only on band change** (M3a-002 knowledge), no tween required; if a crossfade is implemented it is driven by `Boot._animTime` (bible §5) so it freezes with the world clock, never wall-clock | frozen mid-fade acceptable; completes on next Combat frame |
| Rot decal appear/disappear | state-driven (rot bloom ≥ 0.6 / decay); no tween pinned. If a pop is added, reuse the stage-pop envelope: **0.25 s overshoot → settle** (bible §5) | frozen with anim clock |
| Seam/SSAO crease | static lighting artifact, no motion | frozen |

No new juice is introduced by this story (juice is VIS-004). The only motion
risk is a wall-clock-driven tint fade that keeps animating during Tending —
pin it to `_animTime` if implemented.

## Art-direction pins

- GDD §12 (via bible §3): *"painterly, high-contrast. Tree/organisms warm,
  saturated, almost too-alive… UI is grown, not drawn."* Ground art supports
  the organisms — it must not out-compete them for attention at wave pace.
- GDD Appendix B (line ~409): Heartwood = *"inner trunk, warm amber light…
  Eternal Summer"* — the Heartwood ground texture is the warm amber anchor and
  must agree with VIS-003's shipped rig (bg (0.30,0.21,0.12), ambient
  (0.75,0.62,0.38) energy 1.0, AgX exposure 1.0, warm fog density 4e-5).
  Verify in GUI evidence, not hex: lit albedo ≠ displayed color.
- Style source sheets/prompts: `assets/Map_Objects.jpeg` +
  `art_prompts/15_map_objects.md` — "Rot Tile (purple-black toxic soil patch
  with veins)", "Vent (cracked ash ground with ember glow)", "Root Node
  (woven roots)", "Heartwood Core (amber)". Mood reference:
  `assets/The_Fertility_Gamble.jpeg` / `art_prompts/19_fertility_gamble.md`
  (purple-black rot blooming under corpse piles, ember veins). Style prefix
  (both prompts): painterly Ghibli-warmth-meets-dark-decay, amber/moss-green/
  bark-brown against gray-ash with single ember-orange accent.
- **No ground concept sheet exists yet** — textures are authored/generated
  in-repo (procedural or hand-made PNGs), style-matched to the shipped entity
  sheets `res/sprites/enemies/`, `res/sprites/frames/` (96×96-cell sheets,
  bible §7). No external asset-pipeline deps.
- `res/` destinations: `src/Bloomfall.Game/res/sprites/ground/` —
  `base.png`, `lane.png`, `vent.png`, `rootnode.png`, `heartwood.png` (+
  variant sets if the 4-variant MultiMesh route is chosen), `rot_patch.png`.
  Tileable at 64 px source or 128 px. `.import` pins per bible §7 /
  `AssetImportGuardTests`: `compress/mode=0` (lossless),
  `mipmaps/generate=false`, `process/fix_alpha_border=true`.
- Albedo anchors to honor (bible §3 table, GridRenderer.cs constants): Base
  ≈ #21291F, Lane ≈ #574229, Vent ≈ #381F14, RootNode ≈ #428C47, Heartwood
  ≈ #4DB842, Void ≈ #0B0D0A. Textures are additive over these constants; if
  implementation shifts the C# albedo constants, the GridContrastTests text
  pins (Lane R−Tile ≥ 0.20/G ≥ 0.09; Vent R ∈ [0.18,0.26] & ≥ 1.5×Tile;
  Heartwood G/R ≥ 2.3; RootNode G/R ≥ 2.0; Void lum ≤ 0.5×Tile) must be
  re-pinned deliberately in the same cycle.
- Bible §3 palette table lists the OLD solid albedos — update it after
  implementation lands (code wins per AGENTS.md).

## 3C & cognitive load

- **Controls:** none new. Ground is passive; the player reads state, never
  manipulates tiles directly beyond existing belt-tool placement.
- **Camera:** fixed ortho (RotationDegrees (−40, 10, 0), Size 1045.985 @
  1152×648); the full 24×16 grid plus void slab is on screen — nothing hidden,
  no scrolling. The whole map is the state display.
- **Feedback loop:** fertility value → band tint hue (§15 "giant visible
  soil-color meter, not a hidden number") + rot decals at ≥ 0.6. Input →
  visible response is indirect but that is the design: the map itself is the
  meter. Legibility chain: band change → tint redraw (cached gate) → player
  sees hue shift + rot patches appear.
- **Load flags:**
  - Bands 1/3/4 (#6e7a30, #3e6b1f, #1e7a3c) are all green-leaning; under a
    multiply/overlay tint on *textured* ground, distinguishability now depends
    on hue+luminance separation, not a flat wash. This is the story's biggest
    readability risk — 6c grades it from the two-band evidence.
  - Ground texture noise must stay low-frequency/low-internal-contrast so
    96-px entity sprites still pop off a 39×25-px tile (GDD §12: organisms are
    the focus; "visibly breathe"). Squint test at 6c: entities first, ground
    second.
  - No motion to track (static ground) → cognitive load unchanged vs today.

## Testable hooks

**Headless / pure-core pins (step 3 TDD cycles, tests/Bloomfall.Game.Tests):**

1. Variant assignment: pure function of tile coords; deterministic (same tile
   → same variant across runs); all 384 golden-map tiles covered; variant
   indices in range; edge tiles included. No unseeded RNG.
2. `GridMeshLayout.Build` behavior unchanged — existing
   `GridMeshLayoutTests`/`GridFeatureLayoutTests` green with no logic edits.
3. `RotDecalLayout.Projection` dedup/order unchanged.
4. Texture files exist under `res/sprites/ground/` for all five kinds +
   rot patch; each is tileable (64 or 128 px; seamless proxy: wrapped edge
   pixels match within tolerance via headless `Image` load).
5. Mean albedo of each ground texture stays near its kind anchor (tolerance
   pinned in the test) — measurable proxy for "contrast preserved".
6. Text-pin continuity (GridContrastTests pattern): `TintAlpha = <num>f` const
   still parseable and ≥ 0.5 (if renamed/removed, update the test same cycle);
   `AmbientCompensation ≤ 1.0`; `SeamGap ≥ 8f` consumed as
   `TileSizePx - SeamGap`.
7. Guarded texture load: null-on-miss cache (SpriteTextures pattern) — headless
   boot with a missing ground file never crashes (CI SCRIPT ERROR gate).
8. `AssetImportGuardTests` conventions honored by the new `.import` files.

**Step 6c visual grades (GUI evidence at 1152×648, two fertility bands):**

1. Band hue distinguishability on textured ground (bands 0 vs ≥3 minimum;
   squint/silhouette test on the 5-hue table).
2. Lane-vs-base Δ ≥ 8/255 measured fog-on from evidence PNGs (or the
   deliberate re-pin with measured numbers).
3. Heartwood reads warm amber under the VIS-003 rig (lit-albedo check, not hex).
4. No repeated-stamp look across 384 tiles (variation reads, seams still crease
   ≥ 2/255).
5. Vent contact ring ≤ soil − 2; vent ember accent still distinct.
6. Rot patch reads purple-black-with-veins and is separable from band tint and
   all ground kinds at +3 lift.
7. Entity sprites pop off the ground (squint test: organisms first).