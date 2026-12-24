# Brief: M3a-002-hud-fertility-soil

## Story

Build the readable game face: HUD with Sap wallet, Compost, Sap Level, giant
Fertility meter with band markers (×1.0/×1.25/×1.5/×2.0), Wave + phase, wave
preview/scouting, 7-slot tool belt with cooldowns; fertility-band-driven full-map
soil tint + rot decals; Victory/Defeat overlays projected from `RunPhase` with a
minimal back action. Sim side is ready and tested — this is view-layer work only.
Full raw story: `PROGRESS/stories/M3a-002-hud-fertility-soil/story.md`.

## Acceptance criteria

1. HUD economy + fertility meter: Sap wallet (`State.Sap.Amount`), Compost
   (`State.Compost.Amount`), Sap Level (`State.SapLevel`), giant meter showing
   `Fertility.Value` with band markers from `data/fertility.json` `fertility_bands`
   (never hardcoded). Initial pin: Sap 120, Compost 0, SapLevel 100, Fertility 0.2 →
   band ×1.25 (`[min, max)` first-match-wins: 0.2 lands in 0.2–0.4).
2. Wave + phase labels retained (honest wave from `State.Wave`, phase from
   `State.Phase`); Tick label may stay. Existing `HudLabelTests` keep passing.
3. Wave preview when legal (Scouting/Tending per ARCHITECTURE §3.1): wave number, sap
   reward, pressure flag, per-vent composition from `Sim.PreviewNextWave()`, matching
   `data/waves/heartwood.json` (wave 1: 6 cinderlings vent_north, reward 30; wave 2:
   8 vent_north + 2 vent_east cinderlings, reward 35).
4. Tool belt: 7 slots in `data/tools.json` array order (sickle, prune_shears,
   graft_knife, lantern, wheelbarrow, rain_calling, seed_cache); cooldown state from
   `State.ToolCooldowns` (frozen in Tending — M2-002 combat-only ticking, display
   honestly); selection highlight from `InputMapper.SelectedToolId`.
5. Soil tint: pure zero-Godot mapping fertility value → tint; band identity/multiplier
   from data, hues are tuning constants. Boundary pins: 0.0/0.19→×1.0, 0.2/0.39→×1.25,
   0.4/0.59→×1.5, 0.6/0.79→×2.0, 0.8/1.0→×2.0. Applied via GridRenderer or a tint
   layer; updates only on value change.
6. Rot decals: distinct decal per `State.RotTiles` tile. NOTE: story's "RotTileView
   already exists" is FALSE — no such type in `src/Bloomfall.Game/View/`; new work.
7. Victory/Defeat overlays: read-only `RunPhase` projections. Victory = wave-12
   completion (sim table-driven terminality, wave 12 has no sap reward); Defeat =
   `SapLevel <= 0` (sim step 6). One minimal back action each: reload run scene
   (`GetTree().ReloadCurrentScene()`); menu/grove navigation is M7-002. DreamModal
   untouched.
8. Value-change-only updates: keep the `Hud` cached-last-values pattern for all new
   fields; no per-frame string allocation.
9. Pure headless-testable core: all formatting/mapping in a zero-Godot-types class in
   `Bloomfall.Game` (extend `HudLabels` or add `HudModel`); Godot nodes are thin
   projections (Node2D crashes headless xunit — M0-003).
10. No regressions: `dotnet build BLOOMFALL.sln` + both test suites green; headless
    boot and M3a-001 `--scripted-loop` smoke still pass after SyncData + build.

## GDD excerpts

- **§7.1 growth multiplier curve (the meter's band table):** 0–20% ×1.0 Safe; 20–40%
  ×1.25 Safe; 40–60% ×1.5 "Safe — optimal banking band"; 60–80% ×2.0 "Rot tiles bloom;
  Feral triggers armed"; 80%+ ×2.0 "Nightmare guard active (C.1); rot everywhere".
  "Riding 60–80% doubles growth — that is the gamble's prize. Rot is the price."
- **§7 Sap vs. Sap Level (naming):** *Sap Level* is the Heartwood's HP pool (damaged by
  leaks, healed by healthy soil); *Sap* is spendable currency (trickle 1 Sap/8s combat,
  wave rewards, Leech conversion). The two pools share a name, nothing else — HUD must
  label them distinctly.
- **§7.1 wave rewards:** +30 Sap (wave 1) rising to +90 (wave 11), per Appendix B;
  wave 12 carries no reward (Victory, not Tending park).
- **§15 top risk:** "*Fertility readability* → must be a giant visible soil-color
  meter, not a hidden number."

## Architecture constraints

- **§4.1:** "**Soil is the star visual (§15 readability):** fertility drives a
  full-map soil tint + per-tile rot decals; corpse piles are visible mesh/sprite stacks
  that visibly rot."
- **§4.3:** "HUD: Sap, Compost, **giant Fertility meter**, Sap Level, wave
  preview/scouting, tool belt (7 slots + cooldowns), sample rack (6 slots), Feral
  chips + count (C.7), Tree Mood indicator." (This story ships the first six items;
  rack/feral chips/mood are M7-002 — see plan Risks Q1.)
