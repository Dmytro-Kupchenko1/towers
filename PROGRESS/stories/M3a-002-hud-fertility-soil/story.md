---
story-key: M3a-002-hud-fertility-soil
state: in test
lane: full
depends-on: [M3a-001-playable-loop-input, M2-002-sickle-feeding-growth]
branch: sdlc/M3a-002-hud-fertility-soil
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/19
---

# User Story: Complete HUD + fertility soil rendering — the readable game face

## Story

As a player, I want a HUD that shows the economy and the fertility gamble (Sap wallet,
Compost, giant Fertility meter, Sap Level, wave preview/scouting, tool belt with
cooldowns) plus Victory/Defeat overlays and fertility-driven soil tint, so the core
tension loop is *visible* and runs have endings.

## Context

- Audit findings D1/D7: current HUD (`Ui/Hud.cs`) is four text labels — Sap Level /
  Wave / Tick / Phase. No Sap wallet, no Compost, no Fertility meter, no tool belt, no
  wave preview. `FertilityMeter` + `data/fertility.json` exist in sim but are never
  rendered; ARCH §4.1 "soil is the star visual" and §15 readability pillar unmet.
- Sim side ready: `SapWallet`, `CompostWallet`, `FertilityMeter`, `WavePreview`
  (`Sim.PreviewNextWave`), `ToolCatalog` cooldowns, `RunPhase.Victory/Defeat`
  transitions (Sim.cs steps 5b/6) — all tested.
- ARCHITECTURE §4.3 (HUD contents), §4.1 (soil tint + rot decals); GDD §7.1, §15.
- Partially pulls M7-002 (menus + complete HUD) forward; M7-002 keeps the menu/grove
  shell, this story owns the in-run HUD.

## Acceptance criteria (draft — refined in step 1)

- [ ] HUD shows: Sap (wallet), Compost, Sap Level, **giant Fertility meter** with band
      markers (×1.0/×1.25/×1.5/×2.0), Wave + phase, scouting/wave preview when legal
      (composition, vents), tool belt (7 slots + cooldown state from M3a-001 selection).
- [ ] Soil tint: full-map tint driven by Fertility band (GridRenderer or a tint layer);
      rot tiles get a distinct decal (RotTileView already exists — wire visibility).
- [ ] Victory overlay: wave-12 completion (or Sap Level > 0 at end) shows a victory
      screen; Defeat overlay on Sap Level 0. Both are read-only projections of
      `RunPhase` with a "back to boot/menu" action (minimal).
- [ ] Label/texture updates only on value change (no per-frame allocation — keep the
      existing Hud caching pattern).
- [ ] Pure formatting logic stays headless-testable (extend `HudLabels` pattern or add
      a pure `HudModel` core); Godot nodes are thin projections.
- [ ] Tests: band→tint mapping; preview content matches `data/waves/heartwood.json`;
      Victory/Defeat overlays trigger on the right phases.

## Constraints / notes

- Fertility meter is a rendering *requirement*, not polish (ARCH §9).
- No audio in this story (M7-003 owns AudioDirector).
- DreamModal stays as-is; Dream B feral-cap chip is M5 scope.