---
story-key: VIS-004-juice-pass
step: 6b
subject: PROGRESS/stories/VIS-004-juice-pass/test-plan.md + PROGRESS/stories/VIS-004-juice-pass/impl-report.md
subject-revision: 897733a + 636f0269 + ab842af0
produced-at: 2026-12-26 13:32
---

# Manual QA Report: VIS-004-juice-pass

## Verdict: PASS

All 11 test cases pass. No bugs filed.

## Environment

- Branch `sdlc/VIS-004-juice-pass` @ `897733a`, implementation work UNCOMMITTED in the
  working tree (verified as-is; QA did not commit, stash, or fix).
- Godot `4.8.stable.mono.official.6b1d9928d` (`/Applications/Godot_mono.app/Contents/MacOS/Godot`).
- Seed **1234** fixed (`Boot.cs:82–83`, no CLI override) — every headless and GUI run.
- Stale-assembly checklist run before all Godot runs: `dotnet run --project tools/SyncData`
  (synced; no content change this story) → `dotnet build BLOOMFALL.sln` (0 warnings,
  0 errors) → `dotnet build src/Bloomfall.Game` (Debug, 0/0). CLI launches loaded the
  freshly built assembly (no editor open).
- Evidence dir: `PROGRESS/shared/VIS-004/evidence/` (AC-9 path per test plan).

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 8 | headless | PASS | evidence/TC-01.log — build 0 errors/0 warnings; Sim.Tests 309/309 ✓; Game.Tests 170/170 ✓ (baseline 151 + 19 new) |
| TC-02 | AC 8 | headless | PASS | evidence/TC-02.log — exit 143 (SIGTERM kill after 7 s, expected); `Bloomfall boot — run seeded` ✓; `Bloomfall sim tick — tick=` through 300 ✓; SCRIPT ERROR/Invalid set index/null instance/Cannot instantiate grep = 0 ✓ |
| TC-03 | AC 1 | headless | PASS | evidence/TC-03.log — JuiceMathTests 5/5 exit 0 (PhaseSeed_DiffersPerEntity_IsStable, BreatheScale_StaysWithinAmplitude_IsPeriodic_PhaseOffset); JuiceWiringTests 13/13 exit 0 (Boot_AnimClock_AdvancesOnlyInCombatPhase = Tending-freeze pin, ViewSyncNode_AppliesBreathingToSpriteChildren_BottomEdgePinned, SyncViews_TakesAnimTime) |
| TC-04 | AC 2 | headless + gui | PASS | evidence/TC-04.log (both filters exit 0; detailed run names PopScale_OverShootsThenSettlesExactlyToOne + OrganismViewNode_GrowthStageSetter_StartsPopTween green) + TC-04.pop-t1.png / TC-04.pop-t6.png (exist, >10 KB, shasums differ) |
| TC-05 | AC 3 | headless + gui | PASS | evidence/TC-05.log — JuicePoolSteadyTests 1/1 (MorphCycle_TotalCreatedStaysFlat) + JuiceWiringTests 13/13 (ViewSyncNode_ReleasedEnemiesBecomeMorphGhosts_PileTileGrowsIn_LeakFallsBackToFade, CorpsePileViewNode_MoundIsStack_NotSingleFlatQuad) exit 0 + TC-05.death-morph.png (exists, >10 KB, shasum differs from TC-04 t1 frame) |
| TC-06 | AC 4 | headless + gui | PASS | evidence/TC-06.log — JuiceWiringTests 13/13 (TracerStretchedQuad_NotEightPxDot, FlashesTargetEnemy_OrRidesMorphGhost, VentEmberParticles_AtBothVents, SporeDrift_AmbientParticles) + JuiceMathTests 5/5 (Tracer_LengthClamped_YawAligned_ZeroAndUnitCases) exit 0; TC-10.log contains BOTH `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` AND `Bloomfall juice QA — embers at vents, spores drifting`; TC-06.vents.png exists >10 KB |
| TC-07 | AC 5 | headless + gui | PASS | evidence/TC-07.log — EnemyViewNode_Soloist_CarriesGrayOrganOverlay_PlaceholderPinned green (13/13 wiring, exit 0) + TC-07.soloist.png (exists >10 KB, shasum differs from baseline frame) |
| TC-08 | AC 6 | headless | PASS | evidence/TC-08.log — JuiceMathTests 5/5 exit 0; `grep -q "using Godot" src/Bloomfall.Game/View/JuiceMath.cs` exit **1** (absent — zero-Godot guard) |
| TC-09 | AC 7 | headless | PASS | evidence/TC-09.log — JuicePoolSteadyTests 1/1 exit 0 (MorphCycle_TotalCreatedStaysFlat); TC-01's 170/170 confirms existing ViewPool/ViewSyncEntity tests green |
| TC-10 | AC 9 | gui + headless backing | PASS | evidence/TC-10.log + 6 PNGs: breathe-offset-1/2.png (shasums differ ✓), stage-pop.png, death-morph.png, soloist-overlay.png, vents-embers-spores.png — all exist, all >10 KB (Retina full-screen grabs, ~6.6–8.1 MB); log has both sprite-QA lines + juice marker, 0 SCRIPT ERROR. Headless backing: TC-02/TC-03/TC-05 green |
| TC-11 | AC 8 (regression) | headless | PASS | evidence/TC-11.log — SpriteQaHookTests 3/3 exit 0; ViewNodeBindingTests 9/9 exit 0 (pile members formula + projectile node base bindings unchanged) |

