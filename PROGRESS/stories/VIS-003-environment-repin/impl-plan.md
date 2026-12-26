---
story-key: VIS-003-environment-repin
step: 3
subject: PROGRESS/stories/VIS-003-environment-repin/story.md + PROGRESS/stories/VIS-003-environment-repin/story-plan.md + PROGRESS/stories/VIS-003-environment-repin/story-evaluation.md
subject-revision: 03610e5 + a55f57b8 + eb8c9a02 + 92d553b2
produced-at: 2026-12-25 21:00
---

# Implementation Plan: VIS-003-environment-repin

## Scope recap (view-layer only)

- `src/Bloomfall.Game/Scenes/Boot.cs` — `_Ready` `Godot.Environment` block
  (lines ~152–166) + light rig (lines ~185–194): the only production edit sites
  besides GridRenderer.
- `src/Bloomfall.Game/View/GridRenderer.cs` — `AmbientCompensation = 1.5f`
  (line 137) re-derived; comment block lines ~127–136 rewritten.
- `tests/Bloomfall.Game.Tests/` — new `BootEnvironmentRepinTests.cs` +
  re-pin `GridContrastTests.cs` (4 pins + stale header comment) + update the
  two M3a-007 pins in `ViewNodeBindingTests.cs` (NightLight→KeyLight, SSAO
  re-tune).
- `src/Bloomfall.Sim` diff must stay empty; `RunState`/determinism untouched;
  `ViewMath` camera pins (1045.985 @ 1152×648 / 1394.646 @ 800×600) untouched
  and green; `GridMeshLayoutTests` extrusion-16 / fat-AABB pins untouched and
  green.
- `SoilTintView.TintAlpha = 0.5f` stays (conditional touch only — re-pin only
  if step-6b GUI measurement forces it; not a TDD cycle).
- All tests are source-text pins (RepoRoot() walk / `InitializerBlock` pattern,
  never instantiate Godot objects — headless xunit safety).

## GodotSharp 4.8 API spellings (verified against the installed GodotSharp.xml,
## this plan's session — compile-verify again per repo convention)

- `Environment.TonemapMode = Godot.Environment.ToneMapper.Agx` (property is
  `TonemapMode`, nested enum `ToneMapper` — NO *Enum suffix; values
  Aces/Agx/Filmic/Linear/Reinhardt). Godot 4 has no `TonemapEnabled` prop —
  explicit tone map = non-Linear `TonemapMode`.
- `Environment.TonemapExposure` (explicit exposure; `TonemapWhite`,
  `TonemapAgxWhite`/`TonemapAgxContrast` also exist if needed).
- Glow: `GlowEnabled`, `GlowIntensity`, `GlowStrength`, `GlowBloom`.
- Fog: `FogEnabled`, `FogMode = Godot.Environment.FogModeEnum.Exponential`
  (this nested enum DOES carry the *Enum suffix), `FogDensity`,
  `FogLightEnergy`, `FogLightColor`.
- SSAO: `SsaoEnabled`/`SsaoRadius`/`SsaoIntensity` (already pinned).

## Chosen values + rationale (decision record seeds for the worklog)

GDD traces: Appendix B line 234 (Heartwood = warm amber, Eternal Summer),
§Maps line 409 ("warm amber light"), §Art line 250 (ember-orange accent).
The GDD pins hue direction only — these RGB/energy values are view tuning
recorded here per AC 1, not invented GDD numbers.

