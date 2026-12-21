---
story-key: M1-001-sap-compost-wallets
step: 5
subject: impl-plan.md + impl-plan-evaluation.md
subject-revision: 819f724 + c33ade1e + 5203f206
produced-at: 2026-12-21T11:58:06Z
---

# Implementation Report: M1-001-sap-compost-wallets

## Branch

`sdlc/M1-001-sap-compost-wallets`, created from HEAD `819f724` (branch
`sdlc/BACKLOG-004-sdlc-smoke-gates-provenance`) so the carried-over working-tree
PROGRESS changes (INDEX.md, story.md state, M1-001 artifacts) came along
untouched. No commits made (step 6 owns that).

Baseline before work: `dotnet build BLOOMFALL.sln` 0 errors; Sim suite 58/58.

## Cycles executed

All 5 plan cycles, in order. Every cycle: failing test(s) first → RED observed →
minimal implementation → GREEN observed.

| Cycle | Tests | RED confirmed | GREEN confirmed |
|---|---|---|---|
| 1 — Wallet/meter types + RunState shape | `SapWallet_SpendBelowBalance_ClampsToZero`, `CompostWallet_SpendBelowBalance_ClampsToZero`, `FertilityMeter_Add_ClampsTo01`, `RunState_Wallets_SerializeRoundTrip` (+ adapted `SimTests.RunState_SerializesAndRoundTrips`, `SimTests.SameSeed_Advance_IdenticalState`) | Yes — compile error CS0234 (`Bloomfall.Sim.Economy` missing), as planned | Yes — full suite 62/62 |
| 2 — EconomyConfig loader | `EconomyConfig_LoadsGoldenData`, `EconomyConfig_MissingKeys_FailFast` (3 missing-key cases), `EconomyConfig_TrickleRateAboveOne_FailsLoudly` | Yes — compile error CS0246 (`EconomyConfig` missing) | Yes — filter `EconomyConfig` 3/3 |
| 3 — Run wiring (Appendix B state + wave rewards) | `Run_StartingState_AppendixB`, `Run_MissingFertilityJson_FailsFast`, `Run_MissingStartingKeys_FailFast`, `GrantWaveReward_Wave1_Adds30_FromData`, `GrantWaveReward_UnknownWave_NoGrant`, `Run_TrickleRate_ReadsFromData` | Yes — compile errors CS1061 (`GrantWaveReward`, `SapTricklePerSecond` missing) | Yes — filter 7/7 |
| 4 — Combat-gated trickle in Sim.Step | `Trickle_EmitsExactlyOneSapEvery480Ticks`, `Trickle_3600Ticks_Yields7Sap`, `Trickle_5400Ticks_Yields11Sap`, `Trickle_ScoutingAndTending_ZeroAccrual`, `Trickle_AccumulatorPreservedAcrossFreeze`, `SapSpend_DoesNotTouchSapLevel` | Yes — 4 runtime failures (Sap stuck at 120; the zero-accrual gate test passes trivially pre-change, as expected for a gate pin) | Yes — filter `Trickle` 7/7; full suite 77/77 |
| 5 — Determinism + full regression | `SameSeed_IdenticalEconomyState` | Plan-pinned "no implementation expected": test passed green on first run. To honor red→green, a temporary 1-Sap divergence injection into run B made the test fail (observed), then was removed — green restored. | Yes — full Sim suite 78/78 |

Float pins held exactly as planned (decision 4 / Risk 1): 480 Combat ticks →
exactly 1 Sap (0.125 × 1/60 accumulated 480× ≈ 1.00000005 ≥ 1.0); 3600 ticks →
7 Sap (remainder ~0.5); 5400 ticks → 11 Sap. `SapLevel == 88` after 3600 Combat
ticks is the M0-002 leak-only pin — trickle left Sap Level alone (AC-7).

## Files changed

