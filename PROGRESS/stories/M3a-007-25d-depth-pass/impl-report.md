---
story-key: M3a-007-25d-depth-pass
step: 5
subject: PROGRESS/stories/M3a-007-25d-depth-pass/impl-plan.md
subject-revision: f749d8d + 254cf72b
produced-at: 2026-12-25 14:22
---

# Implementation Report: M3a-007-25d-depth-pass

## Branch

`sdlc/M3a-007-25d-depth-pass` (off main @ `f749d8d`). All work uncommitted — step 7
owns commits/PR. Provenance (copied verbatim from dispatch): HEAD `f749d8d`,
impl-plan subject-revision `f749d8d + 254cf72b`.

## Summary

5/5 TDD cycles green in split mode (test workers RED / code workers GREEN,
orchestrator-verified; cycle 5 = knowledge record + gate sweep + GUI evidence).
Full verification at finish: build 0 warn / 0 err; Bloomfall.Sim.Tests **309/309**,
Bloomfall.Game.Tests **129/129** (baseline 120 + 9 new), Bloomfall.Tool.Tests
**57/57**; `git diff --stat -- src/Bloomfall.Sim` **empty**. Godot smoke gate
(headless, fresh Debug assembly): boot line + 5 sim ticks (60–300), 0 canaries —
**PASS**. GUI evidence `evidence/depth-pass-wave1.png` (1152×648) captured via the
`--sprite-qa` hook; lane-vs-base contrast re-measured worst **11/255 ≥ 8** — no
retune needed.

### AC coverage

| AC | Status | Where satisfied |
|----|--------|-----------------|
| 1. Six view decisions recorded in knowledge entry | ✅ | `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` (cycle 5) — all six fields named: extrusion 16 units top-face y = 0 downward; side-albedo via straight-down light N·L + SSAO; shadows ShadowEnabled/Orthogonal/MaxDistance 4000; SSAO radius 32 / intensity 2.0; camera pitch 50°/yaw 10° rotation (−40,10,0) + ortho Size re-derivation; orthographic kept |
| 2. Tile extrusion (height, downward, AABB, golden counts) | ✅ | `ExtrusionDepth_Pinned16_QuarterTile` + `BoxGeometry_TopFaceAtZero_ExtrudesDownward` + `GridRenderer_ExtrudedBoxBuild` (cycles 2–3 GREEN); `KindCounts_GoldenMap` 358/15/2/8/1 = 384 guard green; GUI sides visible in `evidence/depth-pass-wave1.png` |
| 3. Shadows + AO live (no crash under dummy rasterizer) | ✅ | `Boot_Light_ShadowsEnabled_ExtentsCoverGrid` + `Boot_Environment_SsaoEnabled` source pins (cycle 4 GREEN); headless smoke gate = AC 3 crash proof (cycles 3/4 + finish re-run: 5 ticks, 0 SCRIPT ERROR); `GridContrastTests` 4 structural pins green |
| 4. Camera re-pitched/yawed, picking exact | ✅ | `PitchAndYaw_RePinned`, re-pinned OrthoFit trio (Size 1045.985/1394.646, camera (1034.044, 1285.575, 2020.813)), `WorldToScreen_YawAware_TilePitchAndCorners`, `TileFromScreen_AllTiles_RoundTrip` (kept green), `TileFromRay_PinnedOblique_FromNewCamera` (cycles 1–2 GREEN); Boot.cs rotation (−40, 10, 0) pin (cycle 4) |
| 5. Gates green (build + 3 suites + headless smoke + empty sim diff) | ✅ | Cycle 5 gate sweep + finish re-run below |
| 6. Screenshot evidence + contrast ≥ 8/255 | ✅ | `evidence/depth-pass-wave1.png` (1152×648, ~tick 540 wave-1 march) + `evidence/depth-pass-wave1.pil.log`; worst lane-vs-base diff **11/255 ≥ 8** (heartwood-vs-base 132); manual inspection: extruded sides visible, sprites face camera, SSAO contact darkening; visual re-verification deferred to step 6b QA |

## Cycles executed (RED/GREEN evidence, from worklog)

