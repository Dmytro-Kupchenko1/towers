---
story-key: VIS-003-environment-repin
step: 6a
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: 03610e5 + eb8c9a02 + 3f54123e + 3b8c7828
produced-at: 2026-12-26 09:40
---

# Manual Test Plan: VIS-003-environment-repin (REV 4 — FINAL QA re-run, QA loop 3)

**Revision 4 of the plan — this is the plan for the FINAL QA re-run.** QA loop 2
(the final allowed re-run under the max-2-loops rule) ran the REV 3 plan and
FAILED ×3 on the shipped frame: BUG-08 (column seams render as BRIGHT background
void +35.1/+35.6/+31.7), BUG-09 (vent_east base contact ring inverted: +39.8
fog-on / +0.6 fog-off vs the ≤ −2 bar), BUG-10 (soil still ember-warm fog-on:
R−G = 16.0 ≥ 8). The orchestrator escalated; the human chose **Option A** — one
more step-5 loop, then this final QA re-run (if QA fails again, Option B: accept
+ re-pin + ship). Step 5 loop 3 (cycles L8–L9) fixed all three and the rig
values CHANGED AGAIN. Every expected value below is re-derived from the current
source — verified line-by-line against `Boot.cs` / `GridRenderer.cs` /
`HudModel.cs` / the four pin test files — and from `impl-report.md`'s loop-3
bug-fix mapping. Loop-2-final failures become pass criteria here: a run that
reproduces any loop-2-final measurement is a FAIL.

Current rig (what renders, what QA must verify): Boot.cs `WorldEnvironment` —
warm BG (0.30,0.21,0.12) solid, warm ambient (0.75,0.62,0.38), AgX + exposure
1.0, glow 0.35/0.10, exponential fog **density 0.00004 / FogLightEnergy 1.0
UNCHANGED** (BUG-04 fix kept), **FogLightColor (0.72,0.60,0.38)** — R cooled
(0.80,0.58,0.34) → (0.72,0.60,0.38), R−G 0.22 → 0.12, at constant Rec.709
luminance ≈ 0.609 vs the old 0.610 (BUG-10 fix: the fog cools its R bias
WITHOUT thinning, so the far−near delta survives by construction), SSAO 20/3.0
unchanged; KeyLight (−55°, 1.25, (0.90,0.80,0.55), shadows on/ortho/4000)
declared FIRST + FillLight (−90°, 0.35, shadows off). `GridRenderer`:
`AmbientCompensation = 1.0f`, `SeamGap = 8f` (unchanged from loop 2), marker
albedos unchanged (Lane (0.34,0.26,0.16), Vent (0.22,0.12,0.08), Heartwood
(0.30,0.72,0.26) G/R 2.4, RootNode (0.26,0.55,0.28) G/R 2.12, Tile
(0.13,0.16,0.12)), **NEW: the `GroundVoid` slab** — `VoidMargin = 96f`,
`VoidColor = (0.045,0.05,0.04)` (Rec.709 lum ≈ 0.048 ≈ 0.32× Tile 0.151), one
BoxMesh slab spanning grid + 2×96 margin on every side × ExtrusionDepth thick,
**top face at y = −16.25** (0.25 below the box bottoms, no z-fight; SSAO 20/3.0
creases the slab edges) — BUG-08/09 fix: every ray leaking out the extrusion
bottom (column-seam slots), every grid-edge gap, and the off-grid ring band now
lands on the dark slab instead of the background. `HudModel`: band-1 soil hue
`SoilHues[1]` "#7d7a30" → **"#6e7a30"** (olive-green, sRGB R−G = −12, G-
dominant; BUG-10 fix — the 0.5-alpha tint contribution flips from +1.5 to −6
encoded R−G).

What manual QA adds over the **151** automated facts in
`tests/Bloomfall.Game.Tests` (141 baseline + 3 loop-1 + 5 loop-2 + 2 loop-3
facts: `GridRenderer_VoidSlab_DarkUnderGrid`, `Boot_FogLightColor_RCool_BUG10`):
the **actually rendered warm frame** (headless dummy rasterizer proves no-crash
only — every visual claim in ACs 1–5 is a GUI-screenshot claim), the
**lane-vs-base pixel re-measurement** under the rig (old 12/255 navy number NOT
carried forward), and the **blast-radius diff audit** (Boot.cs/GridRenderer.cs/
HudModel.cs/test pins changed; sim, ViewMath, SoilTintView, data, project.godot
untouched).

## Loop-2-final failure measurements → loop-3 (final) pass criteria

