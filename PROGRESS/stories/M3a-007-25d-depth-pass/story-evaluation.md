---
story-key: M3a-007-25d-depth-pass
step: 2
subject: story.md + story-plan.md
subject-revision: b481fb3 + 6ca47035 + 9a26db48
evaluated-at: 2026-12-25 12:45
---

# Story Evaluation: M3a-007-25d-depth-pass

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** Story, restated story (plan), scope in/out, dependencies
   (M3a-003 done, PR #20), touchpoints (9 paths), and 8 risks all present; the M3a-003
   knowledge traps are inherited explicitly in the plan's constraints section.
2. **Testability — PASS.** Every AC has a named verification path: AC1 knowledge-file
   existence with six named fields; AC2 `GridMeshLayoutTests` pure extrusion tests +
   source pin + GUI screenshot; AC3 `ViewNodeBindingTests` source-text pins
   (`ShadowEnabled`, SSAO) + headless smoke gate; AC4 `ViewMathTests` re-pins
   (corner pins (0,0)/(23,15) + oblique ray pins); AC5 explicit command list; AC6
   evidence PNG manually inspected. No AC relies on an unmeasurable claim.
3. **GDD alignment — PASS.** No GDD numbers pin this story; extrusion height, light
   energy, SSAO params, pitch/yaw are view tuning recorded in knowledge (AC 1), per the
   M3a-003 precedent (energy 1.0 → 1.25 explicitly "view tuning, not a GDD pin"). GDD
   citations verified: pillar 5 "Readable chaos" (GDD line 31) and §15 fertility
   readability (line 289) support the readability rationale; no contradiction.
   CONSISTENCY_AUDIT has no view/camera entries — correctly noted as N/A.
4. **Architecture alignment — PASS.** `Bloomfall.Sim` untouched (AC 5 enforces empty
   `git diff --stat -- src/Bloomfall.Sim`); `ViewMath`/`GridMeshLayout` stay zero-Godot
   pure cores with Node3D wiring tested via source-text pins (established
   ViewNodeBindingTests/GridContrastTests pattern); `data/` untouched; seeded Rng streams
   and 60 Hz tick unaffected (view-only). ARCHITECTURE §4.1 (line 228, "flat tile grid
   via MultiMesh/instanced quads") is explicitly superseded on "flat" while keeping the
   MultiMesh mechanism; §10 Q1 (line 324) camera-angle half is resolved and recorded per
   AC 1 — clean spec handling.
5. **Scope — PASS.** One task: extruded ground boxes + shadows/SSAO + camera re-pitch,
   all in `Bloomfall.Game` view layer. Sprite art pipeline (M3a-005), HUD/DreamModal,
   picking/marching plane, and `project.godot` renderer all explicitly out. No hidden
   mega-features.
6. **Determinism — N-A (PASS by absence).** View-only change; no new randomness, no
   unseeded `System.Random` introduced; determinism contract protected by the AC 5 sim
   diff gate.

## Notes for implementer

- **"Pinned 12/255" nuance (risk 5):** `GridContrastTests` pins *structural* constants
  (programmatic `WorldEnvironment` with explicit `BackgroundColor`, `AmbientLight`
  present, `SoilTintView.TintAlpha ≥ 0.5`, `GridRenderer.AmbientCompensation ≤ 1.5`);
  the 12/255 lane-vs-base figure is M3a-003's QA *pixel measurement* (criterion
  lane-vs-base ≥ 8, measured 12 after energy tuning to 1.25 — M3a-003 test-report).
  Re-pin means keeping the structural pins and the ≥ 8 criterion; if shadows/AO shift
  the pixel measurement, re-measure via the M3a-003 QA-hook path — don't delete pins.
- **Suite counts:** M3a-003 knowledge's counts (Game 107 / Sim 284 / Tool 57) are stale —
  M3a-006 moved them to Sim 309 / Game 120 / Tool 57 (step-1 worklog). AC 5 correctly
  says "green" without pinning counts; keep it that way.
- **Extrusion direction:** plan's recommendation (top face at y = 0, extrude downward)
  keeps every existing y = 0 pin (picking plane, `SpriteQuadOffset`, tint/rot +2/+3);
  final decision deferred to step 3 as stated — acceptable.
- **Trap coverage confirmed:** all four orchestrator-flagged traps are addressed in the
  plan's risks — extrusion direction (risk 2), ortho full-height `size` re-derivation
  (risk 3), `GridContrastTests` drift (risk 5), headless-safe shadows/SSAO crash-only
  proof (risk 1). Risk 4 (yaw pick pins) and risk 6 (YBillboard at new pitch) are
  reasonable additions.
- **AC 1 field list:** ensure the knowledge entry names all six decision fields
  (extrusion height, side-albedo scheme, shadow setup, AO setup, pitch/yaw,
  ortho-vs-perspective) — the plan's verification criterion already requires it.