---
story-key: M1-001-sap-compost-wallets
step: 1
subject: story.md
subject-revision: 819f724 + 87f0cc72
produced-at: 2026-12-21T09:35:12Z
---

# Story Plan: M1-001-sap-compost-wallets

## Restated story

As a developer, I want `SapWallet` / `CompostWallet` / `FertilityMeter` in
`Bloomfall.Sim/Economy/`, owned by `RunState`, wired into `Run`/`Sim` with the §7.1
numbers loaded from `data/fertility.json` (and the wave-reward table from
`data/waves/heartwood.json`), initialized to the GDD Appendix B starting state
(120 Sap, 0 Compost, Fertility 20%), so that planting/feeding have real costs,
income exists (trickle + wave rewards), the pools stay distinct from Heartwood
Sap Level, and the whole economy is deterministic and testable.

## Acceptance criteria

Each is verifiable by `dotnet test tests/Bloomfall.Sim.Tests` unless marked manual.

1. **Economy types exist** — `Bloomfall.Sim/Economy/SapWallet.cs`,
   `CompostWallet.cs`, `FertilityMeter.cs` (ARCHITECTURE §2 layout). `RunState`
   holds wallet/meter instances (or equivalent owned members) replacing direct
   raw `Sap`/`Compost`/`Fertility` mutation paths; `RunState` stays fully
   serializable (mercy checkpoint/replay contract, AGENTS.md).
2. **Trickle rate comes from data** — trickle rate is read from
   `data/fertility.json` key `sap_trickle_seconds` (currently `0.125`, i.e.
   0.125 Sap/s ≡ 1 Sap per 8 s, GDD §7). No hardcoded `1/8` or `0.125` in sim
   rule code; a missing/invalid key fails fast with the established loader
   exception contract (M0-001 pattern: `"{path}: [{rule_id}] {field} — {detail}"`).
3. **Trickle is combat-only** — Sap accrues only while `RunState.Phase ==
   RunPhase.Combat`; zero accrual in `Scouting`/`Tending`/`Victory`/`Defeat`
   (ARCHITECTURE §3.1: tending = zero tick advancement, caller stops calling
   `Advance`; the gate makes the rule explicit regardless of caller).
4. **Trickle yield matches GDD §7** — over a 60–90 s combat window (3600–5400
   ticks at 60 Hz), floor-accumulated trickle yields 7–11 Sap (60 s × 0.125 =
   7.5 → 7; 90 s × 0.125 = 11.25 → 11). Integer Sap only; deterministic
   fractional accumulator, no RNG, no transcendentals (§3.14).
5. **Wave reward hook** — a `GrantWaveReward(wave)`-style entry point grants the
   `sap_reward` for that wave read from `data/waves/heartwood.json` (wave 1 = +30,
   already in the data file); unknown wave → no grant (full 12-wave director lands
   in M3-002). Reward is added to the Sap wallet, never touches `SapLevel`.
6. **Wallet floor at 0** — spending below balance clamps to 0 (no negative Sap or
   Compost); `FertilityMeter` clamps Fertility to 0–100% (0.0–1.0), soft constant
   per story (GDD §7.1 bands are 0.0–1.0).
7. **Sap ≠ Sap Level (§7 naming rule)** — all trickle/reward/spend operations
   leave `RunState.SapLevel` untouched; leak damage remains the only Sap Level
   mutator (existing M0-002 behavior preserved).
8. **Determinism** — same seed + same tick sequence → identical wallet/fertility
   state (trickle is pure arithmetic; no new RNG stream needed). Verified by
   running the same scenario twice and comparing state.
9. **No Godot in Sim** — new Economy code has zero Godot references; existing
   `SimProject_HasZeroGodotReferences` guard stays green.
10. **Appendix B starting state, data-driven** — at run construction the wallets/meter
    initialize to **Sap = 120, Compost = 0, Fertility = 0.2 (20%)** (GDD Appendix B
    line 413, confirmed in CONSISTENCY_AUDIT.md "Starting state" row). Sap and
    Fertility come from two new `data/fertility.json` keys — `starting_sap: 120` and
    `starting_fertility: 0.2` — loaded through the same fail-fast contract as
    `sap_trickle_seconds`; Compost = 0 stays the existing wallet default (no new key,
    not a tuning constant). `SapLevel = 100` interplay unchanged: it is initialized
    from the map's Heartwood record (`data/maps/heartwood.json`, sap 100), not from
    fertility.json, and is untouched by wallet init (AC-7). M1-002 (planting, which
    spends Sap) therefore inherits a 120-Sap economy.

## Scope

**In:**
- `src/Bloomfall.Sim/Economy/` — `SapWallet`, `CompostWallet`, `FertilityMeter`.
- `RunState` wiring: wallets/meter owned by state, serializable shape preserved.
- Trickle in `Sim.Step` (replaces the `TODO (§3.1): sap trickle (1/8s)` stub),
  gated on `Phase == Combat`.
