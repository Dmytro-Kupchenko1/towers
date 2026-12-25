---
story-key: VIS-005-hud-bark-theme
state: todo
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (Ui/Hud.cs, Scenes/DreamModal.cs + theme assets + font). Q2–Q5 yes (no sim-rule/GDD changes; HUD stays a snapshot-diff projection over RunState via HudModel)."
branch: —
pr: —
---

# User Story: HUD grown, not drawn — bark panels, seed-pod buttons, display font

As a player, I want the HUD and menus themed as grown wood (bark panels,
seed-pod buttons, a display font, a framed fertility meter), so the interface
matches the GDD's "UI is grown, not drawn" art direction instead of default
Godot chrome.

## Context

- 2026-12-25 visual audit: `Ui/Hud.cs` is programmer art — default-font `Label`s
  floating on nothing, gray `Panel` belt slots, plain `ColorRect` fertility
  meter, default `Button` on the Victory/Defeat overlay; `Scenes/DreamModal.cs`
  same.
- GDD §Art: "UI is grown, not drawn: buttons are seed pods, menus are bark
  panels." ARCHITECTURE §4 names the source: "UI kit from
  `art_prompts/17_ui_kit.md` — seed-pod buttons, bark panels."
- M7-002-menus-hud-complete owns HUD **completeness** (rack, feral chips, mood,
  preview) and explicitly allows placeholder art there; this story owns the
  **theme** so M7-002 lands on a themed kit instead of re-opening art.
- Preserve M3a-002 AC 8: snapshot-diff refresh (`HudModel.HudSnapshot` +
  `NeedsUpdate`) — restyling must not introduce per-frame re-text.

## Acceptance criteria (draft — refined in step 1)

- [ ] Theme assets committed under `res/ui/`: bark 9-patch panels, seed-pod
      button (normal/pressed/hover/selected states as a sprite or StyleBox),
      meter frame; display font file committed and loaded (no system-font
      dependency for headings).
- [ ] `Hud.cs` restyled: wallet/wave/tick/phase labels sit on a bark panel;
      fertility meter gets the bark frame + band-colored fill + data-driven
      band markers (marker logic stays `HudModel.MeterMarkerXs`); belt slots
      become seed-pod buttons with the existing cooldown/selection states;
      Victory/Defeat overlay panel becomes bark.
- [ ] `DreamModal` restyled with the same kit.
- [ ] Snapshot-diff refresh preserved: no per-frame string allocation or
      rebuild on unchanged snapshots (existing AC 8 tests/conventions stay green).
- [ ] QA evidence: themed HUD screenshot in `PROGRESS/shared/VIS-005/evidence/`
      (combat phase + tending phase + overlay).
- [ ] `dotnet build BLOOMFALL.sln` + both test suites green.

## Constraints / notes

- Sim core and `HudModel` pure projections untouched — theme is Godot-side
  (StyleBox/Texture/font), projections stay pure.
- Layout constants remain view-only presentation (Q5 ruling: GDD pins no HUD
  geometry); keep the 1152×648 default-window fit.
- Coordinate with M7-002: if M7-002 lands first, this story themes its kit
  instead of replacing controls; if VIS-005 lands first, M7-002 reuses the kit.
- Font licensing: ship an open/outlined-compatible font or original art font;
  record provenance in the worklog.