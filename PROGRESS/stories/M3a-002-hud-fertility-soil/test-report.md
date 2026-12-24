---
story-key: M3a-002-hud-fertility-soil
step: 6b
subject: test-plan.md + impl-report.md
subject-revision: b38f8b2 + 0c4e0ae8 + 531ead51
produced-at: 2026-12-24 14:45
---

# Test Report: M3a-002-hud-fertility-soil (re-run after BUG-01 fix)

## Environment

- Branch `sdlc/M3a-002-hud-fertility-soil` @ b38f8b2 — story changes uncommitted
  (includes the BUG-01 fix: `Hud.cs` ctor sizes `_meterMarkers` to
  `(MeterWidth, MeterHeight)`; `BandMarkers._Draw` delegates to the new pure seam
  `HudModel.MeterMarkerXs`); step 7 owns the commit.
- Godot 4.8.stable.mono (`/Applications/Godot_mono.app/Contents/MacOS/Godot`),
  GUI on Metal (Apple M1 Max), viewport 1152×648. Seed 1234 everywhere.
- Stale-assembly checklist done before every run: SyncData →
  `dotnet build BLOOMFALL.sln` (0 errors) → fresh Godot runs.
- Locale `LC_ALL=en_US.UTF-8` (machine default C.UTF-8 renders comma decimals;
  band resolution identical either way, plan literals require en_US).
- Throwaway QA hooks (`--qa-hud-dump/--qa-fertility/--qa-rot/--qa-phase/
  --qa-tending/--qa-back/--qa-apply-count/--qa-screenshot`) are applied in
  Boot.cs/Hud.cs and **kept in place** (previous dispatch's ruling; this
  re-dispatch confirms they remain). They include one harness fix from the
  first run: `--qa-fertility` lookup uses the value form (`qaArg`), not the
  plan's exact-match `Contains` which never fired. **Step 7 decides whether
  the hooks are stripped before commit** — recommendation: strip, they are
  throwaway per test-plan §"Throwaway QA hooks".
- This is a full re-run of all 11 cases after the BUG-01 fix (step 5 re-dispatch
  loop 1); pre-fix evidence is preserved alongside under the original names,
  re-run evidence under `*.rerun.*`.

## Results — 11/11 PASS

| TC | AC | Mode | Verdict | Key evidence (re-run) |
|----|----|------|---------|----------------------|
| TC-01 | 1 | headless | **PASS** | `wallets=Sap: 120\|Compost: 0\|Sap Level: 100` (3 distinct labels), `fertility=Fertility: 0.20 (band 1, ×1.25)` — 0.2 → [0.2,0.4) first-match-wins. TC-01.rerun.log |
| TC-02 | 1 | gui | **PASS** (was FAIL → BUG-01 fixed) | Viewport 1152×648 ✓; **all 4 white band-marker ticks render as 28 px full-height lines** (y 12..39) at columns 467/539/611/683 — the ±1 px floor rasterization of the pinned x ∈ {468,540,612,684}, independently confirmed; fill pixel (432,26)=(75,106,48) green-dominant non-white ✓; unfilled (700,26)=(70,58,35) ✓; meter span 360 px ✓. Pure-seam probe BandMarkerTests 2/2 (incl. `MeterMarkerXs_DataBands_TC02Pin`). TC-02.rerun.meter.png, TC-02.rerun.pixels.txt, TC-02.rerun.tests.txt |
| TC-03 | 2 | headless | **PASS** | `wave=Wave: 1` `phase=Phase: Combat` honest passthrough; HudLabelTests 5/5 (within the 81). TC-03.rerun.log |
| TC-04 | 3 | headless | **PASS** | Combat `preview=hidden`; Tending (tick=309) `preview=shown:Wave: 2\nSap: +35\nvent_north: 8 cinderling\nvent_east: 2 cinderling` — exact heartwood.json pin; WavePreviewHudTests 4/4. TC-04.rerun.combat.log, TC-04.rerun.tending.log |
| TC-05 | 4 | headless | **PASS** | `belt=Sickle:Ready\|Prune Shears:Ready\|Graft Knife:Ready\|Lantern:Ready\|Wheelbarrow:Ready\|Rain Calling:Ready\|Seed Cache:Ready` — 7 slots, data/tools.json order, all Ready, no `*`; ToolBeltHudTests 4/4. TC-01.rerun.log (belt line), suites |
| TC-06 | 5 | gui+headless | **PASS** | SoilTintTests 3/3; clean-soil medians band1 (70,58,35) R>G>B vs band3 (43,64,30) G>R>B, \|ΔR\|=27 ≥ 15 with ordering flip ✓; boundary pair 0.39 (70,58,35) vs 0.40 (54,52,30) Δ=16 ≥ 8 — tint shifts AT band boundaries ✓; identical to pre-fix run (marker fix does not touch the tint path). Band pins 0.10/0.35/0.55/0.75/0.95 → bands 0/1/2/3/4 unchanged. TC-06.rerun.*.png/pixels.txt |
| TC-07 | 6 | gui+headless | **PASS** | RotDecalTests 2/2; `QA-ROT tiles=1 last=(11,8)`; rot pixel (555,344)=(97,81,35) R>G>B, R=97 ∈ [70,130] (RotColor ≈ (97,82,36)); neighbor (12,8)=(123,139,65), Δ=58 ≥ 10. TC-07.rerun.rot.png, TC-07.rerun.pixels.txt |
| TC-08 | 7 | headless+gui | **PASS** | OverlayHudTests 4/4; `overlay=Victory:Victory — the Heartwood blooms` ✓; `overlay=Defeat:Defeat — the Heartwood withered` via real drain (SapLevel 0) ✓; back: `QA-BACK pressed` ×1023 + 1024 boot lines ≥ 2 (ReloadCurrentScene re-runs Boot._Ready — Q6) ✓; GUI victory png 48.6 KB > 10 KB, shade darkens soil tile (70,58,35)→(28,23,14) = exact α0.6 black ✓. TC-08.rerun.* |
| TC-09 | 8 | headless | **PASS** | HudSnapshotTests 2/2; `QA-APPLY at-tending=1` == `after-300=1` — parked Tending (sim frozen): zero extra Apply over 300 frames. TC-09.rerun.log |
| TC-10 | 9 | headless | **PASS** | Full Bloomfall.Game.Tests: `Failed: 0, Passed: 81` (79 + 2 new BandMarkerTests) — HUD core runs with no scene tree / no Godot runtime. TC-10.rerun.log |
| TC-11 | 10 | headless | **PASS** | Sim.Tests 284/284 ✓; Tool.Tests 57/57 ✓; SyncData ✓; boot exit 143, `phase=Combat`, 4 sim-tick lines ≥ 2, 0 canaries; scripted-loop: `planted (11,8) ok=True`, `Ready issued (ok=True)`, CI contract line **`Bloomfall scripted loop — wave 2 active`** ✓, 0 canaries; checkpoint dump TC-11.state.json parses, `schema_version: 1`, `run_state` present (view-only fix changed no serialization). TC-11.rerun.boot.log, TC-11.rerun.scripted.log, TC-11.state.json |