- Economy data loader: read `sap_trickle_seconds` from `data/fertility.json`
  (and wave `sap_reward` from `data/waves/heartwood.json`), wired from `Run.cs`
  following the M0-001 fail-fast loader convention.
- **Appendix B starting state (scoped in per step-2 evaluation):** add two keys to
  `data/fertility.json` — `starting_sap: 120`, `starting_fertility: 0.2` — and
  initialize `SapWallet`/`FertilityMeter` from them at run construction (Compost
  stays 0 by default). Missing/invalid keys fail fast with the M0-001 contract.
- Wave reward hook (wave 1 = +30 from existing data; table-driven for all waves
  already present).
- Tests in `tests/Bloomfall.Sim.Tests`.

**Out:**
- Corpse decay / Compost *sources* (M1-003 corpses, M2-001 decay) — wallets exist,
  decay wiring doesn't.
- Leech conversion and Leacher bleed 2/s + wave-reward cap (M3+/M5; story context
  says cap enforced later).
- Soft-lock guard (+5 Sap/10s, Appendix B) — M3-002 wave director story.
- Full phase state machine (Scouting→Combat→Tending transitions) — M3-001; this
  story gates on the existing `RunPhase` enum, tests set phase directly.
- Fertility band → growth-multiplier consumption (M2 growth systems); meter only.
- Heartwood regen +1 Sap Level/15s (§3.6 proposed default) — not in this story.
- `data/fertility.json` schema changes beyond the two starting-state keys above
  (`starting_sap`, `starting_fertility`); no other new constants invented.

## Touchpoints

- `src/Bloomfall.Sim/Economy/` (new folder): `SapWallet.cs`, `CompostWallet.cs`, `FertilityMeter.cs`, plus an economy config loader (e.g. `EconomyConfig.cs` or `FertilityDataLoader.cs`).
- `src/Bloomfall.Sim/Core/RunState.cs` — replace/own raw `Sap`/`Compost`/`Fertility` fields with wallet/meter instances initialized from the Appendix B starting state; keep serializable. Also fix the `Sap` doc comment ("Trickle source: Heartwood Sap Level") so it doesn't imply trickle decrements Sap Level (evaluator note).
- `src/Bloomfall.Sim/Core/Sim.cs` — trickle step in `Step()` (combat-gated), replacing the §3.1 TODO.
- `src/Bloomfall.Sim/Run.cs` — wire economy data load (fertility.json incl. starting-state keys + waves/heartwood.json rewards) with fail-fast contract.
- `data/fertility.json` — **written**: add `starting_sap: 120` and `starting_fertility: 0.2` (GDD Appendix B line 413); `sap_trickle_seconds` and `fertility_bands` remain read-only. `data/waves/heartwood.json` — read-only consumption (`sap_reward` exists today).
- `tests/Bloomfall.Sim.Tests/` — new `EconomyTests.cs` (or similar); existing `SimTests`/`RunDataRootTests` must stay green.
- Possibly `tests/Bloomfall.Sim.Tests/ArchitectureTests.cs` — only if a new data-shape guard is wanted (existing guard already requires `fertility_bands` in fertility.json, still satisfied).

## Dependencies & constraints

- **depends-on:** `M0-002-flow-field-enemy-march` — `state: done` (verified in its
  frontmatter). No unresolved dependencies.
- **GDD §7/§7.1** (source of truth for numbers): trickle 1 Sap/8 s combat-only,
  ~7–11 Sap/wave; wave rewards +30 (w1) → +90 (w11), Appendix B; Fertility bands
  0–100%; Leech conversion cap 8 Sap/wave/hybrid (enforced later).
- **GDD Appendix B (line 413) + CONSISTENCY_AUDIT.md "Starting state" row:** run
  starts at 120 Sap, 0 Compost, Heartwood 100 Sap Level, Fertility 20% — pinned
  by AC-10 with data-driven keys.
- **ARCHITECTURE §3.6** (economy contracts), **§3.14** (determinism: named RNG
  streams, `+ − × ÷ sqrt` only — trickle needs no RNG at all), **§2** (Economy/
  folder layout), **§8** (M1 exit: wallets exist; M3 owns phase machine/rewards
  table/soft-lock).
- **ARCHITECTURE §3.1** (phase): tending = zero tick advancement; trickle is
  combat-only.
- **Hard boundaries:** `Bloomfall.Sim` is net8.0, zero Godot references; all
  numbers from `data/` JSON; `RunState` fully serializable; `tools/SyncData`
  must run before any Godot export build (data consumed at runtime via
  `Run(seed, dataRoot)`).
- **Loader convention (M0-001 knowledge):** fail fast with
  `MapLoadException`-style `(path, field, ruleId)` contract for missing files/keys.

## Risks & open questions