- `src/Bloomfall.Sim/Economy/SapWallet.cs` (new) — integer Sap wallet, floor 0; `Grant`/`Spend` seam (AC-1/AC-6).
- `src/Bloomfall.Sim/Economy/CompostWallet.cs` (new) — same shape for Compost (AC-1/AC-6).
- `src/Bloomfall.Sim/Economy/FertilityMeter.cs` (new) — 0.0–1.0 fraction meter, clamped `Add` (AC-6).
- `src/Bloomfall.Sim/Economy/EconomyConfig.cs` (new) — fail-fast loader for `sap_trickle_seconds` (read as Sap-per-second rate, documented in comment) + `starting_sap`/`starting_fertility`; `trickle_rate_out_of_range` sanity guard > 1.0 Sap/s (AC-2/AC-10, Risk #1/#4).
- `src/Bloomfall.Sim/Core/RunState.cs` — raw `int Sap`/`int Compost`/`double Fertility` → wallet/meter objects (`new()` defaults, serializable); `Sap` doc comment fixed (no longer implies trickle decrements Sap Level); `SapLevel = 100` untouched (AC-1/AC-7).
- `src/Bloomfall.Sim/Core/Sim.cs` — `SapTricklePerSecond` + `WaveSapRewards` + `GrantWaveReward(int)`; private `double _trickleAccum` (transient tick state, not serialized); combat-gated trickle block replacing the `TODO (§3.1): sap trickle (1/8s)` stub, strict `== RunPhase.Combat` gate, placed after the heartwood-null early return (AC-3/AC-4/AC-5/AC-8).
- `src/Bloomfall.Sim/Run.cs` — wave parse now collects every wave's `sap_reward` into `WaveSapRewards`; `EconomyConfig` loaded from `data/fertility.json` last (map → enemies → waves → fertility, keeping RunDataRootTests per-file pins intact); wires trickle rate + Appendix B starting state (AC-2/AC-5/AC-10).
- `tests/Bloomfall.Sim.Tests/EconomyTests.cs` (new) — 20 tests covering all 10 ACs + shared helpers (RepoRoot walk, GoldenDataDir, float-exact AdvanceTicks, temp-data-root builder).
- `tests/Bloomfall.Sim.Tests/SimTests.cs` — adapted the two tests touching the changed RunState fields (wallet-object init, `.Amount`/`.Value` assertions).

## Data changes

- `data/fertility.json` — additive top-level keys only: `"starting_sap": 120`, `"starting_fertility": 0.2` (0–1 fraction matching `fertility_bands` scale, Risk #8). `sap_trickle_seconds: 0.125` and `fertility_bands` unchanged; ArchitectureTests presence-only guard stays green.
- `data/waves/heartwood.json` — read-only consumption (`sap_reward` 30→90 already present; no edits).
- `dotnet run --project tools/SyncData` ran after the data change (twice: after Cycle 2 and before the smoke gate); `src/Bloomfall.Game/res/data/fertility.json` updated accordingly.

## Full verification

- `dotnet build BLOOMFALL.sln` — 0 errors (1 pre-existing warning CS8600 in Sim.cs, unchanged by this story).
- `dotnet test tests/Bloomfall.Sim.Tests` — **78/78 passed** (58 baseline + 20 new; all pre-existing suites green: SimTests, EnemyMarchTests, FlowFieldTests, MapGridLoaderTests, RngTests, RunDataRootTests, ArchitectureTests incl. `SimProject_HasZeroGodotReferences` and the data-shape guard).
- `dotnet test tests/Bloomfall.Game.Tests` — **19/19 passed**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **56/56 passed**.
- Godot smoke gate (data/ changed → active; SyncData → build → headless run):
  - Pipeline exit 124 (wall-clock kill of the still-running engine — expected; macOS has no `timeout`, emulated with background kill, 12 s cap).
  - Error scan: 0 hits for `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`.
  - `Bloomfall sim tick` present: 11 log lines (ticks up to 660 in the window). Log: `/tmp/godot-smoke-m1-001.log`.
  - Note: Phase is Scouting until M3-001, so no trickle is observable in the live run — expected (plan Risk #3).

## Deviations from plan

None material.

- Cycle 5 had no RED phase by the plan's own design ("Minimal implementation: none expected"); a temporary divergence injection was used to observe the determinism assertion actually failing, then reverted (documented above).
- Cycle 2's non-numeric-value fail-fast rule ids (`sap_trickle_seconds_invalid`, `starting_sap_invalid`, `starting_fertility_invalid`) were not pinned by the plan (which only pinned the three `_missing` ids and `trickle_rate_out_of_range`); they follow the same M0-001 message contract. No tests required them.
- `EconomyConfig_LoadsGoldenData` asserts `StartingFertility == 0.2` as a double against the JSON literal `0.2` — exact in IEEE 754 parsing.

## Open issues

- Trickle is unobservable in a real run until M3-001 flips Phase to Combat (plan Risk #3 — tests set `State.Phase` directly; the strict `== Combat` gate is the contract M3-001 must honor).
- `sap_trickle_seconds` key name still reads as "seconds"; the > 1.0 sanity guard makes a re-authoring to `8` fail loudly, but renaming the key is a later data story (plan Risk #4).
- Wave rewards are wired table-driven for waves 1–11 present in data; the 12-wave director and soft-lock guard (+5 Sap/10s) land in M3-002.
- Stale-assembly checklist for the next GUI run: SyncData (done) → `dotnet build` (done) → restart/reload the Godot editor → run.