| Bug | Loop-2-final measured (FAIL) | Loop-3 final pass criterion |
|---|---|---|
| BUG-08 column seams (TC-07 d) | column seams (180,447)/(258,456)/(415,474) fog-on **+35.1/+35.6/+31.7 BRIGHTER** vs tile-centre lum ≈ 95 — the 8f x-gap at 40° elevation showed the fog-dimmed background through the slot (±X walls get zero key); row seams passed at −2.6/−2.9 (loop-2 FAIL 1.8, loop-1 0.0) | TC-07 (d): ALL THREE column-seam probes 3×3 mean luminance ≤ tile-centre mean − 2; the GroundVoid slab (top y = −16.25, lum ≈ 0.32× Tile) catches the ~59% of x-slot rays that leaked to sky → impl-report expects patch ≈ **40–70**, delta ≈ **−25..−55**; row seams (547,502)/(620,510) must STILL be ≤ tile-centre − 2 (loop-2-final −2.6/−2.9 — preserved by construction: every z-slot ray hits the south tile's key-lit north face within descent ≤ 6.8 < slab depth, slab invisible through row seams). Record every probe's delta |
| BUG-09 vent_east ring (TC-07 d2) | east ring (1039,387) 3×3 lum **135.5 vs soil 95.7 = +39.8 BRIGHTER** (need ≤ 93.7); fog-off **88.7 vs 88.2 = +0.6** (need ≤ 86.2); ring probes sit on the grid-edge gap (vent_east is tile (23,8), the LAST column) where the old rig showed raw background | TC-07 (d2): the slab extends 96 past the grid edge — both ring probes now reveal the slab, not sky. East ring ≤ soil (780,386) 5×5 mean − 2 **fog-on** (impl-report expects ring ≈ **40–55 vs soil ≈ 95.7 → ≈ 40 points of margin**); fog-off control ≤ soil − 2 too (expects ≈ **28–35 vs ≈ 86.2 → ≈ 50 points of margin**). West ring (1003,387) recorded for reference. Vent tile top itself untouched (TC-07 a) |
| BUG-10 soil ember-warm (TC-07 e) | soil (581,234) 5×5 fog-on **R−G = 16.0 ≥ 8** (loop-2 FAIL 43.0 → olive hue helped but the warm FogLightColor (0.80,0.58,0.34) re-adds ≈ +9 R bias at ~7–9% fog depth); fog-off control 7.1 PASSES — rig+albedo floor fine | TC-07 (e): soil R−G < 8 fog ON; impl-report projects ≈ **4.4** (16.0 − 4.1 fog bias − 7.5 tint Δ) — **a projection, not a GUI measurement: the tightest margin of the round (≈ 3.5 points over the bar). Record the EXACT measured value.** If it measures ≥ 8, the next levers are the IMPLEMENTER's fallback (cool fog R−G further 0.12 → 0.08, or push band-1 hue more G-dominant — both without touching fog luminance/delta), NOT a QA re-pin. Fog-off control: G-dominant floor ≈ −0.4 expected |
| BUG-04 lane contrast (TC-06 d) — FIXED loop 2 | lane_east fog-on 19 / lane_north 45 / fog-off control 23 — all PASS | Keep the re-measurement: BOTH lanes fog-on max-channel diff ≥ 8; fog luminance unchanged by the loop-3 fix (constant Rec.709 lum), so impl-report expects the values preserved at ≈ **19 / 45** fog-on (record exact values beside loop-2-final's) |
| BUG-01 fog wash (loop 1) — FIXED, re-verified loop 2 | bg (184,144,94) R−B = 90, far−near delta 3.6, far R>G>B all pass | Keep: TC-06 (a) bg R>G>B AND R−B ≥ 12 fog ON — fog R cooling shifts bg R−B from 90 to impl-report's expected ≈ **82**, still ≥ 12; (c) far−near delta ≥ 2 + far R>G>B — **≈ 3.6 preserved by construction** (fog luminance 0.609 ≈ 0.610 at constant density/energy); the human-authorized far−near re-pin fallback was NOT needed — no re-pin in this plan |
| BUG-02/03/05/06/07 (loops 1–2) | dispositions recorded in test-report.md (BUG-01/04 FIXED; 02/03/05/06/07 partial/unfixed by measurement, their still-failing components re-filed as BUG-08/09/10) | Addressed by loop 3: GroundVoid slab (BUG-08/09 = the column-seam + ring components of BUG-02/05/06), fog R cooling + G-dominant band-1 hue (BUG-10 = the soil component of BUG-03/07). Row seams, marker hues, vent ember, lane contrast, side shaping all pass under loop-2-final measurements and are re-measured unchanged under TC-06/TC-07 |

## Environment contract

- **Branch:** `sdlc/VIS-003-environment-repin` @ `03610e5` (branch HEAD = main
  HEAD; story changes are **uncommitted** in the working tree — step 7 owns the
  commit). QA throwaway hooks below live on top; remove ONLY the QA hook block
  when done. NEVER `git checkout --` the story files (that would wipe the
  uncommitted implementation).
- **Stale-assembly checklist (every Godot case):** `dotnet run --project
  tools/SyncData` → `dotnet build BLOOMFALL.sln` → GUI additionally: restart/reload
  the Godot editor (or Build → Reload Current Project) after the build — a stale
  in-memory assembly is the #1 cause of false GUI verdicts (AGENTS.md AC 3).
  Loop 1 hit this class of error once. Treat ANY of these as a stale assembly
  until proven otherwise:
  - **loop-2-final rig set:** FogLightColor (0.80,0.58,0.34), NO `GroundVoid`
    slab in GridRenderer.cs (`grep -c 'GroundVoid'` = 0), band-1 hue "#7d7a30"
    as the assignment, Game.Tests 149 facts, BootEnvironmentRepinTests 10,
    GridContrastTests 8.
  - **loop-1 rig set:** fog density 0.00005, FogLightEnergy 2.0, SSAO 16/2.0,
    ambient R 0.80, key R 0.95, SeamGap 4f, Lane (0.22,0.20,0.14), Vent
    (0.55,0.25,0.20), Heartwood (0.32,0.66,0.28), RootNode (0.24,0.45,0.26),
    band-1 hue #8b5a2b.
  - **loop-0 rig set:** fog 0.0008, SSAO 12/1.5, ambient R 0.85, comp 1.5.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`. Headless:
  `--headless .`; GUI: no flag (both from `src/Bloomfall.Game`).
- **macOS has no `timeout`:** every capped Godot run uses
  `cmd & pid=$!; sleep N; kill $pid` (exit 143 = expected SIGTERM kill of the
  still-running engine, not a failure; the QA hook's `GetTree().Quit()` gives
  exit 0 on shot runs).
- **Harness:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`, state dump) is NOT
  available yet. Cases use current tooling: headless log greps, exact-filter
  `dotnet test` probes (use `FullyQualifiedName~<Name>` — loop-1 deviation D1:
  the `=` form returns no match), the throwaway QA shot hook below, GUI runs +
  PIL pixel checks. When BACKLOG-005 lands, the shot-hook mechanics collapse
  into `--qa-screenshot`.
- **Seed:** Boot pins `new Run(seed: 1234)` (Boot.cs:73–74). Determinism makes
  every case re-runnable; the seed is part of the evidence.
- **Window/viewport:** no display override in project.godot → default
  **1152×648**. The QA hook prints the actual viewport (`QA-VIEWPORT`); screen
  math below uses 1152×648.
- **Pixel checks:** `python3` + Pillow (`pip install pillow` if missing). All
  criteria are difference/ordering-based — AgX tone mapping compresses absolute
  values, so no absolute-hue pins against pre-tonemap albedos. Luminance metric:
  Rec.709 `0.2126·R + 0.7152·G + 0.0722·B` (loop-2 standard, D5).
- **Evidence dir:** `PROGRESS/shared/VIS-003/evidence/` (per AC 5 — note this
  differs from the generic `shared/<story-key>` convention; the AC wins).
  Naming: `TC-NN.log`, `TC-NN.<name>.png`. **Loop-2-final files are already
  there (TC-06.day.png, TC-06b.day-nofog.png, TC-07.vent.png, TC-01..TC-08.log,
  TC-06-07.pil.txt) and will be OVERWRITTEN/supplemented by this final re-run**
  (`SavePng` clobbers; loop-2-final measurements are preserved verbatim in
  test-report.md and bugs/BUG-08..10.md, so nothing is lost). Final-run logs
  must quote the loop-2-final value beside each re-measured value (and the
  loop-1/loop-0 value where it differs).

## Screen math for pixel checks (ortho camera, viewport 1152×648)

Golden grid 24×16 tiles × 64 px = 1536×1024 world px. M3a-007 rig (unchanged by
this story — ViewMath diff is empty): pitch 50° from vertical (elev 40°), yaw
10°, `FitCamera(1536, 1024, (1152,648))` → **Size 1045.985**, CameraPosition
**(1034.044, 1285.575, 2020.813)**, halfW 929.764 / halfH 522.992. Tile (x,y)
center world = (64x+32, 0, 64y+32). Per-tile screen pitch: (1,0) → (+39.05,
+4.43) px; (0,1) → (−6.88, +25.10) px. Tile (x,y) center screen ≈

```
screenX ≈ 178.6 + 39.05·x − 6.88·y
screenY ≈  84.9 +  4.43·x + 25.10·y
```

Key targets (computed from the ViewMath formulas; verify against `QA-VIEWPORT`
if the window differs):

| Target | Tile | Screen px |
|---|---|---|
| vent_north | (12,0) | (647, 138) |
| vent_east | (23,8) — LAST grid column | (1022, 387) |
| heartwood | (12,8) | (592, 339) |
| lane_north mid | (12,4) | (620, 238) |
| lane_north adjacent soil | (11,4) | (581, 234) |
| lane_east mid | (18,8) | (826, 365) |
| lane_east adjacent soil | (17,9) | (780, 386) |
| root node | (11,7) | (560, 309) |
| root adjacent soil | — | (521, 305) |
| soil near vent_north | (11,0) | (608, 134) |
| soil (fog near strip) | (2..6,14) | x∈[160,317], y≈445 |
| soil (fog far strip) | (2..6,0) | x∈[257,335], y≈94 |
| south-edge side strip (TRUE, loop-2 D4) | below (12,15) | (544, 530) |
| row 14/15 seam (SeamGap 8f crease) | between (12,14)/(12,15) | (547, 502) |
| second row seam probe | between (14,14)/(14,15) area | (620, 510) |
| column seam probes (plain soil row 14) | tiles (2,14)/(3,14), (5,14)/(6,14), (8,14)/(9,14) | (180, 447), (258, 456), (415, 474) |
| vent_east base ring, west side (keyLight shadow) | grid-edge gap | (1003, 387) |
| vent_east base ring, east side (contact AO) | off-grid void — slab now | (1039, 387) |
| background (above grid) | — | (5, 5) |

Lit-face budget (worklog decision record, comp 1.0; loop-2/3 R-cooling changed
only R channels — G budget unchanged): top faces ≈ ambient 1.0×0.62G + key
1.25×0.82×0.80G + fill 0.35×0.90 ≈ 1.76×albedo; key-lit box sides (+Z-facing,
N·L ≈ 0.57) distinctly dimmer than tops; −Z sides ambient-only. Marker albedos:
Tile soil (0.13,0.16,0.12) → G≥R-ish; Lane (0.34,0.26,0.16) → R/G-dominant and
clearly brighter than soil (BUG-04 lift, unchanged loop 3); Vent (0.22,0.12,
0.08) → dark ember accent (Rec.709 lum ≈ 0.138 ≤ soil ≈ 0.148, BUG-06);
RootNode (0.26,0.55,0.28) / Heartwood (0.30,0.72,0.26) → G-dominant with G/R
2.12/2.4 ≥ 2.0/2.3 AgX margin (BUG-07 lifts, unchanged loop 3). Seams are
geometric: the **8-unit inset per axis opens a ≈ 3.1 px crease on screen** — and
now the crease reveals the **GroundVoid slab** (top face y = −16.25, Rec.709 lum
≈ 0.048 ≈ 0.32× Tile), not sky: column-seam patch ≈ 40–70 vs tile centres
≈ 95 (delta ≈ −25..−55), row seams still show the south tile's key-lit north
face (−2.6/−2.9 preserved), and the grid-edge/off-grid band around vent_east
(tile (23,8) = last column — no soil to the east) reveals the slab too. The
slab's 96-unit margin stays clear of the screen-corner bg rays (ground footprint
≈ (−351,−260) per QA calibration) → bg (5,5) keeps the warm clear color.

