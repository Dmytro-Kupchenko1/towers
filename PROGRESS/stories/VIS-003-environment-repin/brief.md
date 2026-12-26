# Brief: VIS-003-environment-repin

## Story

Re-pin the Heartwood environment from the night-navy rig to the GDD's Eternal
Summer: warm amber ambient/background, explicit tone mapping + exposure, glow so
ember-orange accents bloom, depth fog, an angled warm key light (~50–60°
elevation) plus a low straight-down fill, SSAO re-tuned to tile scale, and the
`GridRenderer.AmbientCompensation = 1.5` hack removed or re-derived. Contrast
tests re-pinned deliberately with measured rationale; sim, `RunState`, camera
geometry (`ViewMath`), and framing untouched. Full story:
`PROGRESS/stories/VIS-003-environment-repin/story.md`.

## Acceptance criteria

1. **Environment re-pin (decision record).** `Boot.cs` `_Ready` `WorldEnvironment`: warm amber `AmbientLightColor` + warm background (solid or gradient — record choice), explicit `ToneMappingMode` (AgX or Filmic) + explicit exposure, `Glow` enabled tuned so ember accents bloom without washing soil, fog enabled. Values recorded in worklog.
2. **Angled key + fill light.** Angled warm key `DirectionalLight3D` (elevation ~50–60°) + low-energy straight-down fill; box sides/contact shadows read; SSAO radius/energy re-tuned to be visible at 64 px tile scale (baked AO via VIS-002 out of scope — VIS-002 is `todo`).
3. **AmbientCompensation resolved.** `GridRenderer.AmbientCompensation` (1.5f) removed or re-derived against the new rig (no double-brightening); vent/root/heartwood markers keep clear separation from soil.
4. **Contrast tests re-pinned deliberately.** `GridContrastTests` four structural pins updated/replaced with worklog rationale + new pins for glow/tone-map/key/fill; lane-vs-base ≥ 8/255 re-measured from GUI evidence; all green.
5. **QA evidence.** GUI screenshots (day-light look, vent ember glow visible) in `PROGRESS/shared/VIS-003/evidence/` after the stale-assembly checklist.
6. **Gates.** Build + both test suites green; headless log contract `Bloomfall sim tick` unchanged; `git diff --stat -- src/Bloomfall.Sim` empty; `ViewMath` camera pins (Size 1045.985 @ 1152×648 / 1394.646 @ 800×600) unchanged and green.

## GDD excerpts

- Appendix B (line 234): "| **The Heartwood** (tutorial) | Inner trunk, warm amber | **Eternal Summer** — fixed, no season turns (tutorial exception; the turning lesson begins at Fogmire) | None — teaches grafting |"
- §Maps (line 409): "**Map:** The Heartwood — inner trunk, warm amber light, one ring of 8 Root Nodes around the trunk, two open ground lanes converging on the Heartwood. Two Vents (North and East). Eternal Summer: no season modifiers, no hazards."
- §Art (line 250): "**Art:** Painterly, high-contrast. The tree and organisms are warm, saturated, almost too-alive; the Ashen is desaturated gray-ash with a single accent color (ember orange)."
- Line 39 (tone): "Tone: melancholy but hopeful. Ghibli-meets-Decay."
- Line 535: "Feral identity: desaturated body + ember-orange veins (the Ashen accent color)…"
- No numeric light/color pins in the GDD — hue direction only; exact RGB/energy values are view tuning recorded in the worklog.

## Architecture constraints

- ARCHITECTURE §10: "single source of truth = sim; views are read-only projections. Never let UI mutate sim state directly." View never steps the sim; it only projects `RunState`.
- ARCHITECTURE pillar 5 / §15: readability is a rendering requirement — soil/band contrast must survive the re-pin.
- AGENTS.md: `Bloomfall.Sim` net8.0, zero Godot deps (untouched here); `Scenes/Boot.cs` is the Godot entrypoint constructing `Run`; fixed 60 Hz tick via `TickClock` unchanged; GUI runs need SyncData → build → editor reload (stale-assembly checklist).
- M3a-007 pins to keep: extrusion depth 16 (top face y = 0, boxes extrude downward), fat custom AABB (min (−64,−80,−64), size (1664,144,1152)) for the pitched-ortho frustum-cull trap, orthogonal shadow mode, ortho camera pitch 50° from vertical / yaw 10°, `CameraDistance = 2000`.

