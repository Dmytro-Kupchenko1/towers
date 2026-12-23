---
story-key: M3-005-dream-framework-three-dreams
step: 5
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-plan.md
subject-revision: 7d2af0c + 732584e3
produced-at: 2026-12-24 00:54
---

# Implementation Report: M3-005-dream-framework-three-dreams

## Verdict

**PASS** — all 4 TDD cycles RED→GREEN confirmed; full build + all three test suites
green (Sim 284/284, Game 34/34, Tool 57/57); Godot headless smoke gate PASS.

## Branch

`sdlc/M3-005-dream-framework-three-dreams`, HEAD `8c7c327` (merge-base with main:
`7d73de1`). Split mode: RED/GREEN halves run as separate dispatches; finish ran
full verification.

## Cycles executed

| Cycle | RED commit | RED evidence | GREEN commit | GREEN evidence |
|---|---|---|---|---|
| 1 — data + catalog + RunModifiers | `fd780c8` | assertion-red, 4 tests: `data/dreams/heartwood.json` stub `"dreams": []` (expected 3 dreams); `RunModifiers`/`DreamScript` types null (reflection-resolved, no compile-red needed) | `13d1a49` | data populated per D6 (3 dreams × 2 options, boon/curse per GDD 183/544); `Waves/RunModifiers.cs` (static auto-properties, D8) + `Waves/DreamScript.cs` (records + fail-fast Load, D9); `RunState.Modifiers`; Run.cs loads dreams LAST, wires `sim.Dreams`. DreamTests 4/4, Sim.Tests 266/266, Game.Tests 34/34 |
| 2 — pending-dream consumption + ChooseDream + Ready gate | `64427f3` | assertion-red, 6 tests: `RunState.PendingDreamId` member missing (D10); `GameCommandChooseDream` type missing; harness sanity (waves 1/2 park leak-only) proven before the missing-member red | `87581be` | `Core/GameCommandDream.cs` (GameCommandChooseDream + DreamRejection + DreamOutcome); `ReadyRejection.DreamPending`; `RunState.PendingDreamId`/`DreamChoices` (serializable, additive); Sim step-5b catalog consumption after `DreamEvents.Add`, `ChooseDream` with D7 first-failure order, ReadyCommand gate (internal `Ready()` ungated, D1). DreamTests 10/10, Sim.Tests 272/272, Game.Tests 34/34; `WaveDirectorTests.DreamEvents_OnlyAfterWaves2610` + PhaseStateMachineTests 11/11 regressions green |
| 3 — effect application (D11) + feral cap pin | `73ef13a` | assertion-red, 7 tests: all six option-effect pins fail (wallet stays 120, Fertility stays 0.2, RevealWave7PlusCompositions false, SporeThiefExtraSamples 0, SapLevel delta 0, EnragedSoloist false/FeralCap 3); `FeralCap_Default3_Enraged4` red on after-choice == 4 by design | `4de1b5e` | `Sim.ApplyDreamEffects` — D11 data-order switch: sap_grant → `State.Sap.Grant` immediate; fertility_start_shift → clamped `Fertility.Add` + modifier; sap_level_bonus → `SapLevel +=` + modifier; remaining ids → matching `RunModifiers` statics; any soloist effect sets `EnragedSoloist`; unknown effect type fails fast. DreamTests 17/17, Sim.Tests 279/279, Game.Tests 34/34 |
| 4 — determinism pins + Codex stub + DreamModal | `075f992` | assertion-red, 5 tests — 2 red (`Codex_EntriesRecordedPerChoice`, `Codex_SaveStubFileShape`: `Bloomfall.Sim.Grafting.CodexLog` type absent, D5); 3 green-at-RED noted honestly (`DreamChoice_IdenticalStateHash`, `DreamChoice_RngPositionsUnchanged`, `Checkpoint_DreamStateRoundTrip` pass on existing M3-003 infrastructure; RED requirement met by the two Codex tests) | `8c7c327` | `Grafting/CodexLog.cs` (D5 shape `{"codex":[{dream_id,option_id,lore}]}`, record-inheritance forced by fixed reflection test, lore = dream text + option text); `Sim.Codex` property + record in ChooseDream; Run.cs wires `sim.Codex = new CodexLog()` (transient, not RunState); RunCheckpoint doc comment (D3: dream state rides v1 via wholesale embed); `DreamModal.cs`/`.tscn` + Boot.cs GD.Load with code-construction fallback (D12, Risk 3). DreamTests 22/22, Sim.Tests 284/284, Game.Tests 34/34 |