- **§3.1:** "**Scouting:** wave preview (composition, vents, season effects) —
  read-only state the HUD renders."
- **§9 risk table:** "Fertility readability | Sim exposes every hidden state; giant
  soil tint + meter are rendering requirements, not polish."
- **Sim contracts (AGENTS.md):** determinism — seeded Rng, no transcendentals in rule
  code; fixed 60 Hz tick; `RunState` fully serializable. View never mutates sim state
  except through commands. No Godot API in `Bloomfall.Sim`. Numbers live in `data/`.

## Consistency notes

- **Starting state (Appendix B, confirmed):** 120 Sap wallet, 0 Compost, Heartwood 100
  Sap Level, Fertility 20% (`data/fertility.json` `starting_sap`/`starting_fertility`).
- **Fertility bands are `[min, max)` first-match-wins** (`data/fertility.json`);
  Value = 1.0 exactly falls through to the last band (×2.0).
- **M2 (audit):** Corruptor poison = pure Rot — no Compost, no Fertility. Rot tiles are
  a hazard display, not a resource.
- **C11 (audit):** Fertility starts at 20% on Heartwood (data pins it); nightmare guard
  arms at >80% — the 0.8+ band marker is the "rot everywhere" zone.

## Knowledge

- **M0-003 godot-grid-view:** Node2D in xunit crashes headless — keep testable logic in
  pure cores, Godot nodes thin/build-verified only. Runtime data path is
  `res://res/data` (SyncData copies `data/` → `src/Bloomfall.Game/res/data`).
  GodotSharp 4.8 has no `Project.GetResourcePath` — use `GlobalizePath`.
- **M1-001 sap-compost-wallets:** wallet Sap ≠ Heartwood SapLevel (naming rule).
  `sap_trickle_seconds: 0.125` = 0.125 Sap/s rate. Starting keys
  `starting_sap: 120`, `starting_fertility: 0.2` are additive; missing keys fail fast.
- **M2-001 corpse-decay-fertility:** decay model pile → Decaying (45 s, +8 Compost
  +4% Fertility) → Rot tile (90 s). Bands `[min, max)` first-match-wins. Rot poison is
  trigger-only (10 s toxic soil).
- **M2-002 sickle-feeding-growth:** cooldowns tick Combat-only (frozen in Tending);
  belt is data-driven (`data/tools.json` order = hotkeys 1–7); attunement
  (Maren: sickle + prune_shears, −30% cd). Belt cooldown state lives in
  `RunState.ToolCooldowns` (dict, seconds remaining).
- **M3-001 phase-state-machine:** TickClock needs 1e-6 epsilon tolerance in accumulator
  pins. macOS has no `timeout` — use `cmd & pid=$!; sleep N; kill $pid` for capped
  Godot runs.
- **M3a-001 playable-loop-input:** `InputMapper` is the zero-Godot-types input seam
  (`SelectedToolId`, belt order from tools.json array order); Boot is the only Godot
  wiring. `--scripted-loop` headless smoke gate (CI `godot-boot`) must keep passing:
  plant (11,8) → fast-forward wave 1 → Ready → "wave 2 active" log line.

## Touchpoints

- `src/Bloomfall.Game/Ui/Hud.cs` — `HudLabels` (4-tuple) + `Hud` CanvasLayer with
  cached labels + hint line; extend/replace.
- `src/Bloomfall.Game/Ui/HudModel.cs` (new, suggested) — pure formatting core:
  wallets, meter bands, belt, preview, overlay selection. Zero Godot types.
- `src/Bloomfall.Game/View/GridRenderer.cs` — static placeholder-color tile draw
  (`GridFeatureLayout` pure core); hook point for the soil tint layer.
- `src/Bloomfall.Game/View/RotTileView.cs` (new) — rot decals over `State.RotTiles`.
- `src/Bloomfall.Game/Scenes/Boot.cs` — wiring: `_hud.Refresh(_run)` per frame,
  DreamModal binding (leave as-is), overlay back action.
- `data/fertility.json`, `data/tools.json`, `data/waves/heartwood.json` — read-only.
- `tests/Bloomfall.Game.Tests/` — `HudLabelTests.cs` + new pure-core tests.
- Read-only sim refs: `SimCore.State/.PreviewNextWave()/.FertilityBands/.Tools`,
  `RunState.Sap/.Compost/.Fertility/.SapLevel/.Wave/.Phase/.RotTiles/.ToolCooldowns`,
  `InputMapper.SelectedToolId`.

## Verification commands

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Game.Tests
dotnet test tests/Bloomfall.Sim.Tests
dotnet run --project tools/SyncData        # before any Godot run
# headless smoke (macOS: no `timeout`; background-kill cap):
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . &
pid=$!; sleep 5; kill $pid
# scripted-loop gate (must still log "Bloomfall scripted loop — wave 2 active"):
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop
# GUI manual check: restart/reload the Godot editor after dotnet build (stale-assembly checklist).
```