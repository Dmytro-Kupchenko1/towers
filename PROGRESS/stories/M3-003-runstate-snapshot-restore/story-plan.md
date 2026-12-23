---
story-key: M3-003-runstate-snapshot-restore
step: 1
subject: PROGRESS/stories/M3-003-runstate-snapshot-restore/story.md
subject-revision: 8e50fbf + 80134c49
produced-at: 2026-12-23 14:20
---

# Story Plan: M3-003-runstate-snapshot-restore

## Restated story

As a developer, I want full `RunState` serialization — wallets, fertility, phase,
wave index, all entities (organisms, enemies, projectiles, corpse piles, rot
tiles), grid obstacles, and every named RNG stream position — with a wave-11
checkpoint that captures and restores bit-identically (state hash before save
== after restore), so the M6-002 first-loss mercy refight (re-fight from wave 11
with +20 Sap, GDD Appendix B) and replay tooling have a solid, tested
foundation. The checkpoint API is designed now; M6-002 is its first consumer.

## Acceptance criteria

Each AC is verifiable by `dotnet test tests/Bloomfall.Sim.Tests` (or an
explicit manual check noted).

1. **`RunState` snapshot captures the full aggregate.** A capture of
   `RunState` includes: `Phase`, `Wave`, `WaveActiveSinceTick`,
   `LastRewardedWave`, `SapLevel`, Sap/Compost wallets, Fertility,
   `Enemies`, `Organisms`, `Projectiles`, `CorpsePiles`, `RotTiles`,
   `FirstRotBloomFired`, `ToolCooldowns`, `CompostFedThisPhase`,
   `OverfeedTriggered`, plus (currently Sim-owned, must join the snapshot):
   the tick count, grid obstacle bitmap + map identity, and all named RNG
   stream states. Test: capture → mutate every field → restore → every field
   equals the captured value.