## Files changed

Sim (`src/Bloomfall.Sim/`):

- `Waves/RunModifiers.cs` — NEW; queryable dream-modifier state (D8); members are **static** auto-properties (forced by the fixed reflective tests); D4 defaults: FeralCap 3, SoloistRewriteCount 3, SoloistSeedPayout 3, rest zero/false.
- `Waves/DreamScript.cs` — NEW; D9 catalog records (DreamDefinition/DreamOption/DreamEffect) + static `Load(string)` fail-fast (`dream_file_missing` / `json_parse` / `dream_field_missing` / `effects_missing` / `option_object`).
- `Core/GameCommandDream.cs` — NEW; `GameCommandChooseDream` record struct + `DreamRejection { None, PhaseIllegal, NoPendingDream, UnknownDream, UnknownOption, AlreadyChosen }` + `DreamOutcome` (GameCommandReady shape).
- `Core/GameCommandReady.cs` — `ReadyRejection.DreamPending` added (additive).
- `Core/RunState.cs` — `Modifiers` (serializes `{}` — statics), `PendingDreamId` ("" default), `DreamChoices` (Dictionary<string,string>); fully serializable, additive (19 → 22 props).
- `Core/Sim.cs` — step-5b consumption of `DreamEvents` → `PendingDreamId` via `Dreams.TryGetAfterWave`; `ChooseDream` handler (D7 order: phase → pending/AlreadyChosen vs NoPendingDream → UnknownDream → UnknownOption → record choice + clear pending → apply effects in data order → Codex record); `ApplyDreamEffects` (D11); `ReadyCommand` gate (Tending + pending → DreamPending; internal `Ready()` ungated, D1); `Dreams` + `Codex` properties (null-default seams).
- `Grafting/CodexLog.cs` — NEW; D5 meta-save stub: `CodexEntry` record (snake_case dream_id/option_id/lore), `CodexLog : CodexEntry` (inheritance forced by fixed test reflection), `Entries` + `Record` + `Save(path)` wholesale rewrite `{"codex":[…]}`, optional injectable autosave path.
- `Run.cs` — loads `dreams/heartwood.json` LAST (after tools) and wires `sim.Dreams`; catalog OPTIONAL at wiring level (missing → null, see Deviations); wires `sim.Codex = new CodexLog()` unconditionally (transient).
- `RunCheckpoint.cs` — doc comment only (D3: dream state rides checkpoint v1 via the wholesale RunState embed; SchemaVersion stays 1).

Game (`src/Bloomfall.Game/`):

- `Scenes/DreamModal.cs` — NEW; D12 build-verify modal: children built in code, `Bind(Sim)`, `_Process` watches `PendingDreamId` → show with catalog texts + two option buttons → `Sim.ChooseDream(GameCommandChooseDream)`, hide on resolve.
- `Scenes/DreamModal.tscn` — NEW; bare Control root + script ext_resource, hand-written well-formed uid.
- `Scenes/Boot.cs` — wires DreamModal via `GD.Load<PackedScene>` with code-construction fallback (`modalScene is not null ? Instantiate : new DreamModal()` — Risk 3: failed scene load is non-fatal).

Data:

- `data/dreams/heartwood.json` — populated: 3 dreams (D6 ids `ash_snow` / `backwards_voice` / `do_you_remember`), waves 2/6/10, 2 options each with the exact Appendix B effect ids/values; Dream C B carries the GDD §10 (line 544) payout-5-Seeds + FeralCap-4 shape.
- `src/Bloomfall.Game/res/data/dreams/heartwood.json` — SyncData copy (no hand edits).

Tests (`tests/Bloomfall.Sim.Tests/`, written by the RED halves):

