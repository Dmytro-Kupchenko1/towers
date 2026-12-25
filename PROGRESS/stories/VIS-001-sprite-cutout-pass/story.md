---
story-key: VIS-001-sprite-cutout-pass
state: in test
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (res/sprites/** asset pipeline + a cut tool + tests/Bloomfall.Game.Tests assertions). Q2–Q5 yes (no sim-rule/GDD changes; sim core untouched — sprites are view assets consumed by SpriteTextures/SpriteRegistry)."
branch: sdlc/VIS-001-sprite-cutout-pass
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/25
---

# User Story: Sprite cutout pass — entities stop being pasted cards

As a player, I want every enemy and organism sprite to be a clean alpha cutout
with an outline and a baked contact shadow, so creatures read as standing on
the soil instead of gray photo cards stuck onto it.

## Context

- 2026-12-25 visual audit (GUI screenshot via `--sprite-qa`): all sheets in
  `res/sprites/enemies/*.png` (7) and `res/sprites/frames/*_s*.png` (5 frames ×
  4 stages = 20) are raw 96×96 generated images with **opaque gray/dark
  backgrounds**, not cutouts. On screen every entity renders as a rectangular
  card (visible gray border around Cinderling et al.).
- M1-004's "sprite-sheet cut pass" and M3a-005's "coverage" are done and
  shipped these images as-is; ARCHITECTURE §9 open question 2 ("concept sheets
  exist; production sheets don't") was never actually closed.
- Consumers: `View/SpriteTextures.cs` + `View/SpriteRegistry.cs` resolve
  `{kind}/{id}/s{stage}`; `EnemyViewNode`/`OrganismViewNode` (ViewSyncNode.cs)
  render `Sprite3D` Y-billboard, `PixelSize = SpriteCellPx / texture width`,
  cell lifted by `ViewMath.SpriteQuadOffset` (bottom edge on ground).
- Style target: GDD §Art "painterly, high-contrast"; the existing sheets are
  already painterly — the pipeline problem is cutout, not authorship.

## Acceptance criteria (draft — refined in step 1)

- [ ] Every sheet (7 enemy + 20 frame-stage) has a transparent background:
      corner pixels alpha = 0, silhouette intact, content trimmed and
      re-anchored bottom-center inside the 96×96 cell (consistent with
      `SpriteQuadOffset` anchoring).
- [ ] 1–2px dark outline (or rim light) around each silhouette + a baked soft
      contact shadow under the content's bottom edge, inside the cell.
- [ ] The cut is a **repeatable pipeline**, not hand-editing: a tool under
      `tools/` (or a documented deterministic script) that takes a sheet and
      emits the cutout (edge flood-fill with adaptive tolerance is acceptable);
      re-running on unchanged input is idempotent.
- [ ] Headless test in `tests/Bloomfall.Game.Tests` (or a pure asset-integrity
      test): for every shipped sheet, assert corner alpha = 0 and a non-empty
      opaque bbox inside the cell; assert outline+shadow presence via a pixel
      probe (e.g. dark ring pixels adjacent to silhouette).
- [ ] QA evidence: `--sprite-qa` GUI screenshot in `PROGRESS/shared/VIS-001/evidence/`
      shows no rectangular borders on any of the 7 seeded enemies or the fed bulb.
- [ ] `dotnet build BLOOMFALL.sln` + both test suites green.

## Constraints / notes

- Sim core untouched; `data/` untouched — sprites are view assets.
- Keep the 96×96 cell and the `PixelSize = cell / texture width` math unchanged
  (ViewSyncNode.cs D3 pin); only the sheet contents change.
- Do not re-author the art: cut/outline/shadow the existing painterly sheets.
  Regeneration with a transparent background is an acceptable fallback per sheet
  only if the cut tool cannot recover the silhouette (record per-sheet choice
  in the story worklog).
- Import settings (`.import` files) may stay as-is; no mipmap changes required.