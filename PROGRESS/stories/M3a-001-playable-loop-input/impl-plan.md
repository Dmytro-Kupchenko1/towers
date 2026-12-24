---
story-key: M3a-001-playable-loop-input
step: 3
subject: PROGRESS/stories/M3a-001-playable-loop-input/story.md + PROGRESS/stories/M3a-001-playable-loop-input/story-plan.md + PROGRESS/stories/M3a-001-playable-loop-input/story-evaluation.md
subject-revision: e1d9d72 + 81497491 + 6711f6bf + 9073824c
produced-at: 2026-12-24 09:13
---

# Implementation Plan: M3a-001-playable-loop-input

Pure view/input wiring over the tested sim seams — **no sim changes, no `data/` changes**.
Primary test seam: `tests/Bloomfall.Game.Tests/InputMapperTests.cs` (new, pure — no Node2D;
golden-map `Run` seed 1234 + `data/` root per the verified `ClickToPlantTests.BootedRun`
pattern). Regression pins: `ClickToPlantTests` stays green unchanged; `dotnet test
tests/Bloomfall.Sim.Tests` (284 green) untouched.

## Verified repo facts (this step)

- Sim seams (all in `src/Bloomfall.Sim/Core/Sim.cs`, type `SimCore` via `Run.Sim`):
  `ReadyCommand(GameCommandReady)→ReadyOutcome` (Tending-only; `DreamPending` gate),
  `PlantOrganism(GameCommandPlantOrganism)→PlantOutcome`, `HarvestCorpsePile(Vec2i)→HarvestOutcome`,
  `UseTool(GameCommandUseTool)→ToolOutcome` (phase→catalog→cooldown→behavior; sickle live,
  other six stubs "behavior lands M4/M5/M7"), `PruneOrganism(GameCommandPruneOrganism)→PruneOutcome`,
  `FeedOrganism(GameCommandFeedOrganism)→FeedOutcome`. All outcomes `(Ok, Rejected, Detail)`.
- `GameCommand*` records + rejection enums + outcome records all live in
  `src/Bloomfall.Sim/Core/GameCommand.cs` (+ `GameCommandReady.cs`) — emit, never duplicate.
- `RunState` exposes `Phase`, `Wave`, `Sap`, `Compost`, `Organisms`, `CorpsePiles`, `RotTiles`,
  `ToolCooldowns`, `PendingDreamId` — the mapper's snapshot queries need nothing else.
- `Sim.Tick` (long) exists; `Sim.Grid` is a `MapGrid` with `IReadOnlyList<RootNode> RootNodes`
  (`RootNode(Vec2i Tile)` record struct). Golden map `data/maps/heartwood.json` has 8 root
  nodes: (11,7)(12,7)(13,7)(11,8)(13,8)(11,9)(12,9)(13,9) — (11,8) and (13,8) are the
  `ClickToPlantTests` pins.
- Catalogs: `Sim.Tools.Tools` is an ordered `IReadOnlyList<ToolDef>` (tools.json order:
  sickle, prune_shears, graft_knife, lantern, wheelbarrow, rain_calling, seed_cache);
  `Sim.Frames.All` is a dictionary (unordered) — the frame cycle order bulb→stalk→maw→bloom→spire
  must come from the ordered `frames.json` array, loaded view-side.
- Data pins: feed amount 10 = `compost_per_growth_stage: 10` (`data/fertility.json:26`);
  frame order = `data/frames.json`; tool order = `data/tools.json`.
- GodotSharp 4.8 SDK (verified by reflection against the actual `GodotSharp.dll` 4.8.0, not memory):
  `Godot.Key` has `Space`, `Enter`, `F`, `Key1`–`Key7`; `InputEventKey.Keycode` (and
  `PhysicalKeycode`) exist; `OS.GetCmdlineUserArgs()` exists (custom args must follow `--`,
  per the SDK docs).
- `Hud.ShowHint(string)` / `Hud.ClearHint()` exist (`src/Bloomfall.Game/Ui/Hud.cs`); Boot's
  existing convention: success → `ClearHint()`, rejection → `ShowHint(outcome.Detail ?? …)`.
