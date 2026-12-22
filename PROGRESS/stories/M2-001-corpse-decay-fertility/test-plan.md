---
story-key: M2-001-corpse-decay-fertility
step: 6a
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: f75cd7a + 197e6e45 + 77480cf4 + 6beb3beb
produced-at: 2026-12-22T08:52:01Z
---

# Manual Test Plan: M2-001-corpse-decay-fertility

Sim-only story: every AC is observable in sim state (`RunState` values, wallet/meter
deltas, pile/rot-tile lists, poison counters) — nothing is screen-visible, so there are
**no GUI cases**. Primary execution is `dotnet test` probes of the pure core plus two
independent non-test probes (data grep, doc grep); one optional secondary Godot headless
boot smoke (TC-15) per the impl-report's "sim-level tests are the gate" note.

## Environment contract

- **Branch / working tree:** `sdlc/M2-001-corpse-decay-fertility` from main @ `f75cd7a`.
  Step 5 left the implementation **uncommitted** on the branch working tree (step 7 owns
  the commit). QA runs against the working tree as-is — verify first with
  `git branch --show-current` → `sdlc/M2-001-corpse-decay-fertility` and
  `git status --short` showing the impl-report's files-changed list
  (`CorpseDecaySystem.cs`, `RotTile.cs`, `CorpseDecayTests.cs` untracked; Sim/Economy/
  Entities/Core/Run.cs modified). Do not stash or commit anything.
- **Stale-assembly checklist (AGENTS.md):** `dotnet run --project tools/SyncData` →
  `dotnet build BLOOMFALL.sln` → fresh run, before any Godot process (TC-15 only). For
  the `dotnet test` cases (TC-01…TC-14) the build is the gate; no Godot editor involved.
- **Seeds:** unit cases are self-contained (golden map via `MakeIsolatedCombatRun`,
  phase Combat, `Spawns = null`, `SapTricklePerSecond = 0`, or direct state
  manipulation). The determinism twin-run (TC-13) and the Boot smoke (TC-15) use seed
  **1234** (Boot default). M2-001 draws no RNG — seeds are recorded for reproducibility,
  not for variance.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
