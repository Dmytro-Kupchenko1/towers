---
story-key: M3a-002-hud-fertility-soil
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: b38f8b2 + f21c464f + 876c68d8 + 7f125d80
produced-at: 2026-12-24 11:53
---

# Implementation Plan: M3a-002-hud-fertility-soil

View-layer story: sim is ready and read-only (expected zero sim changes). All
formatting/mapping logic lives in a zero-Godot-types pure core in
`Bloomfall.Game` (new `Ui/HudModel.cs`); Godot nodes (`Hud`, tint layer,
`RotTileView`, overlays) are thin projections — Node2D crashes headless xunit
(M0-003 knowledge). 7 cycles → split step-5 orchestrator (≥4 cycles).

## Criterion → test map

| AC | Criterion | Test(s) (all in `tests/Bloomfall.Game.Tests`, pure core) |
|----|-----------|-----------------------------------------------------------|
| 1 | Economy HUD + giant fertility meter w/ data bands | `HudModelTests.Wallets_InitialRunPin` (Sap 120 / Compost 0 / Sap Level 100, distinct labels), `HudModelTests.MeterBand_InitialFertility` (0.2 → ×1.25), `HudModelTests.MeterBand_Fallthrough_1_0` (1.0 → ×2.0) |
| 2 | Wave + phase labels retained | `HudLabelTests` (existing 5 facts, untouched) + `HudModelTests.WavePhase_Passthrough` |
| 3 | Wave preview in Scouting+Tending, matches heartwood.json | `WavePreviewHudTests.Preview_Scouting_Wave1` (6 cinderlings vent_north, reward 30), `Preview_Tending_Wave2` (8 vent_north + 2 vent_east, reward 35), `Preview_PressureFlag_Formats` (wave 4 pin), `Preview_HiddenInCombat` |
| 4 | 7-slot belt, data order, cooldowns, selection | `ToolBeltHudTests.Belt_Order_MatchesData`, `Belt_Cooldowns_FromState`, `Belt_Cooldowns_FrozenInTending`, `Belt_Selection_Highlight` |
| 5 | Band→soil tint, 9 boundary pins | `SoilTintTests.BoundaryPins_AllNine` (0.0/0.19→×1.0, 0.2/0.39→×1.25, 0.4/0.59→×1.5, 0.6/0.79→×2.0, 0.8/1.0→×2.0), `Tint_MatchesSimMultiplier` (sweep vs `FertilityMeter.GrowthMultiplier`), `Tint_Hues_DistinctPerBand` |
| 6 | Rot decals for `RunState.RotTiles` | `RotDecalTests.Projection_OneDecalPerTile` (pure), `RotDecals_SimDriven_AgedCorpsePile` (pile aged to `rot_threshold_seconds` → RotTile → decal) |
| 7 | Victory/Defeat overlays + back action | `OverlayHudTests.Overlay_PhaseMapping` (pure), `Overlay_Defeat_DrainsSapLevel` (sim step 6), `Overlay_Victory_PhasePin` (hand-built pin, Q4), `Overlay_Wave12_NoReward_Pin` (golden data) |
| 8 | Value-change-only updates | `HudSnapshotTests.Snapshot_Identical_NoUpdate`, `Snapshot_ValueChange_Updates` (pure record diff) + code review (cached fields in `Hud`) |
| 9 | Pure headless-testable core | Every cycle above runs via `dotnet test tests/Bloomfall.Game.Tests` with no scene tree |
| 10 | No regressions | `dotnet build BLOOMFALL.sln` + both test suites + headless boot + M3a-001 `--scripted-loop` smoke (Cycle 7 verify block) |

## TDD cycles

### [ ] Cycle 1: HudModel pure core — wallets, meter bands, wave/phase (AC 1, 2, 9)

- **Failing test:** new `tests/Bloomfall.Game.Tests/HudModelTests.cs`:
  - `Wallets_InitialRunPin` — `new Run(1234, GoldenDataDir)` (RepoRoot walk
    pattern, as `HudLabelTests`): wallet strings show Sap **120**, Compost
    **0**, Sap Level **100** with distinct labels (M1-001 naming rule: wallet
    Sap ≠ Heartwood Sap Level).
  - `MeterBand_InitialFertility` — Fertility 0.2 (`starting_fertility`,
    `data/fertility.json`) resolves via `run.Sim.FertilityBands` to band
    ×1.25 (`[min, max)` first-match-wins; 0.2 lands in 0.2–0.4).
  - `MeterBand_Fallthrough_1_0` — value 1.0 matches no `[min, max)` → falls
    through to last band ×2.0 (mirrors `FertilityMeter.GrowthMultiplier`,
    FertilityMeter.cs:34).
  - `WavePhase_Passthrough` — wave/phase strings are honest
    `RunState.Wave` / `RunState.Phase` projections.
