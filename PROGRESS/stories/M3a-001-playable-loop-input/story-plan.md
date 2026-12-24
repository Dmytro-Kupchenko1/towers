---
story-key: M3a-001-playable-loop-input
step: 1
subject: PROGRESS/stories/M3a-001-playable-loop-input/story.md
subject-revision: e1d9d72 + 81497491
produced-at: 2026-12-24 09:00
---

# Story Plan: M3a-001-playable-loop-input

## Restated story

As a player, I want every legal action from the ARCHITECTURE §3.1 phase action matrix
reachable from keyboard/mouse in the Godot build — Ready, tool belt (hotkeys 1–7),
feed, harvest, prune, plant (frame/organ choice) — so a full 12-wave Heartwood run is
playable end-to-end without touching the sim API directly.

Audit finding D1 (2026-12-24): `Boot.cs` wires exactly ONE command (`PlantOrganism` via
left-click, always Bulb+Thorn). No Ready input exists anywhere in `src/Bloomfall.Game`,
so after wave 1 clears the sim parks at `Tending` forever — M3's "full 12-wave run loop"
exit criterion is only true headless. The sim side is fully ready: `Sim.ReadyCommand`,
`Sim.UseTool`, `Sim.FeedOrganism`, `Sim.HarvestCorpsePile`, `Sim.PruneOrganism`,
`Sim.PlantOrganism` all exist and are tested (284 tests green). This story is pure
view/input wiring over tested sim APIs — no new sim features.

## Acceptance criteria

Each AC is verifiable by `dotnet test` (Bloomfall.Game.Tests) or an explicit headless/GUI
check; none requires new sim code.

1. **Input seam exists.** `src/Bloomfall.Game/Input/InputMapper.cs` +
   `Input/GameCommand.cs` (ARCHITECTURE §2 layout, §4.4). `InputMapper` is a **pure
   class (no Godot node)** that maps raw input events (key, mouse button, cursor tile)
   to sim `GameCommand*` record structs already defined in
   `src/Bloomfall.Sim/Core/GameCommand.cs` (+ `GameCommandReady`, `GameCommandDream.cs`
   precedent) — no duplication of those types. Pure-core pattern per M0-003 knowledge #2
   (Node2D crashes headless xunit); the Boot Godot-node wrapper stays thin.

2. **Ready.** Space **and** Enter map to `Sim.ReadyCommand(new GameCommandReady())`.
   Legal in `Tending` only (sim enforces); when a dream is pending the sim rejects with
   `DreamPending` and the detail string surfaces in the HUD hint line (DreamModal, M3-005,
   already resolves dreams — unchanged). Verified: after wave 1 clears → `Tending`, a
   Ready keypress starts wave 2 (`State.Wave == 2`, phase `Combat`).

3. **Tool belt hotkeys 1–7.** Keys `1`–`7` select the belt tool in `data/tools.json`
   order: `sickle`, `prune_shears`, `graft_knife`, `lantern`, `wheelbarrow`,
   `rain_calling`, `seed_cache`. Selection is **view-side state only** (the belt always
   carries all seven — ARCH §3.12; no sim command for selection). Left-click with a
   selected tool fires `Sim.UseTool(new GameCommandUseTool(toolId, tile))` at the cursor
   tile. Cooldown rejection (`ToolOnCooldown`) surfaces the sim's remaining-time detail
   string; a visible cooldown HUD is deferred to M3a-002 (out of scope here).

4. **Feed.** Right-click on a tile holding a non-feral organism →
   `Sim.FeedOrganism(new GameCommandFeedOrganism(tile, 10))` — the amount is pinned to
   `compost_per_growth_stage: 10` from `data/fertility.json` (one growth stage per
   click; no invented number). Rejections (`NoOrganism`, `IsFeral`, `StageCapReached`,
   `InsufficientCompost`, `PhaseIllegal`) surface sim detail via the HUD hint line.

5. **Harvest.** Left-click on a tile with a Fresh/Decaying corpse pile or rot tile
   (and no tool selected) → `Sim.HarvestCorpsePile(tile)` (existing seam takes `Vec2i`
   directly). Rejections (`NothingToHarvest`, `PhaseIllegal`) surface sim detail.

6. **Prune.** With `prune_shears` selected (hotkey 2) and the cursor tile holding an
   organism, left-click → `Sim.PruneOrganism(new GameCommandPruneOrganism(tile))`
   (typed seam, distinct from the `UseTool` stub path). Any other selected tool fires
   via AC 3's `UseTool` path. Rejections (`NoOrganism`, `PhaseIllegal`) surface sim
   detail.

