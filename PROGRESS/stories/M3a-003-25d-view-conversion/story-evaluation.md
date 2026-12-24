---
story-key: M3a-003-25d-view-conversion
step: 2
subject: PROGRESS/stories/M3a-003-25d-view-conversion/story.md + PROGRESS/stories/M3a-003-25d-view-conversion/story-plan.md
subject-revision: 381be7a + 04c62166 + 40e714f2
evaluated-at: 2026-12-24 15:45
---

# Story Evaluation: M3a-003-25d-view-conversion

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/draft-ACs/constraints;
   story-plan.md adds restatement, 10 refined ACs, scope in/out, touchpoints,
   dependencies & constraints, 8 risks, and a test strategy. Nothing missing.
2. **Testability — PASS.** Every AC maps to a check: AC 1 → knowledge-entry file
   existence at completion; AC 2 → `project.godot` value + headless boot with no
   `SCRIPT ERROR`; AC 3 → `SceneBindingTests` (root Node3D) + fit math pinned in
   pure ViewMath; AC 4 → `GridFeatureLayoutTests` unchanged-green; AC 5 →
   `SpriteRegistryTests`/guarded load + `ViewSync*`/`ViewPoolTests` green; AC 6 →
   `ViewMathTests` + `ClickToPlantTests` for all 384 tiles; AC 7 → `Hud*` tests;
   AC 8 → local headless + `--scripted-loop` gates + CI `godot-boot`; AC 9 → GUI
   screenshot; AC 10 → build + 3 suites + `git diff --stat -- src/Bloomfall.Sim`
   empty.
3. **GDD alignment — PASS.** GDD §12 quotes verified verbatim (painterly/warm vs
   ash-gray + ember orange; "Growth is the star juice"); §12 constrains palette/VFX
   only and mandates no camera, so 2.5D is correctly treated as an ARCH decision.
   §15 fertility-readability risk honored by AC 4 (soil tint + rot decals ported,
   boundary pins 0.39→×1.25 / 0.40→×1.5 preserved, no re-tuning). No game numbers
   change; 64 px tile stays a view constant (`ViewMath.TileSizePx`). No relevant
   CONSISTENCY_AUDIT entries (grep for camera/renderer/2.5D/MultiMesh: none).
4. **Architecture alignment — PASS.** ARCH header ("2.5D presentation over a
   2D/2.5D grid simulation") and §4.1 (3D scene, angled orthographic-ish camera,
   MultiMesh ground, billboard sprites) verified at ARCHITECTURE.md:3/228; §10 Q1/Q2
   verified at lines 324–325 and resolved by D1–D4. §4.4 InputMapper seam preserved
   (picking feeds the mapper the same tile semantics; Boot.cs is the only wiring).
   Sim untouched (AC 10 diff gate); all new math in pure zero-Godot classes per the
   M0-003 headless-xunit rule; Godot nodes thin. Boundary pins: current state matches
   the plan's description exactly (`gl_compatibility` at project.godot:25, Node2D
   Boot.tscn root, Camera2D + zoom hack at Boot.cs:116/170–172, `GridFeatureLayout`
   pure at GridRenderer.cs:15, interpolation pin (800, 129.6) confirmed in
   ViewMathTests.cs:45–54).
5. **Scope — PASS.** One coherent view-layer conversion (~12 Game files + 3 test
   updates); sprite production explicitly out (M3a-005 boundary respected); no hidden
   mega-features; lane is `full`, appropriate for the size.
6. **Determinism — PASS.** View-only; no new RNG or streams introduced; interpolation
   uses the deterministic fixed-delta `TickClock.Dt`; sim contracts untouched.

### Decision defensibility (ARCH §10 Q1/Q2)

- **D1 (64 px tiles kept):** adopts ARCH §10 Q1's own suggestion; preserves the M0-003
  interpolation pin and M1-004 96×96 sprite-cell convention. Defensible.
