---
story-key: M3-003-runstate-snapshot-restore
step: 4
subject: PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-plan.md
subject-revision: 8e50fbf + 6ef27e7a
evaluated-at: 2026-12-23 17:10
---

# Implementation Plan Evaluation: M3-003-runstate-snapshot-restore

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 8 story-plan ACs map to named tests in the plan's
   criterion→test table: AC 1 → Cycle 6
   (`Restore_MutatesEveryField_RestoresEveryField`); AC 2 → Cycles 5/7
   (`Serialize_Deserialize_Reserialize_ByteIdentical`,
   `BogusSchemaVersion_ThrowsLoudly`); AC 3 → Cycles 1/2
   (`RngState_ExportImport_RoundTrips`, `RngStreams_SameSeed_SameDerivation`,
   `Streams_NextDrawIdentical_AfterRestore` — all five streams + main);
   AC 4 → Cycle 5 (`Hash_RoundTripEqual_SingleFieldMutationDifferent`);
   AC 5 → Cycle 8 (`Determinism_Wave11Checkpoint_RestoreBitIdentical`);
   AC 6 → Cycle 9 (`MidCombatRestore_ProjectilesInFlight_DualRunIdentical`);
   AC 7 → Cycle 10 (`Api_CallableWithoutInternals` incl. post-restore
   `Sap.Grant(20)` mercy pattern); AC 8 → Cycle 10
   (`CheckpointApi_HasNoGodotTypes` + existing build/guard legs). None dropped.

2. **TDD ordering — PASS.** Every cycle states the failing test before the
   minimal implementation and names the exact verify commands; existing tests
   are only extended additively (RngTests/ArchitectureTests/DeterminismTests),
   so the suite stays green between cycles. Cycles 8/9 are integration pins
   whose implementation is expected to be complete from Cycles 5–6 — the
   documented "shape-by-construction passes immediately" deviation pattern
   (M1-003 knowledge entry); the tests still lead.

3. **Realism — PASS.** Every referenced existing file/fixture verified against
   source: `RunState` has exactly 17 public properties (counted,
   Core/RunState.cs); `Rng` private `_s0.._s3` + SplitMix64 constants
   (Core/Rng.cs); `Sim` private `_clock`/`_rng`/`_nextEnemyId`/
   `_nextProjectileId`/`_trickleAccum`/`_guardDripThisWave`/`_projectilePool`,
   `State { get; set; }`, public `Tick`/`Rng`, `Sim(int seed, MapGrid? grid = null)`
   ctor (Cycle 2 wiring seam exists); `TickClock` `Tick`/`Alpha` private-set +
   `_accumulator` (SetTick seam needed, Cycle 3 correct); `SpawnQueue.ReleaseDue`
   pops `DueTick <= tick`, `_pending` mutated only in ctor/ReleaseDue;
   `WaveScript.TryGetActive` exists; `MapGrid` get-only `bool[,] Blocked`;
   `Run(int seed, string? dataRoot = null)` with repo-root walk
   (`Restore(json)` without dataRoot — Cycle 10 claim verified);
   tests: `CombatTests.MakeDeterminismRun` (line 563: seed-param Run,
   `Phase = Combat` directly, `PlantThornBulb` [12,7], wave-1 dues live),
   `PlantThornBulb`/`AdvanceTicks`/`AdvanceUntilProjectile` (private → plan's
   "local copies" correct), pool-reuse Id-1 pin (lines 331/556);
   `DeterminismTests.DriveToPark` + park pins 309/738/1328/2068 (line 158) +
   heal-SapLevel-to-100-on-arm-≥5 harness (lines 55–64); `RngTests` and
   `ArchitectureTests.SimProject_HasZeroGodotReferences` exist. New files
   (`Core/RngStreams.cs`, `RunCheckpoint.cs`, `CheckpointTests.cs`) clearly
   new. Verify commands are exactly `dotnet build BLOOMFALL.sln` /
   `dotnet test tests/Bloomfall.Sim.Tests` per AGENTS.md.

4. **Boundaries — PASS.** `RunCheckpoint.cs` next to `Run.cs` in
   `Bloomfall.Sim` (net8.0, zero Godot) — ARCHITECTURE §2 verified: the
   `Persistence/` folder (SaveSystem.cs, GroveSave.cs) is Game-side only, so
   the plan's "no Sim-side Persistence/" claim is correct. SHA-256 via
   `System.Security.Cryptography` is BCL — no Godot, no transcendentals
   (ArchitectureTests guards unaffected). No data/ changes, no new game
   numbers; the +20 Sap mercy value stays M6-002's (post-restore wallet
   mutation, exactly AC 7's requirement). Test-harness constants (SapLevel=100
   heal, park pins) follow existing M3-002 test precedent — fixtures, not
   game numbers.

5. **Determinism — PASS.** Named streams derived from the run seed via a
   SplitMix64 chain with the same constants as `Rng` (verified in Core/Rng.cs);
   §3.14's five names (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`,
   `contagion`) adopted verbatim (ARCHITECTURE line 218); derivation invention
   is disclosed (Risk 6) and pinned in a Cycle 2 test. No unseeded
   `System.Random`. `RunState` stays a live serializable POCO (17 props,
   entities JSON-proven by DeterminismTests/CombatTests). Restore = fresh
   `Run(envelope.Seed, dataRoot)`; `TickClock.SetTick` resets accumulator/Alpha
   so both runs advance identically. SpawnQueue derive-not-snapshot verified
   exact: `ReleaseDue(elapsed)` semantics + ctor-only `_pending` mutation +
   byte-identical data-rebuilt script on a fresh Run; the pinned
   `Tick >= WaveActiveSinceTick + 1` capture convention matches the original's
   release semantics (Ready anchors `WaveActiveSinceTick = Tick` at arm; the
   first Step after arm has elapsed ≥ 1 — due-0 releases on the first tick
   after arm, M0-002 convention confirmed in RunState.cs comment and Run.cs
   line 167).

