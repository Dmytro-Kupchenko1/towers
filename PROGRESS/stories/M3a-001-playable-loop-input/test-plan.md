---
story-key: M3a-001-playable-loop-input
step: 6
subject: PROGRESS/stories/M3a-001-playable-loop-input/story-plan.md + PROGRESS/stories/M3a-001-playable-loop-input/impl-plan.md + PROGRESS/stories/M3a-001-playable-loop-input/impl-report.md
subject-revision: e1d9d72 + 6711f6bf + cbfeabce + 0bed316e
produced-at: 2026-12-24 10:32
---

# Manual Test Plan: M3a-001-playable-loop-input

## Environment contract

- **Branch / tree:** `sdlc/M3a-001-playable-loop-input` (base `e1d9d72`; story changes
  UNCOMMITTED — step 7 owns commits). QA runs against the working tree as-is; do not
  commit, do not `git restore`.
- **Stale-assembly checklist (mandatory before EVERY Godot run):**
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`;
     boot log must show `data=.../src/Bloomfall.Game/res/data`)
  2. `dotnet build BLOOMFALL.sln` (expect 0 errors, 0 warnings)
  3. Restart the Godot editor or Build → Reload Current Project (GUI runs only)
  4. Run. A stale in-memory assembly is the #1 cause of false GUI verdicts (AGENTS.md).
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
  One Godot run at a time.
- **Seed:** `1234` — hardcoded in `Boot.cs` (`new Run(seed: 1234, dataRoot: res/data)`).
  The run is deterministic; every case is re-runnable and the seed is part of the evidence.
- **Wall-clock caps (BACKLOG-004: macOS has no `timeout`):**
  `(cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . \
  -- --scripted-loop > evidence/TC-NN.log 2>&1 &); pid=$!; sleep 60; kill $pid 2>/dev/null`
  Caps used: 15 s plain boot, 60 s scripted loop (mirrors the CI step).
- **Harness availability (BACKLOG-005 NOT landed):** no `--qa-script` / `--qa-screenshot` /
  `RunState` state-dump harness exists. Headless evidence = `dotnet test` output + Godot log
  greps. GUI evidence = log greps + screenshots (macOS `screencapture` of the game window;
  best-effort — if no display is available, record the reason; every GUI case has a headless
  equivalent listed). GUI keys/mouse are driven by the QA agent by hand (the
  `--scripted-loop` hook is headless-only and drives plant+Ready itself).
- **Known open issue — do NOT gate verdicts on it:** `tests/Bloomfall.Tool.Tests`
  `IndexGeneratorTests.BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys` fails at
  HEAD `e1d9d72` AND after this story (StoryBoard key regex `^(M[0-7]|BACKLOG)-[0-9]{3}...`
  rejects `M3a-*` keys; verified identical in a clean worktree at `e1d9d72`). Fix is a
  step-7 addendum. Run Tool.Tests for the record: expect **56/57 with exactly this one
  failure**; any OTHER Tool.Tests failure is a story regression.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | clean tree at branch | (1) `ls src/Bloomfall.Game/Input/` (2) `grep -i godot src/Bloomfall.Game/Input/*.cs` (3) `dotnet build BLOOMFALL.sln` (4) `dotnet test tests/Bloomfall.Game.Tests --filter InputMapperTests` | (1) both `InputMapper.cs` + `GameCommand.cs` exist; (2) grep returns 0 lines (zero Godot types in the mapper); (3) build 0 errors 0 warnings; (4) `Passed: 22, Failed: 0` | `TC-01.log` (build+test output), `TC-01.files.txt` (ls+grep) |
| TC-02 | AC 2, AC 10 | headless | stale-assembly checklist; seed 1234 | Scripted-loop run, 60 s cap: `Godot --headless . -- --scripted-loop` (command above) | Log contains ALL of: `Bloomfall scripted loop — planted (11,8) ok=True`, `Bloomfall scripted loop — Ready issued (ok=True)`, `Bloomfall scripted loop — wave 2 active`, `Bloomfall wave advance — wave 1 cleared, wave 2 active`, ≥5× `Bloomfall sim tick`; log contains NONE of: `SCRIPT ERROR`, `FAILED`, `Invalid set index`, `null instance`, `Cannot instantiate C# script` | `TC-02.log` |
| TC-03 | AC 2 (gating pins) | headless | same build as TC-01 | `dotnet test tests/Bloomfall.Game.Tests --filter InputMapperTests` and confirm these four named tests pass: `Space_And_Enter_ProduceReadyCommand`, `Ready_InTending_ResumesCombat`, `Ready_InCombat_RejectsPhaseIllegal`, `Ready_WithPendingDream_RejectsWithDetail` | All four pass; sim detail strings pinned: `Ready illegal in phase Combat (Tending only)` (PhaseIllegal), `dream '…' is pending — choose an option before resuming` (DreamPending) | `TC-03.log` |
| TC-04 | AC 3 (belt + cooldown) | headless | same build | Confirm via `dotnet test … --filter InputMapperTests`: `Hotkeys_1_to_7_SelectTools_InToolsJsonOrder`, `SelectToolSlot_OutOfRange_NoChange`, `ToolSelected_LeftClick_ResolvesToUseTool`, `Sickle_Cooldown_RejectionSurfacesRemainingTime` all pass; `cat data/tools.json \| grep '"id"'` | Slots 1–7 map to tools.json array order: sickle, prune_shears, graft_knife, lantern, wheelbarrow, rain_calling, seed_cache; slots 0/8 leave selection null; back-to-back sickle in Combat rejects with detail containing `remaining` (sim string: `tool 'sickle' is on cooldown (…s remaining)`, sickle cooldown 10 s per tools.json) | `TC-04.log` |
| TC-05 | AC 4 (feed amount) | headless | same build | Confirm `RightClick_ResolvesToFeed_AmountFromFertilityJson` + `Feed_NoOrganism_RejectsWithDetail` pass; `grep compost_per_growth_stage data/fertility.json` | Both pass; feed amount == 10 == `compost_per_growth_stage: 10` (fertility.json:26 — no invented number); right-click empty tile rejects `NoOrganism` with detail `no organism at (X, Y)` | `TC-05.log` |
| TC-06 | AC 5 (harvest) | headless | same build | Confirm `CorpsePile_LeftClick_ResolvesToHarvest` + `RotTile_LeftClick_ResolvesToHarvest` pass | Both pass: no-tool left-click on Fresh/Decaying pile or rot tile resolves to Harvest; empty-tile rejection detail `nothing to harvest at (X, Y) — no corpse pile or rot tile` | `TC-06.log` |
| TC-07 | AC 6 (prune) | headless | same build | Confirm `ShearsPlusOrganism_LeftClick_ResolvesToPrune` + `ShearsOnEmptyTile_FallsThroughToUseTool` pass | Both pass: shears+organism → Prune; shears on empty root node (13,8) → UseTool with `ToolId == "prune_shears"` (stub path NOT swallowed); prune-no-organism detail `no organism at (X, Y)` | `TC-07.log` |
| TC-08 | AC 7 (plant + frame cycle + M1-004 regression) | headless | same build | Confirm `FrameCycle_Wraps_Bulb_Stalk_Maw_Bloom_Spire` + `EmptyRootNode_LeftClick_PlantsSelectedFrame` pass; `dotnet test tests/Bloomfall.Game.Tests --filter ClickToPlantTests` | Frame cycle walks bulb→stalk→maw→bloom→spire→bulb (5 presses wrap; order from data/frames.json array); empty root node plants selected frame + `["thorn"]`; **ClickToPlantTests 3/3 green unchanged** (M1-004 default = bulb+thorn+no tool) | `TC-08.log` |
| TC-09 | AC 8 (precedence) | headless | same build | Confirm `Precedence_ShearsOrganism_BeatsToolAndHarvest`, `Precedence_ToolSelected_BeatsPileAndPlant`, `Precedence_PileBeatsEmptyRootNodePlant`, `LeftClick_OffRootNode_EmptyTile_ResolvesToNone` pass | First-match-wins holds: (a) shears+organism beats (b)/(c); (b) any tool beats pile/rot/plant; (c) pile/rot beats (d) plant; empty non-root tile (10,8) → None (no command; sim stays sole validator); right-click → Feed(tile, 10) | `TC-09.log` |
| TC-10 | AC 9 (no client-side gating) | headless | same build | (1) `grep -rn "Phase\|Cooldown" src/Bloomfall.Game/Input/` (2) confirm `Scouting_PhaseAllCommands_PhaseIllegalWithDetail` + `Tending_PlantAndToolUse_AreLegal` pass (3) plain boot health: `Godot --headless .`, 15 s cap | (1) grep returns 0 matches (mapper reads no phase, pre-clears no cooldown); (2) both pass — Scouting rejects every mapper-resolved command `PhaseIllegal` with non-null Detail; Tending plant+sickle legal; (3) boot log has `Bloomfall boot — run seeded, phase=Combat, data=.../src/Bloomfall.Game/res/data`, ≥5× `Bloomfall sim tick`, 0× `SCRIPT ERROR` | `TC-10.log`, `TC-10.grep.txt` |
| TC-11 | AC 10 (CI wiring) | headless | — | `grep -n "scripted-loop\|timeout 60\|wave 2 active\|124" .github/workflows/ci.yml` | The godot-boot job contains a scripted-loop step with `timeout 60`, `--scripted-loop`, `|| [ $? -eq 124 ]`, grep for `Bloomfall scripted loop — wave 2 active` present + `FAILED` absent + `SCRIPT ERROR` absent; the original boot step (sim-tick grep) is untouched | `TC-11.log` |
| TC-12 | regression (all suites) | headless | stale-assembly checklist (build step) | `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Tool.Tests` | Sim.Tests **284/284**; Game.Tests **56/56** (InputMapperTests 22/22 + ClickToPlantTests 3/3); Tool.Tests **56/57** with EXACTLY the known pre-existing `BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys` failure (see Environment contract — not a story regression, not gated) | `TC-12.log` |
| TC-13 | AC 2 (GUI loop — human-visible face) | gui | stale-assembly checklist incl. editor reload; seed 1234; display available | Launch GUI (`Godot .`, no `--headless`), capture log. (1) Observe boot; (2) left-click root node (11,8) → plant; (3) wait for wave 1 to clear — HUD phase label flips to `Phase: Tending` (screenshot); (4) press **Space** (then repeat with **Enter** in a second run) → wave 2 starts | Log contains `Bloomfall wave advance — wave 1 cleared, wave 2 active`; screenshot shows HUD labels `Wave: 2` and `Phase: Combat` (exact `HudLabels` format `Wave: {n}` / `Phase: {phase}`) and hint line `Wave 1 cleared — Sap banked`; 0× `SCRIPT ERROR` in log. Headless equivalent: TC-02. Capture: `screencapture` of the game window; if no display, record reason — TC-02 still stands | `TC-13.boot.png`, `TC-13.tending.png`, `TC-13.wave2.png`, `TC-13.log` |
| TC-14 | AC 3 (GUI belt + cooldown hint) | gui | TC-13-style GUI run, wave 1 in Combat | Press `1`…`7` in sequence, screenshot the hint line after each; press `1` (sickle), left-click a tile (sickle fires), immediately left-click again | Hint line shows exactly `Tool: sickle`, `Tool: prune_shears`, `Tool: graft_knife`, `Tool: lantern`, `Tool: wheelbarrow`, `Tool: rain_calling`, `Tool: seed_cache` (tools.json order); second back-to-back sickle click shows hint containing `remaining` (sim cooldown detail, 10 s cooldown); 0× `SCRIPT ERROR` | `TC-14.tool-1.png`…`TC-14.tool-7.png`, `TC-14.cooldown.png`, `TC-14.log` |
| TC-15 | AC 4 (GUI feed) | gui | GUI run with a planted organism at a root node (from TC-13 step 2) | (1) Right-click the planted organism tile → feed succeeds; (2) right-click an empty tile (e.g. (10,8)) → rejection | (1) hint line CLEARS on success (Report convention); organism growth-stage change visible in before/after tile screenshots (best-effort); (2) hint shows exactly `no organism at (10, 8)` (sim NoOrganism detail format); 0× `SCRIPT ERROR` | `TC-15.feed-ok.before.png`, `TC-15.feed-ok.after.png`, `TC-15.feed-empty.png`, `TC-15.log` |
| TC-16 | AC 5 + AC 6 (GUI harvest + prune) | gui | GUI run, wave 1 running (enemy corpse piles exist after kills) | (1) Press `2` (shears), left-click an organism tile → prune; (2) with no tool selected, left-click a corpse pile/rot tile → harvest; (3) press `2` again, left-click an EMPTY root node (e.g. (13,8)) → shears fall through to UseTool stub | (1) prune success clears hint (organism removed — before/after screenshots); (2) harvest success clears hint (pile removed); (3) hint shows the prune_shears stub detail (UseTool stub path, not swallowed — step-2 pin made visible); 0× `SCRIPT ERROR`. Resolution logic pinned headless by TC-06/TC-07 | `TC-16.prune.before.png`, `TC-16.prune.after.png`, `TC-16.harvest.png`, `TC-16.shears-stub.png`, `TC-16.log` |
| TC-17 | AC 7 (GUI frame cycle + plant) | gui | fresh GUI run (default selection = bulb, no tool) | (1) Press `F` five times, screenshot hint after each; (2) left-click an empty root node with the selected frame → plants it; (3) fresh run, no keys at all: left-click empty root node → plants default bulb (M1-004 contract face) | Hints show exactly `Frame: stalk`, `Frame: maw`, `Frame: bloom`, `Frame: spire`, `Frame: bulb` (frames.json order, wraps); planted organisms render at the clicked root node; step (3) plants bulb+thorn with no input state (xunit equivalent: ClickToPlantTests, TC-08) | `TC-17.frame-1.png`…`TC-17.frame-5.png`, `TC-17.plant.png`, `TC-17.log` |
| TC-18 | AC 9 (GUI rejection hints) | gui | GUI run, wave 2 in Combat (after TC-13 Ready) | (1) Press Space/Enter during Combat → Ready rejected; (2) right-click empty tile → NoOrganism; (3) double-sickle → cooldown | (1) hint shows exactly `Ready illegal in phase Combat (Tending only)` (sim PhaseIllegal detail); (2) hint shows `no organism at (X, Y)`; (3) hint contains `remaining`; every rejection surfaces the sim's own detail via `Hud.ShowHint` — no client-side gate text invented by the view; 0× `SCRIPT ERROR` | `TC-18.ready-combat.png`, `TC-18.feed-empty.png`, `TC-18.cooldown.png`, `TC-18.log` |

## Coverage map

| AC | Cases | Notes |
|---|---|---|
| 1 (Input seam, pure mapper) | TC-01, TC-12 | Pure-class contract proven by zero-Godot grep + 22 headless tests; no GUI face needed |
| 2 (Ready) | TC-02, TC-03, TC-13, TC-18 | End-to-end wave-2 proof: TC-02 (headless log pin) + TC-13 (GUI, both Space and Enter). **DreamPending hint is GUI-unreachable in a short session** (dreams trigger after waves 2/6/10 and require the DreamModal flow) — covered only by the xunit pin TC-03; noted, not a gap in the story's scope |
| 3 (Tool belt 1–7 + UseTool + cooldown detail) | TC-04, TC-14 | Out-of-range slots (0/8) xunit-only (no GUI key produces them); cooldown HUD visuals deferred to M3a-002 |
| 4 (Feed, amount 10) | TC-05, TC-15 | Amount pin is data-driven (fertility.json), asserted headless; GUI verifies the right-click face + NoOrganism hint |
| 5 (Harvest) | TC-06, TC-16 | |
| 6 (Prune) | TC-07, TC-16 | Shears-on-empty-tile stub fall-through pinned both headless (TC-07) and GUI (TC-16 step 3) |
| 7 (Plant + frame cycle + M1-004 default) | TC-08, TC-17 | ClickToPlantTests regression pin runs in every case batch (TC-08, TC-12) |
| 8 (Deterministic precedence) | TC-09, TC-14/16/17 | Precedence matrix is xunit-only (pure function of snapshot); GUI cases exercise the surviving faces (shears-beats-tool on TC-16, plant-with-selected-frame on TC-17) |
| 9 (No client-side gating; details via ShowHint) | TC-10, TC-13, TC-18 | **Scouting-phase PhaseIllegal is GUI-unreachable** (Boot calls `BeginWave()` in `_Ready` → phase is Combat before any input lands) — covered by the xunit pin TC-10 only |
| 10 (Smoke gate) | TC-02, TC-11, TC-12 | Step 5 ran the gate at finish; QA RE-RUNS it (TC-02) as a case, plus verifies the CI step wiring statically (TC-11) |

**Harness gaps (BACKLOG-005):** no `RunState` state-dump exists, so Phase/Wave/Organisms/
CorpsePiles/ToolCooldowns assertions ride on xunit golden-Run pins (seed 1234, `data/` root)
and Godot log lines instead of a dumped state file. When the QA harness lands, add a
`--qa-state` dump case asserting `Wave == 2 && Phase == Combat` after scripted Ready.

## Out of scope

- Audio, performance, frame rate, visual polish beyond the four HUD labels + hint line.
- Tool behaviors beyond sickle/prune: graft_knife, lantern, wheelbarrow, rain_calling,
  seed_cache are sim stubs until M4/M5/M7 — QA verifies selection + UseTool routing + hint
  surfacing only, not behavior.
- Cooldown/fertility HUD visuals → M3a-002-hud-fertility-soil.
- Organ picker (organs fixed `["thorn"]`), keybind settings UI, tablet/Switch 2 seam.
- Full 12-wave playthrough (wave-12 Victory at tick 8522 is an M3-002 scripted pin; this
  story's loop gate is wave 1 → Tending → Ready → wave 2).
- DreamModal behavior (M3-005 shipped; only Ready's `DreamPending` surfacing is in scope).
- The known pre-existing `Bloomfall.Tool.Tests` key-regex failure (not gated; step-7 addendum).

## Evidence convention

`PROGRESS/shared/M3a-001-playable-loop-input/evidence/TC-NN.<suffix>` — logs, test output,
screenshots (`TC-NN.before.png` / `TC-NN.after.png` pairs where applicable), greps.
Every case records the seed (1234) and the exact commands run.