- **D2 (ortho Camera3D, 60° pitch / 0° yaw, deferred fit):** matches §10 Q1 example and
  §4.1 "angled orthographic-ish"; deferred fit follows the M0-003 bug-3 pattern
  (viewport zero in `_Ready` — verified in knowledge entry and Boot.cs:119–120).
  Risk 2 geometry checks out: 24×16 × 64 px = 1536 × 1024 px; at 60° pitch the
  projected height ≈ 1024·cos60° = 512 px (+ sprite overhang) vs 1152×648 viewport —
  width is the constraining axis; plan correctly requires fitting both axes + resize.
- **D3 (YBillboard Sprite3D, 96×96 bottom-center, 1 unit = 1 px):** one of §10 Q2's
  three options and §4.1's first-listed ("billboard sprites or 3D cutouts"); production
  sprites verified present for all 5 current entities (bulb_s0/stalk_s0/maw_s0,
  cinderling/husk); missing-coverage placeholder path keeps M3a-005 clean. Defensible.
- **D4 (forward_plus):** §4.1's GPUParticles/decals imply forward+; headless CI uses a
  dummy rasterizer so renderer method should be CI-neutral (ci.yml godot-boot verified:
  ubuntu-latest, 15 s boot / 60 s scripted-loop wall-clock caps, `SCRIPT ERROR` grep,
  required log lines — all as the brief claims). Risk 1 + fallback-to-mobile recorded.
  Defensible with the stated confirmation gate.

### Draft-AC coverage (story.md → story-plan.md)

All 8 draft ACs are covered: decision recorded → AC 1; renderer switch + Node3D root →
ACs 2/3; Camera3D framing 24×16 + zoom-hack removal → AC 3; MultiMesh tiles +
GridFeatureLayout preserved → AC 4; billboard entities + ViewSync/ViewPool preserved →
AC 5; ViewMath mapping + exact picking → AC 6; headless smoke + CI green → AC 8;
screenshot evidence → AC 9. ACs 7 (HUD/DreamModal layering) and 10 (no regressions)
are additive and sound. Constraints honored: pure-core testable math (Risk 3, test
strategy), scripted-loop gate (AC 8, M3a-001 knowledge), M3a-005 boundary (AC 5 +
scope Out). Dependencies verified: M1-004 `state: done` ✓, M3a-001/M3a-002 `done` ✓,
M3a-005 `depends-on: [M3a-003-25d-view-conversion]` ✓.

## Notes for implementer

1. **Provenance reconciled:** this dispatch's story.md sha256-first-8 `04c62166` matches
   the value recomputed at step 1; the stale step-1 dispatch value `414ef2a9` is
   superseded. No action needed.
2. **Second renderer key:** `project.godot` also carries
   `renderer/rendering_method.mobile="gl_compatibility"` (line 26). D4 is scoped to
   desktop; either switch the mobile key too or record the deliberate choice in the AC 1
   knowledge entry so the decision record is complete.
3. **Interpolation re-pin:** the 2D pin is tile [12,1]→[12,2], t=0.525 → (800, 129.6) px
   (ViewMathTests.cs:45–54). Under the 3D XZ mapping this becomes
   TileCenter (800, 0, 96) + dir·t·64 → (800, 0, 129.6)-style; keep the formula
   `TileCenter + dir × clamp(Progress + speed·Dt·Alpha, 0, 1)`, recompute the expected
   value, don't delete the pin (worklog gotcha 4).
4. **Ortho fit:** pin the fit math in pure ViewMath tests (both axes + resize); width
   1536 px > 1152 viewport is the binding constraint at 60° pitch.
5. **forward_plus headless neutrality** must be confirmed by the local headless +
   scripted-loop gates before merge (Risk 1); fallback = `mobile` with D4 amended in the
   decision record.
6. **GUI screenshot run (AC 9):** follow the stale-assembly checklist (SyncData →
   dotnet build → restart/reload editor → run); diff `Boot.tscn` against git after any
   editor save (M0-003 bug 2); AC 1 knowledge entry lands at story completion (steps
   5/7), not during implementation.
7. `HudSnapshotTests.cs` exists but isn't named in the plan's keep-green list — include
   it in the "must stay green" set.

VERDICT: APPROVED — PROGRESS/stories/M3a-003-25d-view-conversion/story-evaluation.md