2. **JSON serialization, versioned envelope.** Per ARCHITECTURE §5 ("the
   wave-11 mercy checkpoint is a **versioned JSON snapshot**"), the format is
   System.Text.Json — not binary. The snapshot carries a `schema_version`
   field; unknown/unsupported versions fail loudly. `Vec2i` (readonly record
   struct), `Dictionary<string, double>` (tool cooldowns), and enums
   (`RunPhase`, `CorpsePileState`) round-trip exactly (floats via
   System.Text.Json round-trip formatting). Test: serialize → deserialize →
   re-serialize produces byte-identical JSON; a snapshot with a bogus
   `schema_version` throws.

3. **RNG stream positions serialize; next draw identical.** `Rng`
   (xoshiro256**, private `_s0.._s3`) gains state export/import (4 ulongs).
   Introduce the §3.14 named-stream container with all five streams
   (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`)
   derived from the run seed; each stream's full state serializes into the
   snapshot. Test: capture mid-run, restore, then draw N values from each
   stream on both the original and the restored run — identical sequences
   (stream position equality ⇒ next draw identical).

4. **State hash.** Define a deterministic `RunStateHash` (canonical
   serialization of the snapshot → stable hash, e.g. SHA-256 over the
   canonical JSON with entity lists in their existing order). Two identical
   states hash equal; any field difference changes the hash. Test: hash
   equality across a capture/restore round-trip; hash inequality after a
   single-field mutation (e.g. Sap +1).

5. **Wave-11 checkpoint capture + restore is bit-identical.** Drive a run to
   the wave-11 boundary (wave 11 armed), capture the checkpoint, keep
   stepping the original, then restore into a fresh `Run` with the same seed
   and data: state hash before save == hash after restore, and continued
   ticks produce identical state hashes tick-by-tick for a bounded window
   (mirrors the M3-002 determinism-pin style: tick/wave/SapLevel/Wallet
   equality after N ticks). Test: full round-trip with hash equality.

6. **Mid-combat restore with active projectiles.** Capture during Combat
   with enemies marching AND projectiles in flight (use the M1-003 pinned
   combat geometry: Thorn firing at a marching Cinderling), restore, and
   verify: projectile list (id, target enemy id, dmg, travelled, speed,
   origin tile), enemy list (id, hp, tile, progress), and subsequent tick
   results all match the uninterrupted run. Test: dual-run comparison —
   restored run vs. never-paused run, identical state hashes for the next
   K ticks.

7. **Checkpoint API designed for M6-002.** A public API in
   `Bloomfall.Sim` (no Godot types): capture (e.g.
   `RunCheckpoint.Capture(Run)` → serializable snapshot/string) and restore
   (e.g. `Run.Restore(snapshot, seed, dataRoot)` or equivalent) that M6-002
   can call to implement "re-fight from wave 11 with +20 Sap" — the +20 Sap
   application itself is M6-002's job, but the API must make it a
   post-restore wallet mutation. API shape documented in the story's
   brief.md so step 3 can pin it. Test: API callable from a test without
   touching internals.

8. **No Godot types in the serialized graph; sim boundary holds.** All
   snapshot types live in `Bloomfall.Sim` (net8.0, zero Godot deps). Extend
   the existing `ArchitectureTests` guard (or add an assertion) that the
   snapshot/restore types reference no Godot assemblies. Test: build +
   existing architecture test stays green; `dotnet build BLOOMFALL.sln`
   succeeds.

## Scope

**In:**

- `src/Bloomfall.Sim/Core/RunState.cs` — snapshot support (DTO or
  attributes; keep the live POCO shape — it was built for
  System.Text.Json round-trip in M1-002/M1-003).
- `src/Bloomfall.Sim/Core/Rng.cs` — state export/import; new named-stream
  container (five §3.14 streams) — likely `Core/RngStreams.cs`.
- New checkpoint types (propose `Core/RunCheckpoint.cs` or a
  `Persistence/` folder per ARCHITECTURE §2/§5): capture/restore API,
  versioned JSON envelope, state hash.
- `src/Bloomfall.Sim/Core/Sim.cs` — expose tick + RNG streams for capture;
  restore path rehydrates Sim-owned transient state (Director/SpawnQueue
  position — see Risks 2).
- `src/Bloomfall.Sim/Run.cs` — wire the checkpoint API (same seed + data
  root on restore).
- `src/Bloomfall.Sim/Grid/MapGrid.cs` — obstacle serialization support
  (Blocked bitmap + map id; see Risks 1).
- `tests/Bloomfall.Sim.Tests` — new `CheckpointTests`/`SerializationTests`;
  extend `DeterminismTests` (wave-11 round-trip) and `RngTests` (state
  export/import).
- `PROGRESS/knowledge/` — entry documenting the JSON choice + envelope
  shape (written by a later step per the story's AC).

**Out:**

- Mercy logic itself: +20 Sap application, first-loss detection, Soloist
  refight flow (M6-002).
- Replay tooling UI, Godot save/load screens, `user://saves/` file plumbing
  beyond the API shape (§5 grove.json/settings.json are separate stories).
- Feral state machines, dream choices, season state in the snapshot — those
  systems don't exist yet (M5-001, M3-005); the envelope must be extensible
  (schema_version), not pre-populate them.
- Cross-platform float determinism (pre-1.0 gate, §3.14).
- `tools/BalanceExport` / replay CSVs.

## Touchpoints

- `src/Bloomfall.Sim/Core/RunState.cs` — aggregate to snapshot (16 fields today).
- `src/Bloomfall.Sim/Core/Rng.cs` — add state export/import; named streams.
- `src/Bloomfall.Sim/Core/Sim.cs` — `State`, `_rng`, `Tick`, Director wiring.
- `src/Bloomfall.Sim/Run.cs` — aggregate root; checkpoint API entry point.
- `src/Bloomfall.Sim/Grid/MapGrid.cs` (+ `MapGridLoader.cs`) — obstacles/map identity.
- `src/Bloomfall.Sim/Entities/*.cs` — Enemy/Organism/Projectile/CorpsePile/RotTile (already JSON-ready POCOs; verify only).
- `src/Bloomfall.Sim/Waves/WaveDirector.cs`, `SpawnQueue.cs` — mid-wave restore needs queue position (Risks 2).
- `tests/Bloomfall.Sim.Tests/` — CheckpointTests (new), DeterminismTests, RngTests, ArchitectureTests.
- `PROGRESS/knowledge/` — JSON-choice entry (later step).

## Dependencies & constraints

- **depends-on: M3-002-wave-director-twelve-waves** — `state: done` (verified
  in story frontmatter). Gives the 12-wave script, wave-11 *Breath Before*
  composition, and the determinism-pin test pattern this story extends.
- **ARCHITECTURE §3.14** (quoted in brief): named streams
  `drops`/`wild-graft`/`rot-feed`/`nightmare-target`/`contagion`; determinism
  contract = same seed + same build + same `GameCommand` sequence → identical
  final state hash; rule code uses only `+ − × ÷ sqrt` + table lookups.
- **ARCHITECTURE §5**: `RunState` is a fully serializable aggregate; the
  wave-11 mercy checkpoint is a **versioned JSON snapshot**; restore is
  bit-identical. → JSON is the documented choice, not an open decision.
- **ARCHITECTURE §3.10 / GDD Appendix B**: first-loss mercy re-fights from
  wave 11 with +20 Sap; snapshot written at the wave-11 boundary.
- **Boundary**: `Bloomfall.Sim` is net8.0, zero Godot deps (AGENTS.md,
  ARCHITECTURE §1/§2). Numbers live in `data/` — this story adds no game
  numbers except the +20 Sap mercy value, which M6-002 applies (not here).
- **Determinism**: no unseeded `System.Random`; restore must not perturb
  float paths (System.Text.Json round-trip doubles/floats exactly).

## Risks & open questions

1. **MapGrid shape**: `Width/Height/Blocked/RootNodes/Vents/Lanes/Lattice`
   are get-only/`IReadOnlyList`, built by `MapGridLoader` from
   `data/maps/heartwood.json`. Snapshot options: (a) serialize the Blocked
   bitmap + map id and rebuild via the loader + overlay, or (b) DTO the whole
   grid. Heartwood's grid is data-fixed (no runtime mutation of Blocked is
   known), so (a) is cheaper — step 3 must verify nothing mutates `Blocked`
   at runtime; if it does, (b).
2. **Sim-owned transient state**: `Tick`, `WaveDirector`/`SpawnQueue`
   position (dues released vs. pending), flow fields, EventBus sinks are not
   in `RunState`. The wave-11 boundary capture lands between waves (queue
   idle), but AC 6 demands mid-combat restore — step 3 must decide whether
   to snapshot Director/SpawnQueue state explicitly or derive it from
   `Wave` + `WaveActiveSinceTick` + the data script. Derivation is
   preferred (less state, data-driven) but must be tested.
3. **Named streams don't exist yet**: §3.14 lists five streams but no system
   draws from them yet (M3-002 notes streams land with stochastic systems,
   M3-004+; Run.cs calls it a "seam"). This story introduces the container +
   serialization now so positions are captured from day one; streams start
   unused. Keep the split derivation pinned in a test (same seed → same
   stream seeds).
4. **No state-hash function exists** — `DeterminismTests` compares fields
   individually. This story defines the canonical hash; later determinism
   work (§6 "Determinism" suite row) reuses it.
5. **Restore = new Run vs. mutate existing**: restoring into a fresh `Run`
   (same seed/data root) avoids half-torn state; mutating the live `Run`
   risks stale Director/flow-field caches. Prefer fresh-Run restore; step 3
   pins it.
6. **Envelope extensibility**: schema_version + additive fields for
   feral/dream/season state later; unknown-version snapshots fail loudly
   rather than silently dropping state.

## Suggested test strategy

- **Project**: `tests/Bloomfall.Sim.Tests` (xunit, no Godot) — all ACs are
  sim-level.
- **New** `CheckpointTests.cs`: round-trip hash equality (AC 4/5),
  mid-combat restore with projectiles (AC 6), dual-run tick-by-tick hash
  equality after restore, API-shape test (AC 7), schema-version failure
  (AC 2), field-by-field restore equality (AC 1).
- **Extend** `DeterminismTests.cs`: wave-11 boundary capture/restore in the
  existing pinned style (tick/wave/SapLevel/wallet assertions after N ticks).
- **Extend** `RngTests.cs`: state export/import round-trip; next-draw
  identity after restore for all five named streams (AC 3).
- **Extend** `ArchitectureTests.cs`: no Godot types in snapshot graph (AC 8).
- **Verification**: `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Sim.Tests`; Godot headless smoke run optional
  (no view changes expected).