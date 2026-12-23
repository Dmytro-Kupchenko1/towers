---
story-key: M3-005-dream-framework-three-dreams
step: 3
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/story.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/story-plan.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/story-evaluation.md
subject-revision: 7d73de1 + b0130e8b + fea8f1ad + ca695c94
produced-at: 2026-12-23 23:35
---

# Implementation Plan: M3-005-dream-framework-three-dreams

Cycle count: **4 cycles → step-5 split mode** (sdlc-implement: full lane with ≥4
cycles runs the split cycle loop; ≤3 would be solo).

## Pinned decisions (step-1 open questions resolved)

**D1 — Ready-without-choosing (Risk 1):** a pending dream blocks the `ReadyCommand`
seam with a new `ReadyRejection.DreamPending`; the internal `Ready()` seam stays
ungated (M3-001 precedent: "the phase gate lives on ReadyCommand", Sim.cs:307).
No silent default — the choice is forced ("teaches by occurrence", GDD line 422).
Verified regression-safe: every multi-wave test harness calls `sim.Ready()`
directly (WaveDirectorTests.cs:73/167/206/234, DeterminismTests, EconomyTests:574,
SoftLockGuardTests, WaveScriptTests, WaveOneLoopTests, SeasonScheduleTests), and
`PhaseStateMachineTests.ReadySeam_*` only parks wave 1 (no dream) — both unaffected.

**D2 — Mid-run "+10% fertility" (Risk 2):** immediate application. Dream A
Option B applies `RunState.Fertility.Add(0.10)` (FertilityMeter clamps [0,1];
default start 0.2 → 0.3, `data/fertility.json` `starting_fertility: 0.2`) AND sets
queryable `RunModifiers.FertilityStartShift = 0.10`. Rationale: every shipped
fertility computation is either an additive delta on the current value (decay
+0.04, sickle harvest, feeding) or an absolute-threshold comparison on the current
value (growth bands, rot bloom > 0.6, nightmare > 0.8), so an immediate shift is
behaviorally identical to a baseline shift for all current rules; no new baseline
system is invented. Future baseline consumers read the modifier. Pinned test:
0.2 → 0.3 exactly.

**D3 — Checkpoint envelope: keep schema v1 (Risk 4, verified against M3-003):**
`RunCheckpoint.Restore` gates on strict `SchemaVersion != CurrentSchemaVersion`
(RunCheckpoint.cs:216), but the envelope embeds `RunState` wholesale
(`sim.State = envelope.RunState`, RunCheckpoint.cs:226) through System.Text.Json —
additive RunState properties (Modifiers, PendingDreamId, DreamChoices) ride v1
cleanly; CheckpointTests pin round-trip equality and hash format, not literal hash
values. The envelope doc comment (RunCheckpoint.cs:90–91) explicitly anticipates
"later dream-content state (M3-005)". Only change: a doc comment. No version bump.

**D4 — Future-system consumption (Risk 3):** Feral cap, Enraged Soloist params,
and Spore Thief extra samples are stored + queryable + test-pinned only. Defaults:
`FeralCap = 3`, `SoloistRewriteCount = 3`, `SoloistSeedPayout = 3` (standard Soloist:
GDD line 444 — 3 rewrites at 100/60/20%, win 3 Seeds); Dream C Option B sets
`4 / 4 / 5 / start_hp_fraction 0.4`. First Spore Thief wave = wave 8 (verified:
data/waves/heartwood.json:43–46, evaluator note). Consumers: Feral cap → M5-001,
Soloist params → M6-001, extra samples → M3-004 drop rules.

**D5 — Codex/meta-save stub shape (Risk 6):** new `src/Bloomfall.Sim/Grafting/`
`CodexLog.cs` (ARCHITECTURE §2 line 49): `CodexEntry(string DreamId, string
OptionId, string Lore)` record + `List<CodexEntry> Entries` + `Record(...)` +
`Save(string path)` rewriting the whole stub file as
`{"codex": [{"dream_id": …, "option_id": …, "lore": …}, …]}`. Sim-level transient
(NOT RunState) — the persistent record is `RunState.DreamChoices` (dreamId →
optionId); AC 6's "survives snapshot/restore" = dream choices survive the
checkpoint (pinned in Cycle 4); Codex entries are recorded alongside (in-memory
+ file stub). Run wires `sim.Codex` with an injectable save path (null = memory
only). No `user://` in Sim (zero Godot); full grove.json is M7.

