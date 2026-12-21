---
story-key: M1-001-sap-compost-wallets
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: 819f724 + 87f0cc72 + 1dff3cbe + a1661e98
produced-at: 2026-12-21T11:08:00Z
---

# Implementation Plan: M1-001-sap-compost-wallets

Grounded in the repo as of HEAD `819f724`: `src/Bloomfall.Sim/Economy/` exists
(`.gitkeep` only); `RunState` holds raw `int Sap` / `int Compost` / `double Fertility`
plus `int SapLevel = 100`; `Sim.Step()` carries the `TODO (§3.1): sap trickle (1/8s)`
stub; `Run.cs` wires map → enemies → waves with the `MapLoadException` fail-fast
contract; `data/fertility.json` has `sap_trickle_seconds: 0.125` but no
starting-state keys; `data/waves/heartwood.json` carries `sap_reward` 30→90 for
waves 1–11; `TickClock.Dt = 1f/60f`.

## Criterion → test map

All tests live in `tests/Bloomfall.Sim.Tests/EconomyTests.cs` (new) unless noted;
run via `dotnet test tests/Bloomfall.Sim.Tests`.

| AC | Test(s) |
|---|---|
| AC-1 Economy types exist, owned by RunState, serializable | `RunState_Wallets_SerializeRoundTrip`; `SimTests.RunState_SerializesAndRoundTrips` (adapted to new shape, M0-002 pattern) |
| AC-2 Trickle rate from data, fail-fast | `EconomyConfig_LoadsGoldenData`; `Run_TrickleRate_ReadsFromData` (temp data root, mutated value); `EconomyConfig_MissingKeys_FailFast`; `EconomyConfig_TrickleRateAboveOne_FailsLoudly` |
| AC-3 Trickle combat-only | `Trickle_Combat_YieldsSap`; `Trickle_ScoutingAndTending_ZeroAccrual` |
| AC-4 Trickle yield 7–11 Sap / 60–90 s | `Trickle_3600Ticks_Yields7Sap`; `Trickle_5400Ticks_Yields11Sap`; `Trickle_EmitsExactlyOneSapEvery480Ticks` |
| AC-5 Wave reward hook | `GrantWaveReward_Wave1_Adds30_FromData`; `GrantWaveReward_UnknownWave_NoGrant` |
| AC-6 Wallet floor 0, Fertility clamp 0–1 | `SapWallet_SpendBelowBalance_ClampsToZero`; `CompostWallet_SpendBelowBalance_ClampsToZero`; `FertilityMeter_Add_ClampsTo01` |
| AC-7 Sap ≠ Sap Level | `SapSpend_DoesNotTouchSapLevel`; `Trickle_3600Ticks_Yields7Sap` (asserts `SapLevel == 88` — the M0-002 leak-only pin — alongside Sap 127) |
| AC-8 Determinism | `SameSeed_IdenticalEconomyState` (double `Run`, same seed, same ticks, compare wallets/fertility/SapLevel) |
| AC-9 No Godot in Sim | Existing guard `ArchitectureTests.SimProject_HasZeroGodotReferences` stays green (no new test; new files are in the net8.0 Sim project) |
| AC-10 Appendix B starting state, data-driven | `Run_StartingState_AppendixB` (Sap 120, Compost 0, Fertility 0.2, SapLevel 100); `Run_MissingStartingKeys_FailFast`; `Run_MissingFertilityJson_FailsFast` |

## Shared test helpers (EconomyTests.cs)

- `RepoRoot()` — same `BLOOMFALL.sln` walk as `RunDataRootTests`/`ArchitectureTests`.
- `GoldenDataDir => Path.Combine(RepoRoot(), "data")`.
- `AdvanceTicks(Run run, int ticks)` — float-exact per-tick driving, copied verbatim
  from `RunDataRootTests.AdvanceTicks` (`run.Sim.Advance(TickClock.Dt)` per tick).
- Temp data roots: `Path.GetTempPath() + "bloomfall-economy-tests-" + Guid.NewGuid()`
  pattern from `RunDataRootTests`, cleaned in `finally`. For mutated/missing-key
  fertility.json, copy the golden file and rewrite with `JsonDocument`/hand-built JSON.

