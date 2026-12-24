# Knowledge: M3a-002-hud-fertility-soil

## 2026-12-24 — M3a-002-hud-fertility-soil — pure HudModel core for all HUD logic
verified-on: 2026-12-24
systems: game/ui, game/view, game/scenes, tests/game
All HUD formatting lives in a zero-Godot-types `HudModel` static class
(`src/Bloomfall.Game/Ui/HudModel.cs`): wallet labels, fertility band resolution,
wave/phase passthrough, Scouting/Tending preview strings, 7-slot belt state,
overlay text, and meter tick geometry (`MeterMarkerXs`). Godot-side classes
(`Hud`, `BandMarkers`, `SoilTintView`, `RotTileView`) are thin projections that
delegate to it, so 81 xunit tests run headlessly without a scene tree (M0-003
pattern). `HudLabels.Format`'s 4-tuple + cached-label pattern is unchanged:
labels update only when the snapshot value changes — never per-frame.

## 2026-12-24 — M3a-002-hud-fertility-soil — Godot Controls do not auto-size from parent (BUG-01)
verified-on: 2026-12-24
systems: game/ui, tests/game
A nested `Control` added to a parent keeps its default `Size = (0,0)` unless sized
explicitly — BUG-01: `Hud.BandMarkers` was never sized, so every band-marker tick
resolved to x=0 and drew as a zero-length segment (invisible). Fix: set
`_meterMarkers.Size = new Vector2(MeterWidth, MeterHeight)` in the Hud ctor, the
same explicit-sizing pattern `_meterFill` already used. Geometry is pinned
headlessly by `HudModel.MeterMarkerXs` (data bands → relative x 72/144/216/288 →
screen x 468/540/612/684 at viewport 1152×648) and verified by GUI pixel checks
(28 px full-height white ticks; Godot floor-rasterizes 1 px strokes at −1 px).

## 2026-12-24 — M3a-002-hud-fertility-soil — fertility band resolution must mirror the sim
verified-on: 2026-12-24
systems: game/ui, game/view, data
The HUD/view band lookup mirrors `Sim.FertilityBands` first-match-wins over
`data/fertility.json` bands (`[0,0.2)×1.0 / [0.2,0.4)×1.25 / [0.4,0.6)×1.5 /
[0.6,0.8)×2.0 / [0.8,1.0]×2.0`) so `starting_fertility: 0.2` reads band 1 ×1.25
and the 1.0 fallthrough reads ×2.0 — never hardcode band tables in C#. Soil tint
uses the same resolution; the visible boundary pins are 0.39→×1.25 vs 0.40→×1.5
(QA measured ΔR=16 at the boundary, ΔR=27 clean-soil vs band-3 tint). Rot decals
key off `data/fertility.json` `corpse_pile.rot_threshold_seconds: 90` via
`RunState.CorpsePiles[].AgeSeconds`.