**D6 — Dream ids and data shape:** ids `ash_snow` (wave 2), `backwards_voice`
(wave 6), `do_you_remember` (wave 10); option ids `A`/`B`. Canonical effect ids
(ARCHITECTURE §9 referential integrity — each resolves to a RunModifiers field or
a pinned immediate mutation): `sap_grant`, `growth_stage_bonus`,
`fertility_start_shift`, `reveal_wave_7_plus`, `spore_thief_extra_samples`,
`sap_level_bonus`, `soloist_start_hp_fraction`, `soloist_rewrite_count`,
`soloist_seed_payout`, `feral_cap`.

**D7 — ChooseDream validation order (evaluator note 7):** deterministic
first-failure:
1. `State.Phase != Tending` → `DreamRejection.PhaseIllegal`
2. `PendingDreamId == ""` → `DreamChoices.ContainsKey(dreamId)` ? `AlreadyChosen`
   : `NoPendingDream`
3. `dreamId != PendingDreamId` → `UnknownDream`
4. optionId not among the pending dream's options → `UnknownOption`
5. Apply effects in data order (D11), record `DreamChoices[dreamId] = optionId`,
   clear `PendingDreamId`, record the Codex entry.

**D8 — RunModifiers placement:** `RunState.Modifiers` (`RunModifiers` property on
RunState) — a serializable class of primitive fields that rides the checkpoint v1
envelope wholesale (D3). Sim queries `State.Modifiers.*` (ARCHITECTURE §3.10 line
186: "modifiers are objects the sim queries — not hardcoded branches"). Effect
application is a pinned switch in `Sim.ChooseDream` mapping effect id → modifier
field / immediate mutation (the queryable-state catalog).

**D9 — Dream catalog + loader:** new `src/Bloomfall.Sim/Waves/DreamScript.cs`
(ARCHITECTURE §2 Waves/ folder): records `DreamDefinition(int AfterWave, string
Id, string Text, List<DreamOption> Options)`, `DreamOption(string Id, string Kind,
string Text, List<DreamEffect> Effects)`, `DreamEffect(string Type, double Value)`
(flag effects carry `value: 1` — single numeric effect shape) +
`DreamScript.Load(path)` fail-fast loader following the M0-001 convention
(`MapLoadException(FilePath, Field, RuleId)`, message `"{FilePath}: [{RuleId}]
{Field} — {detail}"`). Run.cs loads `data/dreams/heartwood.json` LAST in the load
order (after tools) so the RunDataRootTests/EconomyTests partial-root pins (which
never reach late files) stay intact; wires `sim.Dreams` (null on hand-built test
Sims, like `Script`/`Director`).

**D10 — Pending-dream state (RunState fields):** `string PendingDreamId` ("" =
none) + `Dictionary<string, string> DreamChoices` (dreamId → optionId).
Consumption point: `Sim.Advance` step (5b), immediately after
`DreamEvents.Add(new DreamEvent(State.Wave))` (Sim.cs:994–995) — look up the
DreamScript entry with `AfterWave == State.Wave` and set `PendingDreamId =
entry.Id`. The `DreamEvents` transient list stays unchanged (M3-002 regression
`WaveDirectorTests.DreamEvents_OnlyAfterWaves2610` stays green); the existing
`Wave > LastRewardedWave` one-shot gate already guarantees once-per-wave.

**D11 — Immediate mutations vs. modifier-only (data order within one option):**
- `sap_grant` → `State.Sap.Grant(amount)` immediate wallet mutation (Dream A A: +20;
  starting_sap 120 → 140).
- `fertility_start_shift` → `State.Fertility.Add(value)` (clamped) +
  `Modifiers.FertilityStartShift = value` (D2).
- `sap_level_bonus` → `State.SapLevel += value` (Heartwood Sap Level, Dream C A:
  +15) + `Modifiers.HeartwoodSapLevelBonus += value`.
- Modifier-only: `growth_stage_bonus` → `Modifiers.GrowthStageBonus`;
  `reveal_wave_7_plus` → `Modifiers.RevealWave7PlusCompositions = true`;
  `spore_thief_extra_samples` → `Modifiers.SporeThiefExtraSamples`;
  `soloist_start_hp_fraction` / `soloist_rewrite_count` / `soloist_seed_payout` /
  `feral_cap` → the matching RunModifiers fields, and applying any soloist effect
  sets `Modifiers.EnragedSoloist = true` (M6-001 queries the flag + params).