- **QA harness:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`, state dump) is still
  `todo` — not landed. All cases below are executable with current tooling:
  `dotnet test --filter` probes, `git`/`jq`/`grep` probes, headless log greps.
- **macOS note (knowledge BACKLOG-004):** no coreutils `timeout` — TC-15 uses
  background-kill (start Godot, kill after ~5 s wall clock, expect exit 143).
- **Evidence:** `PROGRESS/shared/M2-001-corpse-decay-fertility/evidence/TC-NN.<suffix>`.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC1 | headless (dotnet test) | branch working tree built (`dotnet build BLOOMFALL.sln` exit 0) | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.DecayGrant"` | Passed: 2, Failed: 0, exit 0 — `DecayGrant_Crosses45s_OneShot_8Compost_4Pct` (Compost +8, Fertility ≈0.24, pile `State = Decaying` persists, grant fires exactly once) and `DecayGrant_TwoPilesSameTick_ResolvesInListOrder` (Compost +16, Fertility +0.08, list order) | `TC-01.log` |
| TC-02 | AC2 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.RotConversion"` | Passed: 2, Failed: 0, exit 0 — `RotConversion_At90s_PileRemoved_RotTilePlaced` (pile removed, exactly one `RotTile` at same tile) and `RotConversion_OccupiedTile_NoDuplicate` (idempotent boundary: no second rot tile) | `TC-02.log` |
| TC-03 | AC3 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.Poison"` | Passed: 2, Failed: 0, exit 0 — `Poison_StandingOnRot_10sFiresTrigger` (590 ticks ≈9.83 s → `ToxicSoilTriggered == false`; +11 ticks → `true`) and `Poison_OffTile_ResetsCounter` (negative/reset case: `RotStandingSeconds == 0` off-tile) | `TC-03.log` |
| TC-04 | AC4 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.Harvest_FreshPile_ProratedFertility_Age0_15_44"` | Passed: 3, Failed: 0, exit 0 — theory cases age 0 → Fertility +0 (0.2), age 15 → +0.01333 (C3 tutorial beat ≈20%→21%), age 44 → +0.03911; each harvest +12 Compost, pile cleared | `TC-04.log` |
| TC-05 | AC4 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.Harvest_DecayingPile_CappedAt4Pct_Age45_90"` | Passed: 2, Failed: 0, exit 0 — cap boundary: age 45 → +0.04 and age 90 → +0.04 (clamped by `sickle_fertility_cap`), +12 Compost each | `TC-05.log` |
| TC-06 | AC4 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.Harvest_RotTile_12Compost_NoFertility\|FullyQualifiedName~CorpseDecayTests.Harvest_EmptyTile_Rejected"` | Passed: 2, Failed: 0, exit 0 — rot tile: +12 Compost, Fertility +0, rot removed (§7.1 l.149 pin); empty tile (negative case): `Ok == false`, `Rejected == HarvestRejection.NothingToHarvest`, wallets untouched | `TC-06.log` |
| TC-07 | AC4 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.Harvest_PhaseGate_ScoutingAndVictoryDefeatRejected\|FullyQualifiedName~CorpseDecayTests.Harvest_TendingPhase_Succeeds\|FullyQualifiedName~CorpseDecayTests.DecayThenHarvest_DoubleDip_20Compost_8Pct"` | Passed: ≥5, Failed: 0, exit 0 — phase gate (Scouting/Victory/Defeat → `PhaseIllegal`; mirrors `PlantOrganism`), Tending succeeds (ARCHITECTURE §3.1), double-dip pin: kill → decay (+8/+0.04 at 45 s) → harvest at ≈60 s (+12/+0.04 cap) = **+20 Compost, Fertility 0.2 → 0.28** (evaluator note 1) | `TC-07.log` |
| TC-08 | AC5 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~EconomyTests.FertilityMeter_GrowthMultiplier_BandBoundaries"` | Passed: ≥1 (theory, 9 boundary points), Failed: 0, exit 0 — 0.19→×1.0, 0.2→×1.25, 0.39→×1.25, 0.4→×1.5, 0.59→×1.5, 0.6→×2.0, 0.61→×2.0, 0.8→×2.0, 1.0→×2.0 (first-match-wins `[min, max)`, last band inclusive of 1.0) | `TC-08.log` |
| TC-09 | AC6 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~EconomyTests.EconomyConfig_LoadsGoldenData_CorpsePileMawBands\|FullyQualifiedName~EconomyTests.EconomyConfig_MissingCorpsePileKey_FailFast\|FullyQualifiedName~EconomyTests.EconomyConfig_MissingMawOrBands_FailFast"` | Passed: 3, Failed: 0, exit 0 — golden load with exact values (45/90/8/0.04/12/true/0.04/true; maw 1/1.5/0.0; five bands; `survives_season_turn_becomes_rot` not dropped — evaluator note 7); stripped `decay_seconds` → `MapLoadException`; stripped `maw`/`fertility_bands` + malformed band → `MapLoadException` | `TC-09.log` |
| TC-10 | AC6 | headless (shell probe) | repo root; `jq` available | Independent data-side probe, no test code: `jq -e '.corpse_pile.decay_seconds==45 and .corpse_pile.rot_threshold_seconds==90 and .corpse_pile.decay_banks_compost==8 and .corpse_pile.decay_fertility_gain==0.04 and .corpse_pile.sickle_banks_compost==12 and .corpse_pile.sickle_fertility_prorated_by_age==true and .corpse_pile.sickle_fertility_cap==0.04 and .corpse_pile.survives_season_turn_becomes_rot==true and .maw.eat_radius_tiles==1 and .maw.eat_decay_rate_multiplier==1.5 and .maw.eat_fertility_gain==0.0 and (.fertility_bands|length)==5' data/fertility.json`; then `git diff --name-only -- data/` | `jq` exit 0 (all exact values present); `git diff` output **empty** (story scope: no data edits — impl-report "Data changes: None") | `TC-10.txt` |
| TC-11 | AC7 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.MawEat"` | Passed: 2, Failed: 0, exit 0 — `MawEat_InRadius_PilesAndRot_12Compost_NoFertility` (pile + diagonal rot within Chebyshev ≤1 eaten: 12 Compost each = `(int)(8 × 1.5)` from data, +0 Fertility, cleared; organism on Maw tile untouched) and `MawEat_OutOfRadius_Untouched` (negative case: Chebyshev 2 pile untouched, no Compost change) | `TC-11.log` |
| TC-12 | AC8 | headless (dotnet test + grep) | same build | (a) `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpsePileTests"`; (b) `grep -rn "min of merged" src/Bloomfall.Sim/Entities/CorpsePile.cs tests/Bloomfall.Sim.Tests/CorpsePileTests.cs` | (a) Passed: 7, Failed: 0, exit 0 — includes new pin `FormedJoin_MultipleFormedPiles_TakesMaxAge` (formed joins → `Max` age, 1e-4 tolerance) and existing M1-003 pins `ThirdDeath_MergesAdjacentEntries` (young merge → 0), `LaterDeath_JoinsFormedPile_AgeUnchanged`; (b) grep exits **1** (no matches — the wrong "min" docs are gone; Max/0 rule documented) | `TC-12.log`, `TC-12.grep.txt` |
| TC-13 | AC9 | headless (dotnet test) | same build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests.TwinRuns_SameSeed_ScriptedEvents_IdenticalRunState"` | Passed: 1, Failed: 0, exit 0 — two Runs, seed 1234, identical scripted sequence (kill → 5412 ticks decay+rot → 601 ticks poison latch → sickle harvest rot → second kill → Maw eat): byte-identical `JsonSerializer.Serialize(RunState)` + equal tick counts (no RNG drawn; `RotTiles`/`CorpsePileState` fully serializable) | `TC-13.log` |
| TC-14 | AC10 | headless (dotnet test, full regression) | clean build | `dotnet build BLOOMFALL.sln` (exit 0); then `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Tool.Tests` | Build exit 0. Sim.Tests **160/160 passed, 0 failed** (incl. all pre-existing `CorpsePileTests` M1-003 formation/merge pins, `EconomyTests` M1-001 wallet/meter/trickle pins, `CombatTests`/`WaveOneLoopTests` step-order regression from the new decay step slot after `CombatStep()` before leak, `ArchitectureTests` zero-Godot/no-unseeded-Random/no-transcendentals guards on new `RotTile.cs`/`CorpseDecaySystem.cs`); Game.Tests **37/37**; Tool.Tests **57/57**; all exit 0 | `TC-14.build.log`, `TC-14.sim.log`, `TC-14.game.log`, `TC-14.tool.log` |
| TC-15 | AC10 (secondary) | headless (Godot boot smoke, OPTIONAL) | `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` (stale-assembly checklist); sim-only story — this is a boot sanity check only, not an AC gate | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . > /tmp/tc15.log 2>&1 &` then kill the Godot PID after ~5 s wall clock (no `timeout` on macOS — knowledge BACKLOG-004) | Log contains `Bloomfall boot — run seeded` and at least one `Bloomfall sim tick — tick=` line (Boot.cs logs per 60-tick crossing); process killed → exit 143; no `ERROR`/exception lines in log (`grep -c "ERROR\|Exception" /tmp/tc15.log` → 0) | `TC-15.log` |

## Coverage map

| AC | Case(s) | Notes |
|----|---------|-------|
| AC1 decay grant (45 s, one-shot, list order) | TC-01 | One-shot latch + same-tick list-order boundary are both inside the pinned tests |
| AC2 rot conversion (90 s, idempotent) | TC-02 | Occupied-tile idempotence = boundary case |
| AC3 rot poison (10 s C.1 trigger, reset) | TC-03 | 9.83 s not-yet-fired boundary + off-tile reset negative case |
| AC4 sickle harvest (proration C4, cap, phase gate, double-dip) | TC-04, TC-05, TC-06, TC-07 | Boundaries: age 0 / 15 (C3 beat) / 44 / cap 45 & 90; negatives: empty tile, Scouting/Victory/Defeat rejection; double-dip evaluator-note-1 pin |
| AC5 fertility bands | TC-08 | All nine AC boundary pins (0.19…1.0) |
| AC6 config load fail-fast | TC-09, TC-10 | TC-09 = loader code side (golden exact values + stripped-key throws); TC-10 = independent data-side probe (jq exact values + no data edits) |
| AC7 Maw eating stub | TC-11 | Out-of-radius untouched = negative case |
| AC8 merge-age doc fix + pin | TC-12 | Doc-fix verified by grep (no "min of merged" remains); Max pin + existing young-merge-0/continuation pins |
| AC9 determinism | TC-13 | Twin-run byte-identical RunState serialization |
| AC10 build + suite green | TC-14, TC-15 | TC-14 is the regression gate for the diff's blast radius (step-order insert, RunState.Organism/CorpsePile field additions, config/bands extension); TC-15 optional boot smoke |

No AC is uncovered. No GUI cases: every AC outcome is sim-state observable and the story
touches no Godot-side code or scenes (impl-report: "Godot smoke gate … Inactive"); TC-15
is the headless equivalent boot check. BACKLOG-005 harness work (`--qa-script`,
`--qa-screenshot`, state dump) would upgrade TC-01…TC-13 to scripted state-dump
assertions but is not required for this story.

## Out of scope

- Audio, performance, FPS, visual/HUD rendering of rot tiles (no view-side changes;
  rot/pile rendering lands with later view stories).
- Maw enemy entity/frame/behavior/pathing (stub seam only; frames land M6).
- Feral mutation resolution of the toxic-soil trigger, organism HP damage (M5-001;
  organisms are static HP-less Sprouts in M1-002).
- Season-turn rot survival hook (`survives_season_turn_becomes_rot` loaded/exposed only;
  no season turns exist — WaveDirector M3-002).
- Combat-only decay freeze / Tending freeze (M3-001; decay ticks every tick today).
- >60% Fertility auto rot-bloom under corpses (deferred — story-plan Risks #4;
  Corruptor-spawned rot lands M2-003).
- Growth consumption of band multipliers (lookup ships; M2-002 consumes).
- Named `rot-feed` Rng stream (single unnamed stream today; lands M5-002 — M2-001 draws
  no RNG).
- GUI screenshot capture (no screen-visible ACs; headless equivalents above suffice).