| Property | Value | Rationale |
|---|---|---|
| `BackgroundColor` | `(0.30, 0.21, 0.12)` solid, `BGMode.Color` kept | Warm amber-brown; **solid chosen over gradient/sky** (record per AC 1): no sky exists to sample, `AmbientSource.Color` stays consistent; darker than lit soil so the grid reads as the bright focal point. |
| `AmbientLightColor` | `(0.85, 0.62, 0.38)`, `AmbientLightEnergy = 1.0` | Warm amber fill (R>G>B) — GDD Appendix B "warm amber"; replaces cool night `(0.35,0.38,0.45)`. |
| `TonemapMode` | `ToneMapper.Agx` | Explicit tone map (AC 1); AgX handles saturated warm HDR gracefully. |
| `TonemapExposure` | `1.0` | Explicit exposure (AC 1); neutral baseline — re-pin only if GUI shows mud (AgX can darken saturated warms). |
| `GlowEnabled` / `GlowStrength` / `GlowBloom` | `true` / `0.35` / `0.10` | Ember-orange accents bloom (GDD §Art 250): vent albedo `(0.55,0.25,0.20)`×1.0 comp has luminance ≈ 0.35 → glow strength 0.35 blooms it; soil albedos ≤ 0.22 stay below the glow mid-band → no wash-out. Band-pin strength ≤ 0.6 gives re-tune headroom. |
| `FogEnabled` / `FogMode` / `FogDensity` / `FogLightEnergy` | `true` / `Exponential` / `0.0008` / `0.4` | Depth fog (AC 1). Grid view-depth span ~2600 units; density 0.0008 → far-end fog ≈ 1−e^(−0.0008·2600) ≈ 12% — a depth cue, not a wash. Band-pin density ≤ 0.002. |
| Key light `KeyLight` | `RotationDegrees (-55, 0, 0)`, `LightEnergy = 1.25`, `LightColor (1.0, 0.80, 0.55)`, shadows on, `Orthogonal`, `MaxDistance = 4000` | Elevation 55° ∈ [50,60] band (AC 2): forward = (0, −sin55°, −cos55°) → N·L = sin55° ≈ 0.82 on top faces, box sides get shaping (replaces flat N·L=1 straight-down rig). Energy 1.25 keeps M3a-007's tuned direct budget, now angled. Warm amber color per GDD. MaxDistance 4000 kept ≥ 2600 span — **re-checked for the angled direction** (Risk 4), confirm in GUI. |
| Fill light `FillLight` | `RotationDegrees (-90, 0, 0)`, `LightEnergy = 0.35`, `LightColor (1.0, 0.90, 0.75)`, `ShadowEnabled = false` | Straight-down low fill (AC 2); 0.35 ≤ 0.5 band = no double-brightening (Risk 6); single shadow caster (key) avoids doubled contact shadows. |
| `SsaoRadius` / `SsaoIntensity` | `12` / `1.5` | Re-tune (AC 2): tile pitch is 64 world units (`ViewMath.TileSizePx = 64`), extrusion depth 16. Old radius 32 = half a tile — AO smeared across tile tops, QA-judged invisible. 12 ≈ 3/16 tile reads as seam/contact darkening; intensity 1.5 keeps it subtle at the smaller radius. Band-pin radius ∈ [8, 24]. |
| `AmbientCompensation` | `1.5f → 1.0f` | Re-derivation (AC 3): the ×1.5 hack existed only because the navy rig's ambient alone under-lit the albedos. New rig budget on top faces ≈ ambient (1.0×0.62 G) + key (1.25×0.82×0.80 G ≈ 0.82) + fill (0.35×1.0×0.90 ≈ 0.32) ≈ **1.76 × albedo×1.0**, vs old rig 1.5×(0.38+1.25) = **2.44 × albedo** — net ~27% dimmer, warm-shifted, no double-brightening. Marker separation preserved: Vent R 0.55 vs Tile R 0.13 (4.2×), max albedo 0.65×1.0 = 0.65 in range. |

## Criterion → test map

