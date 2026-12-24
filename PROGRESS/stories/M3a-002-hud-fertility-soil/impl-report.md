---
story-key: M3a-002-hud-fertility-soil
step: 5
subject: impl-report.md + bugs/BUG-01.md
subject-revision: b38f8b2 + 6af640ea + ead7f04a
produced-at: 2026-12-24 14:27 (BUG-01 fix re-dispatch loop 1; original finish 2026-12-24 13:31, subject impl-plan.md @ b38f8b2 + 5a76719a)
---

# Implementation Report: M3a-002-hud-fertility-soil

## Branch

`sdlc/M3a-002-hud-fertility-soil` @ b38f8b2 — changes uncommitted; step 7 owns
the commit/PR.

## Summary of what shipped

View-layer HUD story: wallets, giant fertility meter with band markers, wave
preview panel, 7-slot tool belt with cooldowns/selection, soil tint band→hue,
rot decals, Victory/Defeat overlays, and HudSnapshot caching. **Sim changes:
ZERO** (read-only projections over RunState/Sim); **data changes: ZERO**.

| AC | Status | Notes |
|----|--------|-------|
| 1 | SHIPPED | Wallets (Sap / Compost / Sap Level distinct labels, M1-001 naming via `HudModel.Wallets`); fresh-run pins 120 / 0 / 100. **Band markers: BUG-01 fixed + GUI-verified (see below).** |
| 2 | SHIPPED | Giant fertility meter (360×28 px top-center), fill tracks FertilityValue, band markers drawn from `run.Sim.FertilityBands` (data-driven, never hardcoded); `HudLabels.Format` 4-tuple kept intact. |
| 3 | SHIPPED | Wave preview panel — `HudModel.PreviewFor(phase, preview)`: Scouting previews wave 1, Tending previews wave 2, `(PRESSURE)` suffix, per-vent composition lines; hidden in Combat/Victory/Defeat (Q3). |
| 4 | SHIPPED | 7-slot tool belt in data/tools.json order; display names from JSON `name` (ToolDef has no Name); cooldown readout ("Ready" at 0, honest frozen values in Tending per M2-002); selection Modulate highlight. |
| 5 | SHIPPED | Soil tint: `HudModel.SoilTintFor` mirrors FertilityMeter.GrowthMultiplier first-match-wins ([min,max), 1.0 last-band fallthrough) — HUD tint and sim multiplier can never disagree; 5 distinct hues (Q5 tuning constants); `SoilTintView` redraws only on band change (cached). |
| 6 | SHIPPED | Rot decals: `RotDecalLayout.Projection` (deduped Vec2i per tile, pure) + `RotTileView` Node2D drawer; sim-driven aging verified via aged-corpse-pile test (threshold 90 s from data/fertility.json). |
| 7 | SHIPPED | Victory/Defeat overlay mapping (`HudModel.OverlayFor(phase)`); Godot overlay panels + one Back button → `GetTree().ReloadCurrentScene()` (Q6 — no menu scene exists yet). |
| 8 | SHIPPED | Godot wiring: Hud.cs rebuilt as CanvasLayer; Boot.cs adds SoilTintView + RotTileView children (draw order: grid → tint → decals → enemies); `Hud.Setup(toolOrder, toolNames)`; `_Process` drives all refreshes; DreamModal + scripted-loop untouched. |
| 9 | SHIPPED | Pure `HudModel` core — static class, zero Godot types; all formatting logic testable headlessly. |
| 10 | SHIPPED | `HudSnapshot` caching: `Hud.Refresh` diffs snapshots via explicit field comparison (`NeedsUpdate` — preview null-safe, belt/rot lists count + element-wise), re-texts only on change; no per-frame string allocation. |

## BUG-01 fix (step-5 re-dispatch loop 1 — QA TC-02 FAIL, MAJOR)

**Bug:** the fertility meter's band markers rendered invisibly. The nested
`BandMarkers : Control` (`_meterMarkers`) was added to `_meterRoot` but its
`Size` was never set — Godot Controls don't auto-size from their parent, so it
kept the default `Size = (0, 0)`; in `_Draw`, `width = Size.X = 0` collapsed
every boundary tick to relative x=0 and `Size.Y = 0` made them zero-length
segments. The sibling `_meterFill` rendered because its Size is set explicitly
in the Hud ctor; `_meterMarkers` had no such sizing. Details: `bugs/BUG-01.md`.