## GUI run details (TC-04/05/06/07/10 frames)

Three GUI runs of `Godot . -- --sprite-qa` (seed 1234, `caffeinate -dims` wrapped):

- **Run 1** (grabs at t≈1/2/3/6/26/60 s): captured the desktop, not the game — the Godot
  window was not frontmost (Chrome/VirtualBox focus drift, the m1-004 lesson); t1/t2 were
  byte-identical (window not yet drawn). Discarded as evidence.
- **Run 2** (t≈5/6.5/10/60/110 s): frontmost asserted via `osascript` System Events before
  each grab; game window captured (grid + sprites visible). t110 lost focus to the editor.
- **Run 3** (t≈4/5.5/12/62/95/120 s, persistent frontmost loop): all six grabs show the
  Bloomfall window with the playfield; enemy positions advance between frames. Final
  evidence mapping: breathe-offset-1 ← t4, breathe-offset-2 ← t5.5, stage-pop ← t12,
  death-morph ← t62, vents-embers-spores ← t12, soloist-overlay ← run-2 t10.

Frame-diff mechanical criterion met everywhere required: breathe pair shasums differ
(`a5945c59…` vs `1a202bab…`); death-morph shasum differs from the TC-04 t1 frame.

## Bugs found

None.

## Deviations

1. **GUI focus drift (run 1):** first capture session grabbed the desktop (window not
   frontmost, t1/t2 byte-identical). Re-ran with `osascript` frontmost assertion
   (run 3: persistent loop). Mechanical criteria re-verified on run-3 frames.
2. **No mid-pop GUI frame:** `PopDurationSeconds = 0.25` is shorter than the GUI window's
   draw latency (~3 s), so the overshoot can never appear in a `screencapture` grab.
   `stage-pop.png` / `TC-04.pop-t*.png` are settled/post-pop frames; AC 2's tween is
   carried mechanically by `PopScale_OverShootsThenSettlesExactlyToOne` +
   `OrganismViewNode_GrowthStageSetter_StartsPopTween` (both green, named in TC-04.log).
3. **Death-morph is frame-inferred:** kills are not logged (plan gap 3). The t62 grab shows
   the game window mid-run with marching enemies; the morph/leak/pool mechanics are proven
   deterministically headlessly by JuicePoolSteadyTests 1/1 + the morph-ghost/leak-fade and
   mound-stack wiring pins. No kill landed within a verifiable window, so the 120 s
   extension was exercised via run-3 t95/t120 grabs (also window-visible).
4. **Tending freeze** is observable only via the `Boot_AnimClock_AdvancesOnlyInCombatPhase`
   source pin (plan gap 4 — particles animate in all phases, frame diffs cannot isolate it).
5. **BACKLOG-005 absent** (`--qa-script`/`--qa-screenshot`/state dump do not exist):
   evidence rides the real `--sprite-qa` hook + `screencapture -x` exactly as the plan
   specifies; gap flagged, not silently dropped.

## Coverage map confirmation

All 9 ACs covered: AC 1 → TC-03/TC-10; AC 2 → TC-04; AC 3 → TC-05; AC 4 → TC-06;
AC 5 → TC-07; AC 6 → TC-08; AC 7 → TC-09/TC-05; AC 8 → TC-01/TC-02/TC-11;
AC 9 → TC-10 (all three required items captured to `PROGRESS/shared/VIS-004/evidence/`).