- `DreamTests.cs` — NEW, 22 tests across cycles 1–4 (names in the AC map below).
- `ArchitectureTests.cs` — shape-guard entry `["dreams/heartwood.json"] = ["dreams"]`.

## Data changes

`data/dreams/heartwood.json` populated (stub `[]` → 3 dreams × 2 options, 10 effect ids). SyncData run at finish for the smoke gate. `data/waves/heartwood.json` untouched (dream flags 2/6/10 pre-existing from M3-002).

## Full verification (fresh runs, 2026-12-24 00:50–00:54)

| Command | Result |
|---|---|
| `dotnet build BLOOMFALL.sln` | 0 errors, 15 warnings (pre-existing xUnit analyzer warnings) |
| `dotnet test tests/Bloomfall.Sim.Tests` | **Passed — 284/284** (262 pre-existing + 22 DreamTests) |
| `dotnet test tests/Bloomfall.Game.Tests` | **Passed — 34/34** |
| `dotnet test tests/Bloomfall.Tool.Tests` | **Passed — 57/57** (project exists) |

### Godot smoke gate (AC 8 — ACTIVE: diff touches src/Bloomfall.Game)

Stale-assembly checklist in order: `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` (0 errors) → headless run.

Command (macOS pid-kill pattern, no `timeout`): `cd src/Bloomfall.Game && Godot --headless . & pid=$!; sleep 8; kill $pid`.

Mechanical criteria:

