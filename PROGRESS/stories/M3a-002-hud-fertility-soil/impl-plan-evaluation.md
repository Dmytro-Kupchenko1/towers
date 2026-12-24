---
story-key: M3a-002-hud-fertility-soil
step: 4
subject: impl-plan.md
subject-revision: b38f8b2 + 5a76719a
evaluated-at: 2026-12-24 12:00
---

# Implementation Plan Evaluation: M3a-002-hud-fertility-soil

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 10 ACs map to ≥1 test cycle in the plan's
   criterion→test map, and each mapping was verified against source/data:
   AC 1 → Cycle 1 (`Wallets_InitialRunPin` 120/0/100 distinct labels per
   M1-001 naming rule; `MeterBand_InitialFertility` 0.2→×1.25 — bands verified
   in `data/fertility.json`, `starting_fertility: 0.2`; `MeterBand_Fallthrough_1_0`
   mirrors `FertilityMeter.GrowthMultiplier` fallthrough, FertilityMeter.cs:34);
   AC 2 → existing `HudLabelTests` (verified: exactly 5 facts, untouched) +
   `WavePhase_Passthrough`; AC 3 → Cycle 2 (wave-1 pin 6 cinderlings
   vent_north reward 30 and wave-2 pin 8 vent_north + 2 vent_east reward 35
   both verified in `data/waves/heartwood.json`; wave-4 pressure pin
   `WavePreview(4, 45, true, …)` verified — wave 4 is `sap_reward: 45,
   pressure: true`; Scouting/Tending legality per Q3 ruling, Combat hidden);
   AC 4 → Cycle 3 (7-slot order verified in `data/tools.json` array order;
   `RunState.ToolCooldowns` verified RunState.cs:122; Tending freeze verified
   — Sim.cs:1227 strict Combat gate on the cooldown tick; selection via
   `InputMapper.SelectedToolId`, InputMapper.cs:45, zero-Godot-types with
   `SelectToolSlot`); AC 5 → Cycle 4 (all nine boundary pins match the five
   `[min, max)` bands in `data/fertility.json`; `Tint_MatchesSimMultiplier`
   sweep pins HUD/sim agreement against `FertilityMeter.GrowthMultiplier`,
   FertilityMeter.cs:25-34 first-match-wins + last-band fallthrough verified
   verbatim); AC 6 → Cycle 5 (pure `RotDecalLayout.Projection` + sim-driven
   aged-pile test — `rot_threshold_seconds: 90` verified in
   `data/fertility.json`, rot conversion pass verified CorpseDecaySystem.cs:69-89,
   `PhaseStateMachineTests.MakeRun` Combat-pin pattern verified at
   PhaseStateMachineTests.cs:36-43); AC 7 → Cycle 6 (phase→overlay pure
   mapping; Defeat via `SapLevel = 0` → Sim step 6, Sim.cs:1182-1183 verified;
   Victory via phase pin — `RunState.Phase` settable, RunState.cs:14 verified,
   table-driven terminality already sim-tested at Sim.cs:1156-1158 per Q4;
   wave-12 no-reward golden pin verified — heartwood.json wave 12 carries no
   `sap_reward`); AC 8 → Cycle 7 (`HudSnapshotTests` pure record diff + cached
   fields in `Hud`); AC 9 → every cycle runs via `dotnet test
   tests/Bloomfall.Game.Tests` with no scene tree; AC 10 → Cycle 7 full verify
   block (build + both suites + SyncData + headless boot + `--scripted-loop`).

2. **TDD ordering — PASS.** Every cycle states the failing test (RED) before
   the minimal implementation (GREEN), and every cycle's Verify block ends
   with both suites green (suite stays green between cycles). Cycle 7 — the
   Godot wiring cycle — also carries its own failing test (`HudSnapshotTests`,
   pure) before the node work, so no cycle is implementation-only.

