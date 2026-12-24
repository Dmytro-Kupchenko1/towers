---
story-key: M3a-001-playable-loop-input
step: 6
subject: PROGRESS/stories/M3a-001-playable-loop-input/test-plan.md
subject-revision: e1d9d72 + a01af4a3
produced-at: 2026-12-24T10:10:16Z
---

# Manual QA report — M3a-001 playable loop input

## Environment

- Branch `sdlc/M3a-001-playable-loop-input`, HEAD `e1d9d72`, story changes **uncommitted** (working tree verified as-is; step 7 owns commits).
- Stale-assembly checklist run before every Godot execution: `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` (**0 errors, 0 warnings**) → fresh Godot process per GUI run (fresh assembly by construction; no editor involved).
- Godot **4.8.stable.mono.official.6b1d9928d** (`/Applications/Godot_mono.app/Contents/MacOS/Godot`); GUI renderer gl_compatibility / Metal 4.1.
- Seed **1234** (hardcoded in `Scenes/Boot.cs`); boot log line confirms `data=…/src/Bloomfall.Game/res/data` (SyncData output).
- Display session available (screencapture 4112×2658); game window "Bloomfall (DEBUG)" 576×356 pt at (740,446). Input injection via a purpose-built CGEvent injector (`/tmp/godot-inject`, Swift: bounds/click/key); window focus re-asserted with `osascript` System Events after Chrome focus steals.
- Tile→screen mapping derived from the measured grid rect (origin (785,478) pt, zoom 0.3164 pt/world-unit, tile 64 px) and cross-verified against the heartwood centroid (tile (12.49, 8.49) = heartwood (12,8)).
- macOS has no `timeout`; GUI/headless runs capped with background-kill (`sleep N; kill`).
- Known pre-existing failure, not gated: `tests/Bloomfall.Tool.Tests` `BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys` (StoryBoard key regex rejects `M3a-*`). Tool.Tests **56/57** with exactly this failure (TC-12).

## Verdict summary

**18 / 18 test cases PASS. 0 bugs.** Deviations and observations recorded below; none gate the story.

## Results

