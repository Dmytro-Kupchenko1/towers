# Brief: VIS-001-sprite-cutout-pass

## Story

All 27 shipped sprite sheets (`res/sprites/enemies/*.png` ×7,
`res/sprites/frames/*_s*.png` ×20) render as gray rectangular photo cards:
corners are already transparent, but each sheet's content is a solid opaque
rectangle (constant per-row opaque count, bbox nearly full cell, zero partial
alpha) because `tools/sprite_cut/cut.py`'s flat-color trim (BG_TOL = 28 vs the
corner pixel) kept the textured painterly JPEG background inside every crop.
The story cuts true alpha silhouettes with a 1–2 px dark outline/rim and a
baked contact shadow, re-anchors content bottom-center in the 96×96 cell, via
a repeatable pipeline; sim core and `data/` untouched.
Full story: `PROGRESS/stories/VIS-001-sprite-cutout-pass/story.md`.

## Acceptance criteria

1. True alpha cutout on all 27 sheets: four corner pixels alpha = 0; opaque
   bbox strictly inside the 96×96 cell; per-row opaque-pixel count varies
   (silhouette, not solid rectangle) — machine pixel probe per sheet.
2. Bottom-center re-anchoring: bbox center-x within ±6 px of cell center (48);
   opaque silhouette bottom edge within 8 px of cell bottom (or a baked shadow
   band occupies rows below it) — consistent with `SpriteQuadOffset (0, 48, 0)`.
3. Outline + baked contact shadow: 1–2 px dark outline/rim (boundary pixels
   darker than mean interior luminance) plus a soft shadow band (alpha > 0,
   low luminance) below the content's bottom edge, inside the cell.
4. Repeatable pipeline: `python3 tools/sprite_cut/cut.py` regenerates all 27
   sheets from `assets/*.jpeg` (python3 + Pillow only); idempotent — two
   consecutive runs byte-identical (sha256 compare). Per-sheet transparent-bg
   regeneration is the fallback only where the cut fails (record in worklog).
5. Headless test in `tests/Bloomfall.Game.Tests`: AC 1–3 for every sheet via
   pure-C# PNG decode (IHDR + IDAT zlib-inflate + defilter; 8-bit RGBA
   non-interlaced); `SpriteCoverageTests` (27-count, 96×96 IHDR pin) stays green.
6. QA evidence: GUI `--sprite-qa` run, screenshot in
   `PROGRESS/shared/VIS-001/evidence/`, no rectangular gray borders on the 7
   seeded enemies or the fed bulb (s2). Manual check (step 6b).
7. `dotnet build BLOOMFALL.sln` + both `dotnet test` suites green.

## GDD excerpts

- BLOOMFALL_GDD.md line 250 (§Art): "**Art:** Painterly, high-contrast. The
  tree and organisms are warm, saturated, almost too-alive; the Ashen is
  desaturated gray-ash with a single accent color (ember orange). Organisms
  visibly *breathe* — idle animation is respiration, not bobbing. UI is grown,
  not drawn: buttons are seed pods, menus are bark panels."

## Architecture constraints

- ARCHITECTURE.md line 228: entities as "billboard sprites or 3D cutouts from
  the `assets/` concept sheets (needs a sprite-sheet cut pass — see §9 open
  questions)." Line 292 (M1): "**sprite-sheet cut pass** … budgeted here, not
  M7". Line 316: "*2.5D art pipeline:* concept JPEGs are not sprites. Need a
  cut/rig pass". Line 325 (§9 open question 2): "Art pipeline: billboard
  sprites vs. 3D cutouts vs. hand-drawn 2D-over-3D planes. Concept sheets exist
  (`assets/`); production sheets don't." — this story closes it for the 27
  shipped sprites via the billboard route.
- View contract (unchanged by this story): `Sprite3D { Billboard = FixedY,
  PixelSize = ViewMath.SpriteCellPx / texture width (= 1 at 96 px), Position =
  ViewMath.SpriteQuadOffset = (0, 48, 0) }` — cell bottom edge on the ground
  plane; `SpriteTextures.Get(kind, id, stage)` resolves
  `res://res/sprites/{frames/<id>_s<stage>|enemies/<id>}.png` via
  `SpriteRegistry`, null-guarded with placeholder fallback.
- Hard boundaries: `src/Bloomfall.Sim` untouched (net8.0, zero Godot); `data/`
  untouched; `.import` files stay as-is.

## Consistency notes

None — CONSISTENCY_AUDIT.md has no sprite/view entries.

## Knowledge

- `PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md` — D3 pin:
  Sprite3D FixedY billboard, `PixelSize = SpriteCellPx = 96`, child offset
  `SpriteQuadOffset (0,48,0)` bottom-center anchor (no `QuadOffset` property in
  4.8); guarded `SpriteTextures.Get`.
- `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` — ground is extruded
  boxes (top face y = 0), directional shadows + SSAO; sprites sit on the y = 0
  plane, so the baked contact shadow must read against real ground shading.
- `PROGRESS/knowledge/2026-12-m1-004-wave-one-playable-loop.md` — cell
  convention 96×96, 4 px pad, bottom-center anchor; cut pipeline is
  `tools/sprite_cut/cut.py` (python3 + Pillow only, committed REGIONS table on
  the 2688×1512 concept sheets); stems shared with `OrganismView.SpriteKey`.

## Touchpoints

- `tools/sprite_cut/cut.py` — sheet generator; crop → trim → normalize to
  96×96 cell; REGIONS table maps 27 sprites to boxes on three `assets/*.jpeg`
  concept sheets; prints sha256 per output (determinism pin).
- `src/Bloomfall.Game/res/sprites/enemies/*.png` (7: ash_moth, burrower,
  cinderling, corruptor, husk, soloist, spore_thief) — regenerated outputs.
- `src/Bloomfall.Game/res/sprites/frames/*_s*.png` (20: bulb/stalk/maw/bloom/
  spire × s0–s3) — regenerated outputs.
- `tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs` — existing 27-count /
  96×96 IHDR pin; new cutout-integrity test sits beside it.
- `src/Bloomfall.Game/Scenes/Boot.cs` — `--sprite-qa` hook (read-only ref):
  seeds 7 enemies at vents (12,0)/(23,8), plants bulb at (11,8), feeds twice
  (fertility.json 10+10 → s2), LeakDamage 0.
- `PROGRESS/shared/VIS-001/evidence/` — QA screenshot.

## Verification commands

```
python3 tools/sprite_cut/cut.py            # regenerate; run twice, compare sha256s
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
# step 6b (GUI, after SyncData + build + editor restart; M3a-007 pattern):
dotnet run --project tools/SyncData
/Applications/Godot_mono.app/Contents/MacOS/Godot --path src/Bloomfall.Game -- --sprite-qa
# pinned log lines to grep in the run log: "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2"
# and "Bloomfall sprite QA — plant (11,8) ok=True"; screenshot via screencapture (window-bounds
# via System Events, NOT JXA CGWindowList — fails on this host), then PIL probes.
```