7. **Plant with frame/organ choice.** A frame-cycle hotkey (`F`) cycles the selected
   frame through `data/frames.json` order — `bulb → stalk → maw → bloom → spire` —
   wrapping; organ slots stay fixed at `["thorn"]` for this MVP (organ picker deferred).
   Left-click on an empty Root Node (no tool selected) → `Sim.PlantOrganism` with the
   selected frame + `["thorn"]`. **Default selection state = frame `bulb`, organ
   `["thorn"]`, no tool selected — preserving the M1-004 click-to-plant contract
   exactly** (`ClickToPlantTests` regression pin stays green). Sap/occupancy/root-node
   rejections surface sim detail.

8. **Deterministic click resolution (documented precedence in InputMapper).** For a
   left-click at tile T, first match wins: (a) selected tool == `prune_shears` and T
   holds an organism → Prune; (b) a tool is selected → `UseTool`; (c) T holds a corpse
   pile/rot tile → Harvest; (d) T is an empty Root Node → Plant. Right-click: organism
   → Feed. The mapper is a pure function of (event, sim snapshot) — no internal state
   beyond the selection state, no randomness; commands apply in issue order.

9. **Phase gating honored, no view-side mutation.** The mapper performs **no** client-side
   phase gating beyond what the sim enforces; every rejection (`PhaseIllegal` etc. per
   the §3.1 matrix) is surfaced through the existing `Hud.ShowHint(detail)` path. The
   view mutates sim state only through the command seams (ARCH §9 risk).

10. **Godot smoke gate.** Boot gains a scripted-input hook (CLI arg, e.g.
    `--scripted-loop`): a headless run plants on a known Root Node, waits for wave 1 to
    clear (phase → `Tending`), issues Ready through the **same input path** as a real
    keypress, and pins log lines proving `State.Wave == 2` and phase `Combat`
    (e.g. `Bloomfall scripted loop — wave 2 active`). Existing CI `godot-boot` job's
    greps (`Bloomfall boot`, `Bloomfall sim tick`, no `SCRIPT ERROR`) stay green; extend
    the job or add a manual wall-clock-capped run (BACKLOG-004: macOS has no `timeout`).

## Scope

