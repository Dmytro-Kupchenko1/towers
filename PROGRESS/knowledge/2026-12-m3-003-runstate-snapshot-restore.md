# 2026-12 — M3-003-runstate-snapshot-restore: RunState snapshot/restore + checkpoint API

Story: M3-003-runstate-snapshot-restore (full lane, daytime, PR #15, merged 2026-12-23).

Learnings:

1. **Checkpoint format is fixed:** versioned JSON `CheckpointEnvelope` v1 per
   ARCHITECTURE §5 — schema/seed/tick/map bitmap/all 17 RunState properties/Sim
   transient state/six RNG positions (main + the five §3.14 named streams).
   Schema-version mismatch throws loudly; canonical JSON gives a byte-identical
   fixed point and a SHA-256 state hash. M6-002 mercy refight consumes
   `RunCheckpoint` (next to `Run.cs` — ARCHITECTURE §2 has no Sim-side
   Persistence folder); +20 Sap mercy bonus is a post-restore wallet mutation.
2. **Rng now has state export/import and named streams** (`Core/RngStreams.cs`:
   drops, wild-graft, rot-feed, nightmare-target, contagion; SplitMix64
   derivation). Stream positions are captured from day one even when unused, so
   checkpoints are complete. Next-draw identity after restore is the contract.
3. **SpawnQueue is derive-not-snapshot:** re-derive from the data-rebuilt wave
   script with `DueTick ≤ Tick − WaveActiveSinceTick`; capture convention is
   `Tick ≥ WaveActiveSinceTick + 1` (elapsed-0 boundary) with a loud debug
   assert. Wave 11 IS scripted (4 vent groups) — "queue idle at armed" is false;
   the M3-003 harness captures at armed+1 tick.
4. **Sim transient state joins the envelope:** Tick, `_nextEnemyId`,
   `_nextProjectileId`, `_trickleAccum`, `_guardDripThisWave`, projectile pool
   ids (pool-id continuity is observable via CombatTests' pool-reuse pin).
   `Sim.DreamEvents` is explicitly OUT of the v1 envelope (append-only
   transient, never read by sim rules).
5. **Leak-only drive pins:** waves 1–10 driven leak-only with heal-to-100-per-arm;
   wave 9 drains 72 sap (not ≤66 as an early plan comment claimed) — the binding
   constraint is < 100 per wave. Wave-11 bit-identical restore verified with
   K=300 tick-by-tick hash equality; mid-combat restore verified with a projectile
   in flight + marching enemies over a 60-tick dual run.
6. **Gotcha:** `dotnet test --filter FullyQualifiedName~Rng` over-matches
   `CombatTests.CombatPath_DrawsNoRng` (7 vs 6 tests) — QA test filters need
   exact names, not substring tags.
7. **Pipeline note:** a step-3 subagent timed out with zero artifacts written;
   re-dispatch with the worklog resume header worked cleanly (loops: 1).

systems: sim/core, sim/waves, sim/combat, sim/economy, persistence