## BUG-01 closure

**BUG-01 (MAJOR, TC-02/AC 1) — FIXED and verified.** Pre-fix: `Hud.BandMarkers`
was never sized (`Size = (0,0)` default) → all four boundary ticks collapsed to
zero-length segments at relative x=0 → invisible. Fix (step 5 loop 1): Hud ctor
sets `_meterMarkers.Size = new Vector2(MeterWidth, MeterHeight)` and
`BandMarkers._Draw` delegates tick geometry to the new pure seam
`HudModel.MeterMarkerXs(bands, meterWidth)` (headless-testable, 2 facts).
Independent GUI re-verification: all 4 ticks render as 28 px full-height white
lines at columns 467/539/611/683 (±1 px floor rasterization of the pinned
468/540/612/684). `bugs/BUG-01.md` marked FIXED. No open bugs.

## Regression check

The marker-sizing fix touched only the meter marker layer + a new pure seam.
Confirmed unchanged: TC-01/03/04/05/09 headless pins (identical output), TC-06
tint medians (identical to the pre-fix run), TC-07 rot pixels (identical),
TC-08 overlays/shade/back (identical), TC-11 suites + gates (284/57 green,
`wave 2 active`). Game.Tests grew 79 → 81 exactly by the 2 new BandMarkerTests
facts; no other suite count moved.

## Deviations from test-plan (carried from first run; unchanged)

1. Test-plan hook bug: `qa.Contains("--qa-fertility")` never fires for the value
   form — harness fixed to `qaArg` lookup (not a story bug).
2. `--filter FullyQualifiedName=<Class>` matches nothing (vstest strict
   equality); per-method exact FQNs joined with `|` used instead (M3-003 gotcha).
3. TC-06 sample geometry: plan's 9 points are 6/9 under the belt panel
   (BeltY=580); clean-soil y=13 row measured (|ΔR|=27), plan-literal 9-point
   median (|ΔR|=11, belt-contaminated) documented in TC-06.pixels.txt.
4. TC-11 build-warning pin: 15 pre-existing CS8600 warnings in `Sim.cs`
   (unmodified on branch); story files build warning-free.
5. TC-08 back-reload loop: `--qa-phase=Defeat --qa-back` re-applies the pin per
   reload (1023 cycles in 10 s) — harness artifact, criterion (≥2 boots +
   QA-BACK pressed) met.

## Verdict

**PASS — 11/11.** BUG-01 fixed and independently verified; all other cases
re-run clean with identical pins; 422 unit tests green across 3 suites
(81 + 284 + 57); scripted-loop CI gate holds. QA hooks remain in the tree —
step 7 to strip (recommended) or keep per its judgment before commit.
