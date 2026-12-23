story-key: M3-003-runstate-snapshot-restore
step: 5
subject: PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-plan.md + PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-plan-evaluation.md
subject-revision: 8e50fbf + 6ef27e7a + 3d04305b
produced-at: 2026-12-23T16:11:47Z

# M3-003 Implementation Report — RunState snapshot/restore (step 5, TDD)

Branch: `sdlc/M3-003-runstate-snapshot-restore` (from main @ 4a93423).
Commits: `214f529` (steps 1–4 artifacts: impl-plan + approved evaluation + pipeline.json),
`bb10b12633b8308756ec3b2d51bb22b56f623876` (implementation + tests + worklog).
This report committed in a follow-up `chore(progress)` commit.

## What was built

Full RunState snapshot/restore per impl-plan.md (10 cycles, strict red→green):

- **`src/Bloomfall.Sim/Core/Rng.cs`** — `GetState()`/`SetState(s0..s3)`: full
  xoshiro256** state export/import (checkpoint RNG-position identity, AC 3).
- **`src/Bloomfall.Sim/Core/RngStreams.cs`** (new) — the five ARCHITECTURE §3.14
  named streams (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`,
  `contagion`), derived from the run seed via a SplitMix64 chain (same constants
  as Rng). Wired on Sim from day one, unused until M3-004+ (pinned decision 8).
- **`src/Bloomfall.Sim/Core/Sim.cs`** — `Streams` property; transient-state
  exposure (`NextEnemyId`, `NextProjectileId`, `TrickleAccum`,
  `GuardDripThisWave`, `ProjectilePoolIds`) and the rehydration seam
  `ApplyTransientState(tick, nextEnemyId, nextProjectileId, trickleAccum,
  guardDripThisWave, projectilePoolIds)` (pinned decisions 7/10).
- **`src/Bloomfall.Sim/Core/TickClock.cs`** — `SetTick(long)`: tick set with
  accumulator/Alpha reset to 0 (pinned decision 10).
- **`src/Bloomfall.Sim/Run.cs`** — `Seed` and `DataDir` exposed for envelope
  capture/restore.
- **`src/Bloomfall.Sim/RunCheckpoint.cs`** (new, beside Run.cs per plan) —
  `CheckpointEnvelope` v1 POCO (schema_version, seed, tick, map {map_id,
  blocked_base64}, run_state [all 17 props], sim {next_enemy_id,
  next_projectile_id, trickle_accum, guard_drip_this_wave, projectile_pool_ids},
  rng {main + five named streams, 4 ulong words each}); `RunCheckpoint` static
  API: `CurrentSchemaVersion = 1`, `Capture`, `CaptureJson`, `Restore(string)`/
  `Restore(CheckpointEnvelope)`, `Hash` (SHA-256 hex over canonical JSON).
  Restore = fresh `new Run(seed, dataRoot)` (pinned decision 5), wholesale
  RunState swap, transient rehydration, six RNG imports, grid rebuild + loud
  bitmap/map-id verify (pinned decision 6), spawn-queue derive-not-snapshot
  (`ReleaseDue(Tick − WaveActiveSinceTick)`, pinned decision 3) with the
  `Tick >= WaveActiveSinceTick + 1` capture convention enforced by a loud
  debug assert. DreamEvents deliberately OUT of v1 (pinned decision 2).

## Red → green evidence (per cycle)

| Cycle | Test (red first) | Red evidence | Green |
|---|---|---|---|
| 1 | `RngTests.RngState_ExportImport_RoundTrips` | CS1061 `'Rng' does not contain a definition for 'GetState'` | 5/5 Rng tests pass |
| 2 | `RngStreams_SameSeed_SameDerivation`, `RngStreams_ExposesFiveNamedStreams` | CS0246 `'RngStreams' could not be found` | full suite 229 pass |
| 3 | `CheckpointTests.TickClock_SetTick_ResumesCounting` | CS1061 `'TickClock' does not contain ... 'SetTick'` | 1/1 pass |
| 4 | `CheckpointTests.SimTransientState_SetGet_RoundTrips` | CS1061 `'Sim' does not contain ... 'ApplyTransientState'/'NextEnemyId'/...` | full suite 231 pass |
| 5 | `CheckpointTests.Capture_ProducesVersionedEnvelope`, `Hash_RoundTripEqual_SingleFieldMutationDifferent` | CS0117 `Convert.ToHexStringLower` (net8.0 — fixed to ToHexString().ToLowerInvariant()) | full suite 233 pass |
| 6 | `Restore_MutatesEveryField_RestoresEveryField`, `Streams_NextDrawIdentical_AfterRestore` | Debug.Assert capture-convention violation at tick 0 (fixed: +1 tick); PendingCount compare moved to capture time (wave completes during mutation ticks) | 2/2 pass; suite 235 |
| 7 | `Serialize_Deserialize_Reserialize_ByteIdentical`, `BogusSchemaVersion_ThrowsLoudly` | (cycle-5 implementation already satisfied; gates verified) | 2/2 pass |
| 8 | `DeterminismTests.Determinism_Wave11Checkpoint_RestoreBitIdentical` | wave 9 at 5000-tick cap (fixed: cap 12000 — waves 7–11 need more ticks) | 1/1 pass |
| 9 | `CheckpointTests.MidCombatRestore_ProjectilesInFlight_DualRunIdentical` | (green first run — cycle 5–6 implementation complete) | 1/1 pass |
| 10 | `ArchitectureTests.CheckpointApi_HasNoGodotTypes`, `CheckpointTests.Api_CallableWithoutInternals` | empty Restore-overload reflection filter (fixed: `[var first, ..]` pattern) | 2/2 pass |

Cycle 8 harness (per evaluator correction): leak-only drive waves 1–4 with
park pins 309/738/1328/2068 via the auto-Ready loop, `SapLevel = 100` heal on
every arm ≥ 5 (per-wave drains 38/60/44/42/72/62 < 100), capture at wave-11
armed + 1 tick (due-0 husk squad released), restore re-captures
byte-identical, then K=300 ticks with tick-by-tick hash equality (wave-11 leak
drain 97 → SapLevel 3 > 0 in window; no park — spawn dues run to 720).

## Files changed

- `src/Bloomfall.Sim/Core/Rng.cs`, `Core/RngStreams.cs` (new), `Core/Sim.cs`,
  `Core/TickClock.cs`, `Run.cs`, `RunCheckpoint.cs` (new)
- `tests/Bloomfall.Sim.Tests/RngTests.cs`, `DeterminismTests.cs`,
  `ArchitectureTests.cs`, `CheckpointTests.cs` (new)
- `PROGRESS/stories/M3-003-runstate-snapshot-restore/worklog.md` (+ this report)

## Verification (final)

- `dotnet run --project tools/SyncData` — synced.
- `dotnet build BLOOMFALL.sln` — 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — **241 passed** (226 baseline + 15 new), 0 failed.
- `dotnet test tests/Bloomfall.Game.Tests` — **34 passed**, 0 failed.
- `dotnet test tests/Bloomfall.Tool.Tests` — **57 passed**, 0 failed.
- Headless Godot smoke (`--headless`, 8 s, killed): exit 143 (SIGTERM from the
  harness kill — no crash), 0 `SCRIPT ERROR`, `Bloomfall sim tick` ×5 in log.

## Notes for step 6/7

- `RunCheckpoint.Restore` takes an optional `dataRoot`; tests pass the repo-root
  `data/` via the Run walk, Godot callers would pass `res://res/data`.
- M6-002 usage pattern is documented on `RunCheckpoint` (capture at Soloist
  loss → restore → `Sap.Grant(20)` post-restore mutation); wave 11 is already
  armed in the restored run, no Ready needed.
- No `data/` changes in this story — no SyncData dependency for export builds
  beyond the already-run sync.