## Consistency notes

None relevant — CONSISTENCY_AUDIT.md has no lighting/environment entries (checked).

## Knowledge

- `2026-12-m3a-003-25d-view-conversion.md` (systems: game/view, game/scenes, tests/game) — 2.5D conversion pins: 64 px tiles, ortho camera, picking chain; loop-1 BUG-01 supersede: ortho `Size` is FULL viewport height; programmatic WorldEnvironment created there (navy bg (0.04,0.05,0.09), cool ambient (0.35,0.38,0.45), straight-down light energy 1.25); `TintAlpha` 0.35→0.5 because lane-vs-base diff was 6 < 8; MultiMesh traps (Transform3D format, UseColors only at InstanceCount==0, Unshaded MaterialOverride draws nothing).
- `2026-12-m3a-007-25d-depth-pass.md` (systems: game/view, game/scenes, tests/game) — depth pass pins: BoxMesh extrusion 16 downward, `AmbientCompensation = 1.5` unchanged (sides ambient-only), shadows orthogonal max distance 4000, SSAO radius 32 / intensity 2.0 (PascalCase `Ssao*` props), camera pitch 50/yaw 10 → Size 1045.985/1394.646; "12/255 lane-vs-base" is a QA pixel measurement (criterion ≥ 8/255), not an xunit constant; Boot source-pin test pattern (`Boot_Light_*`, `Boot_Environment_*`, `Boot_Camera_*`).
- `2026-12-m3a-002-hud-fertility-soil.md` (systems: game/ui, game/view) — HudModel pure core; `SoilTintView` band tint mirrors `data/fertility.json` bands (QA ΔR=16/27 boundary pins); tint/rot layers sit at +2/+3 lift. Only relevant if `TintAlpha` is touched.

## Touchpoints

- `src/Bloomfall.Game/Scenes/Boot.cs` — `_Ready` Environment block (~lines 152–172: background/ambient/SSAO) + light rig (~lines 185–194); primary edit site.
- `src/Bloomfall.Game/View/GridRenderer.cs` — `AmbientCompensation = 1.5f` (~line 137) baked into per-kind lit albedo (~line 168); marker colors Tile (0.13,0.16,0.12) / Lane (0.22,0.20,0.14) / Vent (0.55,0.25,0.20) / RootNode (0.30,0.42,0.25) / Heartwood (0.45,0.65,0.30).
- `src/Bloomfall.Game/View/SoilTintView.cs` — `TintAlpha = 0.5f` (~line 26); conditional touch only.
- `tests/Bloomfall.Game.Tests/GridContrastTests.cs` — four structural source pins (explicit BackgroundColor, AmbientLight substring, `TintAlpha ≥ 0.5`, `AmbientCompensation ≤ 1.5`); text-pin pattern via RepoRoot() walk, no Godot instantiation.
- `tests/Bloomfall.Game.Tests/` — candidate new Boot environment pin file (glow/fog/tone-map/key+fill).
- `PROGRESS/shared/VIS-003/evidence/` — GUI screenshots (new dir).

## Verification commands

- `dotnet build BLOOMFALL.sln`
- `dotnet test tests/Bloomfall.Sim.Tests`
- `dotnet test tests/Bloomfall.Game.Tests`
- Headless smoke: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` — log contract: `Bloomfall sim tick` lines appear (kill after a few seconds).
- Sim-untouched gate: `git diff --stat -- src/Bloomfall.Sim` empty.
- GUI QA: SyncData → `dotnet build` → restart/reload Godot editor → run (GUI, no `--headless`); screenshots to `PROGRESS/shared/VIS-003/evidence/`.