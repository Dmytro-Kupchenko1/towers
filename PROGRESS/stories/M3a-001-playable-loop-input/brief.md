# Brief: M3a-001-playable-loop-input

## Story

Wire the full ARCHITECTURE §3.1 phase action matrix to keyboard/mouse in the Godot build
so a 12-wave Heartwood run is playable end-to-end: Ready (Space/Enter), tool belt
hotkeys 1–7 + `Sim.UseTool`, feed (right-click), harvest (click pile/rot), prune
(shears-targeted click), plant with frame cycling. Audit D1: `Boot.cs` wires only
`PlantOrganism` (left-click, always Bulb+Thorn) and **no Ready input exists**, so the run
sticks at `Tending` after wave 1. Pure view/input wiring over tested sim APIs — no new
sim features, no `data/` changes. Full story: [story.md](story.md).

## Acceptance criteria

1. `Input/InputMapper.cs` + `Input/GameCommand.cs` in `src/Bloomfall.Game/`; InputMapper
   is a **pure class** (no Godot node) emitting the sim's existing `GameCommand*` records
   from `src/Bloomfall.Sim/Core/GameCommand.cs` — no duplication.
2. Ready: Space **and** Enter → `Sim.ReadyCommand(new GameCommandReady())`; Tending-only
   (sim-enforced); pending dream → `DreamPending` detail in HUD hint; after wave 1 clears,
   Ready starts wave 2 (`State.Wave == 2`, phase `Combat`).
3. Hotkeys `1`–`7` select tools in `data/tools.json` order (sickle, prune_shears,
   graft_knife, lantern, wheelbarrow, rain_calling, seed_cache); selection is view-side
   state only; left-click with a selected tool → `Sim.UseTool(new GameCommandUseTool(id,
   tile))`; cooldown rejection surfaces the sim's remaining-time detail; cooldown HUD
   deferred to M3a-002.
4. Feed: right-click on organism → `Sim.FeedOrganism(new GameCommandFeedOrganism(tile,
   10))`; amount pinned to `compost_per_growth_stage: 10` (`data/fertility.json`).
5. Harvest: left-click on corpse pile/rot tile (no tool selected) →
   `Sim.HarvestCorpsePile(tile)` (seam takes `Vec2i` directly).
6. Prune: `prune_shears` selected (hotkey 2) + organism at tile → left-click →
   `Sim.PruneOrganism(new GameCommandPruneOrganism(tile))`; other selected tools use the
   `UseTool` path.
7. Plant: `F` cycles frame `bulb→stalk→maw→bloom→spire` (`data/frames.json` order,
   wraps); organ fixed `["thorn"]` for MVP; left-click empty Root Node (no tool) →
   `Sim.PlantOrganism` with selected frame. **Defaults = bulb + thorn + no tool →
   M1-004 click-to-plant contract preserved (`ClickToPlantTests` stays green).**
8. Deterministic left-click precedence (first match wins): (a) shears+organism → Prune;
   (b) tool selected → UseTool; (c) pile/rot → Harvest; (d) empty Root Node → Plant.
   Right-click → Feed. Mapper is a pure function of (event, sim snapshot) + selection
   state; commands apply in issue order.
9. No client-side phase gating beyond the sim's; every rejection surfaces via existing
   `Hud.ShowHint(detail)`. View mutates sim state only through command seams.
10. Smoke gate: Boot `--scripted-loop` headless hook — plant, wait for wave-1 clear →
    `Tending`, Ready through the real input path, pin `State.Wave == 2` / `Combat` log
    lines; existing CI `godot-boot` greps stay green; wall-clock cap (macOS has no
    `timeout`).

## GDD excerpts

- §4 pacing rule (BLOOMFALL_GDD.md line 56): "**Pacing rule:** the tending timer pauses
  until the player presses 'Ready.' The deepest decisions of the game (graft, feed,
  prune) live here, so the phase is player-paced — 30s is the target rhythm, not a hard
  clock."
- Run arc (line 58): 12 waves, Summer 1–4 / Autumn 5–8 / Frost 9–12; piles surviving a
  season turn become Rot tiles (§7.1/§10).

## Architecture constraints

- §4.4: "`InputMapper` produces `GameCommand`s (cursor world pos, tool select,
  plant/prune/feed/graft/ready). Mouse+hotkeys 1–7 for MVP; the command layer is the
  seam for tablet/Switch 2."
