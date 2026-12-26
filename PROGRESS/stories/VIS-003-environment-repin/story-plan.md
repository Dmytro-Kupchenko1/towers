---
story-key: VIS-003-environment-repin
step: 1
subject: PROGRESS/stories/VIS-003-environment-repin/story.md
subject-revision: 03610e5 + 0a08aed3
produced-at: 2026-12-25 20:48
---

# Story Plan: VIS-003-environment-repin

## Restated story

As a player, I want the Heartwood map lit as the GDD's Eternal Summer — warm
amber light, glowing ember-orange accents on Vents/Ashen, depth fog, and shaped
shadows — so the scene reads with depth and mood instead of flat objects in a
night-navy void. This is a view-layer environment re-pin: `Boot.cs`'s
programmatic `WorldEnvironment` + light rig are rebuilt warm, the
`AmbientCompensation = 1.5` hack is removed or re-derived against the new rig,
and `GridContrastTests` thresholds are re-pinned deliberately with rationale.
Sim, `RunState`, camera geometry (`ViewMath` ortho fit + picking), and framing
are untouched.

## Acceptance criteria

1. **Environment re-pin (decision record).** `Boot.cs` `_Ready` `WorldEnvironment`
   is re-pinned: warm amber `AmbientLightColor` + a warm background
   (`BackgroundColor` solid or gradient/sky — record the choice), tone mapping
   set explicitly (`ToneMappingMode` = AgX or Filmic) with an explicit exposure
   value, `Glow` enabled and tuned so ember-orange accents bloom **without
   washing the soil** (record glow intensity/bloom/strength), and fog enabled
   for depth. All chosen values are recorded in the worklog.
2. **Angled key + fill light.** The straight-down `DirectionalLight3D` is
   replaced by an **angled warm key light** (elevation ~50–60° above horizon)
   plus a low-energy **straight-down fill**: extruded-box sides and contact
   shadows read (N·L shaping instead of the current all-top-faces-full-albedo
   rig). SSAO radius/energy re-tuned so contact darkening is visible at the
   64 px tile scale (current radius 32 / intensity 2.0 is invisible); SSAO
   re-tune is the in-scope path — baked AO in VIS-002 tiles is not (VIS-002 is
   `todo`).
3. **AmbientCompensation resolved.** `GridRenderer.AmbientCompensation`
   (`= 1.5f`) is removed or re-derived against the new rig so kind albedos are
   not double-brightened; vent/root/heartwood marker colors keep clear
   separation from soil under the new light (verify against the existing
   `MarkerFor` colors 0.55/0.30/0.45 and Tile/Lane soil tones).
4. **Contrast tests re-pinned deliberately.** `GridContrastTests` is re-pinned
   for the new rig — the four existing structural pins (explicit background,
   ambient light, `TintAlpha ≥ 0.5`, `AmbientCompensation ≤ 1.5`) are updated or
   replaced with rationale in the worklog, plus new source pins for glow, tone
   mapping, the angled key light, and the fill light. The QA lane-vs-base
   ≥ 8/255 criterion is re-measured from GUI evidence under the new rig, not
   guessed; all contrast tests green.
5. **QA evidence.** GUI screenshots — day-light look and vent ember glow
   visible — stored in `PROGRESS/shared/VIS-003/evidence/`, captured after the
   stale-assembly checklist (SyncData → `dotnet build` → Godot editor restart/
   reload → run).
6. **Gates.** `dotnet build BLOOMFALL.sln` + `dotnet test tests/Bloomfall.Sim.Tests`
   + `dotnet test tests/Bloomfall.Game.Tests` all green; headless boot log
   contract (`Bloomfall sim tick`) unchanged; `git diff --stat -- src/Bloomfall.Sim`
   empty; `ViewMath` camera pins (Size 1045.985 @ 1152×648, 1394.646 @ 800×600,
   tile-pitch pins) unchanged and green — camera geometry is not re-pinned here.

## Scope

**In:**
- `src/Bloomfall.Game/Scenes/Boot.cs` — `_Ready` `Environment` block (background,
  ambient, glow, fog, tone mapping, exposure, SSAO re-tune) and the light rig
  (angled warm key + straight-down fill; shadows kept, extents re-checked for
  the new light direction).
- `src/Bloomfall.Game/View/GridRenderer.cs` — `AmbientCompensation` removal or
  re-derivation.
- `src/Bloomfall.Game/View/SoilTintView.cs` — `TintAlpha` only if the new rig
  changes the lane-vs-base measurement (re-pin with measured rationale).
- `tests/Bloomfall.Game.Tests/GridContrastTests.cs` (+ any new Boot environment
  source-pin tests) — deliberate re-pin.
- GUI evidence capture + worklog decision record.

**Out:**
- `Bloomfall.Sim` (rules, `RunState`, determinism) — zero diff required.
- Camera geometry / `ViewMath` (ortho fit, `FitCamera`, `WorldToScreen`,
  `TileFromScreen`/`TileFromRay` picking chain) — framing is not this story.
- Ground textures, per-tile variation, rot decals (VIS-002 territory).
- Sprite cutouts (VIS-001, done), juice/FX (VIS-004), HUD bark theme (VIS-005).
- `data/` JSON — no game numbers move; lighting values are view tuning, not
  GDD pins (the GDD pins only "warm amber" / "ember orange" hue direction).
- Long Night / cool-night environment for later maps — Heartwood keeps the
  single warm anchor; cool night is reserved for later maps.

## Touchpoints