| AC | Test(s) (all source-text pins unless noted) |
|---|---|
| 1. Environment re-pin + decision record | `BootEnvironmentRepinTests.Boot_Environment_WarmBackgroundColor` (parse BG floats, R > B), `Boot_Environment_WarmAmbientColor` (parse ambient floats, R > G > B), `Boot_Environment_ExplicitAgXToneMap` (`TonemapMode = …Agx` + explicit `TonemapExposure` parse), `Boot_Environment_GlowEnabled` (`GlowEnabled = true`; `GlowStrength` parse ∈ (0, 0.6]), `Boot_Environment_FogEnabled` (`FogEnabled = true`; `FogDensity` parse ∈ (0, 0.002]); GridContrastTests warm pins (cycle 3); worklog decision record (table above) |
| 2. Angled key + fill + SSAO | `BootEnvironmentRepinTests.Boot_Light_AngledKey_Warm` (KeyLight block: rotation X parse → elevation = −X ∈ [50,60]; `LightColor` R>G>B; `LightEnergy ≥ 1.0`; `ShadowEnabled = true`), `Boot_Light_StraightDownFill` (FillLight block: `RotationDegrees = (-90, 0, 0)` exact; `LightEnergy ≤ 0.5`; `ShadowEnabled = false`); updated `ViewNodeBindingTests.Boot_KeyLight_ShadowsEnabled_ExtentsCoverGrid` (Ortho mode, max distance ≥ 2600, == 4000); updated `ViewNodeBindingTests.Boot_Environment_SsaoEnabled` (`SsaoEnabled = true`; radius ∈ [8,24]; intensity == 1.5); SSAO/key-side visibility proof = step-6b GUI screenshots |
| 3. AmbientCompensation resolved | `GridContrastTests.GridRenderer_AmbientCompensation_Retuned` re-pinned: const parses ≤ 1.0f with re-derivation rationale; budget derivation recorded in worklog; marker separation = GUI check (6b) |
| 4. Contrast tests re-pinned deliberately | All four `GridContrastTests` pins updated/replaced (cycle 3) + the five `BootEnvironmentRepinTests` pins; stale header comment `AmbientCompensation(3f)` → `(1.5f)` fixed; lane-vs-base ≥ 8/255 re-measured from new GUI evidence (6b, not carried over from the navy rig) |
| 5. QA evidence | Step 6b manual QA (out of TDD cycles): GUI screenshots after stale-assembly checklist → `PROGRESS/shared/VIS-003/evidence/` |
| 6. Gates | `dotnet build BLOOMFALL.sln` + `dotnet test tests/Bloomfall.Sim.Tests` + `dotnet test tests/Bloomfall.Game.Tests` green; headless smoke `Bloomfall sim tick` log contract; `git diff --stat -- src/Bloomfall.Sim` empty; `ViewMathTests` 1045.985/1394.646 pins + `GridMeshLayoutTests` extrusion/AABB pins untouched and green |

## TDD cycles