| TC | AC | Mode | Result | Mechanical evidence |
|----|----|------|--------|---------------------|
| TC-01 | AC 1 | headless | PASS | `Input/GameCommand.cs` + `Input/InputMapper.cs` exist; zero `using Godot` / Godot types in mapper; build 0/0; InputMapperTests **22/22** (`TC-01.log`, `TC-01.files.txt`) |
| TC-02 | AC 2, 10 | headless | PASS | scripted-loop: `planted (11,8) ok=True`, `Ready issued (ok=True)`, `wave 2 active`, `Bloomfall wave advance — wave 1 cleared, wave 2 active` each 1×; 5× `Bloomfall sim tick`; 0× SCRIPT ERROR/FAILED/Invalid set index/null instance/Cannot instantiate C# script (`TC-02.log`, `TC-02.grep.txt`) |
| TC-03 | AC 2 | headless | PASS | `Space_And_Enter_ProduceReadyCommand`, `Ready_InTending_ResumesCombat`, `Ready_InCombat_RejectsPhaseIllegal`, `Ready_WithPendingDream_RejectsWithDetail` 4/4; detail strings pinned `Sim.cs:346/349` (`TC-03.log`) |
| TC-04 | AC 3 | headless | PASS | belt order/slot/cooldown tests 4/4; tools.json order sickle→seed_cache; sickle cooldown 10 s; `remaining` pinned `InputMapperTests.cs:489-490` (`TC-04.log`) |
| TC-05 | AC 4 | headless | PASS | feed tests 2/2; amount 10 == `data/fertility.json:26` `compost_per_growth_stage` (`TC-05.log`) |
| TC-06 | AC 5 | headless | PASS | harvest resolution tests 2/2; empty-tile detail `Sim.cs:663` (`TC-06.log`) |
| TC-07 | AC 6 | headless | PASS | prune tests 2/2; shears-on-empty → `UseTool ToolId=prune_shears` (`InputMapperTests.cs:204/209`); no-organism detail `Sim.cs:781/823` (`TC-07.log`) |
| TC-08 | AC 7 | headless | PASS | frame-cycle + empty-root plant 2/2; ClickToPlantTests 3/3; frames.json order bulb→stalk→maw→bloom→spire (`TC-08.log`) |
| TC-09 | AC 8 | headless | PASS | precedence tests 4/4 (shears>tool>pile>plant; empty non-root → None; right-click → Feed(tile,10)) (`TC-09.log`) |
| TC-10 | AC 9 | headless | PASS | `grep "Phase\|Cooldown" src/Bloomfall.Game/Input/` → 0 matches; Scouting+Tending pins 2/2; plain boot 15 s: boot line, 5× sim tick, 0× SCRIPT ERROR (`TC-10.log`, `TC-10.grep.txt`, `TC-10.boot.log`) |
| TC-11 | AC 10 | headless | PASS | ci.yml scripted-loop step L121-137: `timeout 60`, `--scripted-loop`, `|| [ $? -eq 124 ]`, `wave 2 active` present / `SCRIPT ERROR` + `FAILED` absent; original boot step L96-113 untouched (`TC-11.log`) |
| TC-12 | regression | headless | PASS | Sim.Tests **284/284**; Game.Tests **56/56**; Tool.Tests **56/57** with exactly the known BoardStore failure (`TC-12.log`) |
| TC-13 | AC 2 | gui | PASS | run 1: left-click (11,8) plants bulb in Tending, **Space** → `Bloomfall wave advance — wave 1 cleared, wave 2 active` 1× in log; HUD `Wave: 2` / `Phase: Combat` / hint `Wave 1 cleared — Sap banked`; planted bulb visible. run 2: **Enter** → same wave-2 state (`TC-13.boot.png`, `TC-13.tending.png`, `TC-13.planted.png`, `TC-13.wave2.png`, `TC-13.enter-wave2.png`, `TC-13.log`, `TC-13-enter.log`, `TC-13.grep.txt`; 0× SCRIPT ERROR) |
| TC-14 | AC 3 | gui | PASS | keys 1–7 → hints exactly `Tool: sickle`, `Tool: prune_shears`, `Tool: graft_knife`, `Tool: lantern`, `Tool: wheelbarrow`, `Tool: rain_calling`, `Tool: seed_cache` (tools.json order); back-to-back sickle → `tool 'sickle' is on cooldown (7.00s remaining)` contains `remaining`; 0× SCRIPT ERROR (`TC-14.tool-1..7.png`, `TC-14.cooldown.png`, `TC-14.log`, `TC-14.grep.txt`) |
| TC-15 | AC 4 | gui | PASS | right-click empty (10,8) → hint exactly `no organism at (10, 8)`; right-click organism (11,8) with compost 12 (banked by harvest) → feed success **clears** hint; empty-wallet gate also observed (`need 10 Compost, wallet holds 0`); 0× SCRIPT ERROR (`TC-15.feed-empty.png`, `TC-15.feed-ok.before.png`, `TC-15.feed-ok.after.png`, `TC-15.log`) |
| TC-16 | AC 5+6 | gui | PASS | no-tool left-click on corpse pile (12,7) → harvest success clears hint (pile removed); shears (`2`) → `Tool: prune_shears`, left-click organism (11,8) → prune success clears hint (organism removed); shears on empty root (13,8) → UseTool(prune_shears) fall-through visible (`tool 'prune_shears' is on cooldown (10.50s remaining)` — cooldown opened by the immediately preceding successful prune proves the tool resolved on the empty root; headless TC-07 pins `ToolId == "prune_shears"`); 0× SCRIPT ERROR (`TC-16.harvest.png`, `TC-16.prune.before.png`, `TC-16.prune.after.png`, `TC-16.shears-stub.png`, `TC-16.log`) |
| TC-17 | AC 7 | gui | PASS | fresh run, **no keys at all**: left-click empty root (11,8) → default bulb+thorn plants (`TC-17.plant.png`); `F`×5 → hints exactly `Frame: stalk`, `Frame: maw`, `Frame: bloom`, `Frame: spire`, `Frame: bulb` (frames.json order, wraps; `TC-17.frame-1..5.png`); left-click empty root (13,8) → cycled frame plants (`TC-17.plant-cycled.png`); 0× SCRIPT ERROR (`TC-17.log`) |
| TC-18 | AC 9 | gui | PASS | Space during Combat wave 1 → hint exactly `Ready illegal in phase Combat (Tending only)`; right-click (10,8) in Combat → `no organism at (10, 8)`; sickle double-fire → `tool 'sickle' is on cooldown (6.32s remaining)` contains `remaining`; all three are the sim's own details via `Hud.ShowHint`, no invented view text; 0× SCRIPT ERROR (`TC-18.ready-combat.png`, `TC-18.feed-empty.png`, `TC-18.cooldown.png`, `TC-18.log`, `TC-18.grep.txt`) |

