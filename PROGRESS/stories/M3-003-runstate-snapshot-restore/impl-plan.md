---
story-key: M3-003-runstate-snapshot-restore
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: 8e50fbf + 80134c49 + 563538bd + 29c06a82
produced-at: 2026-12-23 16:32
---

# Implementation Plan: M3-003-runstate-snapshot-restore

Full `RunState` snapshot/restore: versioned JSON envelope (ARCHITECTURE §5),
named RNG streams (§3.14) with state export/import, deterministic state hash,
wave-11 bit-identical checkpoint, mid-combat restore with active projectiles,
public capture/restore API for M6-002. All work is sim-level
(`src/Bloomfall.Sim` + `tests/Bloomfall.Sim.Tests`); no Godot types, no data/
changes (no new game numbers — the +20 Sap mercy value is M6-002's).

## Pinned decisions (evaluator flags + plan Risks)

1. **RunState = 17 public properties** (evaluator note 1): Phase, Wave,
   WaveActiveSinceTick, LastRewardedWave, Sap, Compost, Fertility, SapLevel,
   Enemies, Organisms, Projectiles, CorpsePiles, RotTiles,
   FirstRotBloomFired, ToolCooldowns, CompostFedThisPhase, OverfeedTriggered
   (`Core/RunState.cs`, verified). AC 1's enumeration is authoritative; the
   plan's "16 fields" label is stale. Keep the live POCO shape — entities are
   already System.Text.Json-proven (DeterminismTests byte-compares serialized
   RunState; CombatTests `JsonSerializer.Deserialize<RunState>` round-trips it).
2. **`Sim.DreamEvents` is explicitly OUT of the v1 envelope** (evaluator note
   2): it is an append-only transient UI notification queue (waves 2/6/10),
   never read by any sim rule (grep-verified: only `Sim.cs` appends, line 836),
   and no dream wave can fire after wave 11 (waves 12+ are not dream waves), so
   a restored run diverging from the original's stale event list is unobservable
   in sim state or the hash. Document the decision in the envelope type's XML
   doc; the versioned envelope stays extensible for M3-005 dream-content state.
3. **SpawnQueue position: DERIVE, not snapshot** (plan Risk 2). Verified:
   `SpawnQueue.ReleaseDue(elapsed)` pops entries with `DueTick <= elapsed`
   where `elapsed = Tick - WaveActiveSinceTick`; nothing else mutates
   `_pending`, and a fresh `Run` rebuilds the byte-identical script from data.
   Restore derivation: for the armed wave's queues in the rebuilt Script, pop
   the leading entries with `DueTick <= Tick − WaveActiveSinceTick` from the
   fresh (fully-pending) queues. Exact, zero new snapshot fields, data-driven.
   **Boundary convention (pinned):** capture must land at
   `Tick >= WaveActiveSinceTick + 1` (≥ 1 combat tick since arm). At elapsed 0
   the formula would pop due-0 entries the original hasn't released yet
   (due-0 releases on the first tick after arm — M0-002 convention), causing an
   off-by-one spawn divergence. Both AC 5 and AC 6 captures satisfy this
   naturally (AC 5: step 1 tick after arming; AC 6: mid-combat is always
   elapsed ≥ 1). The derivation is unit-tested directly (Cycle 7).
4. **Wave 11 is scripted — "armed = queue idle" is FALSE** (evaluator note 5
   correction): M3-002's `data/waves/heartwood.json` scripts all 12 waves;
   wave 11 carries 4 vent groups (10 husk N dues 0–270, 8 cinderling E from
   300, 5 ash_moth N from 540, 2 corruptor E from 690). Sim.cs/Run.cs comments
   calling waves 5–11 "sap-only" are stale (the sap-only completion branch is
   dead code on golden data). AC 5 therefore captures at **wave 11 armed +
   exactly 1 tick stepped**: `Wave=11`, `Phase=Combat`, queues fully pending at
   arm, due-0 husk squad released on the first tick. Wave-11 drive: leak-only
   waves 1–4 (park pins 309/738/1328/2068), Ready chain for waves 5–10 with
   `SapLevel = 100` heal on every arm ≥ 5 (M3-002 DeterminismTests harness
   pattern; verified leak drain per wave ≤ 66 < 100 using data/enemies.json
   leak_damage), then Ready arms wave 11, step 1 tick, capture.
5. **Restore = fresh `Run`** (plan Risk 5, pinned): `RunCheckpoint.Restore`
   constructs `new Run(seed, dataRoot)` (seed carried in the envelope) and
   rehydrates it — avoids half-torn Director/flow-field caches. The fresh Run
   rebuilds Script/Director/SoftLockGuard/Seasons/catalogs/configs/FlowField
   deterministically from data; none of that needs snapshotting.
6. **Grid: Blocked bitmap + map id, rebuild via loader** (plan Risk 1 option
   (a), verified): `Blocked` is never mutated at runtime (grep-verified —
   only `FlowField` reads it). Envelope carries `map_id` ("heartwood", from
   data/maps/heartwood.json `id`) + base64 of the width×height 0/1 bitmap;
   restore rebuilds via the normal Run ctor and asserts bitmap equality,
   failing loudly on mismatch (future-proofs runtime-mutating maps).
7. **Sim-owned transient state joins the envelope** (extends plan Risk 2):
   besides `Tick` (AC 1), capture `_nextEnemyId`, `_nextProjectileId` (id
   counters — divergence would shift all subsequent enemy/projectile ids),
   `_trickleAccum` (fractional double; gates integer Sap grants),
   `_guardDripThisWave` (Sim.cs comment: "survives checkpoints from M3-003"),
   and the projectile free-list pool **as its list of ids** (M1-003 pins the
   pool out of RunState, but id-continuity of pooled instances is observable:
   CombatTests pins pool reuse keeps Id 1 instead of allocating Id 2 — an
   empty restored pool would diverge on the next fire). The pool instances are
   `Projectile { Id }` shells whose fields are overwritten at fire time.
8. **Named streams introduced now, unused** (plan Risk 3): new
   `Core/RngStreams.cs` holding the five §3.14 streams (`drops`,
   `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`), derived
   deterministically from the run seed (SplitMix64 chain — same constants as
   `Rng`), wired in the `Sim` constructor (new public `Sim.Streams`). The
   primary `Sim.Rng` (held by WaveDirector, zero draws today) is captured too,
   so every position is serialized from day one. Split derivation pinned in a
   test (same seed → identical stream states; different seed → different).
9. **State hash**: SHA-256 (hex) over the canonical envelope JSON produced by
   the one checkpoint serializer — single source of truth, fixed property order
   (class declaration order), entity lists in existing order, enums as ints,
   doubles via System.Text.Json round-trip formatting. `System.Security.
   Cryptography` is BCL — no Godot, no transcendentals (ArchitectureTests
   guards stay green).
10. **Restore seams**: `TickClock` gains `SetTick(long)` (Tick is
    `{ get; private set; }`; accumulator/Alpha reset to 0 — both runs then
    advance identically). `Sim` gains one transient-rehydration method
    (counters, trickle accum, guard drip, pool ids) + already-public `Rng` and
    new `RngStreams`. `RunState` is replaced wholesale on the restored Sim
    (`Sim.State` has a setter; CombatTests proves the deserialize pattern).

## Envelope shape (v1, ARCHITECTURE §5)

```json
{
  "schema_version": 1,
  "seed": 1234,
  "tick": 3227,
  "map": { "map_id": "heartwood", "blocked_base64": "AA==..." },
  "run_state": { /* all 17 RunState properties, existing list orders */ },
  "sim": {
    "next_enemy_id": 7, "next_projectile_id": 2,
    "trickle_accum": 0.5, "guard_drip_this_wave": 5,
    "projectile_pool_ids": [1]
  },
  "rng": {
    "main": [0, 0, 0, 0],
    "drops": [0, 0, 0, 0], "wild-graft": [0, 0, 0, 0],
    "rot-feed": [0, 0, 0, 0], "nightmare-target": [0, 0, 0, 0],
    "contagion": [0, 0, 0, 0]
  }
}
```

Unknown/unsupported `schema_version` fails loudly on Restore (Cycle 8).
DreamEvents deliberately absent (Pinned decision 2). SpawnQueue state absent
(derived, Pinned decision 3).

## API (AC 7, M6-002 contract)

`src/Bloomfall.Sim/RunCheckpoint.cs`, namespace `Bloomfall.Sim` (next to
`Run.cs`; ARCHITECTURE §2 has no Sim-side Persistence folder):

```csharp
public sealed class CheckpointEnvelope { /* sections above; POCO, public */ }

public static class RunCheckpoint
{
    public const int CurrentSchemaVersion = 1;
    public static CheckpointEnvelope Capture(Bloomfall.Sim.Run run);
    public static string CaptureJson(Bloomfall.Sim.Run run);   // canonical JSON
    public static Bloomfall.Sim.Run Restore(string json, string? dataRoot = null);
    public static Bloomfall.Sim.Run Restore(CheckpointEnvelope envelope, string? dataRoot = null);
    public static string Hash(string canonicalJson);           // SHA-256 hex
}
```

M6-002 usage pattern (documented, not implemented here):
`var json = RunCheckpoint.CaptureJson(losingRun);` on first Soloist loss;
later `var run = RunCheckpoint.Restore(json); run.Sim.State.Sap.Grant(20);`
(the +20 Sap mercy is a post-restore public-wallet mutation — exactly what AC 7
requires of the API shape). Wave 11 is already armed in the restored run; no
Ready needed.

## Criterion → test map

| AC | Tests (file — test name) |
|----|--------------------------|
| 1 full aggregate (17 props + tick + grid + RNG streams) | `CheckpointTests.Restore_MutatesEveryField_RestoresEveryField` (capture → mutate all 17 RunState props, Tick, id counters, trickle accum, guard drip, draw streams → restore → equality on every field incl. grid bitmap + map id) |
| 2 versioned JSON envelope | `CheckpointTests.Serialize_Deserialize_Reserialize_ByteIdentical`; `CheckpointTests.BogusSchemaVersion_ThrowsLoudly` |
| 3 RNG stream state, next-draw identity (5 streams) | `RngTests.RngState_ExportImport_RoundTrips`; `RngTests.RngStreams_SameSeed_SameDerivation`; `RngTests.Streams_NextDrawIdentical_AfterRestore` (capture after draws, restore, draw N=100 from each of the five streams + main on both — identical) |
| 4 deterministic state hash | `CheckpointTests.Hash_RoundTripEqual_SingleFieldMutationDifferent` (Sap +1) |
| 5 wave-11 bit-identical | `DeterminismTests.Determinism_Wave11Checkpoint_RestoreBitIdentical` (drive to wave 11 armed + 1 tick per Pinned decision 4; hash before save == after restore; tick-by-tick hash equality for K=300) |
| 6 mid-combat restore, active projectiles | `CheckpointTests.MidCombatRestore_ProjectilesInFlight_DualRunIdentical` (M1-003 fixture: Bulb+Thorn at [12,7], wave-1 dues live; capture with Projectile(s) in flight + enemies marching; field-by-field equality of projectile id/target/dmg/travelled/speed/origin and enemy id/hp/tile/progress; dual-run tick-by-tick hash equality K=300) |
| 7 M6-002-ready API | `CheckpointTests.Api_CallableWithoutInternals` (Capture/CaptureJson/Restore/Hash from a test; Restore(json) with no dataRoot uses repo-root walk like Run; post-restore `State.Sap.Grant(20)` works) |
| 8 no Godot types in serialized graph | `ArchitectureTests.CheckpointApi_HasNoGodotTypes` (reflection: RunCheckpoint public method signatures + CheckpointEnvelope section/field types resolve only to System.*/Bloomfall.Sim.*); existing `SimProject_HasZeroGodotReferences` + build stay green |

## TDD cycles

Each cycle: failing test first → minimal implementation → green
(`dotnet build BLOOMFALL.sln` + `dotnet test tests/Bloomfall.Sim.Tests`).
Existing suite stays green between cycles (no existing test is modified except
additive extensions to RngTests/ArchitectureTests/DeterminismTests).

### Cycle 1: Rng state export/import
- Failing test: `tests/Bloomfall.Sim.Tests/RngTests.cs` —
  `RngState_ExportImport_RoundTrips`: draw k=7 values, GetState, draw more,
  SetState(old), draws continue the k=7 sequence exactly (4 ulongs each).
- Minimal implementation: `src/Bloomfall.Sim/Core/Rng.cs` — add
  `GetState()`/`SetState(...)` exposing private `_s0.._s3` (tuple or 4
  out-params; implementer's choice, pinned by the test). No behavior change.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Rng"` —
  red → green.

### Cycle 2: Named-stream container + Sim wiring
- Failing tests: `RngTests.cs` —
  `RngStreams_SameSeed_SameDerivation` (two `RngStreams(1234)` produce
  identical per-stream initial states; seed 4321 differs) and
  `RngStreams_ExposesFiveNamedStreams` (keys exactly drops / wild-graft /
  rot-feed / nightmare-target / contagion).
- Minimal implementation: new `src/Bloomfall.Sim/Core/RngStreams.cs` —
  five `Rng` instances derived from the run seed via a SplitMix64 chain
  (same constants as Rng; stream seed i = i-th chain output cast unchecked to
  int). `Sim` constructor: `public RngStreams Streams { get; }` wired from the
  same seed (Sim.cs). No draws anywhere yet (streams start unused — Risk 3).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests` — red → green, full suite.

### Cycle 3: TickClock rehydration seam
- Failing test: `CheckpointTests.cs` (new file) —
  `TickClock_SetTick_ResumesCounting`: SetTick(3227) → Tick == 3227, then
  `Consume(TickClock.Dt)` → 3228 (accumulator/Alpha reset clean).
- Minimal implementation: `src/Bloomfall.Sim/Core/TickClock.cs` — add
  `public void SetTick(long tick)` (sets Tick, resets accumulator/Alpha to 0).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests` — red → green.

### Cycle 4: Sim transient-state seams
- Failing test: `CheckpointTests.cs` —
  `SimTransientState_SetGet_RoundTrips`: set next-enemy/projectile id counters,
  trickle accum, guard drip, pool ids via the new Sim seam → read back exact.
- Minimal implementation: `src/Bloomfall.Sim/Core/Sim.cs` — public
  rehydration method (e.g. `ApplyTransientState(long tick, int nextEnemyId,
  int nextProjectileId, double trickleAccum, int guardDripThisWave,
  IReadOnlyList<int> projectilePoolIds)`): assigns the private fields, calls
  `_clock.SetTick`, rebuilds `_projectilePool` as `Projectile { Id = id }`
  shells. `Tick` exposure already public (evaluator note 3).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests` — red → green.

### Cycle 5: Envelope + Capture + Hash
- Failing tests: `CheckpointTests.cs` —
  `Capture_ProducesVersionedEnvelope` (schema_version == 1, seed, tick, map
  id "heartwood" + base64 Blocked bitmap, all 17 RunState sections, sim
  transient section, rng section with main + five streams) and
  `Hash_RoundTripEqual_SingleFieldMutationDifferent` (SHA-256 hex over
  canonical JSON; equal after serialize/deserialize round-trip of an identical
  state, different after `State.Sap.Grant(1)`).
- Minimal implementation: new `src/Bloomfall.Sim/RunCheckpoint.cs` —
  `CheckpointEnvelope` POCO (section classes: map/sim/rng as above), fixed
  `JsonSerializerOptions` (enums as ints — default; round-trip double
  formatting — default), `Capture`/`CaptureJson` (reads RunState, Sim.Tick,
  Sim transient seams, Sim.Rng + Sim.Streams states, Sim.Grid.Blocked + map id
  from data/maps/heartwood.json), `Hash` = SHA-256 hex of the canonical string.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests` — red → green.

### Cycle 6: Restore — full rehydration (AC 1 core)
- Failing test: `CheckpointTests.cs` —
  `Restore_MutatesEveryField_RestoresEveryField`: drive a golden-map run
  (seed 1234) into mid-combat with entities, capture, mutate every field
  (all 17 RunState properties incl. wallets/fertility/entity lists, Tick,
  counters, trickle accum, guard drip, pool ids; draw from main + streams),
  `Restore(json)` → fresh Run; assert equality of every field against the
  capture: RunState props (JSON byte equality as the umbrella + spot
  assertions), Tick, id counters, trickle accum, guard drip, pool ids, all six
  RNG states, grid bitmap + map id.
- Minimal implementation: `RunCheckpoint.Restore(string, string?)` — parse +
  version gate; `new Run(envelope.Seed, dataRoot)`; replace
  `run.Sim.State` with the deserialized RunState; `run.Sim.ApplyTransientState(...)`;
  `SetState` on `run.Sim.Rng` + each named stream; verify map id + Blocked
  bitmap against the rebuilt grid (fail loudly on mismatch); derive armed-wave
  queue releases: for each queue of `Script.TryGetActive(State.Wave)`, pop
  leading entries with `DueTick <= Tick − WaveActiveSinceTick` (Pinned
  decision 3). Add the SpawnQueue rehydration seam if needed
  (`src/Bloomfall.Sim/Waves/SpawnQueue.cs` — e.g.
  `ReleaseDueTicks(long throughTick)` public helper or a pending-replace seam).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests` — red → green.

### Cycle 7: Schema version + byte-identical re-serialize (AC 2)
- Failing tests: `CheckpointTests.cs` —
  `Serialize_Deserialize_Reserialize_ByteIdentical` (serialize → deserialize →
  re-serialize is byte-identical; covers Vec2i record structs,
  Dictionary<string,double> ToolCooldowns, RunPhase/CorpsePileState enums,
  float/double exactness) and `BogusSchemaVersion_ThrowsLoudly`
  (schema_version 999 → Restore throws with a version-naming message).
- Minimal implementation: version gate in `Restore` (throw on
  `!= CurrentSchemaVersion`); envelope serializer options pinned in Cycle 5.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests` — red → green.

### Cycle 8: Wave-11 checkpoint bit-identical (AC 5)
- Failing test: `tests/Bloomfall.Sim.Tests/DeterminismTests.cs` (extend,
  existing style) — `Determinism_Wave11Checkpoint_RestoreBitIdentical`:
  leak-only drive waves 1–4 (park pins 309/738/1328/2068 via existing
  `DriveToPark`), Ready chain waves 5–10 with `SapLevel = 100` heal on every
  arm ≥ 5 (M3-002 harness pattern; drain ≤ 66/wave verified against
  data/enemies.json), Ready arms wave 11, step exactly 1 tick (due-0 husk
  squad released), `hashBefore = RunCheckpoint.Hash(CaptureJson(run))`;
  keep stepping the original; `restored = RunCheckpoint.Restore(json)`;
  assert `Hash(CaptureJson(restored)) == hashBefore` at the capture tick;
  then advance both K=300 ticks asserting tick-by-tick hash equality (no park
  inside the window: wave-11 leak drain 97 leaves SapLevel 3 > 0; corruptor rot
  trails snapshot + age identically).
- Minimal implementation: fixes only if Cycles 5–6 expose gaps (expected: none
  — this cycle is the integration pin).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Wave11"`
  — red → green; then full suite green.

### Cycle 9: Mid-combat restore with projectiles (AC 6)
- Failing test: `CheckpointTests.cs` —
  `MidCombatRestore_ProjectilesInFlight_DualRunIdentical`: reuse the M1-003
  pinned combat geometry (CombatTests pattern — `MakeDeterminismRun`-style
  Run seed 1234 golden data, `State.Phase = Combat` directly, Bulb+Thorn
  planted at Root Node [12,7], wave-1 dues live; local copies of the private
  `AdvanceTicks`/`AdvanceUntilProjectile` helpers). Advance until
  `State.Projectiles.Count >= 1` AND enemies marching (assert both), capture,
  restore. Assert at the capture point: projectile fields (Id, TargetEnemyId,
  Dmg, Travelled, Speed, OriginTile) and enemy fields (Id, Hp, Tile, Progress)
  equal pre/post restore; then dual-run: advance both K=300 ticks, assert
  tick-by-tick `RunCheckpoint.Hash` equality (covers spawn-queue derivation
  mid-wave, id-counter/pool-id continuity, trickle accum).
- Minimal implementation: none expected (integration pin); fix if the
  elapsed-0 boundary or pool-id continuity bites.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~MidCombat"`
  — red → green; full suite green.

### Cycle 10: API shape + Godot boundary (AC 7/8)
- Failing tests: `CheckpointTests.cs` —
  `Api_CallableWithoutInternals` (Capture/CaptureJson/Restore/Hash + envelope
  sections all public; `Restore(json)` without dataRoot uses the Run repo-root
  walk; post-restore `run.Sim.State.Sap.Grant(20)` mutates the wallet — the
  M6-002 mercy pattern); `ArchitectureTests.cs` (extend) —
  `CheckpointApi_HasNoGodotTypes`: reflect RunCheckpoint public method
  signatures + CheckpointEnvelope field/section types, assert every type
  resolves to `System.*` or `Bloomfall.Sim.*` (no Godot assemblies).
- Minimal implementation: visibility fixes only if a cycle leaked an internal.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` (AC 8 build leg) +
  `dotnet test tests/Bloomfall.Sim.Tests` — red → green.

### Final verification (after Cycle 10)

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
# optional headless smoke (no view changes expected; stale-assembly checklist
# applies if GUI: SyncData → dotnet build → restart/reload editor → run):
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .
```

## Branch

`sdlc/M3-003-runstate-snapshot-restore` (created by the implementer; all
commits conventional, story-scoped).

## Out of scope for this task

- Mercy logic: +20 Sap application, first-loss detection, Soloist refight flow
  (M6-002 — only the API contract is pinned here).
- Replay tooling UI, Godot save/load screens, `user://saves/` plumbing
  (§5 grove.json/settings.json are separate stories).
- Feral state machines / dream choices / season state in the envelope — systems
  don't exist yet (M5-001, M3-005); envelope is extensible (schema_version),
  not pre-populated. DreamEvents pinned OUT (Pinned decision 2).
- Cross-platform float determinism (pre-1.0 gate, §3.14); `tools/BalanceExport`.
- Stale "sap-only waves 5–11" comment cleanup in Sim.cs/Run.cs (cosmetic; note
  for a later story — behavior is already correct on golden data).

## Risks / fallbacks

1. **Elapsed-0 capture boundary** (Pinned decision 3): if a future capture site
   steps 0 ticks after arming, queue derivation pops due-0 early. Mitigation:
   convention pinned + Cycle 8/9 captures satisfy it; a debug assert in
   `Capture` (`Tick >= WaveActiveSinceTick + 1` when a scripted wave is armed)
   makes violations loud. Fallback: explicit per-queue released-count snapshot
   (additive envelope field, schema_version bump).
2. **Projectile pool id continuity**: if pool-id snapshot proves insufficient
   (e.g. M4+ reuses pool instances with divergent fields), fallback is to
   snapshot full pooled Projectile instances (additive field).
3. **System.Text.Json property ordering**: class reflection order is stable
   per build but not contractually documented; the hash is over one
   serializer's output, so intra-build determinism holds (the contract that
   matters). If a future .NET change reorders, the hash changes uniformly —
   acceptable pre-1.0; canonical-JSON-with-explicit-order DTO is the fallback.
4. **Wave-11 drive fragility**: waves 5–10 park ticks are unpinned; the test
   drives via `DriveToPark` (no magic tick constants beyond the existing
   309/738/1328/2068 pins) and heals SapLevel per the M3-002 harness. If a
   data retune breaks the drive, the test fails loudly with the park pin —
   re-pin, don't weaken.
5. **Grid bitmap verify on restore**: currently trivially equal (no runtime
   Blocked mutation). If a future story mutates Blocked at runtime, option (b)
   (DTO the whole grid) is the documented fallback — the envelope's map
   section is the single place to change.
6. **RngStreams derivation is invention**: §3.14 fixes the five names, not the
   derivation. SplitMix64 chain is pinned in Cycle 2's test; changing it later
   changes stream positions (checkpoint incompatibility across schema
   versions) — document in the knowledge entry (later step).