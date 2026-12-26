---
story-key: VIS-003-environment-repin
step: 4
subject: PROGRESS/stories/VIS-003-environment-repin/impl-plan.md
subject-revision: 03610e5 + 3f54123e
evaluated-at: 2026-12-25 21:30
---

# Implementation Plan Evaluation: VIS-003-environment-repin

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All six approved ACs map to ≥1 test cycle via the
   plan's criterion→test table: AC 1 → Cycle 1 (five new
   `BootEnvironmentRepinTests` pins + worklog decision-record table); AC 2 →
   Cycle 2 (angled-key/fill pins + `ViewNodeBindingTests` SSAO/light updates);
   AC 3 → Cycle 3 (`AmbientCompensation ≤ 1.0` re-pin + budget derivation);
   AC 4 → Cycle 3 (all four `GridContrastTests` pins updated/replaced + the
   stale `(3f)` header comment fix) with the ≥ 8/255 lane-vs-base re-measure
   explicitly routed to 6b; AC 5 → mapped to step-6b GUI evidence (correctly
   outside TDD cycles, headless blindness acknowledged); AC 6 → gates in every
   cycle's Verify plus the final-cycle gates (headless `Bloomfall sim tick`
   smoke, empty `src/Bloomfall.Sim` diff, empty `ViewMath.cs` diff,
   `GridMeshLayoutTests` extrusion/AABB pins untouched and green).
2. **TDD ordering — PASS.** Every cycle states the failing test before the
   minimal implementation, and I verified the RED claims against the current
   source: navy BG `(0.04,0.05,0.09)` fails `r > b` (Boot.cs line 155); cool
   ambient `(0.35,0.38,0.45)` fails `r > g > b` (line 158); no
   `TonemapMode`/`TonemapExposure`/`GlowEnabled`/`FogEnabled` anywhere (RED);
   `NightLight` at `(-90,0,0)` → elevation 90 outside [50,60] and no fill
   light exists (RED); current SSAO 32/2.0 fails the new radius band [8,24]
   and intensity pin 1.5 (RED, lines 164–165); `AmbientCompensation = 1.5f`
   > 1.0 (RED, GridRenderer.cs line 137). Suite stays green between cycles:
   the surviving old pins (`BackgroundColor = new Color` regex, `AmbientLight`
   substring, `TintAlpha ≥ 0.5`, comp ≤ 1.5) were checked and all still match
   after C1/C2 GREEN states.
3. **Realism — PASS.** All referenced files exist: `Scenes/Boot.cs` (env block
   lines 152–166, light rig 185–194, block comment 140–151, light comment
   174–184 — line refs match), `View/GridRenderer.cs` (comp const line 137,
   marker colors lines 108–112), `View/SoilTintView.cs` (`TintAlpha = 0.5f`
   line 26), `tests/Bloomfall.Game.Tests/GridContrastTests.cs` (four pins as
   described, stale `(3f)` header comment at line 16 confirmed),
   `ViewNodeBindingTests.cs` (`Boot_Light_ShadowsEnabled_ExtentsCoverGrid` /
   `Boot_Environment_SsaoEnabled` / `Boot_Camera_RotationUsesPitchAndYaw`
   confirmed), `ViewMath.cs` (`TileSizePx = 64`, pitch 50, yaw 10 confirmed),
   `GridMeshLayoutTests.cs` exists. `BootEnvironmentRepinTests.cs` is clearly
   new. Test commands are `dotnet build BLOOMFALL.sln` +
   `dotnet test tests/Bloomfall.Sim.Tests` plus `dotnet test
   tests/Bloomfall.Game.Tests` — the extra suite is required by AC 6 and
   correct for this story.
4. **Boundaries — PASS.** View-layer only: `Boot.cs`, `GridRenderer.cs`,
   Game.Tests. `src/Bloomfall.Sim` diff gated empty; `RunState`/determinism
   untouched. Lighting RGB/energy values are view tuning, not `data/` game
   numbers — `data/` explicitly untouched, consistent with the GDD pinning
   hue direction only. No new sim system, so no `Run.cs` wiring needed;
   `Boot.cs` remains the Godot entrypoint constructing `Run`.
5. **Determinism — PASS (N-A).** No randomness introduced, no Rng stream
   changes, no `RunState` changes; nothing for the seeded-stream contract to
   break.
6. **Size — PASS.** One coherent change: 2 production files + 3 test files
   (1 new), one PR on `sdlc/VIS-003-environment-repin`. Cycle count 3 → solo
   lane per the ≤3-cycles rule, consistent with the worklog's lane record.

## Dispatch-focus verification

- **ViewMath camera pins unchanged:** gated via empty `git diff --stat --
  src/Bloomfall.Game/View/ViewMath.cs` + `ViewMathTests` 1045.985/1394.646
  pins green; `Boot_Camera_RotationUsesPitchAndYaw` explicitly untouched.
- **Game.Tests source-text pin pattern:** plan mandates RepoRoot()/
  InitializerBlock text pins, never Godot instantiation — matches the existing
  `GridContrastTests`/`ViewNodeBindingTests` pattern and AGENTS.md headless
  safety rule.
- **M3a-007 pins:** extrusion-16/fat-AABB pins untouched and gated green;
  shadow extents re-derived for the angled light (max distance 4000 kept,
  ≥ 2600 span, GUI-confirmed) per Risk 4.
- **GDD traceability:** quotes verified verbatim this run — GDD line 234
  (Heartwood warm amber / Eternal Summer), line 409 ("warm amber light"),
  line 250 (ember-orange accent), line 535 (feral ember veins). The plan's
  decision-record table explicitly records the GDD traces and states the RGB/
  energy numbers are view tuning per AC 1, not invented GDD pins. The solid-
  over-gradient background choice is recorded per AC 1. Budget derivation
  (top faces ≈ 1.76 new vs 2.44 old, comp → 1.0, no double-brightening) is
  recorded and answers Risk 6.

## Notes for implementer (non-blocking)

- **Glow luminance arithmetic:** Rec.709 luminance of Vent albedo
  `(0.55,0.25,0.20)` at comp 1.0 is ≈ 0.31, not the ≈ 0.35 stated in the
  plan's glow rationale. The conclusion is unchanged (strength 0.35 blooms
  the vent; soil albedos ≤ 0.22 stay below the glow mid-band) — record the
  corrected figure in the worklog decision record.
- **Anchor ordering:** `Boot_Light_AngledKey_Warm` and the updated
  `Boot_Light_ShadowsEnabled_ExtentsCoverGrid` anchor on the FIRST
  `DirectionalLight3D … = new()` initializer block — place `KeyLight` before
  `FillLight` in Boot.cs (or make the anchor name-specific) so the key pins
  capture the key block, not the fill.
- **Step-2 note folded in correctly:** the stale `AmbientCompensation(3f)`
  header comment fix is a C3 RED-phase task, and the old 12/255 navy-rig
  measurement is explicitly not carried forward (6b re-measures ≥ 8/255 from
  new GUI evidence).

VERDICT: APPROVED — PROGRESS/stories/VIS-003-environment-repin/impl-plan-evaluation.md