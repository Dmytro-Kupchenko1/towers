---
story-key: M3a-001-playable-loop-input
step: 5
subject: PROGRESS/stories/M3a-001-playable-loop-input/impl-plan.md
subject-revision: e1d9d72 + cbfeabce
produced-at: 2026-12-24 10:20
---

# Implementation Report: M3a-001-playable-loop-input

## Branch

`sdlc/M3a-001-playable-loop-input` (base e1d9d72; all changes uncommitted — step 7 owns commits).

## Cycles executed

6 cycles, split mode (RED worker = test role, GREEN worker = code role). All GREEN.

| Cycle | Tests (Bloomfall.Game.Tests/InputMapperTests.cs unless noted) | RED | GREEN |
|---|---|---|---|
| 1 | `Hotkeys_1_to_7_SelectTools_InToolsJsonOrder`, `SelectToolSlot_OutOfRange_NoChange` | compile-red: CS0234 `Bloomfall.Game.Input` namespace missing + CS0246 `InputMapper` not found | InputMapperTests 2/2; Sim.Tests 284/284 |
| 2 | `Space_And_Enter_ProduceReadyCommand`, `Ready_InTending_ResumesCombat`, `FrameCycle_Wraps_Bulb_Stalk_Maw_Bloom_Spire` | compile-red: CS1061 `'InputMapper' does not contain 'Ready'` (3 sites) / `'CycleFrame'` (1 site) | InputMapperTests 5/5; Sim.Tests 284/284; Game.Tests 39/39 |
| 3 | 11 tests: `ShearsPlusOrganism_LeftClick_ResolvesToPrune`, `ShearsOnEmptyTile_FallsThroughToUseTool`, `ToolSelected_LeftClick_ResolvesToUseTool`, `CorpsePile_LeftClick_ResolvesToHarvest`, `RotTile_LeftClick_ResolvesToHarvest`, `EmptyRootNode_LeftClick_PlantsSelectedFrame`, `RightClick_ResolvesToFeed_AmountFromFertilityJson`, `EmptyTile_OffRootNode_ResolvesToNone`, `Precedence_ShearsOrganism_BeatsToolAndHarvest`, `Precedence_ToolSelected_BeatsPileAndPlant`, `Precedence_PileBeatsEmptyRootNodePlant` | compile-red: 12× CS1061 `'InputMapper' does not contain a definition for 'ResolveClick'` | InputMapperTests 16/16; Game.Tests 50/50; Sim.Tests 284/284 |
| 4 | 6 contract pins: `Scouting_PhaseAllCommands_PhaseIllegalWithDetail`, `Tending_PlantAndToolUse_AreLegal`, `Sickle_Cooldown_RejectionSurfacesRemainingTime`, `Ready_WithPendingDream_RejectsWithDetail`, `Ready_InCombat_RejectsPhaseIllegal`, `Feed_NoOrganism_RejectsWithDetail` | **GREEN-IMMEDIATE** per the plan's conditional RED — all six passed on first run (build 0 errors; InputMapperTests 22/22). The plan's RED condition ("RED if the mapper grew any client-side phase/tool gating") was FALSE: cycle-3 `ResolveClick` is a pure snapshot scan with no phase read, `Ready()` emits `GameCommandReady` ungated, nothing pre-clears belt cooldowns. The pins are genuine contract pins. | No code changes (verified: zero `Phase`/`Cooldown` references in `src/Bloomfall.Game/Input/**`); InputMapperTests 22/22; Sim.Tests 284/284 |
| 5 | No xunit test — Boot is a Node2D, not xunit-instantiable (M0-003 knowledge #2); RED is mechanical absence per plan | mechanical absence-red: Boot.cs had plant-only hardcoded wiring (lines 133–145, single left-click `PlantOrganism` branch); zero matches for `InputMapper`/`InputEventKey`/`Key.*`/`MouseButton.Right`/`ResolveClick`; InputMapper unwired. Pre-GREEN headless boot baseline healthy (5× sim tick, 0× SCRIPT ERROR) | Boot.cs rewired: `_mapper` field built from data root (tools.json order, frames.json ordered array, fertility.json feed amount, `Grid.RootNodes`); `_UnhandledInput`: Space/Enter → `ReadyCommand(_mapper.Ready())`, F → `CycleFrame()` + hint, Key1–Key7 → `SelectToolSlot` + hint, Left/Right mouse → `ResolveClick` → Prune/UseTool/Harvest/Plant/Feed seams; AC 9 via `Report(ok, detail, fallback)` → `Hud.ShowHint/ClearHint`. InputMapperTests 22/22; Game.Tests 56/56; Sim.Tests 284/284; headless boot healthy |
| 6 | No xunit test — smoke hook; RED by absence per plan | red-by-absence: no `--scripted-loop` hook (`OS.GetCmdlineUserArgs`/`scripted-loop` grep = 0 matches); headless run emitted 0 `Bloomfall scripted loop` lines, boot healthy | `--scripted-loop` hook in Boot.cs: plants via the SAME mapper path (`ResolveClick((11,8), Left)` → `PlantOrganism`), drives `Advance(TickClock.Dt)` 10×/frame while Combat (budget 4000 ticks), issues `ReadyCommand(_mapper.Ready())` on Tending (identical call to the Space/Enter handler), pins wave 2; terminals log `FAILED (…)` on budget/defeat/ready-rejection. CI: new "Headless scripted loop (60s wall clock)" step after the existing godot-boot step. Game.Tests 56/56; Sim.Tests 284/284 |

## Files changed

vs base e1d9d72 (uncommitted; `git status`):

- `src/Bloomfall.Game/Input/GameCommand.cs` (new) — view-side glue: `InputButton`/`ClickAction` enums + `ResolvedClick` record struct; no sim record duplication (uses `Bloomfall.Sim.Core` types).
- `src/Bloomfall.Game/Input/InputMapper.cs` (new) — pure sealed class, zero Godot types: `SelectToolSlot` (1-based, tools.json order), `CycleFrame` (frames.json ordered array), `Ready()` → `GameCommandReady`, `ResolveClick` with deterministic precedence (a) shears+organism→Prune, (b) tool→UseTool, (c) pile/rot→Harvest, (d) empty root node→Plant; right-click→Feed. No RNG, no phase gating.
- `src/Bloomfall.Game/Scenes/Boot.cs` (mod) — wires InputMapper to keyboard/mouse (cycles 1–5), stale comment rewritten, `--scripted-loop` headless hook + wave-2 pin (cycle 6); existing `Bloomfall boot`/`wave advance`/`sim tick` log lines intact.
- `.github/workflows/ci.yml` (mod) — new headless scripted-loop step (60s wall-clock cap, `|| [ $? -eq 124 ]`) with greps: `Bloomfall scripted loop — wave 2 active` present, `FAILED` absent, `SCRIPT ERROR` absent.
- `tests/Bloomfall.Game.Tests/InputMapperTests.cs` (new) — 22 tests (cycles 1–4); golden-map Run seed 1234 + `data/` root pattern per ClickToPlantTests.

## Data changes

None. `data/` untouched; `dotnet run --project tools/SyncData` run at finish = no-op sync.

## Full verification

- `dotnet build BLOOMFALL.sln` → **Build succeeded. 0 Warning(s), 0 Error(s)**.
- `dotnet test tests/Bloomfall.Sim.Tests` → **Passed: 284, Failed: 0** (expected 284 ✓).
- `dotnet test tests/Bloomfall.Game.Tests` → **Passed: 56, Failed: 0** (expected 56 ✓; `--filter InputMapperTests` → 22/22, `--filter ClickToPlantTests` → 3/3).
- `dotnet test tests/Bloomfall.Tool.Tests` → **Passed: 56, Failed: 1, Total: 57**. The failure is `IndexGeneratorTests.BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys`: the StoryBoard key regex `^(M[0-7]|BACKLOG)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$` rejects `M3a-001-playable-loop-input` (and the other seven `M3a-*` keys). **Pre-existing, unrelated to this story's diff**: verified by running the suite in a clean worktree at HEAD e1d9d72 — identical failure there (the `M3a-*` keys were ingested by the HEAD commit "M3a repair slice"). CI runs Tool.Tests, so CI is red at HEAD independent of this story; needs a tool-side fix (regex widening or key migration), out of scope here.

### Godot smoke gate (ACTIVE — diff touches src/Bloomfall.Game/**)

`dotnet run --project tools/SyncData` → `Synced data/ → .../src/Bloomfall.Game/res/data`. One Godot run at a time.

**Plain boot health (15s wall-clock cap) — PASS.** `/tmp/finish-boot.log` verbatim:

```
Godot Engine v4.8.stable.mono.official.6b1d9928d - https://godotengine.org

Bloomfall boot — run seeded, phase=Combat, data=/Users/admin/Development/software/AI/towers/towers/src/Bloomfall.Game/res/data
Bloomfall sim tick — tick=60
Bloomfall sim tick — tick=120
Bloomfall sim tick — tick=180
Bloomfall sim tick — tick=240
Bloomfall sim tick — tick=300
```

5× `Bloomfall sim tick` present; 0× `SCRIPT ERROR`; 0× `Invalid set index`/`null instance`/`Cannot instantiate C# script`.

**Scripted loop (AC 10, 60s wall-clock cap) — PASS.** `/tmp/finish-scripted.log` verbatim:

```
Godot Engine v4.8.stable.mono.official.6b1d9928d - https://godotengine.org

Bloomfall boot — run seeded, phase=Combat, data=/Users/admin/Development/software/AI/towers/towers/src/Bloomfall.Game/res/data
Bloomfall scripted loop — planted (11,8) ok=True
Bloomfall sim tick — tick=60
Bloomfall sim tick — tick=120
Bloomfall sim tick — tick=180
Bloomfall sim tick — tick=240
Bloomfall sim tick — tick=300
Bloomfall scripted loop — Ready issued (ok=True)
Bloomfall scripted loop — wave 2 active
Bloomfall wave advance — wave 1 cleared, wave 2 active
```

Required: `Bloomfall scripted loop — planted` ✓, `— Ready issued` ✓, `— wave 2 active` ✓, `Bloomfall sim tick` ✓ (5×); 0× `SCRIPT ERROR` ✓; 0× `FAILED` ✓.

## AC coverage summary

| AC | Where satisfied | Tests / evidence |
|---|---|---|
| 1. `Input/InputMapper.cs` + `Input/GameCommand.cs`, pure, no record duplication | Cycle 1 GREEN: both files created; InputMapper zero Godot types, emits sim's `GameCommand*` records | All 22 InputMapperTests run the pure class headless |
| 2. Ready: Space+Enter, Tending-only (sim), dream detail, wave 2 after wave-1 clear | Cycle 2: `Ready()` → `GameCommandReady`; Boot Space/Enter wiring; cycle 6 scripted loop pins wave 2 | `Space_And_Enter_ProduceReadyCommand`, `Ready_InTending_ResumesCombat`, `Ready_WithPendingDream_RejectsWithDetail`, `Ready_InCombat_RejectsPhaseIllegal`; smoke log `Ready issued (ok=True)` + `wave 2 active` |
| 3. Hotkeys 1–7 tools.json order, UseTool, cooldown remaining-time detail | Cycle 1: `SelectToolSlot`; cycle 3: tool→UseTool resolution; cycle 4: cooldown pin; Boot Key1–Key7 + hint | `Hotkeys_1_to_7_SelectTools_InToolsJsonOrder` (order read from data/tools.json, not hardcoded), `SelectToolSlot_OutOfRange_NoChange`, `ToolSelected_LeftClick_ResolvesToUseTool`, `Sickle_Cooldown_RejectionSurfacesRemainingTime`. Cooldown HUD → M3a-002 |
| 4. Feed: right-click, amount 10 pinned to fertility.json | Cycle 3: right-click → Feed unconditionally (sim gates NoOrganism); amount read from `data/fertility.json` | `RightClick_ResolvesToFeed_AmountFromFertilityJson`, `Feed_NoOrganism_RejectsWithDetail` |
| 5. Harvest: pile/rot left-click, no tool | Cycle 3: precedence (c) | `CorpsePile_LeftClick_ResolvesToHarvest`, `RotTile_LeftClick_ResolvesToHarvest` |
| 6. Prune: shears + organism; other tools → UseTool | Cycle 3: precedence (a)/(b) | `ShearsPlusOrganism_LeftClick_ResolvesToPrune`, `ShearsOnEmptyTile_FallsThroughToUseTool` |
| 7. F cycles frames (frames.json order, wraps), plant defaults bulb+thorn, M1-004 contract preserved | Cycle 2: `CycleFrame()` from ordered frames.json array; cycle 3: empty root node → Plant; Boot F + hint | `FrameCycle_Wraps_Bulb_Stalk_Maw_Bloom_Spire`, `EmptyRootNode_LeftClick_PlantsSelectedFrame`; `ClickToPlantTests` 3/3 regression pin green every cycle |
| 8. Deterministic precedence (a)→(d), right-click Feed, pure function of (event, snapshot) + selection | Cycle 3: `ResolveClick` snapshot scan, first match wins | `Precedence_ShearsOrganism_BeatsToolAndHarvest`, `Precedence_ToolSelected_BeatsPileAndPlant`, `Precedence_PileBeatsEmptyRootNodePlant` |
| 9. No client-side phase gating; rejections via `Hud.ShowHint(detail)` | Cycle 4 pins (Scouting PhaseIllegal, Tending legality, sim-enforced cooldown/DreamPending/PhaseIllegal/NoOrganism); Boot `Report(ok, detail, fallback)` → ShowHint/ClearHint | `Scouting_PhaseAllCommands_PhaseIllegalWithDetail`, `Tending_PlantAndToolUse_AreLegal` + cycle-4 sim-outcome pins |
| 10. `--scripted-loop` smoke gate + CI greps stay green, wall-clock cap | Cycle 6: hook in Boot.cs + CI scripted-loop step; finish re-ran both gates | Smoke-gate logs above (verbatim); CI step mirrors the proven cap pattern |

## Deviations from plan

- **Cycle 4 GREEN-IMMEDIATE**: the plan's conditional RED ("RED if the mapper grew any client-side phase/tool gating") did not fire — all six contract pins passed on first run; GREEN worker verified no code changes were needed. Recorded honestly per plan.
- **Cycle 3 test count**: dispatch said "ten" tests; the plan's spec list + criterion→test map total 11 names — all 11 written (noted in worklog).
- **Cycle 5 GREEN**: one CS0266 on first build (Godot `Key` enum is long-based) — fixed with an `(int)` cast on slot arithmetic; no behavioral change.
- **Tool.Tests pre-existing failure** (see Full verification): not caused by this story; left unfixed (out of story scope).

## Open issues

- `Bloomfall.Tool.Tests` `IndexGeneratorTests.BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys` fails at HEAD e1d9d72 and after this story: the StoryBoard key regex doesn't accept `M3a-*` story keys. Pre-existing; CI runs Tool.Tests → needs a tool-side fix (widen regex or migrate keys). Not this story's diff.
- Cooldown HUD → M3a-002 (deferred per AC 3).
- Tool behaviors beyond sickle/prune (graft_knife/lantern/wheelbarrow/rain_calling/seed_cache) → M4/M5/M7 per milestone plan; slots select and route through UseTool today.
- GUI manual check left to QA (step 6b) with the stale-assembly checklist: SyncData → `dotnet build` → restart/reload Godot editor → run.

## Known deferrals

- Cooldown HUD → M3a-002.
- Tool behaviors beyond sickle/prune → M4/M5/M7.
- GUI manual verification → step 6b (stale-assembly checklist applies).