# Brief: M3-003-runstate-snapshot-restore

## Story

Full `RunState` serialization — wallets, fertility, phase, wave index, all
entities (organisms, enemies, projectiles, corpse piles, rot), grid obstacles,
and all named RNG stream positions — with a wave-11 checkpoint that restores
bit-identically (state hash before save == after restore), precondition for
M6-002 first-loss mercy refight (wave 11, +20 Sap) and replay tooling.
Checkpoint API designed now; M6-002 is the first consumer. Full raw story:
`PROGRESS/stories/M3-003-runstate-snapshot-restore/story.md`.

## Acceptance criteria

(Numbered ACs verbatim from story-plan.md — 8 ACs: full-aggregate snapshot;
versioned JSON envelope (ARCHITECTURE §5 fixes JSON); RNG stream state
export/import with next-draw identity for all five §3.14 streams; deterministic
state hash; wave-11 checkpoint bit-identical restore; mid-combat restore with
active projectiles (dual-run tick equality); public capture/restore API for
M6-002; no Godot types in the serialized graph. See story-plan.md.)

## GDD excerpts

- **Appendix B, Failure & recovery (line 463):** "**First-loss mercy:** losing
  to the Soloist the first time re-fights from Wave 11 with +20 starting Sap
  (die once, learn the boss, keep the run)." — the +20 Sap application is
  M6-002's job; this story only guarantees the snapshot/restore foundation.
- **§7 (line 140):** Sap = spendable currency (trickle 1 Sap/8s in combat,
  wave rewards, Leech); Sap Level = Heartwood HP pool, damaged by leaks. Both
  are distinct pools on `RunState` (`SapWallet` vs `SapLevel`) — snapshot both.
- **§7.1 numbers (lines 146–150):** corpse pile 8/12 Compost, +4% Fertility,
  45s decay, 90s→rot, Maw 1.5× — carried unchanged through the snapshot;
  this story adds **no new economy numbers**.
- Note: GDD §15 is "MVP Scope & Risks"; the mercy rule the story.md calls
  "§15" actually lives in Appendix B (line 463) and ARCHITECTURE §3.10.

## Architecture constraints

- **§3.14 (Deterministic RNG & determinism contract):** "`Rng` = seeded
  xoshiro/PCG per run, split into **named streams** derived from the run seed
  (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`)… No
  `System.Random` unseeded anywhere in sim. **Determinism contract:** same
  seed + same build + same `GameCommand` sequence → identical final state
  hash. Sim rule code uses only `+ − × ÷ sqrt` and table lookups."
- **§5 (Persistence):** "**`RunState` is a fully serializable aggregate** —
  grid + branch lattice, all entities (organisms, enemies, piles, rot tiles,
  projectiles), wallets, Fertility, Feral state machines, dream choices,
  season state, and **RNG stream positions**. The wave-11 mercy checkpoint
  (§3.10) is a versioned JSON snapshot of it; restore is bit-identical."
  → JSON + versioned envelope is already the documented choice.
- **§3.10:** "a full `RunState` snapshot (§5) is written at the wave-11
  boundary; restore is bit-identical."
- **§6 Determinism suite row:** "Same seed + same bot input → identical final
  state hash across two full 12-wave runs; wave-11 mercy snapshot restores
  bit-identical" — this story's tests are the seed of that suite.
- **§8 M3:** "RunState snapshot/restore" is an explicit M3 deliverable.
- **Boundaries (AGENTS.md / §1–§2):** `Bloomfall.Sim` is net8.0, zero Godot
  deps; numbers live in `data/`; new systems go in `Bloomfall.Sim/<System>/`.

## Consistency notes

None — `CONSISTENCY_AUDIT.md` has no RunState/mercy/serialization entries
(grep-verified).

## Knowledge

Filtered `PROGRESS/knowledge/` (systems: RunState / Rng / determinism /
serialization):

- `2026-12-m0-002-flow-field-enemy-march.md` — RunState shape pinned:
  `SapLevel` is mutable sim state; `Vec2i` round-trips; RunState must stay
  serializable (mercy checkpoint/replay depend on it).
- `2026-12-m1-001-sap-compost-wallets.md` — `RunState` owns
  `SapWallet`/`CompostWallet`/`FertilityMeter` instances and stays fully
  serializable; check GDD Appendix B starting state when adding RunState
  fields.
- `2026-12-m1-002-plant-organisms-root-nodes.md` — determinism contract held:
  `RunState.Organisms` is a serializable list with a JSON round-trip test;
  no RNG in the planting path.
- `2026-12-m1-003-projectiles-corpse-piles.md` — mid-flight projectile travel
  state serializes with RunState (Sim-side free-list pool stays out); combat
  is RNG-free today (Thorn `rng` is a data constant) — named streams land with
  M3-004+ stochastic systems; TDD deviation pattern: shape-by-construction
  cycles pass immediately.
- `2026-12-m2-002-sickle-feeding-growth.md` — over-feed latch is run-wide on
  RunState with a `ResetOverfeedCounter()` seam; serializable.
- `2026-12-m3-002-wave-director.md` — foreman-run pipeline learnings;
  determinism pin: tick-4000 → wave 7 / SapLevel 62 / wallet 375
  (test-plan pattern this story's wave-11 test mirrors).

## Touchpoints

- `src/Bloomfall.Sim/Core/RunState.cs` — 16-field aggregate to snapshot
  (Phase, Wave, WaveActiveSinceTick, LastRewardedWave, Sap, Compost,
  Fertility, SapLevel, Enemies, Organisms, Projectiles, CorpsePiles,
  RotTiles, FirstRotBloomFired, ToolCooldowns, CompostFedThisPhase,
  OverfeedTriggered). Entities are POCOs built for System.Text.Json.
- `src/Bloomfall.Sim/Core/Rng.cs` — xoshiro256**, private `_s0.._s3`, no
  state export/import yet; needs GetState/SetState + named-stream container
  (five §3.14 streams; currently unused — WaveDirector holds the single Rng).
- `src/Bloomfall.Sim/Core/Sim.cs` — owns `_rng`, `Tick`, `State`, Director;
  expose for capture; rehydrate transient state on restore.
- `src/Bloomfall.Sim/Run.cs` — aggregate root (seed, data root, wiring);
  checkpoint API entry point.
- `src/Bloomfall.Sim/Grid/MapGrid.cs` (+ `MapGridLoader.cs`) — get-only
  Width/Height/Blocked/RootNodes/Vents/Lanes/Lattice; snapshot = Blocked
  bitmap + map id, rebuild via loader (verify no runtime Blocked mutation).
- `src/Bloomfall.Sim/Waves/WaveDirector.cs`, `SpawnQueue.cs` — mid-combat
  restore needs queue position (derive from Wave + WaveActiveSinceTick or
  snapshot explicitly — step 3 decides).
- `src/Bloomfall.Sim/Entities/*.cs` — Enemy/Organism/Projectile/CorpsePile/
  RotTile: verify JSON-readiness only.
- `tests/Bloomfall.Sim.Tests/` — new CheckpointTests/SerializationTests;
  extend DeterminismTests, RngTests, ArchitectureTests.
- `PROGRESS/knowledge/` — JSON-choice + envelope entry (later step writes it).

## Verification commands

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Checkpoint"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Determinism"
# optional headless smoke (no view changes expected):
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .
```

Stale-assembly checklist applies to any Godot run: SyncData → dotnet build →
restart/reload editor → run.