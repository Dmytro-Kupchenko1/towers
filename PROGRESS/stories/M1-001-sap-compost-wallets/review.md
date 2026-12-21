---
story-key: M1-001-sap-compost-wallets
step: 6
subject: impl-report.md + impl-plan.md + impl-plan-evaluation.md
subject-revision: 819f724 + 0d59e480 + c33ade1e + 5203f206
produced-at: 2026-12-21T12:05:10Z
---

# Review: M1-001-sap-compost-wallets

## Verdict: APPROVED

## Findings

No BLOCKER, MAJOR, or MINOR findings. The diff matches the approved plan
(cycles 1–5, all pinned design decisions honored) and every AGENTS.md boundary.

- **NIT** — `src/Bloomfall.Sim/Core/Sim.cs:109`: pre-existing CS8600 warning
  (`EnemyStats.TryGetValue` null-literal conversion, old line ~82 — outside this
  story's diff hunks). Unchanged by this story; out of scope to fix here. The
  impl-report's "1 pre-existing warning CS8600, unchanged" claim is accurate
  (verified with `--no-incremental` rebuild; the incremental solution build
  shows 0 warnings because nothing recompiles).
- **NIT** — `data/fertility.json` has no trailing newline; matches the
  pre-existing file style (the original also lacked one). Consistent, no action.

### AC checklist (all verified by `dotnet test tests/Bloomfall.Sim.Tests`, 78/78)

| AC | Evidence |
|---|---|
| AC-1 Economy types owned by RunState, serializable | `RunState_Wallets_SerializeRoundTrip`; adapted `SimTests.RunState_SerializesAndRoundTrips` |
| AC-2 Trickle rate from data, fail-fast | `EconomyConfig_LoadsGoldenData`, `EconomyConfig_MissingKeys_FailFast` (3 cases), `EconomyConfig_TrickleRateAboveOne_FailsLoudly`, `Run_TrickleRate_ReadsFromData` (temp-root mutation proves data-traceability) |
| AC-3 Trickle combat-only | `Trickle_ScoutingAndTending_ZeroAccrual` + Combat-phase pins; strict `== RunPhase.Combat` gate in `Sim.Step` (never "not Tending") |
| AC-4 Yield 7–11 Sap / 60–90 s | `Trickle_3600Ticks_Yields7Sap`, `Trickle_5400Ticks_Yields11Sap`, `Trickle_EmitsExactlyOneSapEvery480Ticks` (float pin held exactly: 0.125 × 1/60 × 480 ≈ 1.00000005) |
| AC-5 Wave reward hook | `GrantWaveReward_Wave1_Adds30_FromData` (120→150 from `data/waves/heartwood.json`), `GrantWaveReward_UnknownWave_NoGrant` |
| AC-6 Wallet floor 0, Fertility clamp 0–1 | `SapWallet_SpendBelowBalance_ClampsToZero`, `CompostWallet_SpendBelowBalance_ClampsToZero`, `FertilityMeter_Add_ClampsTo01` |
| AC-7 Sap ≠ Sap Level | `SapSpend_DoesNotTouchSapLevel`; `SapLevel == 88` leak-only pin inside the 3600-tick test; wallets hold no Sap Level reference |
| AC-8 Determinism | `SameSeed_IdenticalEconomyState` (double Run, same seed/ticks; pure arithmetic, no RNG) |
| AC-9 No Godot in Sim | `ArchitectureTests.SimProject_HasZeroGodotReferences` green in the 78/78 run; new Economy files are net8.0 Sim |
| AC-10 Appendix B starting state, data-driven | `Run_StartingState_AppendixB` (Sap 120 / Compost 0 / Fertility 0.2 / SapLevel 100 map-sourced), `Run_MissingStartingKeys_FailFast`, `Run_MissingFertilityJson_FailsFast` |

### Convention review

- **Zero Godot in `Bloomfall.Sim`:** new `Economy/` types and loader are pure
  net8.0; guard test green.
- **Determinism:** trickle is `+ × ÷` only (double accumulator, `while >= 1.0`
  drain — pinned arithmetic per plan decision 4); accumulator is transient `Sim`
  state (`_trickleAccum`), not serialized, mirroring `_nextEnemyId`.
- **RunState serializable:** wallets/meter are plain `{ get; set; }` classes with
  default ctors — round-trip tested (mercy checkpoint/replay contract).
- **Data-driven constants:** rate + `starting_sap`/`starting_fertility` from
  `data/fertility.json` (additive keys only; `fertility_bands` untouched); wave
  rewards read from `data/waves/heartwood.json` `sap_reward` where the data
  lives (plan Risk #4 resolution). No numbers invented in C#.
- **Loader contract:** `EconomyConfig.Load` follows the M0-001
  `"{path}: [{rule_id}] {field} — {detail}"` contract; missing file → raw
  `FileNotFoundException` (matches enemies/waves precedent, plan decision 5);
  fertility.json loads last in `Run` (decision 6, keeps `RunDataRootTests` pins).
- **Scope:** plan's out-of-scope list honored (no corpse decay, Leech cap,
  soft-lock guard, phase machine, fertility consumption, Heartwood regen). No
  dead code; the `TODO (§3.1)` stub was replaced with the trickle block and the
  remaining TODO items correctly retained.
- **`.tscn` eyeball (skill AC 4):** `git diff origin/main...HEAD -- '*.tscn'`
  is empty — no scene changes, no binding-stripping risk.
- **Prior knowledge:** no economy-specific learnings in `PROGRESS/knowledge/`;
  M0-001/M0-002/M0-003 conventions correctly reflected.

## Verification

Re-run independently at review time (working tree = committed state f531af7):

- `dotnet build BLOOMFALL.sln` — **0 errors** (incremental); forced
  `src/Bloomfall.Sim --no-incremental` rebuild confirms exactly 1 warning:
  pre-existing CS8600 at Sim.cs:109 (see Findings).
- `dotnet test tests/Bloomfall.Sim.Tests` — **78/78 passed** (58 baseline + 20 new).
- `dotnet test tests/Bloomfall.Game.Tests` — **19/19 passed**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **56/56 passed**.
- **SyncData:** `dotnet run --project tools/SyncData` re-run;
  `data/fertility.json` and `src/Bloomfall.Game/res/data/fertility.json` are
  byte-identical (diff empty). Stale-assembly checklist done for the smoke run
  below (SyncData → build → headless run).
- **Godot headless smoke gate (active — diff touches `data/`):**
  - `dotnet build src/Bloomfall.Game` — 0 errors.
  - `/Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` from
    `src/Bloomfall.Game`, wall-clock kill at 12 s: pipeline exit **143** (SIGTERM
    kill of the still-running engine — the expected timeout-kill outcome; macOS
    lacks `timeout`, emulated with background kill, same regime as the impl's
    recorded 124).
  - Error scan: **0 hits** for `SCRIPT ERROR` / `Invalid set index` /
    `null instance` / `Cannot instantiate C# script`.
  - `Bloomfall sim tick` present: **11 log lines** (ticks up to 660).
  - Log: `/tmp/godot-smoke-m1-001-review.log`.
  - Phase is Scouting until M3-001, so no trickle is observable in the live run
    — expected (impl-plan Risk #3).
- **GUI frame capture (skill AC 2):** not required — this story has no AC phrased
  as a visible outcome (story-plan: every AC is test-verifiable, none marked
  manual); the headless smoke gate above is the hard requirement and passed.
- **CI:** checked after PR creation (see below).

## Commit

- `f531af7` — `feat(sim): Sap/Compost wallets + fertility meter + combat-gated sap trickle (M1-001-sap-compost-wallets)` (18 files: 4 new Economy types + EconomyConfig, RunState/Sim/Run wiring, 2 additive data keys + res sync, EconomyTests.cs (20 tests) + adapted SimTests.cs, PROGRESS board state via storyboard, story artifacts).
- `docs(sdlc): M1-001 review.md (step 6)` — this artifact (see git log).

## PR

- https://github.com/Dmytro-Kupchenko1/towers/pull/6 (base `main`, head
  `sdlc/M1-001-sap-compost-wallets`; not merged — human review/merge).
- CI (best-effort, checked once at creation): 3 jobs **pending** —
  `build-test`, `data-sync`, `godot-boot` (run
  https://github.com/Dmytro-Kupchenko1/towers/actions/runs/50796943793). Not
  blocking; `in test` covers awaiting CI/human verification.

## Escalation

None — no BLOCKER/MAJOR findings; all verification gates green.