**D12 — DreamModal (AC 8):** `src/Bloomfall.Game/Scenes/DreamModal.tscn` (Control
root, Boot.tscn shape: `[gd_scene load_steps=2 format=3]` + ext_resource script)
+ `DreamModal.cs` (dream text label + two option buttons; a button emits
`Sim.ChooseDream(new GameCommandChooseDream(dreamId, optionId))`). Thin Boot.cs
wiring: while `PendingDreamId != ""` show the modal; on choice hide it.
Build-verify only — `dotnet build BLOOMFALL.sln` + headless Godot boot (SyncData
first; macOS has no `timeout`: `cmd & pid=$!; sleep 5; kill $pid`). No animation/
polish (out of scope).

## Criterion → test map

All xunit tests in the new `tests/Bloomfall.Sim.Tests/DreamTests.cs` (golden-map
harness pattern: `RepoRoot()/data` dataRoot, seed 1234, `SapTricklePerSecond = 0`,
`BeginWave()`, Advance loop, `Ready()` + `ArmSapLevel` on Tending — mirror
WaveDirectorTests.cs:38–79/193–212).

| AC | Test(s) | Asserts |
|----|---------|---------|
| AC 1 data populated | `Data_ThreeDreamsTwoOptions_AppendixB` | data/dreams/heartwood.json: exactly 3 dreams; ids `ash_snow`/`backwards_voice`/`do_you_remember`; after_wave 2/6/10; GDD texts verbatim; 2 options (A/B) each; effect values verbatim (+20; growth 1 + fertility 0.10; reveal 1; samples 2; sap level 15; 0.4/4/5/4) |
| AC 2 trigger → pending | `PendingWiring_Waves2610_InOrder`; `NoPending_OnNonDreamWaves` | wave-2 completion → PendingDreamId `ash_snow`; after choosing + Ready, wave-6 → `backwards_voice`; wave-10 → `do_you_remember`; order 2→6→10; wave-1 park → ""; `DreamEvents` still `[2,6,10]` (co-existence) |
| AC 3 command | `ChooseDream_PhaseGating_ScoutingCombat`; `ChooseDream_RejectsUnknownDreamOption`; `ChooseDream_RejectsSecondChoice`; `Ready_BlockedWhilePending_UnblockedAfterChoice` | Scouting/Combat → PhaseIllegal; wrong dream id → UnknownDream; wrong option id → UnknownOption; no pending → NoPendingDream; second choice → AlreadyChosen + one DreamChoices entry; ReadyCommand at dream park → DreamPending (phase stays Tending), after choice → accepted (Combat, Wave+1) |
| AC 4 effect pins | `DreamA_OptionA_Sap20`; `DreamA_OptionB_Growth1_Fertility10`; `DreamB_OptionA_RevealWave7Plus`; `DreamB_OptionB_ExtraSamples2`; `DreamC_OptionA_SapLevel15`; `DreamC_OptionB_EnragedParams` | wallet 120→140; GrowthStageBonus 1 + Fertility 0.2→0.3 + FertilityStartShift 0.10; RevealWave7PlusCompositions true; SporeThiefExtraSamples 2; SapLevel +15 (+HeartwoodSapLevelBonus 15); EnragedSoloist true, StartHpFraction 0.4, RewriteCount 4, SeedPayout 5, FeralCap 4 |
| AC 5 feral cap | `FeralCap_Default3_Enraged4` | default run reads `Modifiers.FeralCap == 3`; after Dream C Option B reads 4 (queryable + serializable only — Feral system is M5-001) |
| AC 6 Codex stub + persistence | `Codex_EntriesRecordedPerChoice`; `Codex_SaveStubFileShape`; `Checkpoint_DreamStateRoundTrip` | 3 entries (dream_id/option_id/lore = dream text); Save(path) → file parses as `{"codex":[{dream_id,option_id,lore} ×3]}`; capture at dream park / after choice → restore → PendingDreamId + DreamChoices + Modifiers identical, schema stays v1 |
| AC 7 determinism | `DreamChoice_IdenticalStateHash`; `DreamChoice_RngPositionsUnchanged` | two seed-1234 runs, same command sequence (choose ash_snow B at wave 2) → identical `RunCheckpoint.CaptureJson` hash; option-A run hashes differently (non-trivial coverage); Rng.GetState() + all five named streams equal before/after ChooseDream |
| AC 8 DreamModal | mechanical (not xunit): `dotnet build BLOOMFALL.sln` + headless Godot boot after SyncData (finish gate; diff touches src/Bloomfall.Game) | build passes; headless boot logs tick lines and does not crash |
| AC 9 test surface | all above + `Data_EffectIdsResolveInRunModifiers` (every data effect type ∈ pinned id set, each maps to a RunModifiers field or pinned immediate mutation) + ArchitectureTests `dreams/heartwood.json` shape guard | schema + referential integrity (ARCHITECTURE §9 row) |

