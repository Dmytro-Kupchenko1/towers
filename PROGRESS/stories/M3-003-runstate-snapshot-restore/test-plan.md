---
story-key: M3-003-runstate-snapshot-restore
step: 6a
subject: PROGRESS/stories/M3-003-runstate-snapshot-restore/story-plan.md + PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-plan.md + PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-report.md
subject-revision: 9185076 + 563538bd + 6ef27e7a + 6cbc1304
produced-at: 2026-12-23 17:15
---

# Manual Test Plan: M3-003-runstate-snapshot-restore

RunState snapshot/restore: versioned JSON envelope, named RNG streams with
next-draw identity, SHA-256 state hash, wave-11 bit-identical checkpoint,
mid-combat restore with projectiles in flight, M6-002-ready public API,
zero Godot types in the serialized graph. All 8 ACs are sim-level and
observable in sim state — **no GUI cases**: there are no "see X" ACs, and
every outcome is checkable via `dotnet test` probes or log greps.

## Environment contract

- **Branch:** `sdlc/M3-003-runstate-snapshot-restore` @ `9185076` (verify:
  `git rev-parse --short HEAD` → `9185076`, `git branch --show-current` →
  `sdlc/M3-003-runstate-snapshot-restore`).
- **Stale-assembly checklist (before any test/smoke run):**
  1. `dotnet run --project tools/SyncData` (data unchanged by this story —
     still run per the checklist; no `data/` diff expected).
  2. `dotnet build BLOOMFALL.sln` — must exit 0 with 0 errors.
  3. Fresh runs only — `dotnet test` recompiles against current source; the
     Godot headless run below uses freshly built output (no editor in-memory
     assembly involved for `--headless` CLI runs).
- **Harness:** BACKLOG-005 (`--qa-script` / `--qa-screenshot` / state dump) has
  **NOT landed** — every case below is executable with current tooling:
  `dotnet test tests/Bloomfall.Sim.Tests --filter "..."` (xunit, exit code +
  summary line), full-suite runs, and the headless Godot smoke with log greps.
  Seeds are pinned inside the tests themselves (golden run seed 1234 per
  impl-plan; M3-002 DeterminismTests drive harness) — QA does not choose seeds.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`.
  macOS has no `timeout` (BACKLOG-004 knowledge) — use
  `cmd > log 2>&1 & pid=$!; sleep 8; kill $pid; wait $pid; echo exit=$?`.
- **Evidence dir:** `PROGRESS/shared/M3-003-runstate-snapshot-restore/evidence/`
  — save every command's full stdout/stderr as `TC-NN.log` (tee is fine).
- **Expected counts at HEAD:** Sim suite 241 passed, Game suite 34 passed
  (impl-report final verification). Any count drift = investigate, don't waive.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 (fresh-Run restore, mutate-every-field) | headless (test probe) | Env contract done; branch @ 9185076 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Restore_MutatesEveryField_RestoresEveryField"` | exit 0; output contains `Passed: 1`, `Failed: 0` | TC-01.log |