| Cycle | RED (kind, what failed) | GREEN (implemented, verify) |
|-------|-------------------------|------------------------------|
| 1 | compile-red + assertion-red — ViewMathTests re-pin/pitch block: `dotnet build` CS0117 'ViewMath' does not contain a definition for 'YawDegrees'; with the assertion temporarily commented, filter `PitchAndYaw|OrthoFit` **Failed 4/4** (pitch 60 vs 50; Size 950.4 vs 1045.985; 1267.2 vs 1394.646; px/unit mismatch) | ViewMath.cs: PitchDegreesFromVertical 60→50, new `YawDegrees = 10f`, SinYaw/CosYaw/SinElev/CosElev + CameraForward/CameraRight/CameraUp basis; FitCamera rotated extents (widthExtent 1690.480, heightExtent 819.663) → **Size 1045.985 @1152×648 / 1394.646 @800×600**, camera **(1034.044, 1285.575, 2020.813)**; WorldToScreen/TileFromScreen compile-fixed per C1↔C2 split. Filter **4/4**; suites Sim 309 / Game 121 / Tool 57 |
| 2 | assertion-red — new `WorldToScreen_YawAware_TilePitchAndCorners`: tile pitch (1,0)−(0,0) expected (39.05, 4.43) ±0.05, got (39.0, 0) (zero y drift, x drift 39.65; corner (0,0) off-screen at x ≈ −44.8); filter `WorldToScreen|TileFromScreen|TileFromRay` Failed 1 / Passed 3 (round-trip + camera-agnostic ray pins green by construction) | ViewMath.cs: yaw-aware dot-product form — v = world − CameraPosition; screenX = W/2 + v·CameraRight/halfW·W/2, screenY = H/2 − v·CameraUp/halfH·H/2 (BUG-01 full-height half-extents kept); TileFromScreen origin = CameraPosition + r·(ndcX·halfW) + u·(ndcY·halfH), dir = CameraForward → TileFromRay. Tile pitch (39.05, 4.43)/(−6.88, 25.11)/(32.16, 29.52), corners (178.6, 84.9)/(1076.7, 186.7)/(75.3, 461.3)/(973.4, 563.1) pinned. Filter **4/4**; suites Sim 309 / Game 123 / Tool 57 |
| 3 | compile-red + assertion-red — GridMeshLayoutTests: CS0103 'ExtrusionDepth' + 'BoxCenterWorld' missing; with missing symbols stubbed, filter GridMeshLayout 7/8 — `GridRenderer_ExtrudedBoxBuild` fails Assert.Contains "BoxMesh" (GridRenderer.cs still QuadMesh) | GridMeshLayout: `ExtrusionDepth = 16f` (= TileSizePx/4) + pure `BoxCenterWorld(Vec2i)` (Y = −8 → top face y = 0); GridRenderer.Setup: BoxMesh (64×16×64) for ground kinds Base/Lane with BoxTransform + BoxCenterWorld, markers (Vent/RootNode/Heartwood) stay flat quads at MarkerLift = 1 (orchestrator ambiguity resolution); CustomAabb re-derived min (−64, −80, −64) / size (1664, 144, 1152); Transform3D + per-kind lit MaterialOverride + golden counts kept. Filter **8/8**; suites Sim 309 / Game 126 / Tool 57; headless smoke clean (5 ticks, no SCRIPT ERROR) |
| 4 | assertion-red — ViewNodeBindingTests 3 new Boot source pins: filter ViewNodeBindingTests **Failed 3 / Passed 6** — no ShadowEnabled in NightLight block / no SsaoEnabled in environment block / camera yaw still 0f | Boot.cs: camera RotationDegrees yaw 0f → ViewMath.YawDegrees → **(−40, 10, 0)** (Near 1f/Far 6000f kept); NightLight += ShadowEnabled = true, `DirectionalLight3D.ShadowMode.Orthogonal` (nested enum, compile-verified), DirectionalShadowMaxDistance = 4000f (rotation (−90,0,0) + energy 1.25f unchanged); Environment += SsaoEnabled = true, SsaoRadius = 32f, SsaoIntensity = 2.0f. Filter **9/9**; suites Sim 309 / Game 129 / Tool 57; headless smoke = AC 3 crash proof (shadows + SSAO clean under dummy rasterizer) |
| 5 | evidence-missing (evidence cycle per plan, no new tests) — all suites green but no knowledge entry, no screenshot, no contrast re-measurement | Knowledge entry `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` (all six AC 1 fields named); gate sweep (build 0/0, Sim 309 / Game 129 / Tool 57, SyncData + Debug build clean, headless smoke boot + 5 ticks / 0 canaries, sim diff empty); GUI evidence `evidence/depth-pass-wave1.png` (1152×648) via `--sprite-qa` (pinned log lines fired verbatim: "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2" + "plant (11,8) ok=True", 9 ticks); contrast re-measured from the PNG: lane-vs-base diffs 17/18/11/11 → worst **11/255 ≥ 8 PASS**, heartwood-vs-base 132, bg(5,5) (11,13,22) ≈ M3a-003 ± SSAO dither; **no retune needed**; manual inspection confirms angled yaw board, visible extruded sides (south-end dark band), sprites face camera, SSAO contact darkening |