## Bugs found

**None.** Every mechanical criterion in test-plan.md was observed directly (hint strings, log lines, HUD labels, screenshots, xunit pins).

## Deviations & observations (none gated)

1. **TC-01 grep literal.** Plan says `grep -i godot` returns 0 lines; one hit exists — `InputMapper.cs:10`, a doc comment *stating* purity ("no Godot types"). Zero `using Godot`, zero Godot API/types. Literal-0-line reading failed; intent (no Godot dependency) verified.
2. **TC-03 pins.** The four named tests assert rejection enums (`PhaseIllegal`, `DreamPending`) + non-null Detail through real sim seams; the exact detail strings live in `Sim.cs:346` (`Ready illegal in phase {Phase} (Tending only)`) and `Sim.cs:349` (`dream '…' is pending — choose an option before resuming`), grep-verified. GUI run E additionally exercised the DreamPending face live (`dream 'ash_snow' is pending — choose an option before resuming` after a wave-clear park).
3. **TC-13 plant phase.** Wave 1 clears ≈5.2 s real-time, before the first injected click lands, so the plant happens in **Tending** (legal per §3.1, and the phase where planting is the point) rather than Combat. Both Space and Enter verified in separate runs.
4. **TC-15 evidence substitution.** The first injected right-click after window activation was swallowed twice by a macOS focus race (Chrome stealing frontmost); the valid Tending shot of `no organism at (10, 8)` is `TC-15.feed-ok.before.png`, and `TC-15.feed-empty.png` carries the run-F Combat shot with the identical exact string.
5. **TC-16 shears key slip.** First prune attempt used vk 20 (= slot 3, graft_knife); the resulting graft-cooldown hint (`tool 'graft_knife' is on cooldown (30.00s remaining)`) is kept as extra evidence of UseTool resolution. Prune re-run with vk 19 produced the clean before/after pair.
6. **TC-17 sprite offset (observation, not gated).** Bulb sprites render ≈+1 tile x / −0.7 tile y off `ViewMath.TileCenter` in captures (e.g. plant at (11,8) appears near tile (12,7)-(14,8)); `ViewSyncNode` sets `Node.Position = ViewMath.TileCenter(view.Tile)` and the 96×96 sprite canvas is centered, so this is a pre-existing view-layer cosmetic in the M1 organism sprite path, outside M3a-001's ACs. Sim tile placement is authoritative and pinned (feed-rejection at (11,8), ClickToPlantTests 3/3).
7. **Run bookkeeping.** Run D became an App-Napped zombie (window hidden after a Chrome focus steal) mid-sequence; runs E–H re-asserted focus/visibility via `osascript` and were re-run cleanly. TC-18 screenshots are from run F; its log is run H (run F's log file was overwritten by run G's `TC-17.log`); same build, seed, and window geometry. `TC-15.log`/`TC-16.log`/`TC-18.log` copies of the shared run-E log `TC-15-16-17-18.log` where applicable.
8. **GUI input injection.** Godot has no CLI input injection; clicks/keys were posted via a Swift CGEvent injector (`/tmp/godot-inject`) targeted at the frontmost Godot window, with coordinates derived from the measured grid rect (mapping cross-verified against the heartwood centroid).

## Coverage map check

All ten ACs covered: AC1→TC-01; AC2→TC-02/03/13; AC3→TC-04/14; AC4→TC-05/15; AC5→TC-06/16; AC6→TC-07/16; AC7→TC-08/17; AC8→TC-09; AC9→TC-10/18; AC10→TC-11. Regression: TC-12.