---
story-key: M3a-001-playable-loop-input
step: 4
subject: PROGRESS/stories/M3a-001-playable-loop-input/impl-plan.md
subject-revision: e1d9d72 + cbfeabce
evaluated-at: 2026-12-24 09:20
---

# Implementation Plan Evaluation: M3a-001-playable-loop-input

## Verdict: APPROVED

Evaluated `impl-plan.md` (step 3, 6 TDD cycles) against `story-plan.md` (10 ACs),
`story-evaluation.md` (APPROVED), `brief.md`, and the actual repo source/data/CI. Every
repo fact the plan cites was re-verified against the tree this step.

## Checklist results

1. **Coverage — PASS.** All 10 ACs map to ≥1 test cycle (plan's AC→test table checked
   against story-plan.md's 10 ACs): AC 1 → Cycle 1 (compile seam, file layout) + Cycle 5
   wiring; AC 2 → Cycle 2 (`Space_And_Enter_ProduceReadyCommand`,
   `Ready_InTending_ResumesCombat`) + Cycle 4 (`Ready_WithPendingDream_RejectsWithDetail`,
   `Ready_InCombat_RejectsPhaseIllegal`) + Cycle 6 end-to-end wave-2 proof; AC 3 → Cycle 1
   (hotkeys 1–7 in tools.json order, out-of-range) + Cycle 3 (`ToolSelected_LeftClick_ResolvesToUseTool`)
   + Cycle 4 (`Sickle_Cooldown_RejectionSurfacesRemainingTime`); AC 4 → Cycle 3
   (`RightClick_ResolvesToFeed_AmountFromFertilityJson`, amount == 10) + Cycle 4
   (`Feed_NoOrganism_RejectsWithDetail`); AC 5 → Cycle 3 (`CorpsePile_LeftClick_ResolvesToHarvest`,
   `RotTile_LeftClick_ResolvesToHarvest`); AC 6 → Cycle 3 (`ShearsPlusOrganism_LeftClick_ResolvesToPrune`,
   `ShearsOnEmptyTile_FallsThroughToUseTool` — step-2 stub pin honored); AC 7 → Cycle 2
   (`FrameCycle_Wraps_Bulb_Stalk_Maw_Bloom_Spire`) + Cycle 3 (`EmptyRootNode_LeftClick_PlantsSelectedFrame`)
   + `ClickToPlantTests` regression; AC 8 → Cycle 3 precedence matrix (4 tests); AC 9 →
   Cycle 4 (`Scouting_PhaseAllCommands_PhaseIllegalWithDetail`, `Tending_PlantAndToolUse_AreLegal`)
   + Cycle 5 hint wiring; AC 10 → Cycle 6 (`--scripted-loop` pinned lines + CI extension).

2. **TDD ordering — PASS.** Cycles 1–4 state the failing test(s) before the minimal
   implementation, with an explicit RED state each (C1: namespace absent → compile error;
   C2: `Ready()`/`CycleFrame()` absent; C3: `ResolveClick` absent). Cycles 5–6 are Boot
   (Node2D — not xunit-instantiable per M0-003 knowledge #2) and CI wiring; the plan
   honestly defines mechanical RED states (Boot's single-command hardcoded wiring proven
   by the scripted loop's absence of mapper-path lines; Cycle 6 red by absence of
   `Bloomfall scripted loop` lines). Cycle 4 is a contract-pin cycle with a documented
   conditional RED ("RED if the mapper grew any client-side phase/tool gating") and an
   explicit no-implementation-needed fallback — acceptable. Every cycle's Verify runs both
   test suites, so the suite stays green between cycles; the 284-test Sim suite is
   regression-pinned untouched throughout.

3. **Realism — PASS.** All referenced files/lines verified this step:
   - Six sim seams at the exact cited lines: `ReadyCommand` (Sim.cs:342, Tending-only +
     `DreamPending` gate verified at 344–349), `PlantOrganism` (:528), `HarvestCorpsePile`
     (:620), `UseTool` (:677, gate order phase→catalog→cooldown→behavior; cooldown detail
     contains "s remaining" at :696; stub detail "behavior lands M4/M5/M7" at :708),
     `PruneOrganism` (:762), `FeedOrganism` (:804). All outcomes `(Ok, Rejected, Detail)`.
   - `GameCommand*` records + rejection enums + outcomes in `Sim/Core/GameCommand.cs`;
     `GameCommandReady` in `GameCommandReady.cs` — emit, no duplication (plan matches).
   - `RunState`: `Phase` (default `Scouting`, RunState.cs:14), `CorpsePiles` (:93),
     `RotTiles` (:102), `ToolCooldowns` (:122), `PendingDreamId` (:157) all exist.
   - `Sim.Tick` (long, Sim.cs:291), `Sim.Grid` (:21), `Sim.Frames` (:199), `Sim.Tools`
     (:212); `MapGrid.RootNodes` (`IReadOnlyList<RootNode>`, MapGrid.cs:20);
     `RootNode(Vec2i Tile)` record struct (RootNode.cs:9).
   - Golden map `data/maps/heartwood.json`: exactly the 8 root nodes the plan pins —
     (11,7)(12,7)(13,7)(11,8)(13,8)(11,9)(12,9)(13,9).
   - Data pins: tool order = tools.json array (sickle, prune_shears, graft_knife, lantern,
     wheelbarrow, rain_calling, seed_cache — verified); `ToolCatalog.Tools` is "in file
     order" (ToolCatalog.cs:34–35); frame order = frames.json array
     (bulb/stalk/maw/bloom/spire — verified); `FrameCatalog.All` is an unordered dictionary
     (FrameCatalog.cs:36 — plan's risk 3 correct); `compost_per_growth_stage: 10` at
     `data/fertility.json:26`.
   - `Hud.ShowHint(string)`/`Hud.ClearHint()` exist (Hud.cs:58/61); Boot's hint convention
     (success → ClearHint, rejection → ShowHint(Detail)) verified at Boot.cs:140–143.
   - Boot.cs audit D1 confirmed: only `_UnhandledInput` left-click → `PlantOrganism`
     "bulb"/`["thorn"]` (Boot.cs:133–145); stale comment at :82–83 ("no auto-resume input
     in Boot yet — M3-002") — plan's update-when-rewiring note matches.
   - `ClickToPlantTests` pattern verified: `Run(1234, GoldenDataDir)` repo-root walk,
     pins (11,8)/(13,8), non-root (10,8) — the plan's test-fixture plan mirrors it exactly.
   - CI `godot-boot` job verified (ci.yml:96–113): greps absence of `SCRIPT ERROR` +
     presence of `Bloomfall sim tick` only — the plan correctly does NOT claim a
     `Bloomfall boot` grep (step-2 nit honored); Linux CI uses `timeout 15`, exit 124
     tolerated — the plan's CI extension mirrors this idiom.
   - GodotSharp 4.8 SDK claims independently re-verified against the actual
     `GodotSharp.xml` (4.8.0 NuGet package): `Godot.Key` has `Space/Enter/F/Key1`–`Key7`;
     `InputEventKey.Keycode` exists; `OS.GetCmdlineUserArgs` exists with the documented
     `--` convention for custom args.
   - New files clearly marked NEW (`Input/InputMapper.cs`, `Input/GameCommand.cs`,
     `tests/Bloomfall.Game.Tests/InputMapperTests.cs`); `src/Bloomfall.Game/Input/`
     directory does not exist yet (ARCH §2 layout).
   - Test commands are the repo's documented ones: `dotnet build BLOOMFALL.sln`,
     `dotnet test tests/Bloomfall.Sim.Tests`, `dotnet test tests/Bloomfall.Game.Tests`
     (+ `--filter`), `dotnet run --project tools/SyncData`, headless Godot run with the
     BACKLOG-004 wall-clock cap (`cmd & pid=$!; sleep N; kill $pid` — macOS has no
     `timeout`).

4. **Boundaries — PASS.** InputMapper is a pure sealed class with zero Godot types in its
   API (neutral `InputButton`/`ClickAction`/`ResolvedClick` descriptors; Godot event
   translation confined to Boot's thin layer — Risk 1). No `Bloomfall.Sim` changes at all
   (sim suite untouched, 284 green). All game numbers are data-driven, none hardcoded:
   feed amount read from `fertility.json` (`compost_per_growth_stage`), tool order from
   `tools.json`, frame order from `frames.json` (plan explicitly avoids the unordered
   `FrameCatalog.All` for cycle order). Sim `GameCommand*` records emitted, never
   duplicated. View wiring lives in Boot (the Game entrypoint); no new sim systems to wire
   from `Run.cs`.

5. **Determinism — PASS.** InputMapper holds no RNG — selection state only
   (`SelectedToolId`/`SelectedFrameId`/frame index); `ResolveClick` is a pure function of
   (tile, snapshot, button) with no phase gating (ARCH §3.14). The scripted loop drives
   `Sim.Advance` with a fixed delta and a tick budget (4000) — deterministic, polls sim
   state not wall clock for wave-1 clear (Risk 2 hedge is sound: wave-1 clear unpinned,
   wave-5 at 2677 per M3-002 knowledge). No `RunState` shape changes; no unseeded
   `System.Random` anywhere in the plan.

6. **Size — PASS.** One coherent PR: 2 new source files + 1 new test file + Boot/Hud MODs
   + optional CI extension; 6 cycles, split-mode assignment spelled out (RED workers own
   tests, GREEN workers own `src/Bloomfall.Game/Input/*`, `Scenes/Boot.cs`, `Ui/Hud.cs`
   only if a hint gap appears, `ci.yml`). Scope boundaries explicit (cooldown HUD → M3a-002,
   tool behaviors → M4/M5/M7, organ picker/keybinds/tablet seam → out).

## Notes (non-blocking, for the implementer)

- **Cycle 4 conditional RED:** the contract-pin tests could pass immediately if the mapper
  never grew gating. The plan documents this honestly ("Minimal implementation: none
  expected"); step 5's RED worker should still write the tests first and record the RED
  state as "contract pins written against a mapper with no gating" rather than forcing a
  spurious failure.
- **"284 green" Sim count** is carried from the brief/step-2 verification (not re-runnable
  read-only here); it is a regression pin, not a plan-behavior claim — fine.
- **Boot data reads at runtime** resolve via the existing `res://res/data` path logic
  (Boot.cs:42–45) — Cycle 5's "load from data/tools.json" means that resolved root, not
  the repo-root walk; trivial but worth the implementer's attention when writing `_Ready`.
- **CI extension is optional per story-plan** and the plan includes it — consistent with
  AC 10 ("extend the job or add a manual wall-clock-capped run"); the plan does both
  (manual cap locally, `timeout 60` in Linux CI), which is strictly stronger.
- Step-2 notes all carried into the plan: shears-on-empty-tile stub pin (Cycle 3),
  stale Boot comment (Cycle 5), SDK-verified keycodes (verified again this step),
  tick-budget hedge (Risk 2), stale-assembly checklist for the GUI check (Cycle 6 verify).

## Required revisions

None.