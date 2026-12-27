# BLOOMFALL Visual & UX Bible

One compact source of truth for the view layer. Step 1 (`brief.md`) quotes the
relevant ~15 lines into every story; downstream agents never re-investigate the
corpus. Values below are **pinned from code/knowledge** — if code and this doc
disagree, code wins and this doc gets updated (same rule as
`CONSISTENCY_AUDIT.md`).

## 1. Camera & tile projection (pinned — `ViewMath.cs`, M3a-007)

- Orthographic `Camera3D`, **pitch 50° from vertical (nadir) = elevation 40°,
  yaw 10°**; `RotationDegrees = (−40, 10, 0)`; `CameraDistance = 2000`.
  Perspective is forbidden: the full-grid fit and the ortho unprojection
  picking chain depend on it.
- Godot 4.8 ortho `Camera3D.Size` is the **FULL viewport height** in world
  units (BUG-01 convention). Golden fit: **Size 1045.985 @ 1152×648**,
  1394.646 @ 800×600 (width term binds; `FitMargin = 1.1`).
- px/unit at the golden fit: **0.61951**. One 64-px tile projects to a
  **~39×25 px diamond** (pitch (1,0) → (39.05, 4.43) px, (0,1) →
  (−6.88, 25.11) px; per-row x drift is nonzero under yaw). **Readability
  budget: anything that must be told apart must survive a 39×25 px diamond.**
- Tile size 64 px (`TileSizePx` = 1 world unit = 1 legacy px); sprite cell
  **96 px** (`SpriteCellPx`), anchor `SpriteQuadOffset = (0, 48, 0)`
  (bottom-center on the tile); `Sprite3D.PixelSize` = **world units per
  texel** = `96 / texture width` (NOT the cell pixel count — M3a-003 BUG-01).
- Picking: `GetViewport().GetMousePosition()` → `ViewMath.TileFromScreen` →
  near-plane ray + `TileFromRay`. `GetGlobalMousePosition` is unreliable under
  Node3D — never use it for tile picking.

## 2. Z-layers & ground geometry (pinned — M3a-003/M3a-007/VIS-003)

Monotonic y-offsets, never z-fight: **ground boxes y ∈ [−16, 0] (top face at
0, extrusion `ExtrusionDepth = 16` downward) < feature markers +1 (scales
0.8/0.6/0.9) < soil tint +2 (`TintLift`, `TintAlpha = 0.5`) < rot decals +3
(`RotLift`)**; sprites are Y-billboards above, particles above that.

- Ground: one `MultiMeshInstance3D` **per feature kind**; flat instances need a
  **fat custom AABB** (min (−64, −80, −64), size (1664, 144, 1152)) or the
  pitched ortho frustum culls them mid-map. Camera `Near = 1`, `Far = 6000`.
- `MultiMesh.UseColors` only while `InstanceCount == 0`; instance colors are
  ignored in Transform3D draws; unshaded `MaterialOverride` on a
  MultiMeshInstance3D draws NOTHING; `TransformFormat` defaults to Transform2D.
- Shadow: `DirectionalShadowMaxDistance = 4000`, SSAO radius 32 / intensity 2.0.

## 3. Palettes (pinned — code constants; GDD §12 is the art direction)

GDD §12: *painterly, high-contrast. Tree/organisms warm, saturated, almost
too-alive; the Ashen desaturated gray-ash with a single accent (ember orange).
Organisms visibly **breathe**. **UI is grown, not drawn**: buttons are seed
pods, menus are bark panels.* VFX: growth is the star juice; death turns
enemies into visible compost piles.

Ground kind albedos (`GridRenderer.cs`, lit, `AmbientCompensation = 1.0`).
VIS-002: the RGB/hex consts are **unchanged** — the textures are additive.
Each kind is backed by a 128 px tileable PNG under `res/sprites/ground/`
(`base`/`lane`/`vent`/`rootnode`/`heartwood`/`rot_patch`.png, loaded through
the guarded null-on-miss `GroundTextures` cache; `rot_patch` backs the rot
decals, mean (0.188, 0.133, 0.220)). Texture means = measured PNG means
(`tools/ground_gen`):