## TDD cycles

### Cycle 1: Dream data, catalog, loader, RunModifiers (AC 1, AC 9 data half)

- **Failing test:** `tests/Bloomfall.Sim.Tests/DreamTests.cs` (new file):
  - `Data_ThreeDreamsTwoOptions_AppendixB` — loads `data/dreams/heartwood.json`
    (stub currently `"dreams": []` → red): 3 dreams, ids/after_wave/texts/option
    ids per D6, effect values verbatim per AC 1.
  - `Data_EffectIdsResolveInRunModifiers` — every effect `type` in data ∈ the ten
    pinned effect ids (D6); red while RunModifiers does not exist.
  - `RunModifiers_Defaults` — `FeralCap == 3`, `SoloistRewriteCount == 3`,
    `SoloistSeedPayout == 3`, everything else zero/false.
  - `DreamScript_LoadFailsFast` — malformed/missing file → `MapLoadException`
    convention (temp file; M0-001 message shape).
- **Minimal implementation:**
  - `data/dreams/heartwood.json` — populate: `dreams` array of 3 entries, shape
    `{ "id", "after_wave", "text", "options": [{ "id", "kind", "text", "effects":
    [{ "type", "value" }] }] }` (D6/D9; values per AC 1; Dream C B effects:
    `soloist_start_hp_fraction 0.4`, `soloist_rewrite_count 4`,
    `soloist_seed_payout 5`, `feral_cap 4`).
  - `src/Bloomfall.Sim/Waves/RunModifiers.cs` (new) — serializable class, D8 fields
    with D4 defaults.
  - `src/Bloomfall.Sim/Waves/DreamScript.cs` (new) — D9 records + `Load`.
  - `src/Bloomfall.Sim/Core/RunState.cs` — add `RunModifiers Modifiers { get;
    set; } = new();` (additive property; CheckpointTests pin equality, not count).
  - `src/Bloomfall.Sim/Run.cs` — load dreams LAST (after tools, D9), wire
    `sim.Dreams`.
  - `tests/Bloomfall.Sim.Tests/ArchitectureTests.cs` — add shape-guard entry
    `["dreams/heartwood.json"] = ["dreams"]`.
- **Data changes:** `data/dreams/heartwood.json` populated (stub → full script).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests"`
  red → green; then `dotnet build BLOOMFALL.sln` + full
  `dotnet test tests/Bloomfall.Sim.Tests` green (RunDataRootTests/EconomyTests
  partial-root pins untouched — dreams loads after tools).

### Cycle 2: Pending consumption + ChooseDream command + gating (AC 2, AC 3)