1. Exit 143 — SIGTERM kill of the still-running engine (macOS equivalent of the CI's timeout-124; the process was alive and ticking at kill time). ✅
2. Log contains none of `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script` — log is clean. ✅
3. Log contains `Bloomfall sim tick` — five lines (tick=60…300) plus the boot line `Bloomfall boot — run seeded, phase=Combat, data=…/res/data`. ✅

Risk-3 fallback verified: Boot.cs:71–74 null-checks the `GD.Load<PackedScene>` result and falls back to `new DreamModal()` in code, so a tscn uid failure cannot break boot. No DreamModal errors appeared in the log either way.

## AC coverage map

| AC | Coverage (tests / pins) |
|---|---|
| 1 — data populated, 3 dreams × 2 options, exact Appendix B effects | `Data_ThreeDreamsTwoOptions_AppendixB`, `DreamScript_LoadFailsFast`, `Data_EffectIdsResolveInRunModifiers`, ArchitectureTests shape guard |
| 2 — DreamEvent consumed into pending state, order 2→6→10 | `PendingWiring_Waves2610_InOrder`, `NoPending_OnNonDreamWaves`; regression `WaveDirectorTests.DreamEvents_OnlyAfterWaves2610` |
| 3 — ChooseDream legal only in Tending while pending; rejects Scouting/Combat, unknown ids, double choice | `ChooseDream_PhaseGating_ScoutingCombat`, `ChooseDream_RejectsUnknownDreamOption`, `ChooseDream_RejectsSecondChoice`, `Ready_BlockedWhilePending_UnblockedAfterChoice` (D1) |
| 4 — effects via RunModifiers, queryable not hardcoded | `DreamA_OptionA_Sap20`, `DreamA_OptionB_Growth1_Fertility10`, `DreamB_OptionA_RevealWave7Plus`, `DreamB_OptionB_ExtraSamples2`, `DreamC_OptionA_SapLevel15`, `DreamC_OptionB_EnragedParams`, `RunModifiers_Defaults`, `Data_EffectIdsResolveInRunModifiers` |
| 5 — FeralCap reads 4 after Dream C B (default 3; queryable + test-pinned) | `FeralCap_Default3_Enraged4` |
| 6 — Codex lore entry per choice, survives snapshot/restore | `Codex_EntriesRecordedPerChoice`, `Codex_SaveStubFileShape`, `Checkpoint_DreamStateRoundTrip` |
| 7 — deterministic: no RNG in dreams, identical state hash | `DreamChoice_IdenticalStateHash`, `DreamChoice_RngPositionsUnchanged` (ChooseDream applies no RNG; main + five streams unchanged) |
| 8 — DreamModal.tscn exists; build + headless boot pass | `DreamModal.tscn` on disk; build 0 errors; smoke gate PASS above |
| 9 — tests in Sim.Tests: wiring, 6 effect pins, feral cap, schema/referential, phase gating, checkpoint round-trip | `DreamTests` 22 tests + ArchitectureTests shape guard cover all six required areas |

## Pinned decisions honored (D1–D12)

- **D1** — Ready blocked via `ReadyCommand` → `DreamPending`; internal `Ready()` stays ungated (WaveDirectorTests harness bypasses the gate by design).
- **D2** — fertility +0.10 immediate (0.2→0.3) via clamped `Fertility.Add` **plus** `FertilityStartShift` modifier.
- **D3** — checkpoint stays v1; `Checkpoint_DreamStateRoundTrip` pins `SchemaVersion == 1` explicitly; dream state rides the wholesale RunState embed.
- **D4** — future-system params queryable-only; defaults cap 3 / rewrites 3 / payout 3 pinned by `RunModifiers_Defaults` (which resets first — statics leak in-process).
- **D5** — CodexLog stub shape `{"codex":[{dream_id,option_id,lore}]}`; lore = dream text + option text (both Contains-asserted).
- **D6** — dream ids `ash_snow` / `backwards_voice` / `do_you_remember` + 10 effect ids.
- **D7** — ChooseDream validation order: phase → pending/AlreadyChosen vs NoPendingDream → UnknownDream → UnknownOption.
- **D8** — `RunState.Modifiers`; members static (see Deviations).
- **D9** — `DreamScript.cs` catalog, loads LAST in Run.cs (after tools) to keep partial-root pins.
- **D10** — pending state fields + consumption at DreamEvents emission (step 5b).
- **D11** — immediate vs modifier-only split: sap_grant immediate via `State.Sap.Grant`; fertility immediate + modifier; sap_level immediate + modifier; rest modifier-only. Data order within one option.
- **D12** — DreamModal build-verify only; scene load with code fallback, never exercised by the headless smoke beyond load.

## Deviations from plan

1. **Cycle 1 — optional-catalog wiring.** Plan assumed partial data roots never reach the dreams catalog; false in practice — `EconomyTests.MakeTempDataRoot` and `ToolBeltTests` copy everything through tools.json with no dreams/ dir. Run.cs treats `dreams/heartwood.json` OPTIONAL at the wiring level (missing file → `sim.Dreams` stays null, same seam as Script/Director). `DreamScript.Load` keeps the fail-fast missing-file contract pinned by `DreamScript_LoadFailsFast`. `RunDataRootTests` partial roots (stop before tools) unaffected.
2. **Static RunModifiers members.** D8's object shape became static auto-properties — forced by the fixed tests (`GetMember` with a null instance resolves statics; instance members throw TargetException). Consequence: statics leak across tests in-process, so every effect test resets defaults before and after (handled in the fixed test harness).
3. **CodexLog record inheritance.** `CodexLog : CodexEntry` instead of a plain class with an Entries list — forced by the fixed test's `GetMember(codexType, entry, member)` reflection, which resolves entry members through the CodexLog type. Do not "clean it up" without keeping CodexLog-resolvable DreamId/OptionId/Lore members.
4. **Cycle 4 green-at-RED (noted honestly).** 3 of the 5 cycle-4 tests passed at RED (state-hash, RNG-positions, checkpoint round-trip pins rely on existing M3-003 infrastructure and cycle-2 RunState fields). The cycle's RED requirement was met by the two Codex tests (assertion-red on the absent `CodexLog` type).

## Open issues

None blocking. Carried forward:

- Feral system consuming `RunModifiers.FeralCap` is M5-001 scope (AC 5 is queryable + test-pinned only).
- `SporeThiefExtraSamples` modifier is recorded but the wave-8 drop hook consumes it when the Spore Thief drop rules are wired to modifiers (M3-004 data exists; modifier consumption is a future-system seam per D4).
- DreamModal is build-verify only; interaction QA (option buttons, show/hide under real input) belongs to step 6b manual QA / GUI run.

## Worklog evidence

Per-cycle RED/GREEN entries, orchestrator verification entries, and gotchas live in
`PROGRESS/stories/M3-005-dream-framework-three-dreams/worklog.md` (2026-12-23 23:19 →
2026-12-24 00:54).