1. **`sap_trickle_seconds` semantics are ambiguous by name.** Value is `0.125`,
   which equals 1/8 — i.e. Sap *rate per second* (0.125 Sap/s ≡ 1 Sap per 8 s),
   NOT "seconds per Sap" (that would be 8 and yield 8 Sap/s, contradicting GDD).
   The AC-4 test band (7–11 Sap over 60–90 s) confirms the rate reading. Plan
   pins: interpret as Sap-per-second rate; document in code comment. If the key
   is ever re-authored as `8`, the loader contract should surface it rather than
   silently yield 8 Sap/s — consider a sanity guard (rate ≤ 1 Sap/s) or rename
   in a later data story.
2. **Phase never becomes `Combat` today.** The phase state machine is M3-001;
   `RunState.Phase` defaults to `Scouting` and nothing transitions it. Trickle
   gated on `Combat` is therefore unobservable in a real run until M3-001. Tests
   must set `State.Phase = RunPhase.Combat` directly. Risk: implementer gates on
   "not Tending" instead and leaks trickle into Scouting — AC-3 pins Combat-only.
3. **RunState serialization shape change.** Replacing raw fields with wallet
   objects touches the serializable-state contract (mercy checkpoint/replay,
   M3-003). Keep wallets simple (int amount + meter double) and verify
   round-trip serializability in tests, mirroring M0-002's `Vec2i` round-trip note.
4. **Wave reward source split.** Story AC says constants come from
   `data/fertility.json`, but wave rewards live in `data/waves/heartwood.json`
   (`sap_reward`). Plan reads rewards from the waves file (where the data
   actually is); fertility.json supplies trickle. No numbers invented.
5. **Integer vs fractional Sap.** GDD trickle is 1/8 s; at 60 Hz that's 0.125
   Sap/tick·8s… use a fractional accumulator (double) emitting integer Sap when
   it crosses ≥1. Float determinism: `0.125` is exact in binary float, and the
   §3.14 contract allows `× ÷` — safe; pin the accumulator arithmetic in tests.
6. **Leech/bleed cap (8 Sap/wave/hybrid) deliberately deferred** — do not stub a
   half-cap that M5 will have to rewrite; leave a named seam (wallet `Grant`
   entry point) only.
7. **Knowledge-base relevance:** M0-001 (loader exception contract, ArchitectureTests
   gotchas), M0-002 (RunState shape, data conventions, float-exact march pins),
   M0-003 (`Run(seed, dataRoot)` path resolution — tests must use the repo-root
   walk or explicit dataRoot). No economy-specific prior learnings exist yet.
8. **Starting-state schema lift (new in revision).** `data/fertility.json` gains
   `starting_sap`/`starting_fertility` — the first schema change this story makes.
   The existing `ArchitectureTests` guard only requires the `fertility_bands` key,
   so additive keys stay green; no existing key is renamed or removed. If the keys
   are missing, the loader must fail fast (not silently default to 0) so the
   Appendix B state can never regress silently. `starting_fertility: 0.2` must be
   authored as a 0–1 fraction to match the `fertility_bands` scale (0.0–1.0), not
   as `20`.

## Suggested test strategy

Project: `tests/Bloomfall.Sim.Tests` (xunit, headless, no Godot — Node2D crashes
headless xunit; keep everything in the pure sim core).

- **Unit — wallets/meter:** floor at 0 on overspend; Fertility clamp 0.0/1.0;
  integer-only amounts; serializability round-trip of the new RunState shape.
- **Unit — trickle math:** accumulator at 0.125 Sap/s emits exactly 1 Sap every
  8 s of combat ticks (480 ticks); 3600 ticks → 7 Sap, 5400 ticks → 11 Sap
  (AC-4 band).
- **Integration — phase gating:** via `Run`/`Sim` on the golden map (or a
  constructed `Sim` with inline stats, per existing test patterns): phase
  `Combat` + 3600–5400 ticks → 7–11 Sap; phase `Scouting`/`Tending` → 0 Sap.
- **Integration — frozen tending:** no `Advance` call during Tending → zero
  accrual (ARCHITECTURE §3.1); resume Combat → accrual continues from where it
  left off (accumulator preserved).
- **Wave reward:** grant wave 1 → Sap +30 (from data); unknown wave → no change;
  `SapLevel` unchanged by every grant/spend (AC-7).
- **Data loader:** missing `sap_trickle_seconds` / malformed file → fail-fast
  exception with the M0-001 message contract; values trace to `data/` (no
  hardcoded constants — assert by mutating a temp data root).
- **Starting state (AC-10):** constructing a `Run` on the golden map yields
  Sap = 120, Compost = 0, Fertility = 0.2, SapLevel = 100 (map-sourced, unchanged
  by wallet init); missing `starting_sap`/`starting_fertility` in a temp data root
  → fail-fast exception.
- **Determinism:** same seed + same tick sequence twice → identical wallet/
  fertility state (AC-8).
- **Regression:** existing `SimTests`, `EnemyMarchTests`, `RunDataRootTests`,
  `ArchitectureTests` stay green; full `dotnet build BLOOMFALL.sln` +
  `dotnet test tests/Bloomfall.Sim.Tests`.