- §2 layout: `Bloomfall.Game/ Input/ InputMapper.cs, GameCommand.cs` — neither exists
  (verified: no `src/Bloomfall.Game/Input/` dir).
- §3.1 phase action matrix: Plant/Feed/Prune/Tools legal Combat+Tending; Bench graft +
  Dream choice Tending-only; Ready Tending-only; Scouting read-only. Tending is frozen
  (zero tick advancement; tool cooldowns don't tick). "`GameCommand`s apply **immediately
  to run state in deterministic input order**."
- §3.12 tools: all seven always carried; cooldowns tick only in Combat — a frozen
  Tending cooldown keeps rejecting (`UseTool` gate 3).
- §3.14 determinism: same seed + same `GameCommand` sequence → identical state; no
  unseeded RNG; mapper holds no randomness.
- Sim command seams (verified signatures, `src/Bloomfall.Sim/Core/Sim.cs`):
  `ReadyCommand(GameCommandReady)→ReadyOutcome` (Tending-only; `DreamPending` gate),
  `PlantOrganism(GameCommandPlantOrganism)→PlantOutcome`,
  `HarvestCorpsePile(Vec2i)→HarvestOutcome`,
  `UseTool(GameCommandUseTool)→ToolOutcome` (phase→catalog→cooldown→behavior; sickle live,
  other six stubs "behavior lands M4/M5/M7"),
  `PruneOrganism(GameCommandPruneOrganism)→PruneOutcome`,
  `FeedOrganism(GameCommandFeedOrganism)→FeedOutcome`.
  All outcomes carry `(Ok, Rejected, Detail)` — surface `Detail` on failure.

## Consistency notes

None relevant (CONSISTENCY_AUDIT.md resolutions cover Leacher drain / Feral HP /
Lantern radius — not input wiring).

## Knowledge

- `2026-12-m0-003-godot-grid-view.md` (verified-on 2026-12-20): GodotSharp 4.8 API gaps
  are real — verify `InputEventKey` names against the SDK; Node2D crashes headless xunit
  → keep InputMapper pure, Boot thin; `res://res/data` path; stale-assembly checklist for
  GUI runs; editor can strip tscn script bindings (Boot.tscn is a bare Node2D built in
  code — safe).
- `2026-12-m3-001-phase-state-machine.md`: TickClock epsilon needs 1e-6 tolerance;
  macOS has no `timeout` (BACKLOG-004 workaround: `cmd & pid=$!; sleep N; kill $pid`);
  check disk state before re-dispatching cancelled step-5 runs.
- `2026-12-m3-002-wave-director.md`: wave pins — wave-5 completion tick 2677, wave-12
  Victory tick 8522 (wave-1 clear tick unpinned); "Boot has no Ready input" gap is this
  story; BACKLOG-005 QA harness hasn't landed → minimal scripted hook is the substitute.

## Touchpoints

- `src/Bloomfall.Game/Input/InputMapper.cs` — NEW: pure input→command mapper + precedence.
- `src/Bloomfall.Game/Input/GameCommand.cs` — NEW: view-side input glue (emits sim records).
- `src/Bloomfall.Game/Scenes/Boot.cs` — MOD: `_UnhandledInput` rewiring, selection state,
  `--scripted-loop` hook (currently: left-click→PlantOrganism bulb+thorn only).
- `src/Bloomfall.Game/Ui/Hud.cs` — MOD (minimal): rejection-detail hints (ShowHint/ClearHint
  exist); Sap/Wave/Tick/Phase labels.
- `tests/Bloomfall.Game.Tests/InputMapperTests.cs` — NEW: pure mapper tests.
- Read-only: `src/Bloomfall.Sim/Core/{Sim,GameCommand,GameCommandReady,RunPhase}.cs`,
  `data/{tools,frames,fertility}.json`, `tests/Bloomfall.Game.Tests/ClickToPlantTests.cs`
  (golden-map Run pattern: seed 1234, `data/` root).

## Verification commands

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests          # 284 green — regression, no sim changes
dotnet test tests/Bloomfall.Game.Tests         # InputMapperTests + ClickToPlantTests pin
dotnet run --project tools/SyncData            # before any Godot run
# Headless smoke (AC 10), wall-clock capped (macOS: no `timeout`):
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . \
  -- --scripted-loop    # grep pinned wave-2 lines; kill after cap: cmd & pid=$!; sleep N; kill $pid
# GUI manual check: SyncData → dotnet build → restart/reload Godot editor → run
#   (stale in-memory assembly = #1 cause of false GUI verdicts)
```