- **Failing test:** extend `DreamTests.cs`:
  - `PendingWiring_Waves2610_InOrder` — drive leak-only (harness pattern): wave-2
    completion parks Tending with `PendingDreamId == "ash_snow"`; choose →
    `ReadyCommand` accepted; wave-6 → `backwards_voice`; wave-10 →
    `do_you_remember`; `DreamEvents` still `[2,6,10]`.
  - `NoPending_OnNonDreamWaves` — wave-1 park → `PendingDreamId == ""`.
  - `ChooseDream_PhaseGating_ScoutingCombat` — fresh Run (Scouting) and mid-wave
    (Combat) → `PhaseIllegal`, phase unchanged.
  - `ChooseDream_RejectsUnknownDreamOption` — unknown dream id → `UnknownDream`;
    unknown option id → `UnknownOption`; no pending + unknown id →
    `NoPendingDream`.
  - `ChooseDream_RejectsSecondChoice` — choose once, choose again →
    `AlreadyChosen`; `DreamChoices` has exactly one entry.
  - `Ready_BlockedWhilePending_UnblockedAfterChoice` — `ReadyCommand` at the
    wave-2 park → `DreamPending`, phase stays Tending, Wave unchanged; after
    `ChooseDream` → accepted (Combat, Wave 3, re-anchored).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Core/GameCommandDream.cs` (new — GameCommandReady.cs
    precedent, one command per file): `GameCommandChooseDream(string DreamId,
    string OptionId)` record struct; `DreamRejection { None, PhaseIllegal,
    NoPendingDream, UnknownDream, UnknownOption, AlreadyChosen }`;
    `DreamOutcome(bool Ok, DreamRejection Rejected, string? Detail)`.
  - `src/Bloomfall.Sim/Core/GameCommandReady.cs` — add `DreamPending` to
    `ReadyRejection` (additive enum value).
  - `src/Bloomfall.Sim/Core/RunState.cs` — add `string PendingDreamId` (""
    default) + `Dictionary<string, string> DreamChoices`.
  - `src/Bloomfall.Sim/Core/Sim.cs` — `Dreams` property (`DreamScript?`, null on
    hand-built Sims); consumption in step (5b) right after
    `DreamEvents.Add(new DreamEvent(State.Wave))` (D10); `ChooseDream(GameCommandChooseDream)`
    handler with the D7 validation order — Cycle 2 scope: validate, record
    `DreamChoices`, clear `PendingDreamId` (effect application lands Cycle 3);
    `ReadyCommand` gate: Tending + `PendingDreamId != ""` → `DreamPending`
    (internal `Ready()` stays ungated, D1).
- **Data changes:** none.
- **Verify:** `--filter "FullyQualifiedName~DreamTests"` red → green; regression
  `--filter "FullyQualifiedName~WaveDirectorTests.DreamEvents_OnlyAfterWaves2610"`
  green; `--filter "FullyQualifiedName~PhaseStateMachineTests"` green; full suite
  green.

### Cycle 3: Effect pins — all 6 options + feral cap (AC 4, AC 5)

- **Failing test:** extend `DreamTests.cs` (choose at the parked dream wave, then
  assert):
  - `DreamA_OptionA_Sap20` — wallet 120 → 140 (`Sap.Grant(20)`).
  - `DreamA_OptionB_Growth1_Fertility10` — `Modifiers.GrowthStageBonus == 1`;
    `Fertility.Value` 0.2 → 0.3; `Modifiers.FertilityStartShift == 0.10`.
  - `DreamB_OptionA_RevealWave7Plus` — `Modifiers.RevealWave7PlusCompositions`.
  - `DreamB_OptionB_ExtraSamples2` — `Modifiers.SporeThiefExtraSamples == 2`.
  - `DreamC_OptionA_SapLevel15` — `SapLevel` +15 delta and
    `Modifiers.HeartwoodSapLevelBonus == 15`.
  - `DreamC_OptionB_EnragedParams` — `EnragedSoloist`, `SoloistStartHpFraction
    0.4`, `SoloistRewriteCount 4`, `SoloistSeedPayout 5`, `FeralCap 4`.
  - `FeralCap_Default3_Enraged4` — fresh run `Modifiers.FeralCap == 3`; after
    Dream C Option B `== 4`.
- **Minimal implementation:** `Sim.ChooseDream` applies effects in data order via
  the pinned D11 switch (immediate mutations: sap_grant / fertility_start_shift /
  sap_level_bonus; modifier fields: the rest; `EnragedSoloist = true` on any
  soloist effect). Pure arithmetic/table lookup, no RNG, no transcendentals.
- **Data changes:** none.
- **Verify:** `--filter "FullyQualifiedName~DreamTests"` red → green; full suite
  green (WaveDirectorTests leak arithmetic untouched — that harness never chooses).

### Cycle 4: Determinism + Codex stub + checkpoint round-trip + DreamModal (AC 6, AC 7, AC 8)

- **Failing test:** extend `DreamTests.cs`:
  - `DreamChoice_IdenticalStateHash` — two seed-1234 runs, identical command
    sequence (drive to wave-2 park, `ChooseDream(ash_snow, B)`, Ready, drive to
    Victory) → identical `RunCheckpoint.CaptureJson` hash; an option-A run hashes
    differently.
  - `DreamChoice_RngPositionsUnchanged` — main Rng + all five named streams'
    `GetState()` equal immediately before/after `ChooseDream`.
  - `Codex_EntriesRecordedPerChoice` — after all three choices, `CodexLog.Entries`
    has 3 entries (dream_id, option_id, lore = dream text).
  - `Codex_SaveStubFileShape` — `Save(tempPath)` → file parses as
    `{"codex": [{dream_id, option_id, lore} × 3]}` (D5 shape).
  - `Checkpoint_DreamStateRoundTrip` — capture at the wave-2 park (Tending, avoids
    the Combat capture-convention assert): restore → `PendingDreamId`,
    `DreamChoices`, `Modifiers` identical; capture after choice → restore →
    choice state identical; `SchemaVersion` stays 1 (D3).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Grafting/CodexLog.cs` (new, D5) + `Sim.Codex` property;
    Run wires it (injectable save path, null default); `Sim.ChooseDream` records
    the entry (lore = dream text + option text).
  - `src/Bloomfall.Sim/RunCheckpoint.cs` — doc comment only: dream state (Modifiers/
    PendingDreamId/DreamChoices) rides v1 per D3; no code change.
  - `src/Bloomfall.Game/Scenes/DreamModal.tscn` + `DreamModal.cs` (new) + thin
    `Boot.cs` wiring (D12): show while `PendingDreamId != ""`, buttons →
    `Sim.ChooseDream`, hide on choice. Build-verify only.