3. **Realism — PASS.** Every referenced file/pattern was verified to exist:
   `Ui/Hud.cs` (`HudLabels.Format` 4-tuple `(int, int, int, RunPhase)` intact,
   cached-last-values pattern, `(int)run.Sim.Tick` cast at Hud.cs:68),
   `Economy/FertilityMeter.cs:25-34`, `Core/RunState.cs` (Phase:14, SapLevel
   default 100:68, RotTiles:102, ToolCooldowns:122), `Core/Sim.cs`
   (`PreviewNextWave`:486, `FertilityBands`:228, `Tools`:212, Victory:1156,
   Defeat:1182, Combat-gated cooldown tick:1227), `Economy/CorpseDecaySystem.cs:72-88`,
   `Entities/RotTile.cs`, `Waves/WavePreview.cs` (`WavePreview(int, int, bool,
   IReadOnlyList<VentPreview>)` — matches the plan's hand-built record),
   `Waves/WaveScript.cs` (`TryGetActive` is a plain dictionary lookup, so the
   Tending wave-2 preview composition is valid before wave 2 is armed;
   `SpawnQueue.PendingEntries` is a pure peek), `Input/InputMapper.cs:45`,
   `Core/TickClock.cs` (`Dt` const), `Run.cs` (`Run(int seed, string? dataRoot)`
   ctor, `Wave = 1` at Run.cs:226, `Fertility.Value = StartingFertility` at
   Run.cs:268), `tests/Bloomfall.Game.Tests/HudLabelTests.cs` (RepoRoot walk,
   `AdvanceTicks`, park-tick-309 pattern — all present),
   `tests/Bloomfall.Sim.Tests/PhaseStateMachineTests.cs` (`MakeRun`),
   `View/GridRenderer.cs` (static placeholder colors — untouched per plan).
   New files are clearly marked new: `Ui/HudModel.cs`, `View/SoilTintView.cs`,
   `View/RotTileView.cs`, and six test files. Verification commands are exact:
   `dotnet build BLOOMFALL.sln`, `dotnet test tests/Bloomfall.Game.Tests`,
   `dotnet test tests/Bloomfall.Sim.Tests`, `dotnet run --project tools/SyncData`,
   macOS background-kill headless boot (no `timeout` — M3-001 knowledge), and
   the M3a-001 `--scripted-loop` smoke gate whose log line
   ("Bloomfall scripted loop — wave 2 active", Boot.cs:222) is the CI contract.

4. **Boundaries — PASS.** Zero Godot references in `Bloomfall.Sim` (plan
   expects zero sim changes — correct: every seam the plan reads exists, see
   item 3). The pure core (`HudModel`, `RotDecalLayout`, `HudSnapshot`) lives
   in `Bloomfall.Game` with zero Godot types (sim records `FertilityBand`,
   `RunPhase`, `WavePreview` are pure sim types — fine in the game project);
   Godot API (`CanvasLayer`, `Node2D`, `GetTree().ReloadCurrentScene()`) stays
   in `Hud`/`Boot`/views per evaluation note 4. Numbers trace to `data/`:
   band markers read from `run.Sim.FertilityBands` (never hardcoded), belt
   order + display names from `data/tools.json` (`ToolDef` record has no
   `Name` — verified Tool.cs:12, so names must come from the JSON, as the
   plan says), preview content golden-checked against `data/waves/heartwood.json`,
   `rot_threshold_seconds: 90` from `data/fertility.json`. Tint hues are view
   tuning constants (Q5; GDD pins no colors — verified). Wiring flows from
   `Scenes/Boot.cs` (Cycle 7 adds SoilTintView/RotTileView children, extends
   `Hud.Refresh`, keeps `ShowHint`/`ClearHint` which Boot uses at Boot.cs:177/274/287/339-341).

5. **Determinism — PASS.** No RNG in any new code; HUD/preview/tint/overlays
   are pure read-only projections of `RunState`; `RunState` serialization
   untouched (no sim edits). `HudSnapshot` is a pure value-diff record
   (value-change-only updates, AC 8). Cooldown display is pinned honest about
   the Tending freeze (Sim.cs:1227 Combat-only ticking verified). Test runs
   use the established deterministic patterns (`Run(1234, GoldenDataDir)`,
   `AdvanceTicks`, `MakeRun` with trickle zeroed).

6. **Size — PASS.** One coherent view-layer change on
   `sdlc/M3a-002-hud-fertility-soil`: one pure core file, one Hud rebuild,
   two new thin views, Boot wiring, six test files — committable as one PR.
   7 cycles are naturally scoped (one concern + one test file each: wallets/
   meter → preview → belt → tint → rot → overlays → wiring+caching), and the
   plan correctly flags ≥4 cycles → split step-5 orchestrator.

## Cycle 7 projection check (ACs 1–7) + rot-decal-new check

- **Cycle 7 projects ACs 1–7 correctly:** wallet labels + giant meter with
  band markers from `run.Sim.FertilityBands` (AC 1), wave + phase labels with
  `HudLabels.Format` 4-tuple kept intact (AC 2), preview panel gated to
  Scouting/Tending (AC 3), 7-slot belt with cooldown + selection highlight
  (AC 4), `SoilTintView` from `HudModel.SoilTintFor` re-drawing only on band
  change with GridRenderer left static (AC 5), `RotTileView` decals via
  `RotDecalLayout` (AC 6), Victory/Defeat panels + one "back" button →
  `GetTree().ReloadCurrentScene()` with DreamModal untouched (AC 7, Q6).
  AC 8 via `HudSnapshot`-based caching; AC 10 via the full six-step verify
  block (build → both suites → SyncData → headless boot → scripted-loop gate →
  manual GUI with the stale-assembly checklist).
- **Rot decals treated as new — correct.** Verified `RotTileView` does not
  exist in `src/Bloomfall.Game/View/` (directory listing: CorpsePileView,
  EnemyView, GridRenderer, OrganismView, ProjectileView, SpriteRegistry,
  SpriteTextures, ViewMath, ViewPool, ViewSync, ViewSyncNode — no RotTileView).
  Cycle 5 explicitly notes the story's "already exists" claim is FALSE
  (Q2 confirmed at step 2) and creates `View/RotTileView.cs` as new work;
  Cycle 7 instantiates it. Consistent.

## Non-blocking notes for the step-5 implementer

1. **File paths:** the plan cites `FertilityMeter.cs:25-34` without its folder
   — the file is `src/Bloomfall.Sim/Economy/FertilityMeter.cs`. Cosmetic only.
2. **Scouting preview visibility in the live game:** Boot calls
   `_run.Sim.BeginWave()` in `_Ready` (Boot.cs:118), so a real boot lands in
   Combat and the Scouting (wave-1) preview panel is only exercised by the
   pure tests; in the GUI the preview is visible from the wave-1 Tending park
   (wave-2 pin) onward. This matches the Q3 ruling and AC 3's testable pins —
   no change needed, just don't expect a Scouting panel in a default boot run.
3. **Cycle 5 pile aging:** seeding `AgeSeconds = 90 − TickClock.Dt` works
   because CombatStep ages piles before `CorpseDecaySystem.Step` runs (its
   doc comment, CorpseDecaySystem.cs:10-13, pins that slot), so the pile hits
   90 s within the same tick and converts (line 72 check `≥ RotThresholdSeconds`).
   The Fresh→Decaying decay grant (+8 Compost, +0.04 Fertility) also fires at
   ≥45 s — a harmless side effect; the rot conversion still occurs. The plan's
   Combat-phase MakeRun fallback covers the phase-gate concern.
4. **Cycle 6 Defeat drive:** with `MakeRun` (Combat, Wave=1, trickle zeroed),
   setting `SapLevel = 0` and advancing one tick flips Phase to Defeat via
   Sim step 6 regardless of wave-1 completion state — the test is sound.
5. **Provenance:** dispatch values recorded verbatim per the supply rule
   (`b38f8b2 + 5a76719a`). The plan's own header drift note (story.md
   f21c464f → 38a1e3f3 after the state transition) is the same non-blocking
   pattern recorded at steps 1–2; no plan content depends on it.

VERDICT: APPROVED — PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan-evaluation.md