6. **Size — PASS.** 10 cycles, one coherent change (envelope + capture/restore
   API + hash + seams + tests), one PR on `sdlc/M3-003-runstate-snapshot-restore`.

## Pinned-decision verification (all confirmed against source/data)

1. **17 properties** — counted in Core/RunState.cs; matches the plan's list.
2. **DreamEvents OUT of v1** — repo grep: only declaration (Sim.cs line 44)
   and append (line 836); no sim rule reads it (only WaveDirectorTests reads).
   Dream waves are 2/6/10 only (data `dream: true`; wave 11 explicitly
   unflagged per data comment + CONSISTENCY_AUDIT note), so no dream wave can
   fire after wave 11. Omission is unobservable in sim state/hash. Sound.
3. **SpawnQueue DERIVE** — verified above (Checklist 5).
4. **Wave 11 scripted; "armed = queue idle" FALSE** — data/waves/heartwood.json
   scripts all 12 waves; wave 11 composition matches the plan exactly:
   husk×10 vent_north dues 0–270, cinderling×8 vent_east from 300,
   ash_moth×5 vent_north from 540, corruptor×2 vent_east from 690. Run.cs
   (lines 86–87/99), Sim.cs (line 810) and WaveScript.cs ("waves 1–4")
   "sap-only 5–11" comments are indeed stale; the sap-only completion branch
   (Sim.cs lines 847–864) is dead code on golden data. Capture-at-armed+1-tick
   is the right convention.
5. **Restore = fresh Run** — ctor signature verified; rebuilds Script/Director/
   catalogs/configs/FlowField from data deterministically.
6. **Grid bitmap + map id** — `Blocked` allocated only in the MapGrid ctor;
   only FlowField reads it (grep) — no runtime mutation; `id: "heartwood"`
   present in data/maps/heartwood.json. Option (a) holds with the plan's
   fail-loud restore assertion.
7. **Sim transient state in envelope** — all private fields exist
   (`_nextEnemyId`/`_nextProjectileId`/`_trickleAccum`/`_guardDripThisWave`/
   `_projectilePool`); guard-drip comment "survives checkpoints from M3-003"
   confirmed (Sim.cs lines 58–60); pool Id-continuity pin confirmed
   (CombatTests lines 331/556: pooled reuse keeps Id 1, never allocates Id 2).
8. **Named streams now, unused** — WaveDirector holds the single Rng with zero
   draws (WaveDirector.cs lines 10–12 confirmed); capturing main + five streams
   from day one is the right seam.
9. **SHA-256 hash** — BCL; ArchitectureTests' unseeded-Random and
   transcendental guards stay green (no `Math.*` transcendentals introduced).
10. **Seams** — TickClock private setters (SetTick needed), `Sim.State` setter,
    public `Rng` accessor: all verified.

## Cycle-8 arithmetic verification

- Wave-11 leak drain = 10×6 (husk) + 8×2 (cinderling) + 5×3 (ash_moth) +
  2×3 (corruptor) = 60+16+15+6 = **97** ✓ (data/enemies.json leak_damage);
  heal-to-100 leaves SapLevel 3 > 0, no Defeat in the K=300 window ✓.
- No park inside the K=300 window: wave-11 queues exhaust only after the last
  release at elapsed 720 (corruptor dues 690/720), and completion additionally
  requires zero enemies → earliest park ≫ elapsed 301 ✓.
- Wave 4's corruptor rot trail (released elapsed 241–301 under the wave-4 arm)
  is in `RotTiles` at capture and ages identically on both runs ✓.
- **Correction (non-blocking):** the plan's "verified leak drain ≤ 66/wave" for
  waves 5–10 is wrong — wave 9 drains 12×2 + 6×6 + 4×3 = **72** (the M3-002
  DeterminismTests header itself says "drain (38–97/wave)"). The drive remains
  sound because the heal-to-100-per-arm makes the binding constraint
  drain < 100 (max 72 for waves 5–10); implement against the heal, not the 66.

## Notes for implementer

1. Cycle 8: use per-wave drains 38/60/44/42/72/62 for waves 5–10 (heal to 100
   on each arm ≥ 5 keeps SapLevel ≥ 28 throughout); the plan's "≤ 66" note is
   stale arithmetic — don't encode 66 as an assertion bound.
2. Cycle 9: `MakeDeterminismRun` exists verbatim (CombatTests line 563) — reuse
   its shape; `AdvanceTicks`/`AdvanceUntilProjectile` are private, so the
   plan's local-copy approach is required (correct as written).
3. Stale "sap-only waves 5–11" comments (Run.cs/Sim.cs/WaveScript.cs) are
   correctly deferred out of scope; behavior on golden data is already right.
4. Envelope `rng` section captures main + five named streams — AC 3 requires
   the five; main is additive and pinned by decision 8. Keep the six-state
   assertion in Cycle 6 (`all six RNG states`).

VERDICT: APPROVED — PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-plan-evaluation.md