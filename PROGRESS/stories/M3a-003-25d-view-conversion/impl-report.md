---
story-key: M3a-003-25d-view-conversion
step: 5
subject: PROGRESS/stories/M3a-003-25d-view-conversion/impl-plan.md
subject-revision: 381be7a + 818e376e
produced-at: 2026-12-24 18:34
---

# Implementation Report: M3a-003-25d-view-conversion

## Branch

`sdlc/M3a-003-25d-view-conversion` (off main @ `381be7a`). All work uncommitted —
step 7 owns commits/PR. Provenance (copied verbatim from dispatch): HEAD `381be7a`,
impl-plan sha256-first-8 `818e376e`.

## Summary

6/6 TDD cycles green in split mode (test workers RED / code workers GREEN,
orchestrator-verified). Full verification at finish: build 0 warn / 0 err;
Bloomfall.Sim.Tests **284/284**, Bloomfall.Game.Tests **102/102**,
Bloomfall.Tool.Tests **57/57**; `git diff --stat -- src/Bloomfall.Sim` **empty**
(AC 10). Godot smoke gate (AC 1/AC 8 local half) re-run under forward_plus:
headless boot + `--scripted-loop` both pass (logs below).

### AC coverage

| AC | Status | Where satisfied |
|----|--------|-----------------|
| 1. §10 decisions in knowledge entry | ✅ | `PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md` (cycle 6) |
| 2. Renderer forward_plus; headless boot no SCRIPT ERROR | ✅ | project.godot lines 25–26 both keys (ProjectConfigTests 2/2) + finish headless gate |
| 3. Boot root Node3D; Camera2D removed; Camera3D deferred fit | ✅ | Boot.tscn/Boot.cs (cycle 2), `Boot_Tscn_Root_IsNode3D` + SceneBindingTests green |
| 4. MultiMesh ground w/ feature kinds; GridFeatureLayout core unchanged; tint/rot 3D | ✅ | GridMeshLayoutTests 5/5 + GridFeatureLayout/SoilTint/RotDecal keep-green (cycle 3) |
| 5. Entity Sprite3D via guarded SpriteRegistry load; ViewSync/ViewPool preserved | ✅ | ViewNodeBindingTests 6/6 pins; ViewSync/ViewPool/SpriteRegistry tests unchanged-green (cycle 4) |
| 6. ViewMath 3D XZ mapping; interpolation re-pin; ray→tile picking; all 384 tiles | ✅ | ViewMathTests 12/12 (incl. all-384 round-trip), ClickToPlantTests screen-px chain (cycles 1–2) |
| 7. HUD + DreamModal unchanged over 3D world | ✅ | HudSnapshotTests + Hud* green in Game.Tests 102/102; no HUD files touched |
| 8. Local headless boot + scripted-loop; CI godot-boot green | ✅ local / ⏳ CI | Local gates pass (cycle 5 + finish re-run); **CI godot-boot half deferred to step 7 PR** (step 5 owns no commits) |
| 9. GUI screenshot: Heartwood wave-1 march in 2.5D | ✅ | `evidence/ac9-wave1-2.5d.png` (cycle 6, tick 117 wave 1, 4 Cinderlings on lane_north, HUD readable); visual re-verification at step 6b QA |
| 10. No regressions: build + 3 suites green; no `src/Bloomfall.Sim` diff | ✅ | Finish verification below |

## Cycles executed (RED/GREEN evidence, from worklog)