## Files changed

From `git status --porcelain` + `git diff --stat` (8 tracked files, 748 insertions /
151 deletions, plus untracked knowledge entry + evidence dir):

**src/Bloomfall.Game/** (the story diff):
- `View/ViewMath.cs` — pitch 50°/yaw 10° basis (CameraForward/Right/Up), FitCamera rotated extents (Size 1045.985/1394.646, camera (1034.044, 1285.575, 2020.813)), yaw-aware WorldToScreen/TileFromScreen dot-product form (114 lines)
- `View/GridRenderer.cs` — GridMeshLayout.ExtrusionDepth = 16f + BoxCenterWorld; BoxMesh ground build (top face y = 0), flat marker quads kept, fat AABB (−64,−80,−64)/(1664,144,1152) (93 lines)
- `Scenes/Boot.cs` — camera rotation (−40, 10, 0) via ViewMath.YawDegrees; NightLight ShadowEnabled + DirectionalLight3D.ShadowMode.Orthogonal + MaxDistance 4000f; Environment SsaoEnabled/32f/2.0f (35 lines)

**tests/Bloomfall.Game.Tests/**:
- `ViewMathTests.cs` — pitch/yaw re-pin + OrthoFit re-pins + WorldToScreen yaw-aware + oblique ray pins (200 lines changed)
- `GridMeshLayoutTests.cs` — ExtrusionDepth/BoxGeometry/ExtrudedBoxBuild pins (+64)
- `ViewNodeBindingTests.cs` — 3 Boot source pins: shadows/SSAO/camera rotation (+73)

**PROGRESS artifacts:**
- `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` — new (AC 1, six fields)
- `PROGRESS/stories/M3a-007-25d-depth-pass/evidence/depth-pass-wave1.png` + `depth-pass-wave1.pil.log` — new (AC 6)
- `PROGRESS/stories/M3a-007-25d-depth-pass/worklog.md` — modified (step-1→5 entries)
- `PROGRESS/stories/M3a-007-25d-depth-pass/pipeline.json` — pre-existing modification, left alone

## Data changes

None — no `data/` JSON touched (view/depth pass only). SyncData re-run at finish
produced no diff (`src/Bloomfall.Game/res/data` clean).

## Full verification (finish re-run, 2026-12-25)

- `dotnet build BLOOMFALL.sln` → **0 Warning(s), 0 Error(s)**
- `dotnet test tests/Bloomfall.Sim.Tests` → **Passed 309 / Failed 0** (net8.0)
- `dotnet test tests/Bloomfall.Game.Tests` → **Passed 129 / Failed 0** (net10.0; baseline 120 + 9 new)
- `dotnet test tests/Bloomfall.Tool.Tests` → **Passed 57 / Failed 0** (net8.0)
- `git diff --stat -- src/Bloomfall.Sim` → **empty**
- Stale-assembly checklist: SyncData → `dotnet build src/Bloomfall.Game` (Debug) 0 err → headless gate below (GUI checklist belongs to step 6b)

## Smoke gate

SyncData + Debug build, then headless run (background + SIGTERM at 8 s; macOS has no
`timeout(1)` — exit **143 expected**). Log `/…/opencode/finish-smoke-M3a-007.log`:

- `Bloomfall boot — run seeded, phase=Combat, data=…/src/Bloomfall.Game/res/data` ✅
- `Bloomfall sim tick — tick=60` … `tick=300` (5 lines) ✅
- 0 occurrences of `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script` ✅

**Outcome: PASS** — shadows (ortho, max dist 4000) + SSAO (radius 32, intensity 2.0)
build clean under the dummy rasterizer (AC 3 crash proof). CI `godot-boot` half
deferred to the step-7 PR (step 5 owns no commits).

## Deviations from plan

- **C1↔C2 split wrinkle (flagged at step 4):** replacing ElevSin/ElevCos in C1 forced
  the WorldToScreen/TileFromScreen compile-fix in C1; the full yaw-aware dot-product
  rewrite + pins landed in C2. Both cycles green; no pins lost.
- **Cycle 3 marker ambiguity:** plan said "markers stay flat quads" while the shared
  mesh swapped to BoxMesh — orchestrator resolved: ground kinds (Base/Lane) BoxMesh,
  marker kinds (Vent/RootNode/Heartwood) flat quads at MarkerLift = 1. No pin covers
  it either way; AC 2 satisfied.
- **Cycle 5 RED = evidence-missing** (no test file) — the plan's cycle 5 is a knowledge/
  gates/evidence cycle (M3a-003 cycle-6 precedent); GREEN produced knowledge entry +
  screenshot + contrast re-measurement.
- **`--resolution 1152x648` flag didn't take** on this host (window stayed at the
  M3a-003 default 576×356 pt); the content crop still lands on exactly 1152×648
  because the 576×324 content viewport is exactly 16:9 → ortho Size is exactly the
  pinned 1045.985 (verified in the pil.log Python port).
- **heightExtent rounding:** plan 819.663 vs step-4 recomputation 819.661 (unpinned
  rounding); implementation pins ±0.01 on Size, both consistent.
- **No commits** — step 7 owns commits/PR; all work uncommitted on the branch.
- **pipeline.json** pre-existing modification left untouched (not story-owned).

## Gotchas (GodotSharp 4.8 / host)

- `Vector3.Dot` is an **instance method** (`v.Dot(b)`); static `Vector3.Dot(a, b)` is CS1501 (cycle 2).
- `DirectionalLight3D.ShadowMode` is a **nested enum** with values Orthogonal/Parallel2Splits/Parallel4Splits — NOT the *Enum-suffixed `ShadowOrthogonal` spelling the plan guessed; compile-verified by reflection probe (cycle 4).
- `Environment.SsaoEnabled/SsaoRadius/SsaoIntensity` PascalCase, as planned (cycle 4).
- Host: no `timeout(1)` — background + sleep + kill (exit 143 expected); the shell tool reaps nohup'd children when the command exits non-zero — keep launch → bounds → capture → kill in ONE exit-0 command (cycle 5).
- `screencapture -R` takes POINTS (÷2 Retina); titlebar 64 px → content crop rows 64..712.

## Open issues / follow-ups

1. **Step 6b QA visual re-verification** of AC 6 (angled board, extruded sides, sprite
   visibility, contrast) via the GUI run + stale-assembly checklist; the cycle-5
   capture is provisional evidence.
2. **CI `godot-boot`** on the step-7 PR — local headless gate green; CI is authoritative.
3. **M3a-003 "pinned 12/255" nuance:** that figure is a QA pixel measurement, not an
   xunit constant; re-measured 11/255 here through the same tint (criterion ≥ 8) —
   GridContrastTests structural pins untouched.

## Key decisions pinned (knowledge entry cross-reference)

`PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` — six fields: (1) extrusion 16
units = TileSizePx/4, top face y = 0 extruding downward, BoxMesh ground + flat marker
quads, AABB (−64,−80,−64)/(1664,144,1152); (2) side-albedo via straight-down light
N·L (top 1, sides 0) + SSAO contact darkening, no per-face albedo tricks; (3) shadows
ShadowEnabled / Orthogonal / DirectionalShadowMaxDistance 4000f / energy 1.25f
unchanged; (4) SSAO radius 32f / intensity 2.0f on the programmatic WorldEnvironment;
(5) camera pitch 50° from vertical / yaw 10°, rotation (−40, 10, 0), ortho Size
1045.985 @1152×648 & 1394.646 @800×600, camera (1034.044, 1285.575, 2020.813);
(6) orthographic kept.