| Kind | RGB float | Hex | Lift/scale | Texture mean |
|------|-----------|-----|------------|--------------|
| Base soil | (0.13, 0.16, 0.12) | ≈ #21291F | box | (0.129, 0.161, 0.122) |
| Lane | (0.34, 0.26, 0.16) | ≈ #574229 | box | (0.341, 0.259, 0.161) |
| Vent | (0.22, 0.12, 0.08) | ≈ #381F14 | +1, 0.8 | (0.220, 0.122, 0.078) |
| Root Node | (0.26, 0.55, 0.28) | ≈ #428C47 | +1, 0.6 | (0.259, 0.549, 0.278) |
| Heartwood | (0.30, 0.72, 0.26) | ≈ #4DB842 | +1, 0.9 | (0.302, 0.722, 0.259) |
| Void | (0.045, 0.05, 0.04) | ≈ #0B0D0A | — | — |

Fertility band soil tint (`HudModel.SoilHues`, unshaded quad, **Multiply
blend** — `SoilTintView` Transparency Multiply route + `BlendMode.Mul`,
**α = 0.5**, re-tint only on band change — cached-band gate):

| Band | Range | Growth × | Risk | Hue |
|------|-------|----------|------|-----|
| 0 | [0.0, 0.2) | 1.0 | safe | #b0a18c |
| 1 | [0.2, 0.4) | 1.25 | safe | #6e7a30 |
| 2 | [0.4, 0.6) | 1.5 | safe · optimal banking | #5c4a1e |
| 3 | [0.6, 0.8) | 2.0 | rot blooms, feral triggers armed | #355c1b |
| 4 | [0.8, 1.0] | 2.0 | nightmare guard, rot everywhere | #1e7a3c |

(Band 3 re-pinned VIS-002 cycle 4: #3e6b1f → #355c1b — hue-preserving
darkening so the green-cluster bands 3/4 clear the 0.04 Rec.709 luminance
floor of `BandSeparationTests`.)

