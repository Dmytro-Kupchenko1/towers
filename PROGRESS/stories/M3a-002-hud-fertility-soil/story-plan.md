---
story-key: M3a-002-hud-fertility-soil
step: 1
subject: PROGRESS/stories/M3a-002-hud-fertility-soil/story.md
subject-revision: b38f8b2 + 4cb4ab3c
produced-at: 2026-12-24 11:38
---

# Story Plan: M3a-002-hud-fertility-soil

## Restated story

As a player, I want the core tension loop to be *visible* and runs to have endings: a
HUD showing the Sap wallet, Compost, Sap Level, a giant Fertility meter with band
markers (×1.0/×1.25/×1.5/×2.0), Wave + phase, scouting/wave preview, and a 7-slot tool
belt with cooldown state; fertility-band-driven full-map soil tint with distinct rot-tile
decals; and Victory/Defeat overlays projected from `RunPhase`. The sim side is fully
ready and tested (`SapWallet`, `CompostWallet`, `FertilityMeter`, `Sim.PreviewNextWave`,
`ToolCatalog` cooldowns, `RunPhase.Victory/Defeat` transitions); this story is the view
layer that finally renders it — ARCHITECTURE §4.1 ("soil is the star visual") and the
§15 readability pillar ("fertility must be a giant visible soil-color meter, not a
hidden number").

## Acceptance criteria

1. **HUD economy + fertility meter.** The HUD displays: Sap wallet amount
   (`RunState.Sap.Amount`), Compost (`RunState.Compost.Amount`), Sap Level
   (`RunState.SapLevel`), and a giant Fertility meter showing `Fertility.Value` (0–1)
   with band markers ×1.0/×1.25/×1.5/×2.0 derived from `data/fertility.json`
   `fertility_bands` (never hardcoded). Initial-run pin: Sap 120, Compost 0,
   Sap Level 100, Fertility 0.2 → band ×1.25 (bands are `[min, max)` first-match-wins,
   so 0.2 lands in the 0.2–0.4 band). Testable: pure formatting core over pinned sim
   state.
2. **Wave + phase labels retained.** Existing Wave/Phase labels keep working (honest
   wave number from `RunState.Wave`; phase from `RunState.Phase`); the Tick label may
   stay. Testable: existing `HudLabelTests` patterns still pass.
3. **Wave preview / scouting panel.** When legal (Scouting or Tending — the planning
   phases per ARCHITECTURE §3.1 "Scouting: wave preview … read-only state the HUD
   renders"), the HUD shows the `Sim.PreviewNextWave()` content: wave number, sap
   reward, pressure flag, and per-vent composition. Content must match
   `data/waves/heartwood.json` (e.g. Scouting preview = wave 1: 6 cinderlings at
   vent_north, reward 30; Tending after wave 1 clears previews wave 2: 8 cinderlings
   vent_north + 2 vent_east, reward 35). Testable: pure preview formatting vs golden
   data.
4. **Tool belt: 7 slots + cooldowns + selection.** The belt renders the seven tools in
   `data/tools.json` array order (sickle, prune_shears, graft_knife, lantern,
   wheelbarrow, rain_calling, seed_cache) with cooldown state read from
   `RunState.ToolCooldowns` (seconds remaining; frozen in Tending per M2-002 — the
   display must be honest about that) and selection highlight from
   `InputMapper.SelectedToolId` (M3a-001). Testable: pure belt-model formatting.
5. **Soil tint driven by fertility band.** Full-map soil tint is driven by the
   fertility band: a pure, zero-Godot-types mapping function `band value → tint`
   (band identity/multiplier from `data/fertility.json`; exact hues are view tuning
   constants — the GDD pins no colors). Boundary pins: 0.0/0.19→×1.0 tint,
   0.2/0.39→×1.25, 0.4/0.59→×1.5, 0.6/0.79→×2.0 (rot-bloom), 0.8/1.0→×2.0 (nightmare).
   `GridRenderer` (or a dedicated tint layer) applies it; tint updates only when the
   value/band changes. Testable: band→tint mapping unit tests at every boundary.
6. **Rot decals.** Every `RunState.RotTiles` tile gets a distinct decal (a new
   `RotTileView` or a GridRenderer dynamic layer — note: the story's claim that
   `RotTileView` already exists is false; no such type is in `src/Bloomfall.Game/View/`).
   Testable: pure projection test (rot tile set → decal tile set) plus a sim-driven
   test (corpse pile aged 90 s → rot tile → decal present).
7. **Victory/Defeat overlays.** Read-only projections of `RunPhase`: `Victory` shows a
   victory screen (reached by wave-12 completion — the sim's table-driven terminality:
   no wave+1 in the table → Victory; wave 12 carries no sap reward), `Defeat` shows a
   defeat screen (sim step 6: `SapLevel <= 0`). Each overlay has one minimal action —
   "back" = reload the run scene (`GetTree().ReloadCurrentScene()`); full menu/grove
   navigation belongs to M7-002. DreamModal stays untouched. Testable: phase→overlay
   mapping unit tests + sim-driven trigger tests (Defeat by draining SapLevel; Victory
   via a hand-built sim / phase pin, since the sim transition itself is already tested
   by M3-002/M3-001).
8. **Value-change-only updates (caching).** Labels/textures are reassigned only when a
   displayed value changes — keep the existing `Hud` cached-last-values pattern,
   extended to the new fields; no per-frame string allocation. Testable: pure snapshot
   diff (identical snapshots → no update) + code-review/manual GUI check.
9. **Pure headless-testable core.** All formatting/mapping logic (wallet strings,
   meter bands, belt, preview, tint mapping, overlay selection) lives in a zero-Godot-
   types core in `Bloomfall.Game` (extend `HudLabels` or add a pure `HudModel`); Godot
   nodes (`Hud`, tint layer, overlays) are thin projections, per the M0-003 pattern
   (Node2D crashes headless xunit). Testable: `dotnet test tests/Bloomfall.Game.Tests`
   runs the whole core without a scene tree.
10. **No regressions.** `dotnet build BLOOMFALL.sln` and both test suites green; the
    headless Godot boot (and the M3a-001 `--scripted-loop` smoke) still work after
    SyncData + build.

## Scope

**In:**
- `src/Bloomfall.Game/Ui/Hud.cs` — extend `HudLabels` / add pure `HudModel`; rebuild
  `Hud` (CanvasLayer) with wallet labels, giant fertility meter (band markers), wave +
  phase, preview panel, 7-slot tool belt, Victory/Defeat overlay panels.
- New pure core file(s) in `Ui/` (e.g. `HudModel.cs`) — zero Godot types.
- `src/Bloomfall.Game/View/` — soil tint layer (GridRenderer extension or new
  `SoilTintView`) + rot decals (new `RotTileView` or GridRenderer dynamic layer).
- `src/Bloomfall.Game/Scenes/Boot.cs` — wiring only: feed the extended HUD/overlay from
  `_Process` (same projection pattern as today); overlay "back" action.
- Tests in `tests/Bloomfall.Game.Tests` (pure core) and, only if a sim seam is added,
  `tests/Bloomfall.Sim.Tests` (not expected — sim is ready).

**Out:**
- Audio of any kind (M7-003 owns AudioDirector).
- Menu/grove shell, full HUD kit (sample rack 6 slots, Feral chips + count, Tree Mood
  indicator from ARCHITECTURE §4.3's full list) — M7-002 territory; this story ships
  the story's explicit AC list only (see Risks Q1).
- DreamModal changes; Dream B feral-cap chip (M5).
- Sim changes (expected zero — everything is read-only projection).
- Production sprite art for soil (placeholder band hues are fine; GridRenderer already
  runs on placeholder colors).

## Touchpoints

- `src/Bloomfall.Game/Ui/Hud.cs` — `HudLabels` + `Hud` (extend/replace).
- `src/Bloomfall.Game/Ui/HudModel.cs` (new, suggested) — pure formatting/mapping core.
- `src/Bloomfall.Game/View/GridRenderer.cs` — static tile draw; tint layer hook.
- `src/Bloomfall.Game/View/RotTileView.cs` (new) — rot decal views.
- `src/Bloomfall.Game/Scenes/Boot.cs` — HUD/overlay wiring, overlay back action.
- `data/fertility.json` — read-only (bands, starting values); `data/tools.json` —
  read-only (belt order, cooldowns); `data/waves/heartwood.json` — read-only (preview
  content). No data edits expected.
- `tests/Bloomfall.Game.Tests/` — `HudLabelTests.cs` (extend) + new model/tint/overlay
  tests.
- Read-only sim references: `SimCore` (`State`, `PreviewNextWave`, `FertilityBands`,
  `Tools`), `RunState` (`Sap`, `Compost`, `Fertility`, `SapLevel`, `Wave`, `Phase`,
  `RotTiles`, `ToolCooldowns`), `InputMapper.SelectedToolId`.

## Dependencies & constraints

- **depends-on:** M3a-001-playable-loop-input (`done`, PR #18) and
  M2-002-sickle-feeding-growth (`done`, PR #11) — verified; no ordering risk.
- **GDD §7.1:** growth multiplier curve is the meter's band table (0–20% ×1.0 Safe;
  20–40% ×1.25; 40–60% ×1.5 optimal banking; 60–80% ×2.0 rot bloom + Feral armed;
  80%+ ×2.0 nightmare guard). Sap vs. Sap Level naming: wallet Sap ≠ Heartwood
  SapLevel — the HUD must label them distinctly.
- **GDD §15 risk:** "Fertility readability → must be a giant visible soil-color meter,
  not a hidden number." ARCHITECTURE §9 mitigation: "giant soil tint + meter are
  rendering requirements, not polish."
- **ARCHITECTURE §4.1:** "Soil is the star visual: fertility drives a full-map soil
  tint + per-tile rot decals." **§4.3:** HUD contents list (this story ships the
  economy/meter/preview/belt subset). **§3.1:** Scouting = wave preview, read-only.
- **Boundaries:** no Godot API in `Bloomfall.Sim`; the view never mutates sim state
  except through existing commands; all game numbers trace to `data/` JSON (bands,
  tool order/cooldowns, wave rewards/vents). Tint hues are view tuning constants, not
  game numbers.
- **Determinism:** HUD/overlay/tint are pure read-only projections; no RNG, no new sim
  ticks. Cooldown display freezes in Tending (M2-002 combat-only ticking) — show it
  honestly.
- **Existing patterns to keep:** Hud cached-last-values (AC 8); pure-core-over-Godot-
  nodes (M0-003 knowledge); `res://res/data` path (M0-003 knowledge); macOS has no
  `timeout` — background-kill for Godot smoke runs (M3-001/M3a-001 knowledge).

## Risks & open questions

- **Q1 (scope):** ARCHITECTURE §4.3's full HUD list includes sample rack, Feral chips,
  Tree Mood. The story's AC list omits them. Default decision: ship the story's explicit
  list only; M7-002 finishes the remainder. Flag for step-2 evaluation.
- **Q2 (story inaccuracy):** "RotTileView already exists" is false — grep finds no
  `RotTileView` anywhere; rot tiles are sim-only (`State.RotTiles`, rendered nowhere).
  Plan treats rot decals as new view work (small).
- **Q3 (preview legality):** "when legal" is interpreted as Scouting + Tending (the
  planning phases, ARCHITECTURE §3.1). `PreviewNextWave()` is a pure lookup valid in
  any phase; the plan pins display to Scouting/Tending and leaves Combat showing the
  armed-wave preview as an implementation choice. Step 2 may tighten.
- **Q4 (Victory test drive):** driving a real run to wave 12 is long; the overlay test
  should pin the phase→overlay mapping purely and use a hand-built sim / direct phase
  set (the pattern PhaseStateMachineTests uses), not a full 12-wave run. The sim
  transition itself is already tested (M3-002 AC 6, M3-001).
- **Q5 (tint hues):** GDD pins no colors. Band identity (index + multiplier) comes from
  data; hues are tuning constants. Manual GUI check verifies the tint visibly shifts
  across bands; no numeric AC.
- **Q6 (overlay back action):** no menu scene exists yet (M7-002). Minimal "back to
  boot/menu" = reload the current run scene; a real menu handoff is M7-002's.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Game.Tests` (net10, xunit; pure core only — no Node2D
  instantiation, per M0-003 knowledge). Extend `HudLabelTests.cs`; add
  `HudModelTests` (wallets/meter/belt/preview/overlay formatting),
  `SoilTintTests` (band→tint at every boundary from `data/fertility.json`),
  `WavePreviewHudTests` (preview content vs `data/waves/heartwood.json` golden data,
  using the repo-root walk pattern already in `HudLabelTests`).
- **Sim-driven checks (same project):** Defeat overlay via draining `SapLevel` to 0 on
  a real `Run(1234, data)`; rot decal via corpse pile aged to 90 s (M2-001 decay
  pattern); Victory overlay via hand-built sim / phase pin (Q4).
- **Sim tests:** only if a seam is added (not expected).
- **Godot smoke:** headless boot (`--headless .`, background-kill cap — no `timeout` on
  macOS) after SyncData + build; the M3a-001 `--scripted-loop` gate must still pass.
- **Manual GUI:** tint shifts visibly across bands during a run; belt cooldowns freeze
  in Tending; overlays appear on Victory/Defeat and the back action reloads the run.