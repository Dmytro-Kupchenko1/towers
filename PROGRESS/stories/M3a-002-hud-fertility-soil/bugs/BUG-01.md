# BUG-01: Fertility meter band markers render invisibly (BandMarkers never sized)

- Severity: MAJOR
- Test case: TC-02 (AC 1 — "giant meter showing Fertility.Value with band
  markers from `data/fertility.json` `fertility_bands`")
- Repro: branch `sdlc/M3a-002-hud-fertility-soil` @ b38f8b2 (+ uncommitted story
  changes + QA hooks). Stale-assembly checklist done (SyncData →
  `dotnet build BLOOMFALL.sln`). Seed 1234. GUI run:
  `cd src/Bloomfall.Game && LC_ALL=en_US.UTF-8 /Applications/Godot_mono.app/Contents/MacOS/Godot . -- --qa-screenshot=<evidence>/TC-02.meter.png`
  (frame-30 capture, viewport 1152×648). PIL scan of the meter band.
- Expected (mechanical, test-plan TC-02): white band-marker tick pixels
  (R,G,B ≥ 230) at screen x ∈ {468, 540, 612, 684} (= 396 + boundary×360 for
  boundaries 0.2/0.4/0.6/0.8), y ∈ [12,40].
- Actual: ZERO near-white pixels (≥200 threshold) anywhere in the meter band
  (scanned x 380–780, y 8–48). The meter fill and the fertility readout label
  render correctly — fill pixel (432,26) = (75,106,48) green-dominant (0.2 →
  72 px fill), unfilled region (700,26) = (70,58,35) shows the scene. Only the
  band markers are missing.
- Root cause (src/Bloomfall.Game/Ui/Hud.cs): the nested `BandMarkers : Control`
  instance (`_meterMarkers`) is added to `_meterRoot` but its `Size` is never
  set — Godot Controls do not auto-size from their parent, so it keeps the
  default `Size = (0, 0)`. In `BandMarkers._Draw`, `float width = Size.X;` is 0,
  so every boundary tick resolves to relative x = 0
  (`(bands[i].Max / scale) * 0`), and `DrawLine((x, 0), (x, Size.Y=0), …)` is a
  zero-length segment — nothing visible is drawn. The sibling `_meterFill`
  renders because its `Size` is set explicitly in the Hud ctor; `_meterMarkers`
  has no such sizing.
- Fix direction (step 5): size the marker layer to the meter, e.g.
  `_meterMarkers.Size = new Vector2(MeterWidth, MeterHeight);` in the Hud ctor
  (or set anchors/layout so it fills `_meterRoot`), and re-verify the TC-02
  pixel criterion.
- Evidence: PROGRESS/shared/M3a-002-hud-fertility-soil/evidence/TC-02.meter.png,
  TC-02.log, TC-02.pixels.txt.

---

## Status: FIXED (step 5 re-dispatch loop 1, 2026-12-24)

- Fix applied: `Hud` ctor sets `_meterMarkers.Size = new Vector2(MeterWidth,
  MeterHeight)`; tick geometry extracted to the pure seam
  `HudModel.MeterMarkerXs` and pinned by `tests/Bloomfall.Game.Tests/
  BandMarkerTests.cs` (2 facts; Game.Tests 81/81). RED (CS0117 ×5) → GREEN
  observed; full verify block green (build 0 errors, Sim 284/284, Tool 57/57,
  SyncData, headless boot clean, scripted-loop "wave 2 active").
- TC-02 pixel criterion re-verified in the GUI: all 4 boundary ticks render as
  full-height white lines (112 px; rasterized columns 467/539/611/683 =
  Godot's floor rasterization at geometric x 468/540/612/684). Evidence:
  PROGRESS/shared/M3a-002-hud-fertility-soil/evidence/BUG-01-fix.TC-02.meter.png
  + BUG-01-fix.TC-02.pixels.txt.
- Remaining: step 6b formal TC-02 re-run to close the QA loop.