- **Data changes:** none (SyncData copies data/ for the Godot smoke at finish).
- **Verify:** `--filter "FullyQualifiedName~DreamTests"` red → green;
  `dotnet build BLOOMFALL.sln`; full `dotnet test tests/Bloomfall.Sim.Tests`
  green; Godot smoke at the finish gate (SyncData → headless boot, kill pattern
  from brief.md — the diff touches src/Bloomfall.Game, so the smoke gate is active).

## Branch

`sdlc/M3-005-dream-framework-three-dreams` (from the repo default branch).

## Out of scope for this task

- Real Codex UI / meta-Grove persistence `user://saves/grove.json` (M4-003/M7) —
  only the minimal stub (D5).
- Feral mutation system consuming `FeralCap` (M5-001); Soloist fight consuming
  Enraged params (M6-001); Spore Thief drop-rule wiring for extra samples
  (M3-004 rules) — all queryable/pinned only (D4).
- Dream modal gameplay polish (animations, Tree voice shifts with Sap level).
- Other maps' dream scripts (Heartwood only); dream RNG streams (no RNG in dreams).
- Ready-timeout/auto-pick behaviors (D1 pins block-until-chosen).

## Risks / fallbacks

1. **Existing harnesses park at dream waves without choosing.** WaveDirectorTests /
   DeterminismTests / EconomyTests drive waves 2/6/10 parks via direct `sim.Ready()`
   (ungated, D1) with `PendingDreamId` left set — no existing assertion observes
   pending state or `DreamChoices`, so the suite stays green. Fallback: none needed;
   if a future harness asserts choice emptiness, it is new-test territory.
2. **RunDataRootTests/EconomyTests partial-root pins.** Dreams loads LAST (after
   tools, D9) so roots that stop early never reach `dreams/heartwood.json`; Cycle 1
   GREEN must keep those tests green (they are in the full-suite verify).
3. **tscn uid.** Hand-written `uid://` must be well-formed; Godot regenerates on
   load. If headless boot errors on the scene, fallback: strip the ext_resource
   script attachment (build-verify AC 8 only needs the scene file to exist and the
   boot to pass) and move the C# wiring fully into Boot.cs code.
4. **Fertility clamp edge.** `Fertility.Add(0.10)` clamps at 1.0; the pinned test
   uses the default 0.2 start. No behavior change at the clamp.
5. **Checkpoint capture convention.** Round-trip test captures at a Tending park
   (not Combat) to stay clear of the `Debug.Assert` capture convention
   (RunCheckpoint.cs:147–154).
6. **RunState property growth** (19 → 22: Modifiers, PendingDreamId, DreamChoices):
   no test pins the count (evaluator note 4 — Capture embeds State wholesale);
   additive only.