| TC-02 | AC 2 (JSON envelope byte-identical) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Serialize_Deserialize_Reserialize_ByteIdentical"` | exit 0; `Passed: 1`, `Failed: 0` | TC-02.log |
| TC-03 | AC 2 (negative: bogus schema_version fails loudly) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~BogusSchemaVersion_ThrowsLoudly"` | exit 0; `Passed: 1`, `Failed: 0` (test asserts Restore throws with a version-naming message on schema_version 999) | TC-03.log |
| TC-04 | AC 3 (next-draw identity, all five named streams + main) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Streams_NextDrawIdentical_AfterRestore"` | exit 0; `Passed: 1`, `Failed: 0` (N=100 draws per stream, original vs restored identical) | TC-04.log |
| TC-05 | AC 3 (boundary: Rng state round-trip + stream derivation determinism) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Rng"` | exit 0; `Passed: 6`, `Failed: 0` (RngTests class: SameSeed/DifferentSeed sequences, NextDouble01 range, ExportImport_RoundTrips, RngStreams_SameSeed_SameDerivation — includes different-seed-differs leg, RngStreams_ExposesFiveNamedStreams — keys exactly drops/wild-graft/rot-feed/nightmare-target/contagion) | TC-05.log |
| TC-06 | AC 4 (hash round-trip equal; single-field mutation different) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Hash_RoundTripEqual_SingleFieldMutationDifferent"` | exit 0; `Passed: 1`, `Failed: 0` (SHA-256 equal after round-trip; Sap +1 changes hash) | TC-06.log |
| TC-07 | AC 5 (wave-11 checkpoint bit-identical) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Determinism_Wave11Checkpoint_RestoreBitIdentical"` | exit 0; `Passed: 1`, `Failed: 0` (drive: leak-only waves 1–4 park pins 309/738/1328/2068, Ready chain 5–10 heal-to-100, capture at wave-11 armed + 1 tick; hash before save == hash after restore; tick-by-tick hash equality K=300; runtime bounded — allow up to ~2 min) | TC-07.log |
| TC-08 | AC 6 (mid-combat restore, projectiles in flight) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~MidCombatRestore_ProjectilesInFlight_DualRunIdentical"` | exit 0; `Passed: 1`, `Failed: 0` (Bulb+Thorn [12,7] fixture, projectile in flight + enemies marching at capture; projectile id/target/dmg/travelled/speed/origin and enemy id/hp/tile/progress equal pre/post restore; dual-run tick-by-tick hash equality K=300) | TC-08.log |
| TC-09 | AC 7 (M6-002 API surface) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Api_CallableWithoutInternals"` | exit 0; `Passed: 1`, `Failed: 0` (Capture/CaptureJson/Restore/Hash public; Restore(json) without dataRoot via repo-root walk; post-restore `Sim.State.Sap.Grant(20)` mutates wallet — the mercy pattern) | TC-09.log |
| TC-10 | AC 8 (no-Godot boundary) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ArchitectureTests"` | exit 0; `Passed: 5`, `Failed: 0` (SimProject_HasZeroGodotReferences, SimSource_UsesNoUnseededSystemRandom, SimSource_UsesNoTranscendentals, DataFiles_ParseAndKeepExpectedShape, CheckpointApi_HasNoGodotTypes) | TC-10.log |
| TC-11 | AC 1/4/5/6 regression (full Sim suite — blast radius: Rng.cs, RngStreams.cs, Sim.cs, TickClock.cs, Run.cs, RunCheckpoint.cs) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Sim.Tests` | exit 0; `Passed: 241`, `Failed: 0` (existing determinism pins TwoRunsWaves1To4 / TwoRunsWithTransitions and all CombatTests projectiles/pool-id pins stay green) | TC-11.log |
| TC-12 | Regression (Game suite — Run.cs/Sim.cs consumed by Boot) | headless (test probe) | Env contract done | `dotnet test tests/Bloomfall.Game.Tests` | exit 0; `Passed: 34`, `Failed: 0` | TC-12.log |
| TC-13 | Regression (headless smoke still clean post-implementation) | headless (Godot run) | Env contract done (SyncData + build); from `src/Bloomfall.Game` | `/Applications/Godot_mono.app/Contents/MacOS/Godot --headless . > ../PROGRESS/shared/M3-003-runstate-snapshot-restore/evidence/TC-13.log 2>&1 & pid=$!; sleep 8; kill $pid; wait $pid; echo exit=$?` then `grep -c "SCRIPT ERROR" TC-13.log` and `grep -c "Bloomfall sim tick" TC-13.log` | exit=143 (SIGTERM from harness kill — not a crash); `SCRIPT ERROR` count == 0; `Bloomfall sim tick` count ≥ 1 (impl-report saw ×5 in 8 s) | TC-13.log |

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC 1 — full aggregate snapshot (17 props + tick + grid bitmap/map id + RNG stream states), mutate-every-field → restore equality | TC-01, TC-11 | Fresh-Run restore (pinned decision 5) is exercised inside TC-01/TC-09 (`Restore` constructs `new Run(seed, dataRoot)`); grid bitmap + map-id verify is asserted inside TC-01's test. |
| AC 2 — versioned JSON envelope, schema gate, byte-identical re-serialize | TC-02, TC-03 | TC-03 is the negative case (schema_version 999 → loud throw). |
| AC 3 — RNG stream state serializes; next-draw identity, five §3.14 streams | TC-04, TC-05 | TC-04 covers all five named streams + main Rng next-draw identity after restore; TC-05 covers export/import round-trip and SplitMix64 derivation determinism (same seed → same, different seed → differs). |
| AC 4 — deterministic state hash | TC-06, TC-07, TC-11 | TC-06 is the direct case (round-trip equal; Sap +1 different — the negative leg). |
| AC 5 — wave-11 checkpoint bit-identical | TC-07 | Capture convention `Tick >= WaveActiveSinceTick + 1` (armed + 1 tick) is pinned inside the test; no park inside the K=300 window (spawn dues run to 720, leak drain 97 → SapLevel 3 > 0). |
| AC 6 — mid-combat restore with active projectiles | TC-08 | Dual-run tick-by-tick hash equality K=300; spawn-queue derive-not-snapshot (pinned decision 3) is exercised mid-wave. |
| AC 7 — public capture/restore API for M6-002 | TC-09 | +20 Sap application itself is M6-002's job; the API-shape requirement (post-restore wallet mutation works) is what TC-09 verifies. |
| AC 8 — no Godot types in serialized graph; boundary holds | TC-10, TC-11 | Build leg (`dotnet build BLOOMFALL.sln` exit 0) is part of the env contract and re-checked by TC-11/TC-12 running. |
| Regression — nearest existing behavior | TC-11, TC-12, TC-13 | Files-changed blast radius (Core/Rng, Core/RngStreams, Core/Sim, Core/TickClock, Run, RunCheckpoint) is covered by the full Sim suite; Game-side boot/regression by Game suite + headless smoke. |

All 8 ACs covered. No AC requires GUI: every outcome is sim state or test
output. If QA wants a live scripted `RunState` dump or screenshot-level
evidence of a restored run, that needs BACKLOG-005 (`--qa-script`,
`--qa-screenshot`); until then the `dotnet test` probes above are the
mechanical channel (per M2-001 knowledge: unit-test evidence with exact
`--filter` commands and counts is the primary QA channel).

## Out of scope

- Mercy logic itself: +20 Sap application, first-loss detection, Soloist
  refight flow (M6-002 — only the API contract is verified here).
- Replay tooling UI, Godot save/load screens, `user://saves/` file plumbing
  (§5 grove.json/settings.json are separate stories).
- DreamEvents in the envelope (pinned OUT of v1, impl-plan decision 2 —
  append-only UI queue, never read by sim rules).
- Feral state machines / dream choices / season state (systems don't exist
  yet; envelope extensibility via schema_version only).
- `tools/Bloomfall.Tool.Tests` (57 tests) — SyncData/BalanceExport untouched
  by this diff; not re-run (impl-report already verified once at HEAD).
- Audio, performance, visual rendering, cross-platform float determinism
  (pre-1.0 gate, §3.14).