## Throwaway QA shot hook (apply once, remove after evidence capture)

BACKLOG-005 is not built, so screenshots use the M3a-003-proven viewport dump.
The hook was removed after the loop-2-final run (verified: no `_qaFrames` in
Boot.cs) — apply it fresh. In `src/Bloomfall.Game/Scenes/Boot.cs`: add fields
`private int _qaFrames; private bool _qaShotDone;` and in `_Process` (after the
sim advance):

```csharp
string[] qaArgs = OS.GetCmdlineUserArgs();
string? shot = qaArgs.FirstOrDefault(a => a.StartsWith("--qa-shot=", StringComparison.Ordinal))
    ?.Substring("--qa-shot=".Length);
if (shot is not null && !_qaShotDone)
{
    _qaFrames++;
    if (_qaFrames == 150)
    {
        _qaShotDone = true;
        GD.Print($"QA-VIEWPORT w={GetViewport().GetVisibleRect().Size.X} h={GetViewport().GetVisibleRect().Size.Y}");
        GetViewport().GetTexture().GetImage().SavePng(shot);
        GD.Print($"QA-SHOT saved={shot}");
        GetTree().Quit();
    }
}
```

(`using System.Linq;` is present. `StringComparison.Ordinal` is the loop-2 D3
compile fix — the bare `null` overload doesn't compile. Frame 150 ≈ 2.5 s in —
after the deferred camera fit and sprite load; `GetTexture().GetImage()` returns
the last rendered frame, cycle-6 gotcha.) Run:
`cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot . --
--qa-shot=<abs evidence path>` — the hook quits at frame 150; `sleep 12` is a
backstop kill.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | clean build; seed 1234 | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~BootEnvironmentRepinTests`; (2) `grep -c 'BackgroundColor = new Color(0.30f, 0.21f, 0.12f)' src/Bloomfall.Game/Scenes/Boot.cs`; (3) same for `AmbientLightColor = new Color(0.75f, 0.62f, 0.38f)`, `ToneMapper.Agx`, `TonemapExposure = 1.0f`, `GlowEnabled = true`, `GlowStrength = 0.35f`, `GlowBloom = 0.10f`, `FogEnabled = true`, `FogDensity = 0.00004f`, `FogLightColor = new Color(0.72f, 0.60f, 0.38f)`, `FogLightEnergy = 1.0f` (each `1`); (4) `grep -c 'BGMode.Color' src/Bloomfall.Game/Scenes/Boot.cs`; (5) `grep -c 'FogLightColor = new Color(0.80f, 0.58f, 0.34f)' src/Bloomfall.Game/Scenes/Boot.cs` | (1) `Passed: 11, Failed: 0` (10 loop-1/2 facts incl. `Boot_Environment_FogEnabled` band [4e-5, 8e-5] + `Boot_Environment_WarmFogLightColor` (R>G>B, energy ≥ 1.0) + `Boot_Environment_FogThin_ForLaneContrast` (FogLightEnergy == 1.0 AND FogDensity == 0.00004 exact) + `Boot_Lights_RCooled_BUG07` (ambient == (0.75,0.62,0.38), key == (0.90,0.80,0.55), both stay warm R>G>B) + **loop-3's `Boot_FogLightColor_RCool_BUG10` (FogLightColor == (0.72,0.60,0.38) exact AND R>G>B)**); (2–3) every grep = `1` — warm BG R>B, warm ambient R>G>B (R 0.75), AgX explicit, exposure explicit, glow on, fog on, **fog density 0.00004 / energy 1.0 UNCHANGED from loop 2 (BUG-04 fix kept; 0.00005/2.0 are loop-1 values, 0.0008 the loop-0 FAIL value — none may appear as an assignment), FogLightColor (0.72,0.60,0.38) (loop-3 R-cooling; the loop-2-final (0.80,0.58,0.34) and the default cool (0.518,0.553,0.608) must be absent as assignments)**; (4) `1` (solid-over-gradient choice, recorded per AC 1); (5) `0` (loop-2-final fog color gone) | TC-01.log |
| TC-02 | AC 2 | headless | clean build | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~ViewNodeBindingTests`; (2) `grep -c 'RotationDegrees = new Vector3(-55f, 0f, 0f)' src/Bloomfall.Game/Scenes/Boot.cs` (key elevation 55 ∈ [50,60]); (3) greps for `LightEnergy = 1.25f`, `LightColor = new Color(0.90f, 0.80f, 0.55f)` (key warm, R cooled per BUG-07 — unchanged loop 3), `Name = "FillLight"`, `RotationDegrees = new Vector3(-90f, 0f, 0f)`, `LightEnergy = 0.35f` (≤ 0.5 boundary), `ShadowEnabled = false` on fill, `DirectionalShadowMaxDistance = 4000f`, `SsaoRadius = 20f`, `SsaoIntensity = 3.0f` (each `1`); (4) `grep -c 'NightLight' src/Bloomfall.Game/Scenes/Boot.cs` | (1) `Passed: 9, Failed: 0` — incl. re-pinned `Boot_Light_ShadowsEnabled_ExtentsCoverGrid` (KeyLight anchor, extents ≥2600/==4000/Ortho kept) and `Boot_Environment_SsaoEnabled` (radius ∈ [8,24], **== 20.0**, **intensity == 3.0** — unchanged from loop 2; 16/2.0 loop-2 FAIL, 12/1.5 loop-1 FAIL); (2–3) every grep = `1`; (4) `1` comment-only (historical comment Boot.cs:228 — loop-1/2 deviation D2; the rig node itself is gone: `Name = "NightLight"` = 0) | TC-02.log |
| TC-03 | AC 3 | headless | clean build | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~GridContrastTests`; (2) `grep -c 'AmbientCompensation = 1.0f' src/Bloomfall.Game/View/GridRenderer.cs`; (3) `grep -c 'AmbientCompensation = 1.5f' src/Bloomfall.Game/View/GridRenderer.cs`; (4) `grep -c 'SeamGap = 8f' src/Bloomfall.Game/View/GridRenderer.cs`; (5) `grep -c 'HeartwoodColor = new(0.30f, 0.72f, 0.26f)' src/Bloomfall.Game/View/GridRenderer.cs` and `grep -c 'RootNodeColor = new(0.26f, 0.55f, 0.28f)' src/Bloomfall.Game/View/GridRenderer.cs` and `grep -c 'LaneColor = new(0.34f, 0.26f, 0.16f)' src/Bloomfall.Game/View/GridRenderer.cs` and `grep -c 'VentColor = new(0.22f, 0.12f, 0.08f)' src/Bloomfall.Game/View/GridRenderer.cs`; (6) `grep -c 'TileSizePx - SeamGap' src/Bloomfall.Game/View/GridRenderer.cs`; (7) **loop-3 slab greps:** `grep -c 'VoidMargin = 96f' src/Bloomfall.Game/View/GridRenderer.cs`, `grep -c 'VoidColor = new(0.045f, 0.05f, 0.04f)' …`, `grep -c 'gridW + 2f \* VoidMargin' …`, `grep -c 'AddChild(slabNode)' …`, `grep -c 'ExtrusionDepth - 0.25f' …` (top face y = −16.25), `grep -c 'Name = "GroundVoid"' …` (each `1`); (8) `grep -c '"#6e7a30"' src/Bloomfall.Game/Ui/HudModel.cs` and `grep -c '"#7d7a30"' src/Bloomfall.Game/Ui/HudModel.cs` and `grep -c '"#8b5a2b"' src/Bloomfall.Game/Ui/HudModel.cs` | (1) `Passed: 9, Failed: 0` (explicit warm BG R>B parse, warm ambient R>G>B parse, `TintAlpha ≥ 0.5` unchanged, `AmbientCompensation ≤ 1.0f`, `GridRenderer_GroundSeamGap_AtLeastEight`, `GridRenderer_LaneContrast_OverTile` (0.21/0.10 actual), `GridRenderer_VentDarkened_ContactRing` (Vent R 0.22 ∈ [0.18,0.26] ∧ ≥ 1.5× Tile), `GridRenderer_MarkerHue_SurvivesAgX` (G/R 2.4/2.12 ≥ 2.3/2.0) + **loop-3's `GridRenderer_VoidSlab_DarkUnderGrid`** (VoidColor Rec.709 lum ≤ 0.5× TileColor — actual ≈ 0.048 vs 0.0755 cap; VoidMargin ∈ [64,200] — actual 96; slab BoxMesh consumes `gridW + 2f * VoidMargin`; `AddChild(slabNode)`; Position below ExtrusionDepth)); (2) `1` (re-derived, not removed); (3) `0`; (4) `1` (unchanged loop 2; 4f is the loop-1 value); (5) each `1` (marker albedos unchanged loop 3 — verified against source); (6) `1` (gap geometric); (7) each `1` — **the slab is the loop-3 BUG-08/09 fix; `GroundVoid` = 0 here means the pre-loop-3 assembly is running**; (8) `2` / `1` / `1` — `"#6e7a30"` = value at HudModel.cs:164 + explanatory comment (D6 carryover: the loop-2 `"#7d7a30"` count was also 2, value + comment); `"#7d7a30"` and `"#8b5a2b"` survive comment-only (HudModel.cs:154/:152) — neither may be the assignment | TC-03.log |
| TC-04 | AC 4 | headless | clean build | (1) `grep -n 'AmbientCompensation' tests/Bloomfall.Game.Tests/GridContrastTests.cs | head -5`; (2) `grep -c '(3f)' tests/Bloomfall.Game.Tests/GridContrastTests.cs`; (3) `git diff --stat -- src/Bloomfall.Game/View/SoilTintView.cs`; (4) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~SoilTintTests` | (1) header comment says `(1.5f)` + VIS-003 note (stale `(3f)` comment fixed per step-2 eval); (2) `0`; (3) **empty** — TintAlpha untouched (0.5), so the lane-vs-base pixel re-measurement (TC-06) is the only contrast change surface; (4) `Passed: 4, Failed: 0` — incl. loop-2's **`Band1_Hue_NotEmberWarm_BUG07`**, tightened in loop 3 to band-1 hue sRGB R−G **≤ 0** (G-dominant): actual "#6e7a30" R−G = −12 passes; "#7d7a30" (R−G = 3) and "#8b5a2b" (R−G = 49) both fail the tightened pin; + `Tint_Hues_DistinctPerBand` still green (ladder identity kept: band 0 lum 0.64 > band 1 0.43 > band 2 0.29) | TC-04.log |
| TC-05 | AC 6 | headless | SyncData + build done | (1) `dotnet build BLOOMFALL.sln`; (2) `dotnet test tests/Bloomfall.Sim.Tests`; (3) `dotnet test tests/Bloomfall.Game.Tests`; (4) `dotnet test tests/Bloomfall.Tool.Tests`; (5) `git diff --stat -- src/Bloomfall.Sim src/Bloomfall.Game/View/ViewMath.cs data`; (6) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~ViewMathTests`; (7) headless boot: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . & pid=$!; sleep 8; kill $pid` | (1) `0 Error(s)`; (2) `Failed: 0, Passed: 309`; (3) `Failed: 0, Passed: 151` (**141 baseline + 3 loop-1 + 5 loop-2 + 2 loop-3 facts**); (4) `Failed: 0, Passed: 58`; (5) **empty both** (sim untouched; camera geometry not re-pinned — the GroundVoid slab is a GridRenderer addition, ViewMath untouched); (6) `Failed: 0` — Size 1045.985 @1152×648 / 1394.646 @800×600 pins green; (7) log contains `Bloomfall boot — run seeded, phase=` AND ≥ 2 `Bloomfall sim tick` lines, ZERO `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`; exit 143 — log contract unchanged (`Bloomfall sim tick` contract preserved; the slab is view-only) | TC-05.log |
| TC-06 | AC 1, AC 4, AC 5 (day-light look) | gui | seed 1234; shot hook applied (D3 `StringComparison.Ordinal`); stale-assembly checklist (SyncData → build → editor restart/reload → run) | (1) GUI run with `-- --qa-shot=<evidence>/TC-06.day.png` (hook quits ~frame 150; `sleep 12` backstop); (2) PIL checks on the 1152×648 PNG: (a) background (5,5): R>G>B AND R−B ≥ 12 **with fog ON** — **the GroundVoid slab (margin 96) must NOT leak into the bg corner rays** (corner ground footprint ≈ (−351,−260); slab spans only ±96 past the grid): loop-2-final measured (184,144,94) R−B=90 PASS; impl-report expects ≈ **82** after the fog R cooling — record the exact value; a bg reading that shifts far darker than ≈ 82 (toward slab lum) means the margin overreached; (b) grid focal: heartwood patch (592,339) 5×5 mean differs from background (5,5) by ≥ 10 in any channel (loop-2-final: 53); (c) fog depth cue: far strip mean luminance (x∈[257,335], y∈[90,98]) − near strip mean luminance (x∈[160,317], y∈[441,449]) ≥ 2 AND far strip R>G>B — **fog luminance unchanged by the loop-3 fix (Rec.709 0.609 ≈ 0.610 at constant density 4e-5/energy 1.0): impl-report expects ≈ 3.6 preserved (loop-2-final measured 3.6)** — the human-authorized far−near re-pin fallback was NOT needed, so no re-pin here; record the exact delta; (d) **lane-vs-base re-measurement (BUG-04, fixed loop 2 — keep):** max-channel diff lane_north (620,238) vs soil (581,234) ≥ 8 AND lane_east (826,365) vs soil (780,386) ≥ 8, fog ON — fog luminance unchanged → impl-report expects the loop-2-final values preserved (north 45 / east 19); record BOTH lanes' exact fog-on values beside loop-2-final's; (e) soil not washed/crushed: soil patch (581,234) mean luminance ∈ [40, 200] (loop-2-final: 96.2 fog-on / 88.2 fog-off; Risk 6 double-brightening → >200, AgX mud → <40); (3) fog-off control: throwaway edit `FogEnabled = false` in Boot.cs env block → re-run → `TC-06b.day-nofog.png` (loop-1/2 bisection method; revert the edit after capture): bg R−B ≥ 12 AND lane_east diff ≥ 8 fog-off — the rig-alone floor (loop-2-final: bg R−B 51, lane_east 23) | Log has `QA-SHOT saved=` + `QA-VIEWPORT w=1152 h=648`; PNGs exist > 10 KB; (a)–(e) all hold with fog ON; control holds fog-off; measured lane deltas + fog delta + bg R−B recorded beside loop-2-final values. If any fails: bug report with the loop-2-final value beside it (lane margin → Lane albedo up / fog density down; bg corner darkened by the slab → VoidMargin down; mud → exposure; wash-out → glow strength). If no display: record reason — headless TC-01–05 stand but AC 1/4/5 visual claims are unproven | TC-06.day.png + TC-06b.day-nofog.png + PIL output + measured contrast values in TC-06.log |
| TC-07 | AC 2, AC 3, AC 5 (vent ember glow) | gui | same run/capture as TC-06 (one frame serves both) | (1) crop `TC-06.day.png` at vent_north (647,138) ±48 px → `TC-07.vent.png` (PIL); (2) PIL checks: (a) vent ember ordering: vent_north patch (647,138) 5×5 mean R > G + 8 AND vent_east patch (1022,387) R > G + 8 — the darkened vent albedo (0.22,0.12,0.08) keeps ember identity via R−G; the slab is BELOW the vent tile top, untouched; impl-report expects ≈ **+23.5 ≥ 8** (loop-2-final measured 24.2 / 22.7 — record exact); (b) glow bloom ring: ≥ 3 pixels within 12 px of (647,138) where (R−B) ≥ soil baseline (608,134)'s (R−B) + 6 (ember hue blooms into surroundings, Risk 3; loop-2-final measured 181 px — record the count; if < 3, bug report — glow lever is GlowStrength 0.35, pinned (0, 0.6]); (c) side shaping: **true south-edge side strip (544,530)** vs top face (551,490) differ ≥ 6 in any channel (N·L shaping, not flat all-top albedo; loop-2 D4: the old plan point (544,522) lands on the top face — use (544,530); loop-2-final measured 45; the slab below does not change the ambient-only south face); (d) **SeamGap + GroundVoid seam darkening (BUG-05/08):** 3×3 seam patches vs tile-centre mean luminance, delta ≤ −2 at ALL FIVE probes: row seams (547,502) and (620,510) — loop-2-final passed at −2.6/−2.9, preserved by construction (z-slot rays hit the south tile's key-lit north face within descent ≤ 6.8 < slab depth; slab invisible through row seams) — AND column seams (180,447)/(258,456)/(415,474) — **loop-2-final FAIL baselines +35.1/+35.6/+31.7 (bright background through the x-slot)**; with the slab (top y = −16.25, lum ≈ 0.32× Tile) catching the ~59% of leaking x-slot rays, impl-report expects patch ≈ 40–70 → delta ≈ **−25..−55**; record every probe's delta; (d2) **vent-base contact ring (BUG-06/09):** 3×3 patch east side (1039,387) mean luminance ≤ soil baseline (780,386) 5×5 mean − 2 **fog ON** — the ring probes sit on the grid-edge gap + off-grid void (vent_east is tile (23,8), the LAST column — no soil to the east), which now reveal the slab: impl-report expects ring ≈ **40–55 vs soil ≈ 95.7 → ≈ 40 points of margin** (loop-2-final FAIL: 135.5 vs 95.7 = +39.8 BRIGHTER); fog-off control (TC-06b frame): east ≤ soil − 2 too — expects ≈ **28–35 vs ≈ 86.2 → ≈ 50 points of margin** (loop-2-final fog-off +0.6); record both frames + west ring (1003,387) for reference (also slab-revealing now); (e) marker hue separation (BUG-07/10): heartwood patch (592,339) fog-on **G > R + 6** — impl-report expects ≈ **+29** (loop-2-final measured +25 PASS; the fog R-bias reduction adds ≈ +4); root patch (560,309) fog-on **G > R + 3** — expects ≈ **+15** (loop-2-final +11 PASS); margins WIDEN under loop 3; root luminance ≥ soil patch (521,305) + 5 kept (loop-2-final delta +30.9 PASS; fog luminance unchanged → preserved); soil baseline (581,234) **R − G < 8** fog ON (soil is not ember-warm): impl-report projects ≈ **4.4** — **the tightest projection of the round (≈ 3.5 points of margin; NOT a GUI measurement). Record the EXACT measured value.** If ≥ 8: bug report quoting the exact value — the next levers are the implementer's fallback (fog R−G 0.12 → 0.08, or band-1 hue more G-dominant), NOT a QA re-pin; fog-off control as the albedo floor: heartwood/root G−R stay positive (loop-2-final fog-off +33/+21; G-dominant hue keeps them), soil R−G fog-off ≈ −0.4 expected (G-dominant floor) | Crop exists; (a)–(e) incl. (d2) all hold. (d) failing at column seams = the slab isn't catching the leak (or margin over/under-shot) → bug report (widen/deepen slab, VoidMargin up); (d) failing at row seams = loop-2-final's −2.6/−2.9 margin collapsed → bug report; (d2) failing = the slab doesn't extend far enough past the grid edge, or SSAO base ring still weak → bug report (MINOR candidate if only the fog-off frame fails, record values); (e) failing on soil R−G = BUG-10 projection missed → bug report with the exact value + the implementer's fallback levers; heartwood/root failing = AgX flip not beaten → bug report. If no display: record reason — headless pins stand, visual claims unproven | TC-07.vent.png + PIL output in TC-07.log |
| TC-08 | regression (blast radius) | headless | clean checkout of branch state | (1) `git status --porcelain src/ tests/ data` — changed set must be exactly: `Boot.cs`, `HudModel.cs`, `GridRenderer.cs`, `GridContrastTests.cs`, `SoilTintTests.cs`, `ViewNodeBindingTests.cs` (M) + `BootEnvironmentRepinTests.cs` (??) (+ PROGRESS artifacts; ignore untracked `.local/`/`Library/` build-cache dirs — not story changes); (2) `git diff -- src/Bloomfall.Game/View/GridRenderer.cs | grep -c 'VoidMargin\|GroundVoid\|VoidColor'` ≥ `1` AND `git diff -- src/Bloomfall.Game/View/GridRenderer.cs | grep -c 'SeamGap'` ≥ `1` AND `git diff -- src/Bloomfall.Game/Ui/HudModel.cs | grep -c '6e7a30'` ≥ `1` AND `git diff --stat -- src/Bloomfall.Game/View/SoilTintView.cs src/Bloomfall.Game/project.godot src/Bloomfall.Sim src/Bloomfall.Game/View/ViewMath.cs data src/Bloomfall.Game/res/data` → **empty**; (3) keep-green exact filters: `ViewMathTests`, `GridMeshLayoutTests` (extrusion-16 / fat-AABB pins — the SeamGap inset is X/Z only and the GroundVoid slab is a separate MeshInstance3D, top face y=0 untouched), `ProjectConfigTests` (forward_plus), `SceneBindingTests`, `GridFeatureLayoutTests`, `RotDecalTests`, `SoilTintTests` (4 facts incl. the tightened Band1 pin) → all `Failed: 0` | (1) changed set matches exactly — **loop 3 adds NO new files vs loop 2** (the slab lives inside GridRenderer.cs, the fog color inside Boot.cs, the hue inside HudModel.cs); (2) GridRenderer diff actually contains the loop-3 VoidSlab work AND the loop-2 SeamGap/albedo work, HudModel diff the SoilHues[1] change (verified against the real diffs, not the report); empty stat lines — sim/determinism, camera geometry, tint-band renderer, renderer config, data all untouched; (3) all `Failed: 0` — nearest existing behavior (M3a-007 depth pins incl. the new slab's frustum behavior via the fat-AABB pattern, M3a-003 renderer pins, M3a-002 tint pins) survives the light-rig + seam-gap + slab + hue changes | TC-08.log |

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| 1 — warm env re-pin + decision record | TC-01, TC-06 | Source pins (BG/ambient/AgX/exposure/glow/fog values grepped incl. loop-3's FogLightColor (0.72,0.60,0.38) exact-value `FogLightColor_RCool_BUG10` pin + unchanged density 4e-5 / energy 1.0) + GUI warm-frame PIL (warm BG ordering R−B ≥ 12 with fog ON — slab margin 96 must not leak into the bg corner reading; grid focal; fog far/near depth delta ≥ 2 — preserved at ≈ 3.6 by constant fog luminance, no re-pin; soil luminance band). Decision record lives in the worklog (step 5 loops 0+1+2+3); QA verifies the recorded values are what renders |
| 2 — angled key + fill + SSAO | TC-02, TC-07 | Rig pins (elevation 55 ∈ [50,60], fill ≤ 0.5, shadows extents kept, SSAO 20/3.0 with radius == 20.0 / intensity == 3.0 exact — unchanged loop 3) + GUI side-shaping diff at the true strip (544,530), **SeamGap 8f + GroundVoid slab seam darkening ≤ −2 at row AND column seams (BUG-05/08)** + vent-base contact ring ≤ soil − 2 fog-on and fog-off (BUG-06/09 — slab extends 96 past the grid edge, ring probes reveal the slab), NightLight gone |
| 3 — AmbientCompensation resolved + marker separation | TC-03, TC-04, TC-07 | comp ≤ 1.0 pin + value grep; SeamGap ≥ 8f + geometric consumption + **VoidSlab pin (VoidColor lum ≤ 0.5× Tile, VoidMargin ∈ [64,200], geometry consumed, added to tree)**, LaneContrast_OverTile + VentDarkened_ContactRing + MarkerHue G/R ≥ 2.3/2.0 pins, Band1_Hue pin tightened to R−G ≤ 0 (G-dominant "#6e7a30"); GUI marker hue-order separation vent R-dom / heartwood+root G-dom vs soil-not-ember (R−G < 8, exact value recorded) + soil luminance band (no double-brightening) |
| 4 — contrast re-pinned deliberately | TC-04, TC-06 | Nine structural pins green in GridContrastTests (4 original + 2 loop-1 + 2 loop-2 + 1 loop-3 slab) + tightened SoilTintTests Band1 pin + stale `(3f)` comment fixed + TintAlpha untouched; lane-vs-base ≥ 8/255 re-measured from NEW GUI evidence (two lanes, fog-on + fog-off floor), old 12/255 not carried forward; loop-2-final's fixed lane values (19/45/23) are the bar to preserve |
| 5 — QA evidence | TC-06, TC-07 | `PROGRESS/shared/VIS-003/evidence/`: day-light look (TC-06.day.png) + fog-off control (TC-06b.day-nofog.png) + vent ember glow crop (TC-07.vent.png), after the stale-assembly checklist; loop-2-final files overwritten/supplemented, loop-2-final values quoted beside re-measurements (preserved in test-report.md + bugs/BUG-08..10.md) |
| 6 — gates | TC-05, TC-08 | Build + 3 suites (**309/151/58**), `Bloomfall sim tick` log contract, Sim/ViewMath/data diffs empty, camera pins green; blast-radius diff audit (GridRenderer diff verified to carry BOTH the loop-2 SeamGap work and the loop-3 VoidSlab work; HudModel diff the hue change) + keep-green pin set (incl. SoilTintTests 4/4) |
| regression | TC-08 | Nearest-behavior set: M3a-007 depth/camera pins (incl. GridMeshLayoutTests 8/8 against the BoxMesh inset + the new slab MeshInstance3D), M3a-003 renderer pins, M3a-002 tint pins (4 facts with the tightened Band1 hue pin) |

Bug coverage: BUG-08 → TC-03 (`VoidSlab_DarkUnderGrid` pin + slab greps: VoidMargin
96f / VoidColor (0.045,0.05,0.04) / gridW + 2f*VoidMargin / AddChild(slabNode) /
top y = −16.25 via `ExtrusionDepth - 0.25f`), TC-08 (GridRenderer diff carries the
slab work), TC-07 (d) all five seam probes (column seams are the bar); BUG-09 →
TC-03 (same slab pins — VoidMargin ∈ [64,200] is the grid-edge-extension pin),
TC-07 (d2) both frames (fog-on ≈ 40–55 vs soil ≈ 95.7, fog-off ≈ 28–35 vs ≈ 86.2);
BUG-10 → TC-01 (`FogLightColor_RCool_BUG10` exact pin + (0.72,0.60,0.38) grep +
loop-2-final (0.80,0.58,0.34) absent), TC-03 (`"#6e7a30"` value grep, D6-style
count 2), TC-04 (Band1 pin tightened R−G ≤ 0), TC-07 (e) soil R−G < 8 with the
exact value recorded + the implementer's fallback levers if it misses. BUG-04
(FIXED loop 2) → keep TC-06 (d) + TC-06b control re-measurements; BUG-01 (FIXED)
→ keep TC-06 (a)(c) re-measurements (fog luminance constant → delta ≈ 3.6
preserved); BUG-02/03/05/06/07 → their still-failing components live on as
BUG-08/09/10 above, their passing components (row seams, marker hues, vent ember,
lane contrast) are re-measured unchanged under TC-06/TC-07. All loop-2-final
failures have a headless pin AND a GUI re-measurement.

ACs not separately covered: none. Harness gaps: BACKLOG-005 not landed →
screenshots use the throwaway `--qa-shot` viewport hook (TC-06/07) and pixel
checks are PIL; when the harness lands, TC-06/07 mechanics collapse into
`--qa-screenshot`. GUI cases are best-effort: if no display is available, record
the reason — the headless pins (TC-01–05, TC-08) still stand, but the AC 1/2/3/4
visual claims (warm look, side shaping, seam/slab visibility, marker hue order,
fog depth, pixel contrast) remain unproven and must be re-run before sign-off.

**Honesty note (impl-report loop-3 caveat, carried into this plan):** the slab/
soil margins are derived from QA's measured pixel values and the rig's
linear-light arithmetic (Rec.709 luminance ratios, fog transmittance, AgX), not
from a GUI run — step 5 did not run the GUI. The column-seam (−25..−55) and ring
(≈ 40–50 points) margins are wide enough to absorb AgX nonlinearity; the soil
R−G estimate (≈ 4.4) carries ≈ 3.5 points of margin over the < 8 bar and is the
tightest projection. This final re-run records the EXACT measured soil R−G; if it
measures ≥ 8, the next levers are the implementer's fallback (fog R−G → 0.08 or a
more G-dominant band-1 hue — both without touching fog luminance/delta), not a
QA re-pin.

## Out of scope

- Audio (M7-003), performance/framerate (no FPS AC), memory.
- VIS-002-ground-tile-art territory: ground textures, per-tile variation, rot
  decals, baked AO (VIS-002 is `todo` — the SeamGap crease + GroundVoid slab +
  SSAO re-tune are the in-scope paths).
- Long Night / cool-night environment for later maps (Heartwood keeps the single
  warm anchor; cool night reserved).
- Absolute-hue equivalence to pre-tonemap albedos — AgX compresses; criteria are
  ordering/difference-based only.
- Sprite art fidelity (VIS-001, done), HUD bark theme (VIS-005), juice/FX
  (VIS-004), DreamModal interaction.
- CI `godot-boot` job (step 7 PR; local neutrality already established by TC-05).
- Far−near delta re-pin: the human-authorized fallback exists but was NOT used —
  the loop-3 fog fix cools the colour at constant luminance, so the ≈ 3.6 delta
  is preserved by construction and the ≥ 2 bar stands as-is.