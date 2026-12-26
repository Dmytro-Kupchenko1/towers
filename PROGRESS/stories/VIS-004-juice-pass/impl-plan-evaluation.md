---
story-key: VIS-004-juice-pass
step: 4
subject: PROGRESS/stories/VIS-004-juice-pass/impl-plan.md
subject-revision: 897733a + 0b8e35dd
evaluated-at: 2026-12-26 11:18
---

# Implementation Plan Evaluation: VIS-004-juice-pass

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 9 story-plan ACs map to ≥1 test cycle via the
   criterion→test table: AC 1 → Cycle 2 (3 tests incl. the Combat-gated anim
   clock pin); AC 2 → Cycle 3 (`PopScale` + setter pin); AC 3 → Cycle 4 (4 tests:
   morph ghost/leak fallback, 3-quad mound stack, pool flatness); AC 4 → Cycles
   5+6 (tracer/hit-flash pins, both-vent ember pins, spore drift pin, headless
   smoke proof point); AC 5 → Cycle 3 (`EnemyViewNode_Soloist_CarriesGrayOrgan
   Overlay_PlaceholderPinned` + step 6b `soloist-overlay.png` — the step-2
   evaluator's only note is explicitly addressed); AC 6 → Cycle 1 JuiceMathTests
   + `JuiceMath_HasZeroGodotDependencies` source pin; AC 7 →
   `JuicePoolSteadyTests.MorphCycle_TotalCreatedStaysFlat` + existing suites stay
   green; AC 8 → per-cycle build/test verification + unchanged boot-log pins;
   AC 9 → `SpriteQaHook_LogsJuiceMarkers` pins the grep-able markers + the step
   6b screenshot list (evidence capture is correctly not a test cycle). Every
   cycle test name is a concrete method name.

2. **TDD ordering — PASS.** Each cycle states the failing test(s) first, then the
   minimal implementation, then data changes (none — correct for a pure view
   pass), then a RED→GREEN verify step with a filtered test run followed by the
   full suite; the suite stays green between cycles (new tests are additive to
   the 129 baseline; existing pins — members formula, sprite-QA hook, boot log
   lines — are explicitly kept green).

3. **Realism — PASS.** All referenced files verified against source:
   `ViewSyncNode.cs` (four node classes at lines 230/276/357/402; `SyncViews(Run)`
   line 33; pile formula `MathF.Min(2f, 0.6f + 0.25f * Members)` line 390 with
   the existing `ViewNodeBindingTests.CorpsePileViewNode_Node3D_MembersScaled
   Placeholder` pin at line 112); `ViewSync.cs` (`TotalCreated` line 63;
   `CorpsePiles` dictionary line 74); `ViewSyncNode.ViewSyncCore` property
   (line 30) resolves the plan's `ViewSyncCore.TotalCreated` reference;
   `ViewMath.cs` (`TileFromWorld(Vector2)` line 98 — type-matches
   `EnemyView.RenderPosition` which is a `Vector2`, EnemyView.cs:22;
   `TileCenterWorld` line 81; `SpriteCellPx = 96`; `SpriteQuadOffset`);
   `ViewPool.cs` (`TotalCreated` line 23); `Boot.cs` (`_Process` line 358,
   `SyncViews` call line 411, boot log line 298, sim-tick line 409, `--sprite-qa`
   hook lines 317–355 seeding all 7 enemy types incl. soloist at the vents +
   bulb fed to s2); projectile loop locals `from/to/dir/dist/travelledPx`
   (ViewSyncNode.cs:138–144). New files (`View/JuiceMath.cs`, JuiceMathTests,
   JuiceWiringTests, JuicePoolSteadyTests) are clearly new and follow existing
   patterns (ViewNodeBindingTests/SpriteQaHookTests source-pin pattern;
   ViewSyncEntityTests headless-Run pattern). `res/sprites/frames/` verified to
   contain only bloom/bulb/maw/spire/stalk — no thorn art, so the gray placeholder
   quad (not a missing-texture Sprite3D) is correct. Vents (12,0)/(23,8) verified
   in `data/maps/heartwood.json`. Sim line cites verified: `Core/Sim.cs:951–954`
   (Advance Combat gate), `1108–1117` (leaks consumed without a pile),
   `1419–1423` (deaths → CorpsePiles/RecordCorpseDeath). Test commands match
   AGENTS.md (`dotnet build BLOOMFALL.sln`, both `dotnet test` suites, SyncData,
   headless Godot run).

4. **Boundaries — PASS.** Everything lands in `Bloomfall.Game` (net10.0 Godot
   project); `Bloomfall.Sim` is untouched (no new sim fields — stage via
   `GrowthStage`, death via view release, piles via `State.CorpsePiles`, vents via
   map data, all source-verified). `JuiceMath.cs` is zero-Godot-types, stricter
   than the ViewMath precedent, and pinned by `JuiceMath_HasZeroGodotDependencies`.
   No game numbers hardcoded: juice timings are presentation constants per the
   `TileSizePx = 64` precedent sanctioned in story-plan; vents read from
   `data/maps/heartwood.json` (read-only). View wiring follows the established
   Boot.cs/ViewSyncNode pattern (Boot is the view entrypoint; the Run.cs wiring
   convention applies to sim systems, none added here). No `PixelSize` mutation
   (M3a-003 loop-1 trap explicitly avoided); transparent-pass RenderPriority 10
   contract honored for the tracer (VIS-001 BUG-01/02 lesson).

5. **Determinism — PASS.** Phase seeds are integer mixes of tile coords / enemy
   Id — deterministic, no `System.Random`, no new RNG streams (none needed;
   presentation math only). The anim clock is a pure Combat-gated accumulator
   mirroring `Sim.Advance`'s verified gate → Tending freeze. `RunState` untouched
   and fully serializable; all juice state is view-side (wrapper ghost list,
   pooled view records). Float trig is view projection per the ViewMath precedent.

6. **Size — PASS.** One coherent change on `sdlc/VIS-004-juice-pass`: one new
   pure helper, thin wiring in two existing view files, three new test files
   (~17 tests on the 129 baseline), 6 cycles ≥ 4 → step 5 split mode; committable
   as one PR. Risks/fallbacks are concrete (GPUParticles headless proof with
   MultiMesh fallback + impl-report record per AC 4; sprite scale-vs-anchor;
   pop×breathe single composition point; bounded ghost pool; existing-pin
   compatibility; M6-001 hand-off comment; kill-vs-leak via `State.CorpsePiles`
   tile check; BACKLOG-005 gap flagged; stale-assembly checklist).

## Notes (non-blocking, for step 5)

1. Cycle 3 allows either "delta via the anim-time path" or a
   `SyncViews(run, animTime, delta)` param — pick one in implementation and keep
   the Cycle 2 signature pin consistent (plain float params, no alloc).
2. Game.Tests baseline 129 is confirmed by knowledge m3a-007 (120 → 129); the
   plan correctly mandates re-confirmation at step 5.
3. AC 4's GPUParticles-vs-MultiMesh record in impl-report is mandated by both the
   story plan and Cycle 6 — keep it.