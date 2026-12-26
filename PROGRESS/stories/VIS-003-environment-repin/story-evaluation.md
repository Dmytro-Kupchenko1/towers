---
story-key: VIS-003-environment-repin
step: 2
subject: story.md + story-plan.md
subject-revision: 03610e5 + a55f57b8 + eb8c9a02
evaluated-at: 2026-12-25 21:12
---

# Story Evaluation: VIS-003-environment-repin

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries context, six draft ACs, constraints
   (view-only, ViewMath untouched, VIS-002 hue coordination); story-plan.md adds
   a restatement, six refined ACs, explicit scope in/out, touchpoints,
   dependencies, six risks with mitigations, and a suggested test strategy.
   Nothing material is missing.
2. **Testability — PASS.** Each AC maps to a mechanical check: AC 1 → new Boot
   environment source pins (glow/tone-map/fog) + worklog decision record;
   AC 2 → source pins for angled key/fill + SSAO values + GUI screenshot proof
   (headless dummy rasterizer explicitly acknowledged as no-crash-only); AC 3 →
   `AmbientCompensation` source pin re-derived with rationale; AC 4 → the four
   `GridContrastTests` pins updated/replaced + lane-vs-base ≥ 8/255 re-measured
   from GUI evidence; AC 5 → screenshots in `PROGRESS/shared/VIS-003/evidence/`
   after the stale-assembly checklist; AC 6 → build + both suites + `Bloomfall
   sim tick` log contract + empty `src/Bloomfall.Sim` diff + ViewMath pins.
   Verified the four existing GridContrastTests pins exist as described
   (explicit `BackgroundColor` regex, `AmbientLight` substring, `TintAlpha ≥
   0.5`, `AmbientCompensation ≤ 1.5`), so the re-pin target is concrete.
3. **GDD alignment — PASS.** GDD quotes verified verbatim: Appendix B line 234
   (Heartwood = warm amber, Eternal Summer), §Maps line 409 ("warm amber
   light", two Vents), §Art line 250 ("single accent color (ember orange)"),
   line 535 (feral ember veins). The GDD pins only hue direction; the plan
   explicitly states lighting RGB/energy are view tuning recorded in the worklog,
   not invented GDD numbers. CONSISTENCY_AUDIT.md checked — no
   lighting/environment entries, so no resolved contradiction applies.
4. **Architecture alignment — PASS.** Touchpoints are all view-layer:
   `Scenes/Boot.cs`, `View/GridRenderer.cs`, `View/SoilTintView.cs`,
   `tests/Bloomfall.Game.Tests`. `Bloomfall.Sim` diff is gated empty; `RunState`
   and determinism untouched; M3a-007 pins (extrusion 16, fat AABB, orthogonal
   shadows, ortho camera pitch 50/yaw 10) explicitly preserved; source-text pin
   pattern keeps Godot scene-tree objects out of headless xunit, consistent with
   AGENTS.md. `data/` is correctly left alone (no game numbers move).
5. **Scope — PASS.** One task, ~4 source/test files plus evidence; VIS-002,
   VIS-001/004/005, camera framing, and Long Night are explicitly out. No hidden
   mega-feature. The VIS-002 coordination risk is handled honestly: VIS-002 is
   `todo` and not a declared dependency, and the plan records the amber-hue
   anchor + "whoever lands second re-measures contrast" protocol rather than
   inventing a blocking dependency.
6. **Determinism — N-A.** No randomness introduced, no sim or `RunState`
   changes; existing per-system Rng streams unaffected.

## Notes for implementer

- **Stale comment in GridContrastTests.cs:** the file header comment says
  "AmbientCompensation(3f)" while the actual const is 1.5f (line 137 of
  GridRenderer.cs). Fix or update the comment when re-pinning so the new test
  file's rationale is consistent.
- **AC 6 pin list:** `ViewMathTests` pins 1045.985 @ 1152×648 and 1394.646 @
  800×600 confirmed present; keep `Boot_Camera_RotationUsesPitchAndYaw` and the
  extrusion/AABB pins green while changing light direction (Risk 4: shadow max
  distance 4000 and the fat AABB were derived for the straight-down rig —
  re-check, don't assume).
- **AC 1 recording:** chosen background/ambient RGB, tone-map mode, exposure,
  glow/fog values, and the re-measured lane-vs-base delta must land in the
  worklog — the plan treats the worklog as the decision record, so keep it
  complete enough for VIS-002 to mirror the hue anchor.
- **Contrast re-measurement (Risk 2):** do not carry the old 12/255 measurement
  forward; it was taken under the navy rig. Re-measure from new GUI screenshots.
- GUI runs: SyncData → `dotnet build` → editor restart/reload → run; a stale
  assembly is the #1 cause of false visual verdicts.