| Cycle | RED (kind, what failed) | GREEN (implemented, verify) |
|-------|-------------------------|------------------------------|
| 1 | compile-red — ViewMathTests 7 new 3D tests; 82× CS0117 'ViewMath' does not contain a definition for X (TileCenterWorld/EnemyRenderPositionWorld/FitCamera/WorldToScreen/TileFromScreen/TileFromRay/SpriteCellPx/SpriteQuadOffset/PitchDegreesFromVertical/CameraDistance) | ViewMath 3D API: PitchDegreesFromVertical=60, CameraDistance=2000, FitMargin=1.1, OrthoFit record, TileCenterWorld/WorldFromTilePx/EnemyRenderPositionWorld, FitCamera (Size 475.2 @1152×648 width binds; camera (768, 1000, 2244.05)), WorldToScreen, TileFromScreen/TileFromRay, SpriteQuadOffset=(0,48,0). Filter ViewMathTests **12/12** (5 legacy + 7 new); full Game.Tests **88/88**; build 0 err; sim diff empty |
| 2 | assertion-red — filter SceneBindingTests+ClickToPlantTests 9 tests: Failed 1 / Passed 8; sole failure `Boot_Tscn_Root_IsNode3D` (tscn root still Node2D, Boot.cs still `Boot : Node2D`); 3 ClickScreenPx tests pass immediately on cycle-1 math | Boot.tscn root Node2D → Node3D (uid/binding byte-identical); Boot.cs `Boot : Node3D`, Camera2D → Camera3D (Orthogonal, RotationDegrees (−30,0,0) from constant), deferred FitCamera fit in _Process (M0-003 bug-3 pattern), `_fit` stored for picking, mouse branch `TileFromScreen(GetViewport().GetMousePosition(), _fit)`. Filter **9/9**; full Game.Tests **89/89**; build 0/0 |
| 3 | compile-red — new GridMeshLayoutTests (5 tests): CS0234 'GridMeshLayout' missing + CS0246 'GridMeshCell' ×3; sanity stub showed GridRenderer still Node2D (assertion-red as planned) | Top-level `GridMeshLayout` (TileFeatureKind {Base,Lane,Vent,RootNode,Heartwood}, GridMeshCell, row-major Build index = y·Width+x, precedence Heartwood>Vent>RootNode>Lane>Base); GridRenderer → Node3D + one MultiMeshInstance3D (384 instances, _Draw gone); SoilTintView/RotTileView → Node3D MeshInstance3D quads at lifts 2/3 (Z-fight offsets 0<1<2<3; HudModel/RotDecalLayout cores untouched). Filter **11/11**; full Game.Tests **94/94**; build 0/0 |
| 4 | assertion-red — new ViewNodeBindingTests 6 source-text pins: filter 20 tests → Failed 6 / Passed 14 (views still Node2D `_Draw`, no Sprite3D/BillboardMode.YBillboard/PixelsToUnits=1); keep-green ViewSync/ViewSyncEntity/ViewPool/SpriteRegistry 14/14 | ViewSyncNode → Node3D (PixelsToUnits=1f const); EnemyViewNode/OrganismViewNode Node3D + child Sprite3D (Billboard=FixedY i.e. YBillboard, PixelSize, child Position=ViewMath.SpriteQuadOffset) with guarded SpriteTextures.Get + unshaded placeholder fallback; CorpsePileViewNode members-scaled mound (MathF.Min(2f, 0.6f+0.25f·Members) preserved); ProjectileViewNode thorn-dot placeholder; view records Node2D?→Node3D? Node. Filter **20/20**; full Game.Tests **100/100**; Sim.Tests 284/284 |
| 5 | assertion-red — new ProjectConfigTests 2 tests: Failed 2 / Passed 0 (`renderer/rendering_method="forward_plus"` missing; `gl_compatibility` still present at pos 582) | project.godot lines 25–26 → `forward_plus` both desktop + mobile keys (no C# change). Filter **2/2**; full Game.Tests **102/102**; local gates under forward_plus: headless boot (`Bloomfall boot` + `Bloomfall sim tick`, no SCRIPT ERROR) and `--scripted-loop` (`Bloomfall scripted loop — wave 2 active`, no FAILED) — risk 1 neutral, no mobile fallback needed |
| 6 | evidence-missing (approved deviation from strict test-first, step 4 gotcha 4; no new tests) — all suites green but no AC 9 screenshot, no impl-report.md, no knowledge entry | Regression for the record (Sim 284/284, Game 102/102, Tool 57/57, build 0/0, sim diff empty) + real 2.5D view bugs fixed (MultiMesh per-kind lit materials, albedo alpha pin, camera Near/Far + fat AABBs, **Sprite3D.PixelSize = world-units-per-texel root cause** → PixelSize = SpriteCellPx/texel-width = 1, soil tint verified). Evidence: `evidence/ac9-wave1-2.5d.png` (127 KB, tick 117 wave 1); knowledge entry `PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md` |

## Files changed

From `git status --porcelain` + `git diff --stat` (17 tracked files, 768 insertions /
179 deletions, plus untracked artifacts):

**src/Bloomfall.Game/** (the story diff):
- `Scenes/Boot.cs` — Node3D root, Camera3D orthogonal deferred fit, screen-px picking chain (51 lines changed)
- `Scenes/Boot.tscn` — root Node2D → Node3D (single line; uid/binding byte-identical)
- `View/ViewMath.cs` — 3D pure core: XZ mapping, ortho fit, ray picking, interpolation re-pin (131 lines)
- `View/GridRenderer.cs` — GridMeshLayout pure core + Node3D MultiMesh ground, per-kind lit materials (178 lines)
- `View/ViewSyncNode.cs` — ViewSyncNode Node3D + Sprite3D/placeholder wiring, PixelsToUnits=1 (210 lines)
- `View/SoilTintView.cs` — Node3D tinted quad at lift 2, band-cache preserved (87 lines)
- `View/RotTileView.cs` — Node3D pooled rot-decal quads at lift 3 (81 lines)
- `View/EnemyView.cs`, `View/OrganismView.cs`, `View/CorpsePileView.cs`, `View/ProjectileView.cs` — view records Node2D? → Node3D? Node
- `project.godot` — lines 25–26 both renderer keys → forward_plus

**tests/Bloomfall.Game.Tests/**:
- `ViewMathTests.cs` (+7 3D tests), `SceneBindingTests.cs` (+Boot_Tscn_Root_IsNode3D), `ClickToPlantTests.cs` (Click_* → ClickScreenPx_* conversions) — modified
- `GridMeshLayoutTests.cs` (5), `ViewNodeBindingTests.cs` (6), `ProjectConfigTests.cs` (2) — new

**PROGRESS artifacts:**
- `PROGRESS/INDEX.md`, `PROGRESS/stories/M3a-003-25d-view-conversion/story.md` — modified (frontmatter)
- Story dir (untracked, carried onto branch): brief.md, story-plan.md, story-evaluation.md, impl-plan.md, impl-plan-evaluation.md, pipeline.json, worklog.md, evidence/ac9-wave1-2.5d.png
- `PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md` — new (AC 1)

**Data-adjacent:** `src/Bloomfall.Game/res/data` is SyncData's copy target; `data/` JSON unchanged this story, res/data tracked and clean (SyncData re-run at finish, no diff).

## Data changes

None — no `data/` JSON touched (renderer/view conversion only). SyncData run at finish produced no diff.

## Full verification (finish re-run)

- `dotnet build BLOOMFALL.sln` → **0 Warning(s), 0 Error(s)**
- `dotnet test tests/Bloomfall.Sim.Tests` → **Passed 284 / Failed 0** (net8.0)
- `dotnet test tests/Bloomfall.Game.Tests` → **Passed 102 / Failed 0** (net10.0)
- `dotnet test tests/Bloomfall.Tool.Tests` → **Passed 57 / Failed 0** (net8.0)
- `git diff --stat -- src/Bloomfall.Sim` → **empty** (AC 10)
- Stale-assembly checklist: SyncData → build 0/0 → headless gates (GUI checklist belongs to step 6b)

## Smoke gate (AC 1 / AC 8 local half)

Re-run at finish after SyncData + build, macOS background+sleep+kill (no `timeout`):

**Headless boot** (`--headless`, killed after 5 s) — log `/…/opencode/finish-boot.log`:
- `Bloomfall boot — run seeded, phase=Combat, data=…/src/Bloomfall.Game/res/data` ✅
- `Bloomfall sim tick — tick=60` … `tick=240` ✅ (present, grep-only per BACKLOG-003)
- 0 occurrences of `SCRIPT ERROR` / `FAILED` ✅

**Scripted loop** (`-- --scripted-loop`, killed after 30 s) — log `/…/opencode/finish-loop.log`:
- `Bloomfall scripted loop — planted (11,8) ok=True` ✅
- ticks 60–300; `Bloomfall scripted loop — Ready issued (ok=True)` ✅
- `Bloomfall scripted loop — wave 2 active` ✅ (required line)
- `Bloomfall wave advance — wave 1 cleared, wave 2 active` ✅
- 0 occurrences of `SCRIPT ERROR` / `FAILED` ✅

**Outcome: PASS** under forward_plus both keys — risk 1 (CI renderer-neutrality) confirmed
locally; D4 stands, no mobile fallback needed. **CI godot-boot half of AC 8 deferred to
the step-7 PR** (step 5 owns no commits; CI runs on the pushed branch).

## Key decisions pinned

- **D1** — tile footprint stays 64 px (1 world unit = 1 legacy px).
- **D2** — orthographic Camera3D, 60° pitch / 0° yaw, deferred ortho-size fit in first `_Process`.
- **D3** — sprites = YBillboard Sprite3D, 96×96 cells, bottom-center anchored at tile center.
- **D4** — renderer `forward_plus` (both desktop + mobile keys), headless CI renderer-neutral.
- **Pitch convention:** D2's "60° pitch" = 60° **from vertical (nadir)** = camera 30° above
  horizon → Godot `RotationDegrees.X = −30` (step-3 gotcha 1; pinned, not re-derived).
- **Sprite3D API adaptation (GodotSharp 4.8):** property is `Billboard` typed
  `BaseMaterial3D.BillboardModeEnum` — **FixedY is the YBillboard equivalent**; `PixelSize`
  is a float and means **world units per texel** (cycle-6 root cause: `PixelSize = 96` made
  each sprite a 9216-unit blob — now `SpriteCellPx / texelWidth = 1`); there is no `QuadOffset`
  property — bottom-center anchor done via Sprite3D child `Position = ViewMath.SpriteQuadOffset`
  (0, 48, 0).
- **MultiMesh API notes:** `UseColors` (plural); `MultiMeshInstance3D.Multimesh` (lowercase m);
  `TransformFormat` defaults to Transform2D (instance colors ignored in Transform3D draw);
  `UseColors` only settable while `InstanceCount == 0`; Unshaded `MaterialOverride` draws
  nothing on MultiMeshInstance3D → per-kind lit StandardMaterial3D albedo with alpha pinned to 1;
  fat per-kind CustomAABB (y-thickness 128) so flat instances survive the pitched ortho frustum.
- Cross-reference: `PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md` (AC 1 entry,
  D1–D4 + conventions).

## Deviations from plan

- **Cycle 6 RED = evidence-missing** (no test file) — approved deviation from strict
  test-first (step 4 gotcha 4); GREEN produced regression + AC 9 screenshot + knowledge entry.
- **CI godot-boot (AC 8 second half) deferred to step 7 PR** — step 5 makes no commits;
  local headless + scripted-loop gates (the merge gate for risk 1) pass.
- **AC 9 visual re-verification deferred to step 6b QA** — screenshot evidence exists; QA
  re-verifies in the GUI run per the stale-assembly checklist.

## Open issues / risks / follow-ups

1. **CI godot-boot on the PR** — step 7: confirm `godot-boot` job green with forward_plus on
   the pushed branch (local neutrality confirmed; CI is the authoritative check).
2. **Step 6b QA visual re-verification** of AC 9 (2.5D wave-1 march, sprite visibility, HUD
   readability) via the GUI run + stale-assembly checklist.
3. **Sprite coverage completion is M3a-005** — entities without a sprite currently render the
   unshaded placeholder quad (guarded `SpriteTextures.Get` → `ViewPlaceholders`); M3a-005
   fills the sprite set.
4. Story.md frontmatter drift between steps (hashes `414ef2a9` → `04c62166` → `47291b2c`) —
   reconciled at step 2; dispatch provenance copied verbatim throughout.

## Loop 1 (QA FAIL re-dispatch — BUG-01)

Provenance unchanged by loop 1 (copied verbatim from the re-dispatch): HEAD `381be7a`,
impl-plan sha256-first-8 `818e376e`. Branch `sdlc/M3a-003-25d-view-conversion` @ `381be7a`
+ uncommitted work (loop-1 changes uncommitted; step 7 owns commits).

### Trigger

Step 6b QA **FAIL** — TC-10, `bugs/BUG-01.md` (MAJOR):

- Grid rendered at **2× the pick-mapping pitch**: Godot 4.8 ortho `size` is the **FULL**
  viewport height, but `ViewMath.FitCamera`/`WorldToScreen`/`TileFromScreen` treated it as
  half-height → render px/unit 648/475.2 = 1.3635 (87.3/44 px per tile) vs pick mapping
  43.6/21.8 px per tile; tile (0,0) rendered off-screen at (−461,−23); **both vents
  off-screen** (north y ≈ −2, east x ≈ 1569).
- `Ground_Base` albedo rendered **pixel-identical to the clear color** (QA-measured
  (87,60,31) in-run / (83,61,36) capture): south-row diff 0 < 10 — base soil visually
  nonexistent (magenta `MaterialOverride` probe proved the MultiMesh draws).
- Lane tint diff 6 < 8 (`SoilTintView` alpha 0.35 read as a near-invisible band).
- Pre-existing, not QA-induced: the step-5 `evidence/ac9-wave1-2.5d.png` shows the same defect.

### Cycle L1-A — ortho full-height re-pin

**RED** (test worker, ping-pong 1 empty + ping-pong 2 test typo): `ViewMathTests.cs` pins
re-pinned to full-height semantics — Size **950.4** @1152×648 (was 475.2), **1267.2** @800×600
(was 633.6), plus new `OrthoFit_FullHeightSemantics_GodotConvention` (px/unit 0.68182, tile
pitch (43.636, 0) / (0, 21.818) / diagonal (43.636, 21.818), corners (74.2,160.4) +
(1077.8,487.6) and both vents on-screen, height-binding discriminator `FitCamera(800,4000)`
== **2200**). Filter run: **Failed 3 / Passed 10 / Total 13** — assertion-red on exactly the
three Size pins (current code 475.2 / 633.6 / 1100). Ping-pong 1: first worker reply claimed
completion with empty artifacts (no test edits, filter still 12/12 green) — re-dispatched.
Ping-pong 2: test typo at `ViewMathTests.cs:178` — stray `* 0.5f` in
`viewMathPxPerUnit = X / (Size·aspect·0.5)` made the consistency pair algebraically
unsatisfiable (demanded Size ≥ 648000 vs pin 950.4); fixed to `X / (Size·aspect)` →
13/13 green against the landed src fix.

**GREEN** (code worker): `ViewMath.FitCamera` → `Size = max(gridW·margin/aspect,
projectedHeight·margin)` (full-height; golden 950.4, resize 1267.2, tall-discriminator 2200);
camera position unchanged (768, 1000, 2244.05); `WorldToScreen`/`TileFromScreen` rewritten with
explicit half-extents `halfW = Size·aspect/2`, `halfH = Size/2` — screen mapping numbers
**unchanged** (43.636/21.818 px per tile, corners, vents, all-384 round-trip). `TileFromRay`,
`EnemyRenderPositionWorld`, `TileCenterWorld`, legacy Vector2 pins, interpolation world pin
(800, 0, 129.6) untouched. `Boot.cs` `_camera.Size = _fit.Size` is a direct assignment — **no
Boot change needed**. Verified: ViewMathTests **13/13** filter, full Game.Tests **103/103**
(= 102 + FullHeightSemantics), Sim 284/284, Tool 57/57, build 0/0, sim diff empty.

### Cycle L1-B — contrast / lighting

**RED** (test worker): new `tests/Bloomfall.Game.Tests/GridContrastTests.cs`, 4 source-text
pins (SceneBindingTests/ProjectConfigTests pattern, no Godot instantiation). Filter run
`--filter FullyQualifiedName~GridContrastTests` → **Failed 4 / Passed 0**: no `WorldEnvironment`
in Boot.cs, no `AmbientLight`, `TintAlpha` 0.35 < 0.5, `AmbientCompensation` 3 > 1.5.

**GREEN** (code worker, src/Bloomfall.Game only):

- `Boot.cs` `_Ready` builds an explicit programmatic **WorldEnvironment** (before this NO
  WorldEnvironment existed anywhere — project.godot has no environment section, Boot.tscn is a
  bare Node3D — which is why lit Ground_Base albedo matched the engine default clear color):
  `BackgroundMode = BGMode.Color`, `BackgroundColor = new Color(0.04f, 0.05f, 0.09f)` (dark
  night ≈ (10,13,23)), `AmbientLightSource = AmbientSource.Color`, `AmbientLightEnergy = 1.0f`,
  `AmbientLightColor = new Color(0.35f, 0.38f, 0.45f)` (cool night fill; no sky to sample).
  Plus a **DirectionalLight3D** ("NightLight", rotated −90° about X → straight down onto the
  +Y-facing ground quads at N·L = 1; ambient alone left lane-vs-base delta below threshold).
  Light energy tuned **1.0 → 1.25** for QA margin (first capture passed all criteria but the
  (3b) lane-vs-base margin was thin: diff 10 vs required 8 → 12 at 1.25).
- `GridRenderer.cs` `AmbientCompensation` **3f → 1.5f** (×3 clamped Vent/Heartwood/RootNode at
  full brightness and landed Ground_Base exactly on the clear color; 0.65·1.5 = 0.975 max keeps
  every marker in range). Lit StandardMaterial3D albedo path + `MaterialOverride` on
  MultiMeshInstance3D **kept** — cycle-6 gotcha: Unshaded `MaterialOverride` on
  MultiMeshInstance3D draws nothing.
- `SoilTintView.cs` `TintAlpha` **0.35f → 0.5f** (QA measured lane-vs-base diff 6 < 8 at 0.35).

Godot 4.8 API notes found by compiling: nested enums are **not** `*Enum`-suffixed in
GodotSharp 4.8 — `Environment.BGMode.Color` (not SolidColor/BGModeEnum) and
`Environment.AmbientSource.Color` (not AmbientLightSourceEnum); `Godot.Environment` must be
fully qualified (CS0104 ambiguity with `System.Environment`); light class is `DirectionalLight3D`.

Verified: GridContrastTests **4/4** filter, full Game.Tests **107/107** (= 103 + 4), Sim
284/284, Tool 57/57, build 0/0, sim diff empty.

### QA-criteria evidence (loop-1 provisional — QA re-runs step 6b)

Forced-1152×648 GUI capture under the L1-A re-pin; temporary `--qa-shot` hook added to Boot.cs
for the capture, then **STRIPPED** (0 hook refs remain — grep-verified at this finish). QA hook
B three-frame pattern (entities off @28 → ref @30, on @148 → a @150, b @330 + quit;
GetTexture().GetImage() two-frame settle). Evidence:
`PROGRESS/stories/M3a-003-25d-view-conversion/evidence/L1B-loop1.{ref,a,b}.png` (ticks
29/109/225) + `L1B-loop1.log` + `L1B-loop1.pil.log`. Runtime probe `QA-CAM size=950.4`
(L1-A re-pin active), `QA-GRID` all 5 Ground_* visible: Base 358 / Lane 15 / Vent 2 / RootNode 8
/ Heartwood 1; bg(5,5) = (10,13,23). **All 10 TC-10 pixel criteria PASS**:

| Criterion | Measured | Required |
|-----------|----------|----------|
| (2c) south row (598,488) = (111,85,56) vs bg diff | **101** | ≥ 10 ✅ |
| (3b) lane (598,226) = (124,94,62) vs base (554,226) = (112,86,57) diff | **12** | ≥ 8 ✅ |
| heartwood (598,335) = (174,221,106) vs base (554,313) = (139,151,91) diff | **70** | ≥ 8 ✅ |
| grid-top (598,100) vs bg diff (edge ≈ 149, grid starts below probe) | **0** | < 10 ✅ |
| vents on-screen: north (598,160) = (204,106,78) / east (1077,335) = (202,105,77) diffs | **194 / 192** | ≥ 10 ✅ |
| corners (74,160) / (1078,488) diffs | **102 / 101** | ≥ 10 ✅ |
| sprite band x∈[565,631] y∈[90,292]: pixels \|a−ref\| ≥ 15 | **7310** | ≥ 30 ✅ |
| march band: pixels \|b−a\| ≥ 10 | **7379** | ≥ 10 ✅ |

### Loop-1 files changed

Confirmed against `git status --porcelain` / `git diff --stat` (cumulative story diff vs main;
loop-1 edits land on top of cycles 1–6):

- `src/Bloomfall.Game/View/ViewMath.cs` — L1-A: `FitCamera` full-height `Size` formula,
  half-extent `WorldToScreen`/`TileFromScreen` (screen numbers unchanged)
- `src/Bloomfall.Game/Scenes/Boot.cs` — L1-B: programmatic WorldEnvironment + DirectionalLight3D
  (temporary `--qa-shot` hook added then stripped; 0 hook refs remain)
- `src/Bloomfall.Game/View/GridRenderer.cs` — L1-B: `AmbientCompensation` 1.5f
- `src/Bloomfall.Game/View/SoilTintView.cs` — L1-B: `TintAlpha` 0.5f
- `tests/Bloomfall.Game.Tests/ViewMathTests.cs` — L1-A: Size pins 950.4/1267.2 +
  `OrthoFit_FullHeightSemantics_GodotConvention` (13 tests)
- `tests/Bloomfall.Game.Tests/GridContrastTests.cs` — L1-B: new, 4 text pins

### Loop-1 verification (finish re-run)

- `dotnet build BLOOMFALL.sln` → **0 Warning(s), 0 Error(s)**
- `dotnet test tests/Bloomfall.Sim.Tests` → **Passed 284 / Failed 0** (net8.0)
- `dotnet test tests/Bloomfall.Game.Tests` → **Passed 107 / Failed 0** (net10.0; = 103 + 4 GridContrastTests)
- `dotnet test tests/Bloomfall.Tool.Tests` → **Passed 57 / Failed 0** (net8.0)
- `git diff --stat -- src/Bloomfall.Sim` → **empty** (AC 10)
- Stale-assembly checklist: SyncData synced → build 0/0 → headless gates below (GUI checklist belongs to step 6b).

**Smoke gate re-run (forward_plus), macOS background+sleep+kill:**

Headless boot (`--headless`, killed after 5 s) — log `…/opencode/finish-loop1-boot.log`:
- `Bloomfall boot — run seeded, phase=Combat, data=…/src/Bloomfall.Game/res/data` ✅
- `Bloomfall sim tick — tick=60` … `tick=240` (4 lines) ✅
- 0 occurrences of `SCRIPT ERROR` ✅

Scripted loop (`-- --scripted-loop`, killed after 30 s) — log `…/opencode/finish-loop1-loop.log`:
- `Bloomfall scripted loop — planted (11,8) ok=True` ✅
- ticks 60–300; `Bloomfall scripted loop — Ready issued (ok=True)` ✅
- `Bloomfall scripted loop — wave 2 active` ✅ (required line)
- `Bloomfall wave advance — wave 1 cleared, wave 2 active` ✅
- 0 occurrences of `SCRIPT ERROR` / `FAILED` ✅

**Outcome: PASS** under forward_plus — BUG-01 fixed, smoke gate still green.

### Deferred

- **CI godot-boot** (AC 8 second half) → step 7 PR (step 5 owns no commits).
- **Step 6b QA re-run of TC-10** with re-derived pixel coords — screen math unchanged under
  the re-pin: `screenX = 74.2 + 43.6·x`, `screenY = 160.4 + 21.8·y` @1152×648. The loop-1
  capture above is provisional evidence, not the gate.

### Ping-pong accounting

- **L1-A: 2 of 2 used** — ping-pong 1: first test worker reply claimed completion with empty
  artifacts (no test edits; filter still 12/12 green) → re-dispatch produced the real RED
  (Failed 3 / Passed 10 / Total 13); ping-pong 2: test typo BLOCKED (stray `* 0.5f` at
  ViewMathTests.cs:178, algebraically unsatisfiable) → test worker fixed it, 13/13.
- **L1-B: 0** — RED and GREEN both landed first try.
- No escalations.