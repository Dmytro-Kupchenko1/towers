---
story-key: VIS-006-heartwood-tree-presence
state: todo
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (View/GridRenderer.cs or a new WorldbarkView + res/sprites/worldbark asset + Ui/HudModel or ViewMath pure helper + tests/Bloomfall.Game.Tests). Q2–Q5 yes (no sim-rule/GDD changes; Sap Level stays a read-only projection; AssetImportGuard pins updated for the new texture)."
branch: —
pr: —
---

# User Story: The Heartwood reads as a living tree

As a player, I want the Heartwood I am defending to read as a living tree — the tallest,
warmest object on the map, breathing, and showing its Sap Level — instead of one more green
square in the root-node ring.

## Context

- `data/maps/heartwood.json` pins Heartwood at tile (12,8) with `sap_level: 100`; it is the run's
  defense object (GDD Appendix B). The view renders it as a 0.9-scale green marker box
  (`GridRenderer` albedo table, VISUAL_UX_BIBLE §3: Heartwood ≈ #4DB842) sitting among eight
  identical-looking root-node markers — baseline capture
  `PROGRESS/shared/WAVE1-SLICE/baseline/wave1-combat-t4.png`: the tree is indistinguishable
  from the planting ring.
- Concept source exists: `assets/The_Worldbark.jpeg` + `art_prompts/05_worldbark.md`; the cut
  pipeline is `tools/sprite_cut/cut.py` (VISUAL_UX_BIBLE §7: 96 px cells, alpha cutout, dark
  outline, baked contact shadow, bottom-center anchor).
- GDD §12 / VISUAL_UX_BIBLE §3: organisms visibly **breathe**; §5 pins the combat-gated
  breathing idle (`Boot._animTime`, phase-offset sine, never in unison).
- Readability budget: 39×25 px diamond at the golden fit (BIBLE §1) — the tree must dominate
  root nodes at that scale, not just exist.

## Acceptance criteria (draft — refined in step 1)

- [ ] Worldbark sprite cut from `assets/The_Worldbark.jpeg` via `tools/sprite_cut/cut.py` into
      `res/sprites/worldbark/` (heartwood idle + a damaged/wilt variant if the sheet yields one);
      `.import` pins per BIBLE §7; `AssetImportGuardTests` extended for the new folder.
- [ ] Heartwood renders as a Y-billboard tree sprite anchored bottom-center at tile (12,8),
      scaled to read as the map's tallest object at the golden fit (record the scale in the
      worklog; squint test: tree unmistakable at 39×25 diamond).
- [ ] Breathing idle per BIBLE §5 (combat-gated anim clock, phase-offset sine); Tending freezes it.
- [ ] Sap-Level legibility on the tree: pure projection helper (view-side, zero Godot) maps
      `State.Heartwood.SapLevel` to a visual state (e.g. sprite variant or wilt/tint factor in
      bands); leaks flash the tree (coordinate with M3a-008 leak feedback — one mechanism, both stories consume it).
- [ ] The green marker box under the tree stays or is replaced — record the choice; z-layer pins
      (ground 0 / markers +1 / tint +2 / rot +3) unchanged.
- [ ] No steady-state per-frame allocation (`ViewPool` contract).
- [ ] Golden evidence 1152×648, wave-combat state, in `PROGRESS/shared/VIS-006/evidence/`:
      tree dominant over the root ring; sap-level state visible at two Sap Levels.
- [ ] `dotnet build BLOOMFALL.sln` + all three test suites green; headless smoke gate green.

## Constraints / notes

- Sim core and `RunState` untouched — `SapLevel` is read-only projection input.
- Palette coordinates with VIS-003's warm Eternal-Summer pin (tree warm/saturated vs soil);
  step 6c visual-critic grades the match.
- If VIS-002 lands first, the tree sits on textured ground — contrast pin against the new
  ground albedos, not the old flat ones.