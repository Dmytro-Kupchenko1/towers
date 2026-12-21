---
story-key: M1-001-sap-compost-wallets
step: 4
subject: impl-plan.md + story.md + story-plan.md + story-evaluation.md
subject-revision: 819f724 + c33ade1e + 87f0cc72 + 1dff3cbe + a1661e98
evaluated-at: 2026-12-21T11:45:00Z
---

# Implementation Plan Evaluation: M1-001-sap-compost-wallets

## Verdict: APPROVED

All six checklist items PASS. The plan is grounded in the repo as verified
against HEAD `819f724` source/data, covers all 10 ACs with concrete tests in
test-first cycles, and honors every hard boundary (zero Godot in Sim, data-driven
numbers, deterministic arithmetic, serializable RunState).

## Checklist results

1. **Coverage — PASS.** All 10 ACs from `story-plan.md` map to ≥1 test in the
   criterion→test table: AC-1 (`RunState_Wallets_SerializeRoundTrip` + adapted
   `SimTests`), AC-2 (`EconomyConfig_*` + `Run_TrickleRate_ReadsFromData` temp-root
   mutation), AC-3 (`Trickle_Combat_YieldsSap` / `Trickle_ScoutingAndTending_ZeroAccrual`),
   AC-4 (3600→7 / 5400→11 / 480-tick emission pins), AC-5 (`GrantWaveReward_Wave1_Adds30_FromData`
   + unknown-wave no-op), AC-6 (floor/clamp tests), AC-7 (`SapSpend_DoesNotTouchSapLevel`
   + `SapLevel == 88` pin inside the 3600-tick test), AC-8 (`SameSeed_IdenticalEconomyState`),
   AC-9 (existing `SimProject_HasZeroGodotReferences` guard, verified present at
   ArchitectureTests.cs line 29), AC-10 (`Run_StartingState_AppendixB` + missing-key/
   missing-file fail-fast).

2. **TDD ordering — PASS.** Every cycle (1–5) states failing tests first, then minimal
   implementation, then verify; Cycle 1's red is an accepted compile-error red. The two
   `SimTests` that touch the changed RunState fields are explicitly adapted in Cycle 1
   so the suite stays green between cycles — verified these are exactly the two tests
   (`RunState_SerializesAndRoundTrips`, `SameSeed_Advance_IdenticalState`) and that no
   other consumer breaks: `Hud.cs` reads `SapLevel` only (grep-verified), so the Game
   project is unaffected by the shape change (plan Risk #2 confirmed). Cycle 2's inline
   "Wait —" resolves cleanly within the cycle: the two additive `starting_sap`/
   `starting_fertility` keys are added there, before Cycle 3's `Run_StartingState_AppendixB`
   needs them — ordering is consistent.

3. **Realism — PASS.** All referenced files verified: `src/Bloomfall.Sim/Economy/` exists
   (`.gitkeep` only, as claimed); `RunState.cs` holds raw `int Sap`/`int Compost`/`double Fertility`
   + `SapLevel = 100`; `Sim.cs` carries the `TODO (§3.1): sap trickle (1/8s)` stub after the
   heartwood-null early return; `Run.cs` wires map→enemies→waves with the map-level
   `MapLoadException` wrap and raw `FileNotFoundException` for enemies/waves (matches
   decisions 5/6 and `RunDataRootTests` pins); `TickClock.Dt = 1f/TickRate` (60 Hz);
   `RunPhase` has Combat/Tending; `data/fertility.json` has `sap_trickle_seconds: 0.125`
   and no starting-state keys; `data/waves/heartwood.json` carries `sap_reward` 30→90 for
   waves 1–11. Verification commands are exactly `dotnet build BLOOMFALL.sln` /
   `dotnet test tests/Bloomfall.Sim.Tests`; the per-cycle `--filter` runs are the same
   command (AGENTS.md-sanctioned) with the full suite gated in Cycle 5.

4. **Boundaries — PASS.** New code lives in the net8.0 zero-Godot Sim project
   (`Economy/`, `Core/`); the existing Godot-reference guard covers the new files. All
   numbers are data-driven: trickle rate + starting Sap/Fertility from `data/fertility.json`
   (two additive keys, ArchitectureTests guard verified presence-only for `fertility_bands`
   at ArchitectureTests.cs line 79, so additive keys stay green), wave rewards from
   `data/waves/heartwood.json` where the data actually lives (Risk #4 resolution matches
   story-plan); Compost = 0 is the wallet default, justified as not a tuning constant.
   Fertility clamp 0.0–1.0 matches the `fertility_bands` scale; `starting_fertility: 0.2`
   authored as a fraction per Risk #8. New systems wired from `Run.cs` (fertility.json
   loaded last, keeping existing per-file exception pins intact).

5. **Determinism — PASS.** Trickle is pure arithmetic (`+ × ÷`, no RNG, no transcendentals —
   §3.14/AGENTS.md); the double accumulator is transient `Sim` state (like `_nextEnemyId`),
   not serialized. Float pins re-verified independently: `0.125 × (1f/60f)` ≈ 0.0020833334/tick;
   480 ticks ≈ 1.00000005 ≥ 1.0 → exactly 1 Sap; 3600 → 7.5000004 → 7 Sap; 5400 →
   11.2500006 → 11 Sap — the AC-4 band and the 480-tick pin hold, matching the M0-002
   float-exactness regime. RunState stays fully serializable: wallets are plain
   `{ get; set; }` classes (default ctor → System.Text.Json round-trip, mirroring the M0-002
   `Vec2i` note) with a dedicated round-trip test (mercy-checkpoint contract).

6. **Size — PASS.** One coherent PR: three small Economy types + RunState shape change +
   EconomyConfig loader + Run wiring + trickle step + two additive data keys + one new test
   file + two adapted SimTests. Scope-out list correctly defers corpse decay, Leech/bleed cap,
   soft-lock guard, phase machine, fertility consumption, and Heartwood regen to their
   owning stories; no hidden mega-features.

## Notes for implementer (non-blocking)

- **Cycle 2 drafting artifact:** the "Wait —" paragraph inside Cycle 2 is a leftover from
  drafting; its resolution (add the two keys to `data/fertility.json` in Cycle 2) is correct
  and consistent with Cycle 3's dependencies. Implement as written.
- **`sap_trickle_seconds` semantics:** keep the code comment pinning the rate reading
  (0.125 Sap/s ≡ 1 Sap/8 s, GDD §7 line 140) and the `trickle_rate_out_of_range` sanity
  guard (rate > 1.0 fails loudly) — a re-authoring to `8` must error, not silently yield
  8 Sap/s.
- **Phase gate:** strictly `Phase == RunPhase.Combat`, never "not Tending"; tests set
  `State.Phase` directly since the phase machine is M3-001.
- **SyncData:** `data/fertility.json` changes this story → run `dotnet run --project
  tools/SyncData` before any Godot export build (stale-assembly checklist, AGENTS.md).
  Sim tests read `data/` directly and need no SyncData.
- **Knowledge alignment confirmed:** M0-001 (loader contract), M0-002 (RunState shape,
  float-exact pins, SapLevel 100→88 leak pin, SyncData nit), M0-003 (`Run(seed, dataRoot)`
  resolution) are all correctly reflected; no economy-specific prior learnings exist.