## Pinned design decisions (from story-plan risks 1–8 + evaluator notes)

1. **`sap_trickle_seconds` = Sap-per-second rate** (0.125 Sap/s ≡ 1 Sap per 8 s,
   GDD §7 line 140). Code comment pins the reading; loader sanity guard fails
   loudly if rate > 1.0 (rule `trickle_rate_out_of_range`) so a re-authoring to `8`
   errors instead of silently yielding 8 Sap/s.
2. **Phase gate is strictly `Phase == RunPhase.Combat`** — never "not Tending".
   Tests set `State.Phase = RunPhase.Combat` directly (the phase machine is M3-001;
   nothing transitions Phase today, Risk #2).
3. **RunState shape:** property names `Sap`/`Compost`/`Fertility` stay; types become
   `SapWallet`/`CompostWallet`/`FertilityMeter` (simple classes, public
   `{ get; set; }` amounts — System.Text.Json round-trips them, mirroring the M0-002
   `Vec2i` round-trip note). `SimTests`' two tests that touch these fields are
   adapted in Cycle 1 so the suite stays green.
4. **Trickle accumulator** lives in `Sim` as a private `double _trickleAccum`
   (transient tick state, like `_nextEnemyId` — not in RunState, not serialized).
   Arithmetic: `_trickleAccum += rate * TickClock.Dt; while (_trickleAccum >= 1.0)
   { _trickleAccum -= 1.0; State.Sap.Grant(1); }`. Float pin: 0.125 is exact in
   binary; `0.125 × (1f/60f)` accumulated 480 times ≈ 1.00000005 ≥ 1.0 → emits
   exactly 1 Sap on tick 480 (same float-exactness regime as the M0-002 march pin).
   No RNG, no transcendentals — `+ × ÷` only (§3.14).
5. **File-missing behavior for fertility.json:** raw `FileNotFoundException` from
   `File.ReadAllText`, consistent with the existing enemies.json/waves per-file
   behavior pinned in `RunDataRootTests` (only the map file is wrapped at file
   level). Missing/malformed **keys** fail fast with `MapLoadException`.
6. **Run.cs load order:** map → enemies → waves → **fertility.json last** (additive;
   keeps all existing `RunDataRootTests` per-file exception pins intact).
7. **Wave rewards** come from `data/waves/heartwood.json` `sap_reward` (where the
   data lives — Risk #4); fertility.json supplies trickle + starting state. No
   numbers invented. Run builds `Dictionary<int,int> wave → sap_reward` for waves
   1–11 and hands it to `Sim`; unknown wave → no grant.
8. **Compost = 0** stays the wallet default (no new data key, not a tuning
   constant — AC-10/evaluator note).

## TDD cycles

Each cycle: failing test(s) first → minimal implementation → green suite.

### Cycle 1: Wallet/meter types + RunState shape

- **Failing tests** (`tests/Bloomfall.Sim.Tests/EconomyTests.cs`, new file; compile
  error = red):
  - `SapWallet_SpendBelowBalance_ClampsToZero` — `Grant(120)`, `Spend(200)` returns
    120 and `Amount == 0` (floor, AC-6).
  - `CompostWallet_SpendBelowBalance_ClampsToZero` — same shape for Compost.
  - `FertilityMeter_Add_ClampsTo01` — start 0.5: `Add(-1.0)` → 0.0; `Add(2.0)` → 1.0
    (clamp 0.0–1.0, AC-6; bands scale is 0–1 per `fertility_bands`).
  - `RunState_Wallets_SerializeRoundTrip` — construct `RunState` with wallets
    (Sap 42 / Compost 7 / Fertility 0.5) + an enemy, `JsonSerializer` round-trip,
    assert amounts/values survive (AC-1, mercy-checkpoint contract).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Economy/SapWallet.cs` — `sealed class`: `int Amount { get; set; }`,
    `Grant(int)` adds, `Spend(int)` clamps to available balance and returns amount
    actually spent (never negative).
  - `src/Bloomfall.Sim/Economy/CompostWallet.cs` — same shape.
  - `src/Bloomfall.Sim/Economy/FertilityMeter.cs` — `sealed class`: `double Value { get; set; }`,
    `Add(double delta)` → `Math.Clamp(Value + delta, 0.0, 1.0)`.
  - `src/Bloomfall.Sim/Core/RunState.cs` — replace `int Sap`/`int Compost`/`double Fertility`
    with `SapWallet Sap = new()`, `CompostWallet Compost = new()`, `FertilityMeter Fertility = new()`;
    fix the `Sap` doc comment ("Trickle source: Heartwood Sap Level") so it no longer
    implies trickle decrements Sap Level (evaluator note). `SapLevel = 100` untouched.
  - `tests/Bloomfall.Sim.Tests/SimTests.cs` — adapt the two tests that touch the
    changed fields: `RunState_SerializesAndRoundTrips` (wallet-object init +
    `.Amount`/`.Value` assertions) and `SameSeed_Advance_IdenticalState`
    (`.Sap.Amount`, `.Compost.Amount`, `.Fertility.Value`).
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` then
  `dotnet test tests/Bloomfall.Sim.Tests` — red (missing types) → green (full suite
  incl. adapted SimTests).

### Cycle 2: EconomyConfig loader (fertility.json keys)

- **Failing tests** (`EconomyTests.cs`):
  - `EconomyConfig_LoadsGoldenData` — `EconomyConfig.Load(data/fertility.json)` →
    rate 0.125, starting Sap 120, starting Fertility 0.2 (AC-2/AC-10).
  - `EconomyConfig_MissingKeys_FailFast` — temp-root fertility.json without
    `starting_sap` (and separately without `starting_fertility`, and without
    `sap_trickle_seconds`) → `MapLoadException` with the M0-001 message contract
    `"{path}: [{rule_id}] {field} — {detail}"`; rule ids `starting_sap_missing`,
    `starting_fertility_missing`, `sap_trickle_seconds_missing`.
  - `EconomyConfig_TrickleRateAboveOne_FailsLoudly` — `sap_trickle_seconds: 8` →
    `MapLoadException` rule `trickle_rate_out_of_range` (Risk #1 sanity guard).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Economy/EconomyConfig.cs` — `sealed record EconomyConfig(
    double SapTricklePerSecond, int StartingSap, double StartingFertility)` +
    `static EconomyConfig Load(string path)`: `File.ReadAllText` (missing file →
    raw `FileNotFoundException`, decision 5); `JsonDocument.Parse` failure →
    `MapLoadException(path, "$", "json_parse", ...)`; missing keys → the three
    `_missing` rule ids; non-numeric values → same fail-fast; rate > 1.0 →
    `trickle_rate_out_of_range`. Comment pins the rate semantics (decision 1).
- **Data changes:** none yet (loader reads what exists; Cycle 4 adds the keys).
  Wait — the golden file needs `starting_sap`/`starting_fertility` for
  `EconomyConfig_LoadsGoldenData` to pass: **add the two keys to `data/fertility.json`
  now** (additive, top level): `"starting_sap": 120, "starting_fertility": 0.2`
  (fraction scale 0–1, Risk #8). `fertility_bands` unchanged; ArchitectureTests
  presence-only guard stays green.
- **Verify:** `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Sim.Tests --filter EconomyConfig` — red → green.

### Cycle 3: Run wiring — Appendix B starting state + wave rewards

- **Failing tests** (`EconomyTests.cs`):
  - `Run_StartingState_AppendixB` — `new Run(seed: 1234, dataRoot: GoldenDataDir)`
    → `State.Sap.Amount == 120`, `State.Compost.Amount == 0`,
    `State.Fertility.Value == 0.2`, `State.SapLevel == 100` (map-sourced, untouched
    by wallet init) (AC-10).
  - `Run_MissingFertilityJson_FailsFast` — temp root with maps+enemies+waves but no
    fertility.json → raw `FileNotFoundException` (decision 5/6, mirrors
    `RunDataRootTests` per-file behavior).
  - `Run_MissingStartingKeys_FailFast` — temp root with a fertility.json stripped of
    `starting_sap` → `MapLoadException` (AC-10: Appendix B state can never regress
    silently).
  - `GrantWaveReward_Wave1_Adds30_FromData` — `run.Sim.GrantWaveReward(1)` →
    Sap 120 → 150 (from `data/waves/heartwood.json`), `SapLevel` unchanged (AC-5/AC-7).
  - `GrantWaveReward_UnknownWave_NoGrant` — `GrantWaveReward(12)` → no change (AC-5).
  - `Run_TrickleRate_ReadsFromData` — temp root with `sap_trickle_seconds: 0.25` →
    `run.Sim.SapTricklePerSecond == 0.25` (AC-2: value traces to data, no hardcode).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Core/Sim.cs` — add `public double SapTricklePerSecond { get; set; }`
    (default 0), `public IReadOnlyDictionary<int, int> WaveSapRewards { get; set; }`
    (empty default), and `public void GrantWaveReward(int wave)` — grants
    `WaveSapRewards[wave]` into `State.Sap.Grant` when present, no-op otherwise.
  - `src/Bloomfall.Sim/Run.cs` — after the existing waves block: load
    `EconomyConfig` from `data/fertility.json`; set `sim.SapTricklePerSecond`,
    `sim.State.Sap.Amount = startingSap`, `sim.State.Fertility.Value = startingFertility`
    (Compost stays 0). In the existing waves parse, also collect every wave's
    `sap_reward` into a `Dictionary<int,int>` and set `sim.WaveSapRewards`.
- **Data changes:** none (keys added in Cycle 2).
- **Verify:** `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Sim.Tests --filter "StartingState|WaveReward|TrickleRate|MissingFertility|MissingStartingKeys"` — red → green.

### Cycle 4: Combat-gated sap trickle in Sim.Step

- **Failing tests** (`EconomyTests.cs`):
  - `Trickle_EmitsExactlyOneSapEvery480Ticks` — Run on golden map, `Phase = Combat`,
    480 ticks → Sap 121 (float-exact accumulator pin, decision 4).
  - `Trickle_3600Ticks_Yields7Sap` — 3600 ticks (60 s) → Sap 127 (= 120 + 7, AC-4
    lower bound) **and** `SapLevel == 88` (M0-002 leak-only pin; proves trickle left
    Sap Level alone, AC-7).
  - `Trickle_5400Ticks_Yields11Sap` — 5400 ticks (90 s) → Sap 131 (= 120 + 11,
    AC-4 upper bound; band 7–11 per GDD §7).
  - `Trickle_ScoutingAndTending_ZeroAccrual` — phase `Scouting` (default) + 3600
    ticks → Sap stays 120; set `Tending` + 600 ticks → still 120 (AC-3, strict
    Combat gate, decision 2).
  - `Trickle_AccumulatorPreservedAcrossFreeze` — Combat 479 ticks → Sap 120;
    Tending 120 ticks → Sap 120 (frozen: caller stops advancing / zero accrual,
    ARCHITECTURE §3.1); Combat 1 tick → Sap 121 (accumulator carried over, not reset).
  - `SapSpend_DoesNotTouchSapLevel` — `run.Sim.State.Sap.Spend(50)` on the golden
    Run → Sap 70, `SapLevel == 100` (AC-7; wallets hold no Sap Level reference).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Core/Sim.cs` — private `double _trickleAccum`; in `Step()`,
    after the existing spawn/move/leak/defeat steps, replace the
    `TODO (§3.1): sap trickle (1/8s)` stub with the combat-gated trickle block
    (decision 4 arithmetic; keep the remaining TODO items — corpse decay, combat,
    tool cooldowns — for later stories). Gate: `State.Phase == RunPhase.Combat &&
    SapTricklePerSecond > 0`. Trickle sits after the heartwood-null early return
    (trickle is drawn from the Heartwood; empty default map keeps `SimTests` green).
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Sim.Tests --filter Trickle` — red → green; then full
  `dotnet test tests/Bloomfall.Sim.Tests`.

### Cycle 5: Determinism + full regression

- **Failing tests** (`EconomyTests.cs`):
  - `SameSeed_IdenticalEconomyState` — two `Run`s, seed 1234, golden dataRoot, both
    `Phase = Combat`, both advanced 3600 ticks via `AdvanceTicks`; assert equal
    `Sap.Amount`, `Compost.Amount`, `Fertility.Value`, `SapLevel`, `Wave`, `Phase`
    (AC-8; trickle is pure arithmetic — no new RNG stream needed).
- **Minimal implementation:** none expected (trickle is deterministic by
  construction); if the double-run diverges, fix the accumulator to the pinned
  arithmetic rather than adding state.
- **Regression gate (all pre-existing suites must stay green):**
  `SimTests`, `EnemyMarchTests`, `FlowFieldTests`, `MapGridLoaderTests`, `RngTests`,
  `RunDataRootTests`, `ArchitectureTests` (incl. `SimProject_HasZeroGodotReferences`,
  `DataFiles_ParseAndKeepExpectedShape` with the two additive fertility.json keys).
- **Verify:** `dotnet build BLOOMFALL.sln` and
  `dotnet test tests/Bloomfall.Sim.Tests` — full suite green.

## Branch

`sdlc/M1-001-sap-compost-wallets` (per pipeline convention; orchestrator owns the
`branch` tracker key).

## Out of scope for this task

- Corpse decay / Compost sources (M1-003 corpses, M2-001 decay) — wallets exist,
  decay wiring doesn't.
- Leech conversion + Leacher bleed 2/s and the 8 Sap/wave/hybrid cap (M3+/M5);
  only the named `SapWallet.Grant` seam exists.
- Soft-lock guard (+5 Sap/10s, Appendix B) — M3-002.
- Phase state machine (Scouting→Combat→Tending transitions) — M3-001; tests set
  `State.Phase` directly.
- Fertility band → growth-multiplier consumption (M2 growth systems); meter only.
- Heartwood regen +1 Sap Level/15s (§3.6 proposed default).
- `data/fertility.json` schema changes beyond `starting_sap`/`starting_fertility`.

## Risks / fallbacks

1. **Float accumulation at 480 ticks.** `0.125 × (1f/60f)` in double ≈ 0.0020833334
   per tick; 480 ticks ≈ 1.00000005 ≥ 1.0 → exactly 1 Sap, remainder ~5.1e-8.
   3600 ticks → 7 Sap + 0.5 remainder; 5400 → 11 Sap + 0.25 remainder. If the
   pins drift, keep the `double` accumulator and the `while >= 1.0` drain — do not
   switch to integer-tick counting (would hardcode the 8 s period).
2. **RunState shape change breaks serialization consumers.** Only
   `SimTests.RunState_SerializesAndRoundTrips` touches the changed fields today
   (verified by grep: `Hud.cs` reads `SapLevel` only); adapt it in Cycle 1 and keep
   wallets as plain `{ get; set; }` classes so System.Text.Json round-trips them.
3. **Phase never becomes Combat in a real run until M3-001.** Trickle is therefore
   unobservable outside tests; the strict `== Combat` gate (never "not Tending") is
   the contract M3-001 will honor.
4. **`sap_trickle_seconds` re-authored as `8`.** Sanity guard (rate > 1.0 →
   `trickle_rate_out_of_range`) fails loudly instead of silently yielding 8 Sap/s;
   rename is a later data story.
5. ** fertility.json missing-file behavior.** Raw `FileNotFoundException` matches
   the enemies/waves precedent pinned in `RunDataRootTests`; the map stays the only
   file wrapped at file level. Do not "fix" this inconsistency in this story.
6. **Godot export builds.** `data/fertility.json` changes this story → run
   `dotnet run --project tools/SyncData` before any Godot export build (AGENTS.md
   stale-assembly checklist); sim tests read `data/` directly and need no SyncData.
7. **Knowledge-base alignment.** M0-001 (loader contract, ArchitectureTests gotchas),
   M0-002 (RunState shape, float-exact pins, SyncData nit), M0-003 (`Run(seed,
   dataRoot)` resolution — all economy tests use the repo-root walk or an explicit
   dataRoot). No economy-specific prior learnings exist yet.