- CI `godot-boot` job (`.github/workflows/ci.yml`): greps **absence of `SCRIPT ERROR`** and
  **presence of `Bloomfall sim tick`** only — `Bloomfall boot` is emitted but not grepped
  (step-2 nit; keep emitting all lines regardless). Linux CI has `timeout`; macOS does not
  (BACKLOG-004: `cmd & pid=$!; sleep N; kill $pid`).
- `Boot.cs:82–83` carries a stale comment ("no auto-resume input in Boot yet — M3-002") —
  update when rewiring (step-2 note).
- Provenance note: dispatch-time story.md hash `81497491` no longer matches the working tree
  (`aaaa09b9` — frontmatter drift after dispatch, likely the orchestrator's state flip);
  dispatch values copied verbatim per the supply rule.

## Criterion → test map

| AC | Test(s) / check |
|---|---|
| 1 (Input seam, pure mapper) | `InputMapperTests` compiles against `Bloomfall.Game.Input.InputMapper` with zero Godot types in its API; `dotnet build BLOOMFALL.sln` green; files at `src/Bloomfall.Game/Input/{InputMapper,GameCommand}.cs` |
| 2 (Ready) | `Space_And_Enter_ProduceReadyCommand`; `Ready_InTending_ResumesCombat` (golden Run: Tending → `ReadyCommand` ok, phase `Combat`); `Ready_WithPendingDream_RejectsWithDetail` (Cycle 4); end-to-end wave-2 proof = Cycle 6 scripted-loop log line |
| 3 (Tool belt 1–7 + UseTool) | `Hotkeys_1_to_7_SelectTools_InToolsJsonOrder`; `SelectToolSlot_OutOfRange_NoChange`; `ToolSelected_LeftClick_ResolvesToUseTool`; `Sickle_Cooldown_RejectionSurfacesRemainingTime` (Cycle 4) |
| 4 (Feed) | `RightClick_ResolvesToFeed_AmountFromFertilityJson` (amount == 10); `Feed_NoOrganism_RejectsWithDetail` (Cycle 4) |
| 5 (Harvest) | `CorpsePile_LeftClick_ResolvesToHarvest`; `RotTile_LeftClick_ResolvesToHarvest` |
| 6 (Prune) | `ShearsPlusOrganism_LeftClick_ResolvesToPrune`; `ShearsOnEmptyTile_FallsThroughToUseTool` (step-2 pin: stub detail asserted, not swallowed) |
| 7 (Plant + frame cycle) | `FrameCycle_Wraps_Bulb_Stalk_Maw_Bloom_Spire`; `EmptyRootNode_LeftClick_PlantsSelectedFrame`; regression: `ClickToPlantTests` (all 3) stays green unchanged |
| 8 (Click precedence) | `Precedence_ShearsOrganism_BeatsToolAndHarvest`; `Precedence_ToolSelected_BeatsPileAndPlant`; `Precedence_PileBeatsEmptyRootNodePlant`; `LeftClick_OffRootNode_EmptyTile_ResolvesToNone` |
| 9 (No client-side gating; details surface) | `Scouting_PhaseAllCommands_PhaseIllegalWithDetail`; `Tending_PlantAndToolUse_AreLegal`; Boot hint wiring = build + headless boot health (Cycle 5), no xunit Node2D instantiation |
| 10 (Smoke gate) | Cycle 6: `--scripted-loop` headless run emits pinned lines `Bloomfall scripted loop — planted`, `— Ready issued`, `— wave 2 active`; CI `godot-boot` greps (`Bloomfall sim tick` present, no `SCRIPT ERROR`) stay green |

## TDD cycles

Six cycles (≥4 → step-5 split mode). Suite stays green after every cycle; sim suite
(284 tests) is untouched throughout — run it once per cycle as a regression pin.

### Cycle 1: Input seam skeleton + tool belt hotkeys (AC 1, AC 3-selection)

- Failing test: `tests/Bloomfall.Game.Tests/InputMapperTests.cs` (NEW file) —
  `Hotkeys_1_to_7_SelectTools_InToolsJsonOrder`: construct `InputMapper` with tool order read
  from `data/tools.json` (repo-root walk, `ClickToPlantTests.RepoRoot()` pattern);
  `SelectToolSlot(1..7)` → `SelectedToolId` == sickle, prune_shears, graft_knife, lantern,
  wheelbarrow, rain_calling, seed_cache. `SelectToolSlot_OutOfRange_NoChange`: slot 0 and 8
  leave `SelectedToolId` null (no selection by default — M1-004 contract). RED: the
  `Bloomfall.Game.Input` namespace doesn't exist → compile error.
- Minimal implementation: NEW `src/Bloomfall.Game/Input/GameCommand.cs` — view-side input
  glue, no duplication of sim records: `enum InputButton { Left, Right }`,
  `enum ClickAction { None, Prune, UseTool, Harvest, Plant, Feed }`,
  `readonly record struct ResolvedClick(ClickAction Action, Vec2i Tile, string? ToolId,
  string? FrameId, int FeedAmount)`. NEW `src/Bloomfall.Game/Input/InputMapper.cs` — **pure
  sealed class, zero Godot types** (M0-003 knowledge #2): ctor
  `(IReadOnlyList<string> toolOrder, IReadOnlyList<string> frameOrder, IEnumerable<Vec2i>
  rootNodeTiles, int feedAmountPerStage)`; selection state `SelectedToolId` (null default),
  `SelectedFrameId` (default `frameOrder[0]` = "bulb"); `SelectToolSlot(int slot)` (1-based,
  out-of-range → false, no change). No RNG, no phase gating.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` (red → green);
  `dotnet test tests/Bloomfall.Game.Tests --filter InputMapperTests` (red → green);
  `dotnet test tests/Bloomfall.Sim.Tests` (284 green, unchanged).

### Cycle 2: Ready keys + frame cycling (AC 2-keys, AC 7-frame)

- Failing test (same `InputMapperTests.cs`):
  `Space_And_Enter_ProduceReadyCommand` — `mapper.Ready()` returns `new GameCommandReady()`
  (the sim record from `Sim/Core/GameCommandReady.cs`);
  `Ready_InTending_ResumesCombat` — golden `Run(1234, data/)`, `State.Phase = RunPhase.Tending`,
  `State.Wave = 1` → `Sim.ReadyCommand(mapper.Ready())` → `Ok`, phase `Combat`;
  `FrameCycle_Wraps_Bulb_Stalk_Maw_Bloom_Spire` — default `SelectedFrameId == "bulb"`;
  five `CycleFrame()` presses walk stalk→maw→bloom→spire→bulb (frames.json order, wraps);
  frame order supplied from the ordered `data/frames.json` array (the sim's `FrameCatalog.All`
  dictionary is unordered — do not use it for order). RED: `Ready()`/`CycleFrame()` absent.
- Minimal implementation: `InputMapper.Ready()` → `GameCommandReady()`; `CycleFrame()` advances
  an index through `_frameOrder` with wrap; `SelectedFrameId` getter.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Game.Tests --filter
  InputMapperTests` (red → green); `dotnet test tests/Bloomfall.Sim.Tests` (284 green).

### Cycle 3: Click precedence matrix (AC 8, AC 4/5/6/7 commands)

- Failing test (same file), golden-map `Run(1234, data/)` per `ClickToPlantTests.BootedRun`
  pattern (Combat, Wave 1):
  - `ShearsPlusOrganism_LeftClick_ResolvesToPrune` — plant at (11,8) via the sim seam first,
    select slot 2 (`prune_shears`) → `ResolveClick((11,8), state, Left)` → `Prune`.
  - `ShearsOnEmptyTile_FallsThroughToUseTool` — shears selected, empty root node (13,8) →
    `UseTool` with `ToolId == "prune_shears"` (step-2 note: pin the stub path, don't swallow it).
  - `ToolSelected_LeftClick_ResolvesToUseTool` — sickle selected (slot 1), tile (12,7) →
    `UseTool("sickle", (12,7))`.
  - `CorpsePile_LeftClick_ResolvesToHarvest` — no tool; add `new CorpsePile { Tile = (12,7) }`
    to `state.CorpsePiles` → `Harvest`.
  - `RotTile_LeftClick_ResolvesToHarvest` — no tool; `state.RotTiles.Add(new RotTile { Tile =
    (11,9) })` → `Harvest`.
  - `EmptyRootNode_LeftClick_PlantsSelectedFrame` — no tool, empty root node (11,8) → `Plant`
    with `FrameId == "bulb"` (default); after one `CycleFrame()` → `FrameId == "stalk"`.
  - `RightClick_ResolvesToFeed_AmountFromFertilityJson` — right-click (11,8) → `Feed` with
    `Amount` == `compost_per_growth_stage` read from `data/fertility.json` (== 10; no invented
    number).
  - `LeftClick_OffRootNode_EmptyTile_ResolvesToNone` — empty non-root tile (10,8) → `None`
    (no command; sim stays the sole validator).
  - `Precedence_ShearsOrganism_BeatsToolAndHarvest` / `Precedence_ToolSelected_BeatsPileAndPlant` /
    `Precedence_PileBeatsEmptyRootNodePlant` — compound tiles pin first-match-wins:
    (a) shears+organism beats (b)/(c); (b) any tool beats pile/rot/plant; (c) pile/rot on a
    root node beats (d) plant.
  RED: `ResolveClick` absent.
- Minimal implementation: `InputMapper.ResolveClick(Vec2i tile, RunState state, InputButton
  button)` — pure snapshot scan (organism by tile in `state.Organisms`; pile in
  `state.CorpsePiles` Fresh/Decaying; rot in `state.RotTiles`; root-node membership in the
  ctor-supplied set): Right → `Feed(tile, feedAmountPerStage)` unconditionally (sim gates
  `NoOrganism`); Left precedence (a) shears+organism → Prune, (b) tool selected → UseTool,
  (c) pile/rot → Harvest, (d) empty root node → Plant(selected frame), else None. **No phase
  gating, no randomness** (ARCH §3.14).
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Game.Tests --filter
  InputMapperTests` (red → green); `dotnet test tests/Bloomfall.Game.Tests` (ClickToPlantTests
  regression green); `dotnet test tests/Bloomfall.Sim.Tests` (284 green).

### Cycle 4: Phase gating falls through to sim; rejection details (AC 9, AC 2-dream, AC 3-cooldown)

- Failing test (same file) — contract pins on the golden map (ClickToPlantTests precedent):
  - `Scouting_PhaseAllCommands_PhaseIllegalWithDetail` — fresh `Run(1234, data/)`, phase
    `Scouting` (no `BeginWave`): mapper-resolved plant/feed/prune/use-tool commands all
    rejected by the sim with `PhaseIllegal` and **non-null `Detail`**.
  - `Tending_PlantAndToolUse_AreLegal` — phase `Tending`: plant ok; sickle use ok (cooldown
    spent).
  - `Sickle_Cooldown_RejectionSurfacesRemainingTime` — use sickle twice back-to-back in
    Combat: second rejects `ToolOnCooldown` with detail containing "remaining" (frozen-Tending
    cooldown keeps rejecting — ARCH §3.12; the mapper must not pre-clear or bypass).
  - `Ready_WithPendingDream_RejectsWithDetail` — `State.PendingDreamId = "test-dream"` →
    `ReadyCommand(mapper.Ready())` rejects `DreamPending`, detail non-null (DreamModal, M3-005,
    resolves it — unchanged here).
  - `Ready_InCombat_RejectsPhaseIllegal` — Combat → `PhaseIllegal` (sim-enforced; mapper adds
    no client-side gate).
  - `Feed_NoOrganism_RejectsWithDetail` — right-click empty tile → sim `NoOrganism`, detail
    non-null.
  RED if the mapper grew any client-side phase/tool gating; green pins the fall-through.
- Minimal implementation: none expected — these pin the no-gating contract already required by
  Cycles 2–3. If any test forces a change, it lands here (e.g. detail pass-through).
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Game.Tests --filter InputMapperTests` (red → green);
  `dotnet test tests/Bloomfall.Sim.Tests` (284 green).

### Cycle 5: Boot rewiring through the mapper (AC 1-view, AC 2/4/5/6/7/9 wiring)

- Failing check: Boot is a Node2D — not xunit-instantiable (M0-003 knowledge #2). Red state =
  `Boot.cs` still hardcodes left-click→`PlantOrganism("bulb", ["thorn"])` only, no keys, no
  right-click, no selection (audit D1); proven mechanically by the Cycle 6 scripted loop's
  absence of mapper-path lines. Cycle 5's own gate: full suite green + headless boot healthy.
- Minimal implementation — `src/Bloomfall.Game/Scenes/Boot.cs` MOD:
  - `_Ready`: load ordered tool ids from `data/tools.json` (`tools[].id`) and frame ids from
    `data/frames.json` (`frames[].id`, ordered array — not the unordered `FrameCatalog.All`),
    feed amount from `data/fertility.json` (`compost_per_growth_stage`), root-node tiles from
    `_run.Sim.Grid.RootNodes` (`RootNode.Tile`); construct `InputMapper` after grid load.
    Update the stale comment at Boot.cs:82–83 (M3-002 shipped, this story owns the gap).
  - `_UnhandledInput` rewrite: `InputEventKey { Pressed }` — `Key.Space`/`Key.Enter` →
    `Sim.ReadyCommand(_mapper.Ready())`; `Key.F` → `_mapper.CycleFrame()`; `Key.Key1`–`Key.Key7`
    → `_mapper.SelectToolSlot(n)`. `InputEventMouseButton { Pressed }` — Left/Right →
    `tile = ViewMath.TileFromWorld(GetGlobalMousePosition())` → `_mapper.ResolveClick(tile,
    _run.Sim.State, button)` → switch on `ClickAction` calling the matching seam
    (`PruneOrganism` / `UseTool` / `HarvestCorpsePile(tile)` / `PlantOrganism` with selected
    frame + `["thorn"]` / `FeedOrganism(tile, amount)`). Existing hint convention kept:
    success → `_hud.ClearHint()`, rejection → `_hud.ShowHint(outcome.Detail ?? …)` (AC 9).
    Selection beats: `ShowHint($"Tool: …")` / `ShowHint($"Frame: …")` (minimal Hud text; no
    Hud API change needed beyond existing ShowHint/ClearHint).
  - Godot event translation stays in Boot (neutral descriptors in the mapper — plan Risk 1);
    SDK-verified key names: `Key.Space/Enter/F/Key1..Key7`, `InputEventKey.Keycode`.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Game.Tests` (all green,
  ClickToPlantTests unchanged); `dotnet test tests/Bloomfall.Sim.Tests` (284 green);
  `dotnet run --project tools/SyncData` then headless boot health (mirrors CI):
  `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . 2>&1
  | tee /tmp/boot.log || true` — no `SCRIPT ERROR`, `Bloomfall sim tick` present (wall-clock
  cap: `cmd & pid=$!; sleep 15; kill $pid` — macOS has no `timeout`).

### Cycle 6: `--scripted-loop` smoke gate + CI extension (AC 10)

- Failing check: headless `--scripted-loop` run emits no `Bloomfall scripted loop` lines
  (hook doesn't exist yet) — red by absence.
- Minimal implementation:
  - `Boot.cs` MOD: detect `--scripted-loop` in `_Ready` via `OS.GetCmdlineUserArgs()`
    (SDK-verified; custom args follow `--`). Scripted sequence, all through the **same mapper
    path as real input**: (1) plant at root node (11,8) via
    `_mapper.ResolveClick(new Vec2i(11,8), _run.Sim.State, InputButton.Left)` → log
    `Bloomfall scripted loop — planted (11,8)`; (2) fast-forward: in `_Process`, while scripted
    and phase != `Tending` and tick < budget, drive `_run.Sim.Advance` with a fixed delta
    (deterministic; TickClock epsilon 1e-6 tolerance per M3-001 knowledge) — tick budget e.g.
    4000 (wave-1 clear is unpinned; wave-5 completion is tick 2677, M3-002 knowledge — budget
    is the Risk-2 hedge), log `Bloomfall scripted loop — tending reached at tick N`; (3) issue
    Ready through the mapper: `Sim.ReadyCommand(_mapper.Ready())` — the identical call the
    Space/Enter handler makes — log `Bloomfall scripted loop — Ready issued (ok=…)`; (4) when
    `State.Wave == 2 && Phase == Combat` log **`Bloomfall scripted loop — wave 2 active`** and
    stop advancing. Budget exhaustion logs `Bloomfall scripted loop — FAILED (budget)` and
    exits non-zero-visible in the log.
  - `.github/workflows/ci.yml` MOD (optional per story-plan, included): in the `godot-boot`
    job, after the existing boot step (whose greps — `Bloomfall sim tick` present, no `SCRIPT
    ERROR` — stay untouched and green), add a second wall-clock-capped run
    (`timeout 60 "$GODOT_BIN" --headless . -- --scripted-loop`, `|| [ $? -eq 124 ]`) grepping
    `Bloomfall scripted loop — wave 2 active` + no `SCRIPT ERROR`.
- Data changes: none.
- Verify (manual + CI):
  `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` →
  `cd src/Bloomfall.Game && (/Applications/Godot_mono.app/Contents/MacOS/Godot --headless .
  -- --scripted-loop > /tmp/scripted.log 2>&1 &) ; pid=$!; sleep 60; kill $pid 2>/dev/null`
  (BACKLOG-004 cap) — grep `Bloomfall scripted loop — planted`, `— Ready issued`,
  `— wave 2 active`, and `Bloomfall sim tick`; no `SCRIPT ERROR`. Then full
  `dotnet test tests/Bloomfall.Game.Tests` + `dotnet test tests/Bloomfall.Sim.Tests` green.
  GUI manual check (stale-assembly checklist): SyncData → `dotnet build` → restart/reload Godot
  editor → run: keys 1–7/F/Space/Enter, left/right click all behave; wave 1 → Tending → Ready
  → wave 2.

**Cycle count: 6** (≥4 → step-5 split mode: RED workers write `InputMapperTests.cs`; GREEN
workers own `src/Bloomfall.Game/Input/*`, `Scenes/Boot.cs`, `Ui/Hud.cs` (only if a hint API
gap appears), `.github/workflows/ci.yml`).

## Branch

`sdlc/M3a-001-playable-loop-input` (orchestrator sets up; no commits by this step).

## Out of scope for this task

- Cooldown/fertility HUD visuals → M3a-002-hud-fertility-soil.
- Tool behaviors beyond sickle + prune (sim stubs land M4/M5/M7).
- GraftBench scene / bench-graft UI (graft knife fires via the `UseTool` stub).
- Organ picker (organ slots fixed `["thorn"]`), keybind settings UI, tablet/Switch 2 seam.
- DreamModal changes (M3-005 shipped; Ready's `DreamPending` rejection just surfaces).
- Any sim-side change; any `data/` change.

## Risks / fallbacks

1. **Godot event translation** — SDK-verified this step (`Key.Space/Enter/F/Key1..Key7`,
   `InputEventKey.Keycode`, `OS.GetCmdlineUserArgs` all exist in GodotSharp 4.8.0). Neutral
   descriptors keep any residual gap (e.g. macOS right-click capture) confined to Boot's thin
   layer; fallback: `SetInputAsHandled`/`InputEventMouseButton.ButtonIndex == MouseButton.Right`
   quirks handled in Boot only.
2. **Wave-1 clear duration headless** — unpinned (M3-002 pins wave-5 at tick 2677, wave-12
   Victory at 8522). Fixed-delta fast-forward + tick budget (4000) in the scripted loop is the
   hedge; wall-clock cap via `cmd & pid=$!; sleep N; kill $pid` (macOS has no `timeout`,
   BACKLOG-004). CI (Linux) uses `timeout 60`.
3. **Frame cycle order** — `FrameCatalog.All` is an unordered dictionary; the mapper gets the
   ordered `frames.json` array from Boot. Test asserts the full bulb→stalk→maw→bloom→spire wrap.
4. **DreamModal interaction** — Ready during a pending dream surfaces `DreamPending` via the
   hint line (Cycle 4 pin); verify the hint doesn't fight the modal in the GUI check.
5. **Stale-assembly trap** — GUI verification requires SyncData → `dotnet build` → editor
   restart/reload (AGENTS.md standing item; Risk 6 of the story plan).
6. **BACKLOG-005 QA harness absent** — this story's `--scripted-loop` hook is the minimal
   substitute; a future harness story should absorb it.