Boundary pins: 0.39 → ×1.25, 0.40 → ×1.5 (first-match-wins, mirrors
`Sim.FertilityBands` over `data/fertility.json` — never hardcode in C#).
Contrast pin: lane-vs-base **Δ ≥ 8/255 any channel** (`GridContrastTests`;
`TintAlpha ≥ 0.5`, `AmbientCompensation ≤ 1.5` structural pins).

Heartwood environment (VIS-003, `Boot.cs` — **Eternal Summer, warm amber**):
background (0.30, 0.21, 0.12) ≈ #4D361F; ambient color (0.75, 0.62, 0.38)
energy 1.0; **AgX** tone mapper, exposure 1.0; Glow 0.35 / bloom 0.10 (ember
accents bloom without washing soil); exponential fog density 0.00004, fog
light (0.72, 0.60, 0.38) energy 1.0 (warm — never the default cool
(0.518, 0.553, 0.608)); KeyLight elevation 55° (rot X −55), FillLight
straight-down energy 0.35. Ashen maps keep cool night light — warm amber is
the Heartwood pin only.

## 4. Feral identity & telegraphs (ARCHITECTURE §4.1 / GDD C.7)

Desaturated body, **ember-orange veins**, floating stolen-Sap gauge, craving
icon states: **gray pulse = Triggered**, **flicker gray-orange = At Risk**
(at-risk window closes at wave end → Feral, or saved via Lantern, M5-002).
Sap drop / Feral conversion must be legible from screen state alone before it
happens (playtester attribution audit).

## 5. Motion & the Tending freeze (pinned — VIS-004)

- `Boot._animTime` advances **only while `RunPhase == Combat`** (mirrors
  `Sim.Advance`'s gate); `SyncViews(run, animTime)` is the two-param
  convention. Tending freezes all world idle motion (breathing, pop tweens)
  because the clock stops — no per-node phase checks. UI hover/bench feedback
  stays responsive via unscaled delta.
- Breathing idle: per-organism phase-offset sine (never pulse in unison).
- Stage pop: 0.25 s overshoot → settle (sub-latency frames are not
  GUI-capturable; unit pin `PopScale_OverShootsThenSettlesExactlyToOne`).
- Death morph: killed → shrink/fade into the growing corpse pile (3-quad mound,
  members formula `min(2, 0.6 + 0.25·Members)`); leaked → plain fade (leaked
  enemies leave no pile — Sim.cs).
- Combat juice: projectile tracer + hit flash; vent embers at tiles (12,0)/
  (23,8) = world (800,0,32)/(1504,0,544); ambient spore drift. No steady-state
  per-frame allocation (`ViewPool` contract).
- Motion envelopes for new juice: anticipation → impact → settle, exact
  durations recorded in the story's `ux-spec.md`.

## 6. HUD & UI kit (ARCHITECTURE §4.3, M3a-002/VIS-005)

- **`HudModel` is a pure projection** (zero Godot types): snapshot-diff
  refresh (`HudSnapshot` + `NeedsUpdate`), labels update only on value change
  — never per-frame re-text. Theme work stays Godot-side (`Theme`/`StyleBox`/
  fonts); projections stay pure.
- Default window **1152×648**. Fertility meter band markers at screen
  x 468/540/612/684; nested `Control`s **do not auto-size** — set
  `Size` explicitly (M3a-002 BUG-01 zero-size trap).
- Belt = 7 tool slots + cooldowns; kit from `art_prompts/17_ui_kit.md`:
  seed-pod buttons (normal/pressed/hover/selected), bark panels as 9-patch
  `StyleBoxTexture`, display font committed under `res/ui/` (no system-font
  dependency for headings). Zero default Godot gray chrome.
- Diegetic rejection cues preferred over text hints (Sap flash + subtle shake
  on a rejected `InputMapper` command).

## 7. Asset pipeline (VIS-001, `tools/sprite_cut/cut.py`)

- Source concept sheets: `assets/*.jpeg` (guided by `art_prompts/*.md`).
  Production sheets: `res/sprites/{enemies,frames}/*.png`, **96×96 cells**,
  alpha cutout + 1–2 px dark outline + baked contact shadow, trimmed and
  re-anchored **bottom-center** (consistent with `SpriteQuadOffset`).
- `.import` pins for sprite textures: `compress/mode=0` (lossless),
  `mipmaps/generate=false`, `process/fix_alpha_border=true` — enforced by
  `AssetImportGuardTests`. Re-running the cut tool on unchanged input is
  idempotent; no hand-editing sheets.
- `Sprite3D` cutouts: `ALPHA_SCISSOR` threshold on the material so depth
  writes/shadows behave without `RenderPriority` sorting bugs against
  `SoilTintView`; `BillboardModeEnum.FixedY` (== YBillboard).

## 8. Godot 4.8 (mono) gotcha table

| Trap | Fix |
|------|-----|
| `Sprite3D.PixelSize` is world units per texel | `96 / texture width`, not 96 |
| Ortho `Size` is FULL viewport height | half-extents `Size/2`, `Size·aspect/2` |
| `MultiMesh.UseColors` (plural), only while `InstanceCount == 0` | set before instances |
| Flat MultiMesh instances culled by pitched ortho | fat custom AABB |
| Nested `Control` defaults to `Size = (0,0)` | set `Size` explicitly |
| `DirectionalLight3D.ShadowMode` nested enum (Orthogonal/…) | compile-verified spelling |
| `Environment.Ssao*` PascalCase; `FogModeEnum` suffixed | follow Boot.cs |
| `Vector3.Dot` instance method; no `MathF.DegToRad` | `v.Dot(b)`; `MathF.PI/180f` |
| `GpuParticles3D` alias for `GPUParticles3D` | in-repo spelling; headless-safe |
| Stale in-memory assembly after `dotnet build` | SyncData → build → editor reload → run |

## 9. Verification contract for view stories

- Mechanical: build + 3 test suites + headless smoke gate (exit 0/124, no
  `SCRIPT ERROR`, `Bloomfall sim tick` present) + `AssetImportGuardTests`.
- Golden evidence PNGs at **1152×648** for standardized states:
  *wave-combat*, *tending-hud*, *high-fertility-rot*, *modal-open*
  (`PROGRESS/shared/<key>/evidence/`). Capture reality today: `--sprite-qa`
  hook (seed 1234) + timed `screencapture -x` under `caffeinate` (assert
  frontmost via `osascript`); `--qa-script`/`--qa-screenshot` land with
  BACKLOG-005.
- Aesthetic judgment: step 6c `sdlc-visual-critic` (squint/silhouette test,
  art-direction match, UI craft) — subjective taste calls escalate
  `NEEDS_HUMAN`, never burn night-shift loops.