**Cycle count: 3** (→ ≤ 3, solo lane per the orchestrator's mode rule).
Each cycle ends with the full Game.Tests suite green.

### Cycle 1: Warm environment re-pin (AC 1)

- **Failing test (RED first):** new file
  `tests/Bloomfall.Game.Tests/BootEnvironmentRepinTests.cs` — self-contained
  RepoRoot()/InitializerBlock helpers mirroring `ViewNodeBindingTests`. Five
  facts, all RED against the current navy rig:
  - `Boot_Environment_WarmBackgroundColor` — parse `BackgroundColor = new Color(r, g, b)` floats from Boot.cs; assert `r > b` (warm amber, not night navy `(0.04,0.05,0.09)` where r < b). GDD Appendix B / §Maps 409.
  - `Boot_Environment_WarmAmbientColor` — parse `AmbientLightColor` floats; assert `r > g > b` (amber). Current `(0.35,0.38,0.45)` is cool → RED.
  - `Boot_Environment_ExplicitAgXToneMap` — `TonemapMode = …Agx` regex + `TonemapExposure = <num>` parse present. Currently absent → RED.
  - `Boot_Environment_GlowEnabled` — `GlowEnabled = true` + `GlowStrength` parse ∈ (0, 0.6]. Currently absent → RED.
  - `Boot_Environment_FogEnabled` — `FogEnabled = true` + `FogDensity` parse ∈ (0, 0.002]. Currently absent → RED.
- **Minimal implementation (GREEN):** rewrite the `Godot.Environment` block in
  `Boot.cs` `_Ready` with the table values above (solid warm background —
  record the solid-vs-gradient choice in the worklog; `AmbientSource.Color`
  kept; AgX + exposure 1.0; glow 0.35/0.10; exponential fog density 0.0008,
  `FogLightEnergy = 0.4`; SSAO untouched this cycle). Update the block comment
  (~lines 140–151) for the Eternal-Summer rig. Lights untouched.
- **Data changes:** none (`data/` untouched — lighting is view tuning).
- **Verify:** `dotnet build BLOOMFALL.sln` → `dotnet test tests/Bloomfall.Game.Tests --filter BootEnvironmentRepin` (5 red → green) → full `dotnet test tests/Bloomfall.Game.Tests` green (old GridContrastTests pins still pass: explicit `BackgroundColor = new Color` and `AmbientLight` substring survive the warm re-pin) → `dotnet test tests/Bloomfall.Sim.Tests` green (untouched).

### Cycle 2: Angled key + straight-down fill + SSAO re-tune (AC 2)

- **Failing test (RED first):**
  - `BootEnvironmentRepinTests.Boot_Light_AngledKey_Warm` — anchor
    `DirectionalLight3D keyLight = new()` initializer block; assert Name
    `"KeyLight"`, rotation X parsed from `RotationDegrees = new Vector3(-<num>f?` → elevation = −X ∈ [50, 60], `LightColor` floats R>G>B, `LightEnergy ≥ 1.0`, `ShadowEnabled = true`. RED: Boot.cs has only straight-down `NightLight` (-90° → elevation 90, outside band).
  - `BootEnvironmentRepinTests.Boot_Light_StraightDownFill` — anchor
    `DirectionalLight3D fillLight = new()`; assert `RotationDegrees = new Vector3(-90f, 0f, 0f)` exact, `LightEnergy ≤ 0.5`, `ShadowEnabled = false`. RED: no fill light exists.
  - Update `ViewNodeBindingTests.Boot_Light_ShadowsEnabled_ExtentsCoverGrid` —
    anchor `DirectionalLight3D keyLight`, `Assert.Contains("KeyLight", light)`;
    keep Ortho-mode regex, `DirectionalShadowMaxDistance ≥ 2600` and `== 4000`
    (Risk 4: extents re-derived for the angled light — 4000 kept, GUI confirms).
    RED: Boot.cs still declares `NightLight`.
  - Update `ViewNodeBindingTests.Boot_Environment_SsaoEnabled` — re-tuned
    pins: `SsaoEnabled = true`, `SsaoRadius` parse ∈ [8, 24] (tile-scale
    rationale: 64-unit tile pitch, 16-unit extrusion; old 32 = half-tile,
    invisible), `SsaoIntensity == 1.5`. RED: current 32/2.0 fails the radius
    band and intensity pin.
- **Minimal implementation (GREEN):** replace `NightLight` in `Boot.cs` with
  `KeyLight` (`RotationDegrees (-55, 0, 0)`, energy 1.25, warm
  `(1.0, 0.80, 0.55)`, shadows on, Orthogonal, max distance 4000) + `FillLight`
  (`(-90, 0, 0)`, energy 0.35, `(1.0, 0.90, 0.75)`, shadows off); set
  `SsaoRadius = 12f`, `SsaoIntensity = 1.5f` in the environment block; rewrite
  the light comment (~lines 174–184) with the N·L shaping + budget derivation.
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` → new/updated pins red → green →
  full `dotnet test tests/Bloomfall.Game.Tests` green (GridContrastTests still
  pass — `AmbientLight` substring intact, comp still 1.5 ≤ 1.5) →
  `dotnet test tests/Bloomfall.Sim.Tests` green.

### Cycle 3: AmbientCompensation re-derivation + GridContrastTests re-pin (ACs 3–4)

- **Failing test (RED first):** re-pin `tests/Bloomfall.Game.Tests/GridContrastTests.cs`:
  - Fix the stale header comment: `AmbientCompensation(3f)` → `(1.5f)` +
    VIS-003 warm-rig note (step-2 evaluation note).
  - `Boot_SetsWorldEnvironment_ExplicitBackground` — keep WorldEnvironment +
    explicit `BackgroundColor = new Color` asserts; ADD float parse asserting
    `r > b` (warm, replaces "dark-night contrasting the soil" wording).
  - `Boot_AddsAmbientLight` → rename `Boot_AddsWarmAmbientLight` — parse
    `AmbientLightColor` floats, assert `r > g > b` (warm amber).
  - `SoilTint_TintAlpha_AtLeastHalf` — unchanged (≥ 0.5; TintAlpha stays 0.5;
    6b re-measures lane-vs-base ≥ 8/255 from new GUI evidence — the old 12/255
    navy-rig measurement is NOT carried forward).
  - `GridRenderer_AmbientCompensation_Retuned` — threshold re-derived: parsed
    const ≤ **1.0f** with the worklog budget rationale (new rig supplies the
    light; 1.0 = no compensation, no double-brightening). RED: current 1.5f
    > 1.0.
- **Minimal implementation (GREEN):** `GridRenderer.cs` —
  `AmbientCompensation = 1.5f` → `1.0f`; rewrite the comment block
  (~lines 127–136) for the warm rig (old ≤1.5 rationale was navy-rig-specific);
  marker colors/`MarkerFor` untouched (Vent 0.55 R vs Tile 0.13 R separation
  preserved; 0.65×1.0 = 0.65 max in range).
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` → `dotnet test tests/Bloomfall.Game.Tests --filter GridContrastTests` (comp pin red → green) → full `dotnet test tests/Bloomfall.Game.Tests` green → `dotnet test tests/Bloomfall.Sim.Tests` green → final gates: headless smoke `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (kill after a few seconds; `Bloomfall sim tick` lines present) + `git diff --stat -- src/Bloomfall.Sim` empty + `git diff --stat -- src/Bloomfall.Game/View/ViewMath.cs` empty.

## Branch

`sdlc/VIS-003-environment-repin` (created by the step-5 orchestrator).

## Out of scope for this task

- `src/Bloomfall.Sim` (rules, `RunState`, determinism) — zero diff, gated.
- `ViewMath` camera geometry (ortho fit, `FitCamera`, picking chain) and
  `Boot_Camera_RotationUsesPitchAndYaw` — framing is not this story.
- `GridMeshLayoutTests` extrusion-16 / fat-AABB / `BoxCenterWorld` pins —
  untouched, must stay green.
- `SoilTintView.TintAlpha` change — only if 6b measurement forces it.
- Ground textures / per-tile variation / baked AO (VIS-002, `todo`).
- `data/` JSON — no game numbers move.
- GUI screenshots + lane-vs-base pixel re-measurement — step 6b manual QA.
- Long Night / cool-night environment for later maps.

## Risks / fallbacks

1. **API spelling drift** — `TonemapMode`/`ToneMapper.Agx`/`FogModeEnum`
   spellings verified against the installed GodotSharp.xml this session;
   compile-verify per repo convention anyway. If a spelling differs, adapt the
   pin regex in the same cycle (test-first contract keeps the assertion, not
   the spelling).
2. **Glow wash-out / fog density** — band pins (`GlowStrength ≤ 0.6`,
   `FogDensity ≤ 0.002`) give re-tune headroom; if 6b screenshots show bleed
   into soil or a washed grid, re-pin within the band and record rationale.
3. **AgX darkening saturated warms** — if soil reads muddy in GUI, re-pin
   `TonemapExposure` (explicitly pinned, trivially adjustable); record in
   worklog.
4. **Shadow extents vs angled light (Risk 4)** — `DirectionalShadowMaxDistance
   = 4000` kept (≥ 2600 span); the fat custom AABB and extrusion pins are
   untouched, so the mid-map frustum-cull trap cannot regress silently; GUI
   confirms side/contact shadows read.
5. **SSAO headless blindness** — dummy rasterizer proves no-crash only; radius
   band [8, 24] + intensity pin are source-level; visibility is a 6b
   screenshot claim.
6. **Budget stacking (Risk 6)** — the ambient+key+fill+comp derivation above
   (≈1.76 vs old 2.44 on top faces) is recorded in the worklog; comp → 1.0
   prevents double-brightening.
7. **VIS-002 coordination** — Heartwood amber `(0.85,0.62,0.38)` ambient /
   `(0.30,0.21,0.12)` background is pinned as the single warm anchor in the
   worklog decision record; whoever lands second re-measures lane-vs-base
   contrast.
8. **Suite drift** — baseline at dispatch: Sim 309 / Game 129 / Tool 57;
   Game.Tests count grows by the new `BootEnvironmentRepinTests` facts (5 +
   2 light pins) — report actual counts in the worklog, don't pin counts.