- `src/Bloomfall.Game/Scenes/Boot.cs` — programmatic `WorldEnvironment` +
  `DirectionalLight3D` construction in `_Ready` (lines ~152–194); the primary
  edit site.
- `src/Bloomfall.Game/View/GridRenderer.cs` — `AmbientCompensation = 1.5f`
  baked into per-kind lit `StandardMaterial3D` albedo (line ~137, ~168).
- `src/Bloomfall.Game/View/SoilTintView.cs` — `TintAlpha = 0.5f` (line ~26),
  conditional touch only.
- `tests/Bloomfall.Game.Tests/GridContrastTests.cs` — four structural source
  pins to re-pin; text-pin pattern (no Godot instantiation).
- `tests/Bloomfall.Game.Tests/` (new file candidate) — Boot environment source
  pins (glow/tone-map/fog/key+fill lights), mirroring the M3a-007
  `Boot_Light_*` / `Boot_Environment_*` pin pattern.
- `PROGRESS/shared/VIS-003/evidence/` — GUI screenshots (new dir).
- Worklog decision record — chosen colors, tone map, exposure, glow/fog values,
  contrast re-measurement.

## Dependencies & constraints

- **GDD Appendix B (line 234):** Heartwood = "Inner trunk, warm amber —
  **Eternal Summer** — fixed, no season turns (tutorial exception)".
- **GDD §Maps (line 409):** "The Heartwood — inner trunk, **warm amber light**…
  Two Vents (North and East). Eternal Summer: no season modifiers, no hazards."
- **GDD §Art (line 250):** "the Ashen is desaturated gray-ash with a **single
  accent color (ember orange)**" — the accent needs glow to read; feral veins
  are ember-orange too (line 535).
- **ARCHITECTURE:** view is a read-only projection of `RunState` (§10, "single
  source of truth = sim"); readability is a rendering requirement (pillar 5 /
  §15). `Bloomfall.Sim` stays net8.0, zero Godot deps.
- **AGENTS.md:** fixed 60 Hz tick untouched; stale-assembly checklist for GUI
  runs (SyncData → build → editor reload); Node2D/scene-tree code crashes
  headless xunit — keep pure logic testable (source-text pin pattern).
- **M3a-007-25d pins kept:** extrusion depth 16, top face y = 0, fat custom
  AABB (frustum-cull trap), orthogonal shadow mode, ortho camera (pitch 50° from
  vertical, yaw 10°) — light direction changes must not reintroduce the
  mid-map frustum cull or the flat-fit contract break.
- **Godot 4.8 API notes (from knowledge):** nested enums not `*Enum`-suffixed;
  `Environment.Ssao*` PascalCase; headless dummy rasterizer proves no-crash
  only — all visual claims need GUI evidence.

## Risks & open questions

1. **VIS-002 coordination (open).** VIS-002-ground-tile-art is `todo` and not a
   declared dependency, but it rewrites the same `GridRenderer` albedo layer
   and `SoilTintView`. This story pins the Heartwood amber hue as the **single
   warm anchor** (GDD Appendix B); cool night is reserved for later maps / Long
   Night. If VIS-002 lands after this re-pin, its painterly albedos must agree
   with the warm rig — record the shared hue anchor in both worklogs; whoever
   lands second re-measures the lane-vs-base contrast.
2. **Contrast re-measurement.** The ≥ 8/255 lane-vs-base bar and the current
   pins are QA pixel measurements from the old navy rig. Under warm ambient +
   tone mapping the absolute pixel values shift; re-pin must be measured from
   new GUI evidence, not carried over.
3. **Glow wash-out.** Ember-orange bloom can bleed into soil; tune
   intensity/bloom/strength and verify in screenshots (AC 1/5).
4. **Light-angle vs shadow extents.** An angled key changes which box sides get
   direct light; `DirectionalShadowMaxDistance = 4000` and the fat AABB were
   derived for the old rig — re-check both so the pitched ortho frustum still
   doesn't cull the grid mid-map.
5. **SSAO headless blindness.** Dummy rasterizer proves no-crash only; SSAO
   visibility at tile scale is a GUI-screenshot claim (AC 2/5).
6. **Fill-light double-brightening.** Ambient + angled key + straight-down fill
   + any leftover `AmbientCompensation` can stack; AC 3 forces the budget to be
   re-derived explicitly.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Game.Tests` (xunit, headless, source-text pins —
  the `GridContrastTests`/`SceneBindingTests`/M3a-007 `Boot_*` pattern; never
  instantiate Godot objects).
- **Re-pin:** the four existing `GridContrastTests` pins updated for the warm
  rig (e.g. background regex stays, ambient-color assertion becomes warm-amber
  aware, `TintAlpha`/`AmbientCompensation` bounds re-derived with rationale).
- **New pins:** glow enabled, fog enabled, explicit `ToneMappingMode`, angled
  key light (rotation implies elevation in the ~50–60° band) + straight-down
  fill light present; SSAO re-tuned value pinned.
- **Unchanged pins that must stay green:** all `ViewMathTests` camera/picking
  pins, `Boot_Camera_RotationUsesPitchAndYaw`, extrusion/AABB pins.
- **Gates:** both test suites + build; headless smoke `Bloomfall sim tick` log
  contract; empty `src/Bloomfall.Sim` diff.
- **Manual QA (step 6b):** GUI run after stale-assembly checklist; screenshots
  to `PROGRESS/shared/VIS-003/evidence/`; lane-vs-base pixel delta re-measured.