**Fix (one TDD cycle, RED → GREEN observed):**
- **RED** (compile-red): new `tests/Bloomfall.Game.Tests/BandMarkerTests.cs` —
  2 facts pinning a new pure seam `HudModel.MeterMarkerXs(bands, meterWidth)`
  (band-boundary tick x-positions: `band.Max` of every band but the last,
  normalized to the last band's Max, in meter pixels). `dotnet build
  BLOOMFALL.sln` → CS0117 "'HudModel' does not contain a definition for
  'MeterMarkerXs'" ×5, all confined to the new file. Facts:
  `MeterMarkerXs_DataBands_TC02Pin` (data-loaded bands → 4 ticks at relative
  x 72/144/216/288, screen x = 396 + those = 468/540/612/684 — the TC-02 pin)
  and `MeterMarkerXs_EdgeCases` (<2 bands / degenerate full scale → empty).
- **GREEN**: `HudModel.MeterMarkerXs` added (pure geometry, zero Godot types);
  `Hud` ctor now sets `_meterMarkers.Size = new Vector2(MeterWidth,
  MeterHeight)` (the actual sizing fix — same pattern as `_meterFill`);
  `BandMarkers._Draw` refactored to delegate tick math to the pure seam (thin
  Godot projection, M0-003 pattern). No sim/data changes.

**Verification (fresh, after the fix):**
- `dotnet build BLOOMFALL.sln --no-incremental` — **0 Error(s), 15 Warning(s)**
  — all 15 pre-existing (Sim.cs CS8600 ×6, Sim.Tests CS8600 ×2 / CS8602 ×2 /
  xUnit2013 ×5), exactly QA's TC-11 pin; story files warning-free.
- `dotnet test tests/Bloomfall.Game.Tests` — **81 passed / 0 failed** (79 +
  BandMarkerTests 2/2); `Sim.Tests` **284/284**; `Tool.Tests` **57/57**.
- `dotnet run --project tools/SyncData` — synced (stale-assembly checklist:
  SyncData → build → run).
- Headless boot (macOS background-kill, 6 s): exit 143 (expected SIGTERM);
  "Bloomfall boot — run seeded, phase=Combat" + sim-tick lines; 0 canaries.
- M3a-001 `--scripted-loop` gate (20 s cap): exit 143; "planted (11,8)
  ok=True", "Ready issued (ok=True)", **"Bloomfall scripted loop — wave 2
  active"** (CI contract line); 0 canaries.
- **GUI TC-02 re-run (the bug's own criterion):** seed 1234, frame-30 capture,
  viewport 1152×648, `LC_ALL=en_US.UTF-8`. All 4 boundary ticks render:
  28 full-height white (255,255,255) pixels each at boundaries 0.2/0.4/0.6/0.8
  (112 white px total, y 12..39). Rasterization note: the 1px-wide stroke
  rasterizes to columns 467/539/611/683 — Godot's floor rasterization of a
  width-1 `DrawLine` at geometric x 468/540/612/684 (396 + boundary×360);
  within the ±2 px scan tolerance, geometry matches the plan pins exactly.
  Fill pixel (432,26) = (75,106,48) green-dominant, unfilled (700,26) =
  (70,58,35) — unchanged from QA's baseline. **PASS.** Evidence:
  `PROGRESS/shared/M3a-002-hud-fertility-soil/evidence/BUG-01-fix.TC-02.meter.png`
  + `BUG-01-fix.TC-02.pixels.txt`.

**Files changed (this fix):** `src/Bloomfall.Game/Ui/HudModel.cs` (new
`MeterMarkerXs` pure seam), `src/Bloomfall.Game/Ui/Hud.cs` (ctor sizes
`_meterMarkers` to the meter; `_Draw` delegates to the seam),
`tests/Bloomfall.Game.Tests/BandMarkerTests.cs` (new, 2 facts). QA hooks in
Boot.cs/Hud.cs untouched (step 7 decides stripping).

## Cycles executed

All 7 TDD cycles completed with observed RED → GREEN (worklog entries per
cycle). Every cycle ended with the touched suite(s) green.

| Cycle | Concern | RED (observed) | GREEN (observed) |
|-------|---------|----------------|------------------|
| 1 | HudModel pure core — wallets/meter bands/wave-phase (AC 1,2,9) | compile-red CS0103 "The name 'HudModel' does not exist" ×7, HudModelTests.cs | HudModelTests 4/4; Game.Tests 60/60; Sim.Tests 284/284 |
| 2 | Wave preview formatting vs heartwood.json pins (AC 3) | compile-red CS0117 "'HudModel' does not contain a definition for 'PreviewFor'" ×8, WavePreviewHudTests.cs | WavePreviewHudTests 4/4; Game.Tests 64/64; Sim.Tests 284/284 |
| 3 | Tool belt model — data order/cooldowns/selection (AC 4) | compile-red CS0117 "'HudModel' does not contain a definition for 'Belt'" ×6, ToolBeltHudTests.cs | ToolBeltHudTests 4/4; Game.Tests 68/68; Sim.Tests 284/284 |
| 4 | Soil tint band→hue mapping (AC 5) | compile-red CS0117 'SoilTintFor' ×4 + CS0426 'SoilTint' ×3, SoilTintTests.cs | SoilTintTests 3/3; Game.Tests 71/71; Sim.Tests 284/284 |
| 5 | Rot decals — pure projection + sim-driven aged pile (AC 6) | compile-red CS0103 "The name 'RotDecalLayout' does not exist in the current context" ×2, RotDecalTests.cs | RotDecalTests 2/2; Game.Tests 73/73; Sim.Tests 284/284 |
| 6 | Victory/Defeat overlay mapping — phase pin + SapLevel-drain Defeat (AC 7) | compile-red CS0117 'OverlayFor'/'OverlayKind' ×16 + CS0426 'Overlay' ×2 (18 errors), OverlayHudTests.cs | OverlayHudTests 4/4; Game.Tests 77/77; Sim.Tests 284/284 |
| 7 | Godot wiring + HudSnapshot caching (AC 8,10; full AC-10 verify block) | compile-red CS0426 "The type name 'HudSnapshot' does not exist in the type 'HudModel'" ×1, HudSnapshotTests.cs:58 | HudSnapshotTests 2/2; Game.Tests 79/79; Sim.Tests 284/284; Tool.Tests 57/57 |

## Files changed

**src (modified):**
- `src/Bloomfall.Game/Ui/Hud.cs` — rebuilt CanvasLayer HUD: wallet labels, giant fertility meter + data-driven BandMarkers, wave/tick/phase labels (HudLabels.Format intact), preview panel (Scouting/Tending only), belt slots (count from data, cooldown + selection), Victory/Defeat overlay with Back → ReloadCurrentScene; snapshot-based `Refresh` via `NeedsUpdate`; ShowHint/ClearHint kept.
- `src/Bloomfall.Game/Scenes/Boot.cs` — wiring: SoilTintView + RotTileView children (draw order grid → tint → decals → enemies); `LoadToolNames` (data/tools.json name → id); `Hud.Setup(toolIds, toolNames)`; `_Process` drives tint/decals/Hud refresh. DreamModal + scripted-loop path untouched.

**src (new):**
- `src/Bloomfall.Game/Ui/HudModel.cs` — pure static core (zero Godot types): `Wallets`, `MeterBand`, `WaveLabel`/`PhaseLabel`, `PreviewFor`, `BeltSlot`/`Belt`, `SoilTint`/`SoilTintFor` (5 hues, SoilHues constants), `OverlayKind`/`Overlay`/`OverlayFor`, `HudSnapshot`/`NeedsUpdate` (explicit field diff, SameBelt/SameRotTiles element-wise helpers).
- `src/Bloomfall.Game/View/RotDecalLayout.cs` — pure projection: one deduped Vec2i per RotTile (first-occurrence order).
- `src/Bloomfall.Game/View/RotTileView.cs` — Node2D thin drawer: `Setup(Run)` + `Refresh()` → QueueRedraw; one tinted quad + outline per decal tile (placeholder sprites, M7-002).
- `src/Bloomfall.Game/View/SoilTintView.cs` — Node2D full-map tint quad from `SoilTintFor` hue; redraws only when band changes (cached `_lastBand`); TintAlpha 0.35 view constant.

**tests (new, Bloomfall.Game.Tests):** `HudModelTests.cs` (4 facts), `WavePreviewHudTests.cs` (4), `ToolBeltHudTests.cs` (4), `SoilTintTests.cs` (3), `RotDecalTests.cs` (2), `OverlayHudTests.cs` (4), `HudSnapshotTests.cs` (2), `BandMarkerTests.cs` (2, BUG-01 fix) — 25 facts total; Game.Tests suite now 81/81.

## Data changes

None. data/fertility.json, data/tools.json, data/waves/heartwood.json all
read-only; SyncData run at finish for consistency.

## Full verification (finish dispatch — fresh runs, 2026-12-24 13:31)

- `dotnet build BLOOMFALL.sln` — **Build succeeded, 0 Warning(s), 0 Error(s)**.
- `dotnet test tests/Bloomfall.Game.Tests` — **Passed! Failed: 0, Passed: 79, Total: 79**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed! Failed: 0, Passed: 284, Total: 284**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **Passed! Failed: 0, Passed: 57, Total: 57**.
- `dotnet run --project tools/SyncData` — data/ → res/data synced.

### Godot smoke gate (AC 1 — active: diff touches src/Bloomfall.Game/**)

- **Headless boot** (macOS background-kill, 5 s): exit 143 (expected SIGTERM);
  log contains "Bloomfall boot — run seeded, phase=Combat" + "Bloomfall sim
  tick — tick=60/120/180/240…"; zero canaries (SCRIPT ERROR / Invalid set
  index / null instance / Cannot instantiate C# script). **PASS**.
- **M3a-001 scripted-loop gate** (`-- --scripted-loop`, 20 s background-kill
  cap): exit 143; logged "Bloomfall scripted loop — planted (11,8) ok=True",
  "Ready issued (ok=True)", and the CI contract line **"Bloomfall scripted
  loop — wave 2 active"**; zero canaries. **PASS**.

## Cycle-7 AC-10 block (from worklog, orchestrator-verified)

Build green; Game.Tests 79/79; Sim.Tests 284/284; Tool.Tests 57/57; SyncData
synced; headless boot clean; scripted-loop logged "wave 2 active".

## Manual GUI checklist for step 6b

Stale-assembly checklist (AC 3): **SyncData → `dotnet build` → restart/reload
the Godot editor (Build → Reload Current Project) → run** — a stale in-memory
assembly is the #1 cause of false GUI verdicts.

Visual pins for QA:
- Soil tint shifts visibly across fertility bands (SoilTintView cache; tint only changes at band boundaries).
- Belt cooldowns freeze in Tending (RunState.ToolCooldowns read as-is; M2-002 Combat-gated tick).
- Victory/Defeat overlays show title/body + Back reloads the run (ReloadCurrentScene).

## Deviations from plan

None material. GD0001 (Godot nested classes must be `partial`) caught by the
build during cycle 7 and fixed — implementation detail, not a plan deviation.

## Notes / risks for review

- **Scouting preview visibility (eval note 2, matches Q3):** Boot calls
  BeginWave in `_Ready`, so the Scouting-phase preview panel is only visible in
  pure tests and in post-wave-1 Tending (where wave 2 previews). In a live
  fresh run the sim immediately enters Combat, hiding the preview. Accepted by
  Q3 ruling; flagging for reviewer visibility.
- **GD0001 fix:** nested Godot-derived classes (`BandMarkers`, `BeltSlotView`)
  needed `partial`; build-verified, no runtime impact.
- **NeedsUpdate rot-diff inversion (cycle 7):** the rot-tiles comparison was
  initially `return SameRotTiles(...)` (inverted — identical snapshots returned
  true, rot add returned false); caught and corrected pre-suite in the GREEN
  half (`return !SameRotTiles(...)`); HudSnapshotTests pins both directions.
- **RotTileView sprites are placeholder** (tinted quad); production sprites are
  M7-002 scope.
- **HudLabels.Format 4-tuple intact** throughout (step-2 gotcha honored); wave/
  phase labels unchanged.

## Open issues

- **BUG-01 (MAJOR): FIXED** in this re-dispatch — sizing fix + pure-seam tests
  + GUI TC-02 pixel re-verification all PASS (see the BUG-01 section above).
  Step 6b should re-run TC-02 formally to close the loop.
- QA hooks (`--qa-*` args in Boot.cs/Hud.cs) are still in place per the step-6b
  dispatch — step 7 decides whether they're stripped before commit.

Otherwise none blocking. Original pipeline position: step 6a (manual test plan)
→ step 6b (manual QA with the GUI stale-assembly checklist) via orchestrator.