**In:**
- `src/Bloomfall.Game/Input/` — `InputMapper.cs` (pure mapping + precedence), `GameCommand.cs` (view-side input event/mapping glue emitting the sim's existing `GameCommand*` records).
- `Scenes/Boot.cs` — rewire `_UnhandledInput` (keys + mouse buttons) through InputMapper; selection state (tool/frame); scripted-loop headless hook.
- `Ui/Hud.cs` — surface rejection detail (existing `ShowHint`); minimal selected-tool/frame hint text if cheap.
- `tests/Bloomfall.Game.Tests/` — new `InputMapperTests` (pure); existing pins stay green.

**Out:**
- Cooldown/fertility HUD visuals (M3a-002-hud-fertility-soil).
- Tool behaviors beyond sickle + prune (sim stubs land M4/M5/M7 per `Sim.UseTool`).
- GraftBench scene / bench-graft UI (not in the draft AC list; Graft Knife fires via the `UseTool` stub).
- Keybind settings UI, tablet/Switch 2 input seam (post-MVP, ARCH §4.4).
- Any sim-side change; any `data/` change.
- DreamModal changes (M3-005 shipped; Ready's `DreamPending` rejection just surfaces).

## Touchpoints

| Path | Change |
|---|---|
| `src/Bloomfall.Game/Input/InputMapper.cs` | NEW — pure input→command mapper + click precedence |
| `src/Bloomfall.Game/Input/GameCommand.cs` | NEW — view-side input event glue (emits sim `GameCommand*` records; no duplication) |
| `src/Bloomfall.Game/Scenes/Boot.cs` | MOD — `_UnhandledInput` rewiring, selection state, scripted-loop hook |
| `src/Bloomfall.Game/Ui/Hud.cs` | MOD (minimal) — hint surfacing of rejection detail / selection |
| `tests/Bloomfall.Game.Tests/InputMapperTests.cs` | NEW — pure mapper tests |
| `.github/workflows/ci.yml` | OPTIONAL — extend `godot-boot` with the scripted-loop grep |
| Read-only references | `src/Bloomfall.Sim/Core/Sim.cs` (command seams), `Core/GameCommand.cs`, `Core/GameCommandReady.cs`, `data/tools.json`, `data/frames.json`, `data/fertility.json` |

## Dependencies & constraints

- **Dependencies (verified done):** `M3-001-phase-state-machine` (state: done — phase
  machine, `ReadyCommand` seam, Boot `BeginWave` kickoff) and
  `M3-002-wave-director-twelve-waves` (state: done — 12 waves, wave completion parks
  `Tending`). Ordering is the orchestrator's job; both are satisfied.
- **ARCHITECTURE §4.4:** "`InputMapper` produces `GameCommand`s (cursor world pos, tool
  select, plant/prune/feed/graft/ready). Mouse+hotkeys 1–7 for MVP."
- **ARCHITECTURE §2:** `Bloomfall.Game/Input/ InputMapper.cs, GameCommand.cs` — neither
  exists yet (verified: no `src/Bloomfall.Game/Input/` directory).
- **ARCHITECTURE §3.1 phase action matrix:** Plant/Feed/Prune/Tools legal in Combat +
  Tending; Ready Tending-only; Scouting read-only. The sim enforces all of it — the
  mapper must not duplicate or override the gates.
- **ARCHITECTURE §3.12 / data/tools.json:** all seven tools always carried; cooldowns
  tick only in Combat (frozen Tending cooldown keeps rejecting — `UseTool` gate (3)).
- **GDD §4 pacing rule (line 56):** "the tending timer pauses until the player presses
  'Ready.' … the phase is player-paced — 30s is the target rhythm, not a hard clock."
- **Determinism (ARCH §3.14):** same seed + same `GameCommand` sequence → identical
  state. Commands apply in deterministic input order; InputMapper holds no RNG.
- **Boundaries:** no Godot API in `Bloomfall.Sim` (untouched anyway); numbers live in
  `data/` — feed amount 10 (`fertility.json`), tool order/ids (`tools.json`), frame
  order (`frames.json`). Never invent numbers.
- **GodotSharp 4.8 API gap risk (M0-003 knowledge #1):** verify `InputEventKey` /
  key-code API names against the actual SDK before pinning them; `Project.GetResourcePath`
  does not exist — don't assume similar gaps away.
- **Node2D in xunit (M0-003 knowledge #2):** InputMapper must be a plain class; Boot
  wiring is build-verified + headless-Godot verified, not xunit-instantiated.

## Risks & open questions

1. **Godot 4.8 key/mouse API specifics** — `InputEventKey.Keycode` vs
   `PhysicalKeycode`, right-click capture on macOS. Mitigation: InputMapper takes a
   neutral input descriptor (enum + tile), Boot does the thin Godot-event translation;
   verify against SDK, not memory.
2. **Headless wave-1 clear duration** — wave 1 clears via the WaveScript (M3-002 pins
   wave-5 at tick 2677, wave-12 Victory at 8522; wave-1 clear tick unpinned here). The
   scripted loop must poll for `Tending` under a wall-clock cap (BACKLOG-004: no
   `timeout` on macOS — `cmd & pid=$!; sleep N; kill $pid`). If wave 1 takes too long
   headless, pin via tick budget instead.
3. **DreamModal interaction** — Ready during a pending dream must surface
   `DreamPending`, not crash or bypass. DreamModal already binds `Sim` (M3-005); verify
   the hint line doesn't fight the modal.
4. **BACKLOG-005 QA harness not landed** (M3-002 knowledge #5) — no reusable scripted
   GUI harness; this story's `--scripted-loop` hook is the minimal substitute. A future
   harness story should absorb it.
5. **Organ picker deferred** — draft AC allowed "cycle Bulb/Stalk/Maw + organ picker,
   or hotkey-driven"; plan picks frame-cycle + fixed thorn (simplest, data-driven). If
   step 2 wants the organ picker, it's a small mapper addition.
6. **Stale-assembly trap** — GUI verification requires SyncData → build → editor
   restart/reload (AGENTS.md standing item); a stale in-memory assembly is the #1 cause
   of false GUI verdicts.

## Suggested test strategy

- **`tests/Bloomfall.Game.Tests` (xunit, primary):** new `InputMapperTests` — pure, no
  Node2D:
  - hotkeys `1`–`7` → tool ids in `data/tools.json` order; unknown key → no selection.
  - Space/Enter → `GameCommandReady`; frame-cycle `F` wraps `bulb→stalk→maw→bloom→spire`.
  - click precedence matrix (AC 8): shears+organism → Prune; tool selected → UseTool;
    pile/rot → Harvest; empty Root Node → Plant with selected frame; right-click →
    Feed(tile, 10).
  - against a golden-map `Run` (seed 1234, `data/` root — `ClickToPlantTests.BootedRun`
    pattern): phase gating falls through to sim rejections (`PhaseIllegal` in Scouting),
    detail strings non-null.
- **Regression:** `ClickToPlantTests` (default selection = Bulb+Thorn left-click) stays
  green unchanged; full `dotnet test tests/Bloomfall.Sim.Tests` (284 green) and
  `dotnet test tests/Bloomfall.Game.Tests` green.
- **Headless smoke gate (AC 10):** `--scripted-loop` Godot run greps the pinned
  wave-2 lines; existing CI `godot-boot` greps stay green. Wall-clock-capped per
  BACKLOG-004.
- **Manual GUI check:** boot → plant → clear wave 1 → Ready → wave 2, with the
  stale-assembly checklist (SyncData → build → editor restart → run).