- **Minimal implementation:** new `src/Bloomfall.Game/Ui/HudModel.cs` —
  static pure class, zero Godot types (sim records `FertilityBand`,
  `RunPhase` are fine to reference): `Wallets(RunState)`,
  `MeterBand(double value, IReadOnlyList<FertilityBand> bands)` →
  (bandIndex, multiplier), wave/phase passthrough helpers. **Leave
  `HudLabels.Format`'s 4-tuple signature intact** (evaluation note 1; AC 2) —
  add alongside, don't mutate.
- **Data changes:** none (`data/fertility.json` read-only).
- **Verify:** `dotnet build BLOOMFALL.sln`;
  `dotnet test tests/Bloomfall.Game.Tests --filter HudModelTests` → RED
  (HudModel missing) → GREEN after adding HudModel.cs;
  `dotnet test tests/Bloomfall.Game.Tests` + `dotnet test tests/Bloomfall.Sim.Tests` stay green.

### [ ] Cycle 2: wave preview / scouting formatting (AC 3)

- **Failing test:** new `tests/Bloomfall.Game.Tests/WavePreviewHudTests.cs`:
  - `Preview_Scouting_Wave1` — fresh run (Scouting): `Sim.PreviewNextWave()`
    (Sim.cs:486) = wave 1, sap reward 30, one vent `vent_north` with 6
    cinderlings; formatted preview matches `data/waves/heartwood.json` wave 1
    (golden read via RepoRoot walk).
  - `Preview_Tending_Wave2` — drive wave 1 to its Tending park (tick 309, the
    `HudLabelTests.Hud_PhaseLabelUpdatesOnTransition` pattern): preview =
    wave 2, reward 35, 8 cinderlings `vent_north` + 2 `vent_east`
    (heartwood.json wave-2 pin).
  - `Preview_PressureFlag_Formats` — hand-built `WavePreview(4, 45, true, …)`
    record renders the pressure flag (data pin: wave 4 `pressure: true`).
  - `Preview_HiddenInCombat` — legality gate: preview displays in Scouting +
    Tending only (Q3 ruling; Combat hides it — safer default).
- **Minimal implementation:** `HudModel` preview formatting — wave number,
  sap reward, pressure flag, per-vent composition lines from
  `WavePreview`/`VentPreview` (Waves/WavePreview.cs);
  `PreviewFor(RunPhase, WavePreview)` → null outside Scouting/Tending.
- **Data changes:** none (`data/waves/heartwood.json` read-only).
- **Verify:** build; `--filter WavePreviewHudTests` RED → GREEN; both suites green.

### [ ] Cycle 3: tool belt model (AC 4)

- **Failing test:** new `tests/Bloomfall.Game.Tests/ToolBeltHudTests.cs`:
  - `Belt_Order_MatchesData` — 7 slots in `data/tools.json` array order:
    sickle, prune_shears, graft_knife, lantern, wheelbarrow, rain_calling,
    seed_cache (never hardcoded; display names from the same JSON's `name`).
  - `Belt_Cooldowns_FromState` — per-slot seconds remaining read from
    `RunState.ToolCooldowns` (Dictionary<string,double>, RunState.cs:122);
    0/missing → ready.
  - `Belt_Cooldowns_FrozenInTending` — drive a run to Tending; cooldown
    values are unchanged across the park (M2-002 combat-only ticking; the
    display shows the frozen value honestly).
  - `Belt_Selection_Highlight` — `InputMapper.SelectedToolId` (InputMapper.cs:45):
    default null → no highlight; after `SelectToolSlot(1)` → sickle selected
    (InputMapper is zero-Godot-types; `InputMapperTests` pattern).
- **Minimal implementation:** `HudModel` belt formatting — slot list
  (id + display name from data, cooldown seconds, selected flag) taking
  `(IReadOnlyList<string> toolOrder, names, Dictionary<string,double> cooldowns, string? selectedToolId)`.
- **Data changes:** none (`data/tools.json` read-only).
- **Verify:** build; `--filter ToolBeltHudTests` RED → GREEN; both suites green.

### [ ] Cycle 4: soil tint mapping — band → tint (AC 5)

- **Failing test:** new `tests/Bloomfall.Game.Tests/SoilTintTests.cs`:
  - `BoundaryPins_AllNine` — bands from `run.Sim.FertilityBands`
    (`data/fertility.json` `fertility_bands`): 0.0→×1.0, 0.19→×1.0,
    0.2→×1.25, 0.39→×1.25, 0.4→×1.5, 0.59→×1.5, 0.6→×2.0, 0.79→×2.0,
    0.8→×2.0, 1.0→×2.0 (all nine boundary pins, not band middles —
    evaluation note 3).
  - `Tint_MatchesSimMultiplier` — over a sweep (0.0, 0.05, …, 1.0) the
    HudModel band resolution equals `FertilityMeter.GrowthMultiplier(bands)`
    exactly (evaluation note 2: HUD tint and sim multiplier can never
    disagree — mirror first-match-wins + last-band fallthrough).
  - `Tint_Hues_DistinctPerBand` — each of the 5 bands maps to a distinct
    tuning hue (Q5: GDD pins no colors; identity/stability only, no numeric pin).
- **Minimal implementation:** `HudModel.SoilTintFor(double value,
  IReadOnlyList<FertilityBand> bands)` → (bandIndex, multiplier, hue) with
  first-match-wins identical to FertilityMeter.cs:25-34; hues as named
  tuning constants in the view layer.
- **Data changes:** none.
- **Verify:** build; `--filter SoilTintTests` RED → GREEN; both suites green.

### [ ] Cycle 5: rot decals (AC 6)

- **Failing test:** new `tests/Bloomfall.Game.Tests/RotDecalTests.cs`:
  - `Projection_OneDecalPerTile` — pure: `State.RotTiles` tiles
    {(3,4),(9,2)} → decal tile set = same tiles, one per tile
    (`RotTile` is a pure sim class, Entities/RotTile.cs).
  - `RotDecals_SimDriven_AgedCorpsePile` — `Run(1234, GoldenDataDir)` with
    the `PhaseStateMachineTests.MakeRun` pattern (Phase=Combat, Wave=1,
    trickle zeroed); add `CorpsePile { Tile = (11,8), Members = 1,
    AgeSeconds = 90 − TickClock.Dt }` (90 = `rot_threshold_seconds`,
    data/fertility.json); advance one tick → CorpseDecaySystem converts
    (CorpseDecaySystem.cs:72-88) → `State.RotTiles` contains (11,8) →
    decal present.
- **Minimal implementation:** pure `RotDecalLayout.Projection(IReadOnlyList<RotTile>)`
  (zero-Godot, in `src/Bloomfall.Game/View/`) + new `View/RotTileView.cs`
  Node2D thin drawer (build-verified in Cycle 7; not instantiated in tests —
  M0-003). Note for implementer: story's "RotTileView already exists" is
  FALSE (Q2 confirmed) — this is new work.
- **Data changes:** none.
- **Verify:** build; `--filter RotDecalTests` RED → GREEN; both suites green.

### [ ] Cycle 6: Victory/Defeat overlay mapping (AC 7)

- **Failing test:** new `tests/Bloomfall.Game.Tests/OverlayHudTests.cs`:
  - `Overlay_PhaseMapping` — pure phase→overlay: Scouting/Combat/Tending →
    None; Victory → Victory overlay; Defeat → Defeat overlay.
  - `Overlay_Defeat_DrainsSapLevel` — sim-driven: run in Combat, set
    `State.SapLevel = 0`, advance one tick → Sim step 6 (Sim.cs:1182-1183)
    flips Phase to Defeat → overlay maps to Defeat.
  - `Overlay_Victory_PhasePin` — Q4 ruling: hand-built pin, `State.Phase`
    is settable (RunState.cs:14) → set `RunPhase.Victory` → overlay Victory.
    (Wave-12 terminality itself is already sim-tested: Sim.cs:1156-1158,
    M3-002 AC 6 — no full 12-wave run needed.)
  - `Overlay_Wave12_NoReward_Pin` — golden data read: heartwood.json wave 12
    carries no `sap_reward` (Victory, not Tending park — backs the pin).
- **Minimal implementation:** `HudModel` overlay selection (pure enum
  mapping + overlay title/body strings); Godot overlay panels wired in
  Cycle 7.
- **Data changes:** none.
- **Verify:** build; `--filter OverlayHudTests` RED → GREEN; both suites green.

### [ ] Cycle 7: Godot wiring — Hud rebuild, tint layer, rot view, overlays, caching (AC 8, 10; projects AC 1–7)

- **Failing test:** new `tests/Bloomfall.Game.Tests/HudSnapshotTests.cs` (pure):
  - `Snapshot_Identical_NoUpdate` — two identical `HudSnapshot` records →
    `NeedsUpdate` false (value-equality record; AC 8: no per-frame re-text).
  - `Snapshot_ValueChange_Updates` — change of any displayed field (wallet,
    fertility band, wave, tick, phase, preview, belt cooldown, rot set,
    overlay) → true.
- **Minimal implementation:**
  - `Ui/HudModel.cs`: add `HudSnapshot` record (all displayed fields: Sap,
    Compost, SapLevel, FertilityValue + band, Wave, Tick, Phase, preview
    (nullable), belt slots, rot tiles, overlay kind) + `NeedsUpdate(prev, cur)`.
  - `Ui/Hud.cs`: rebuild `Hud` (CanvasLayer) — wallet labels, giant fertility
    meter with band markers from `run.Sim.FertilityBands` (never hardcoded),
    wave + phase labels (keep `HudLabels.Format` 4-tuple intact), preview
    panel (Scouting/Tending only), 7-slot belt with cooldown + selection
    highlight, Victory/Defeat overlay panels with one "back" button. Extend
    the cached-last-values pattern to all new fields via `HudSnapshot`
    (AC 8). Keep `ShowHint`/`ClearHint` (Boot uses them).
  - `View/SoilTintView.cs` (new Node2D): full-map tint quad from
    `HudModel.SoilTintFor` hue; re-draws only when the band changes (cached).
    GridRenderer stays static (placeholder colors untouched).
  - `View/RotTileView.cs` (new Node2D, from Cycle 5): decals per
    `State.RotTiles` via `RotDecalLayout`.
  - `Scenes/Boot.cs`: add SoilTintView + RotTileView children; `Hud.Refresh`
    extended to snapshot-based refresh; overlay "back" button →
    `GetTree().ReloadCurrentScene()` (Godot API stays in Boot/Hud —
    evaluation note 4; Q6: no menu scene exists, M7-002 owns real handoff).
    DreamModal untouched. Scripted-loop path unchanged (its log line is the
    CI gate).
- **Data changes:** none.
- **Verify (full AC 10 block):**
  1. `dotnet build BLOOMFALL.sln`
  2. `dotnet test tests/Bloomfall.Game.Tests` and `dotnet test tests/Bloomfall.Sim.Tests` — both green.
  3. `dotnet run --project tools/SyncData` (before any Godot run).
  4. Headless boot (macOS has no `timeout` — background-kill cap):
     `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . & pid=$!; sleep 5; kill $pid` — boots without error.
  5. M3a-001 smoke gate: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop` — must still log `Bloomfall scripted loop — wave 2 active`.
  6. Manual GUI (stale-assembly checklist: SyncData → build → restart/reload editor → run): tint shifts visibly across bands; belt cooldowns freeze in Tending; overlays appear on Victory/Defeat and "back" reloads the run.

## Branch

`sdlc/M3a-002-hud-fertility-soil`

## Out of scope for this task

- Audio (M7-003 owns AudioDirector).
- ARCH §4.3 HUD remainder: sample rack (6 slots), Feral chips + count (C.7),
  Tree Mood indicator — M7-002 (Q1 ruling).
- DreamModal changes; Dream B feral-cap chip (M5).
- Menu/grove shell + real overlay navigation (M7-002; Q6).
- Production soil sprite art (placeholder band hues fine; GridRenderer already
  placeholder).
- Sim changes (expected zero — everything is read-only projection).

## Risks / fallbacks

- **Band resolution drift:** HudModel must mirror `FertilityMeter.GrowthMultiplier`
  exactly (first-match-wins, last-band fallthrough for 1.0). Fallback: reuse
  the sim method directly (`FertilityMeter.GrowthMultiplier(run.Sim.FertilityBands)`)
  for the multiplier and keep only the hue/index mapping in HudModel.
- **HudLabels signature:** AC 2 requires existing `HudLabelTests` to pass
  untouched — add `HudModel` alongside; do not mutate `Format`'s 4-tuple.
- **Tick cast:** `Sim.Tick` is long; HUD labels use int (existing convention,
  Hud.cs:68). Keep it.
- **Corpse→rot timing:** pile aging needs `AgeSeconds ≥ rot_threshold_seconds`
  (90 s) checked by CorpseDecaySystem each Combat tick; seed
  `AgeSeconds = 90 − TickClock.Dt` so one tick converts. If the system skips
  Scouting/frozen phases, use the Combat-phase MakeRun pattern (Cycle 5 test
  already does).
- **Stale assemblies:** the #1 cause of false GUI verdicts (AGENTS.md AC 3) —
  SyncData → build → editor reload before the manual check; headless/scripted
  gates run from the built assembly.
- **macOS no `timeout`:** background-kill pattern for all capped Godot runs
  (M3-001/M3a-001 knowledge).
- **Provenance drift (non-blocking):** dispatch subject-revision `f21c464f`
  for story.md was computed before the orchestrator's `state: in progress`
  transition; story.md now hashes `38a1e3f3`. Dispatch values recorded
  verbatim per the supply rule (same pattern as steps 1–2 worklog notes).