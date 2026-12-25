---
story-key: VIS-001-sprite-cutout-pass
step: 1
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/story.md
subject-revision: 0f50201 + 944578fe
produced-at: 2026-12-25 15:27
---

# Story Plan: VIS-001-sprite-cutout-pass

## Restated story

As a player, I want every enemy and organism sprite to be a clean alpha cutout
with an outline and a baked contact shadow, so creatures read as standing on
the soil instead of gray photo cards pasted onto it.

**Verified current state (2026-12-25 audit of the shipped sheets):** all 27
sheets (`res/sprites/enemies/*.png` ×7, `res/sprites/frames/*_s*.png` ×20) are
96×96 RGBA PNGs whose four corners are *already* transparent (alpha 0), but
each sheet's content is a **solid rectangular card**: the opaque bbox nearly
fills the cell (e.g. cinderling bbox (5,4,90,92)), the per-row opaque pixel
count is constant across every row (e.g. 85 px on all rows), and there is zero
partial alpha (no anti-aliased silhouette at all). The gray painterly JPEG
background inside each crop rectangle survived `trim_background` in
`tools/sprite_cut/cut.py` (BG_TOL = 28 against the corner pixel color; the
concept-sheet backgrounds carry vignette/gradient/noise, so nothing inside the
rectangle was trimmed). That is the "pasted card" the player sees. The fix is
cutout + outline + baked shadow + bottom-center re-anchor inside the existing
96×96 cell — not re-authorship.

## Acceptance criteria

1. **True alpha cutout on all 27 sheets** (7 enemies + 20 frame-stage): every
   sheet's four corner pixels have alpha = 0; the opaque bounding box lies
   strictly inside the 96×96 cell (not full-bleed); and the opaque region is a
   silhouette, not a solid rectangle — the per-row opaque-pixel count varies
   (topmost opaque row narrower than the widest row). Machine-checkable pixel
   probe per sheet.
2. **Bottom-center re-anchoring inside the cell:** each sheet's content bbox is
   horizontally centered (bbox center-x within ±6 px of cell center x = 48) and
   bottom-anchored (opaque silhouette bottom edge within 8 px of the cell
   bottom, or a baked shadow band occupies the rows below it) — consistent with
   `ViewMath.SpriteQuadOffset = (0, 48, 0)` lifting the cell so its bottom edge
   sits on the ground plane. Current sheets are *center*-anchored by
   `cut.py normalize()`; this AC changes that.
3. **Outline + baked contact shadow:** each silhouette carries a 1–2 px dark
   outline (or rim light) — machine probe: pixels adjacent to the silhouette
   boundary are darker (lower luminance) than the silhouette's mean interior
   luminance — plus a soft baked contact shadow below the content's bottom
   edge (pixels with alpha > 0 and low luminance in the band under the
   silhouette), all inside the 96×96 cell.
4. **Repeatable pipeline, not hand-editing:** `python3 tools/sprite_cut/cut.py`
   (python3 + Pillow only — the repo's established convention, no ImageMagick)
   regenerates all 27 sheets from the `assets/*.jpeg` concept sheets with
   cutout + outline + shadow + bottom-center anchoring. Idempotent: two
   consecutive runs produce byte-identical outputs (the tool already prints
   sha256 per output; the idempotency check compares them). Per-sheet
   regeneration from a transparent-background render is the sanctioned fallback
   only where the cut cannot recover the silhouette (record per-sheet choice in
   the story worklog).
5. **Headless asset-integrity test** in `tests/Bloomfall.Game.Tests`: for every
   shipped sheet, assert AC 1–3 (corner alpha = 0, non-empty opaque bbox inside
   the cell, silhouette-not-card probe, outline + shadow pixel probes). Pure
   C# PNG decode (IHDR parse + IDAT zlib-inflate via `DeflateStream` +
   scanline defilter — all sheets are 8-bit RGBA non-interlaced; no PIL/Godot
   in xunit, matching the existing IHDR-pin convention in
   `SpriteCoverageTests`). Existing `SpriteCoverageTests` pins (27 files,
   96×96) must stay green.
6. **QA evidence:** GUI run with `--sprite-qa` (SyncData → `dotnet build` →
   restart Godot editor per the stale-assembly checklist) with a screenshot
   stored in `PROGRESS/shared/VIS-001/evidence/` showing **no rectangular gray
   borders** on any of the 7 seeded enemies (cinderling, husk, ash_moth,
   burrower, corruptor, spore_thief, soloist) or the fed bulb (s2). Manual
   check, step 6b.
7. **Build + tests green:** `dotnet build BLOOMFALL.sln`,
   `dotnet test tests/Bloomfall.Sim.Tests`,
   `dotnet test tests/Bloomfall.Game.Tests` all pass.

## Scope

**In:**
- `tools/sprite_cut/cut.py` — extend/replace the trim+normalize stage with an
  edge-flood-fill cutout (adaptive tolerance), 1–2 px dark outline/rim, baked
  soft contact shadow, bottom-center anchoring in the 96×96 cell.
- `src/Bloomfall.Game/res/sprites/enemies/*.png` (7) and
  `src/Bloomfall.Game/res/sprites/frames/*_s*.png` (20) — regenerated contents.
- `tests/Bloomfall.Game.Tests` — new cutout-integrity test (AC 5); keep
  `SpriteCoverageTests` green.
- `PROGRESS/shared/VIS-001/evidence/` — QA screenshot.

**Out:**
- `src/Bloomfall.Sim` (untouched — sprites are view assets; sim diff must stay
  empty), `data/` (untouched).
- View code: `SpriteTextures.cs`, `SpriteRegistry.cs`, `ViewSyncNode.cs`,
  `ViewMath.cs` — the `PixelSize = SpriteCellPx / texture width` and
  `SpriteQuadOffset` math is unchanged (D3 pin); only sheet contents change.
- `.import` files (stay as-is, no mipmap changes).
- Re-authoring the painterly art; corpse-pile/projectile sprites (no sheets
  exist for those); `siege_bellow` (pinned no-sprite exception, no concept art).

## Touchpoints

- `tools/sprite_cut/cut.py` — the sheet generator (Pillow; REGIONS table maps
  each sprite to a crop box on `assets/Organism_Frames.jpeg`,
  `assets/The_Ashen_Basic_Roster.jpeg`, `assets/Soloist_Combat_Phases.jpeg`).
- `src/Bloomfall.Game/res/sprites/enemies/*.png` (7), `…/frames/*_s*.png` (20) — output.
- `tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs` (+ new cutout test file) — asset integrity.
- `src/Bloomfall.Game/Scenes/Boot.cs` — `--sprite-qa` hook (read-only reference:
  seeds 7 enemies at vents (12,0)/(23,8), plants bulb at (11,8), feeds to s2).
- `PROGRESS/shared/VIS-001/evidence/` — QA screenshot.

## Dependencies & constraints

- `depends-on: []` — no story dependencies.
- GDD §Art (BLOOMFALL_GDD.md line 250): "Painterly, high-contrast. … the Ashen
  is desaturated gray-ash with a single accent color (ember orange)." The
  existing sheets are already painterly; the dark outline must read against
  both warm organisms and gray-ash enemies.
- ARCHITECTURE §9 open question 2 (line 325): "Art pipeline: … Concept sheets
  exist (`assets/`); production sheets don't." This story closes it for the
  27 shipped sprites (billboard-sprite route, M1 budget line 292).
- Determinism/boundaries: no Godot API changes; `Bloomfall.Sim` untouched;
  numbers live in `data/` (untouched — no game numbers change).
- 96×96 cell + `PixelSize = SpriteCellPx / texture width` (= 1 at 96 px) +
  `SpriteQuadOffset = (0, 48, 0)` bottom-edge anchoring unchanged (M3a-003-25d
  D3 pin).
- Tool convention: python3 + Pillow only (cut.py header: "no ImageMagick on
  this machine"); deterministic byte-identical outputs.

## Risks & open questions

1. **Silhouette recovery is the hard part.** The backgrounds are textured
   painterly JPEGs (vignette/gradient), which is exactly what defeated the old
   flat-color trim (BG_TOL = 28). Edge flood-fill with adaptive tolerance may
   leak into dark-gray Ashen enemies (husk, soloist, ash_moth are gray-ash on
   gray-ish backgrounds). Fallback per story: regenerate a sheet with a
   transparent background where the cut fails; record per-sheet choice in the
   worklog.
2. **Outline contrast on gray-ash enemies.** A dark outline on already-dark
   gray sprites can vanish; a rim light may be needed for the Ashen. Decide per
   sheet family; the AC allows outline *or* rim light.
3. **Full-bleed sheets.** bloom_s2/s3, bulb_s2/s3, maw_s3, spire_s3 currently
   have bboxes touching the cell edges (x1 = 92) — the cutout must not clip
   limbs/roots; verify per sheet after the cut.
4. **Shadow + bottom-anchor interaction.** The baked shadow occupies rows below
   the silhouette; it must fit inside the cell (no clipping) and the AC 2 probe
   must tolerate it. Exact tolerances are pinned in the step 3 impl plan.
5. **Pillow version drift.** Idempotency is checked as run-to-run byte identity
   (sha256), not against committed hashes; a Pillow upgrade could shift output
   — acceptable, the tool's own double-run check is the pin.
6. **Test decode scope.** The minimal pure-C# PNG decoder only needs 8-bit
   RGBA non-interlaced (all 27 sheets); if a regenerated sheet changes color
   type, the test must fail loudly, not silently.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Game.Tests` (xunit; pure file-based asset
  integrity, no Godot Node2D — same pattern as `SpriteCoverageTests`).
- **New test file** (e.g. `SpriteCutoutTests.cs`): walk the same 27 paths via
  `SpriteRegistry` + the `DiskPathFor` convention; decode each PNG's alpha in
  pure C# (IHDR width/height + color-type check, IDAT zlib-inflate via
  `System.IO.Compression.DeflateStream`, scanline defilter for the 5 filter
  types); assert per sheet: corner alpha = 0 (AC 1), bbox strictly inside cell
  + row-count variation (AC 1), center-x/bottom anchoring (AC 2), boundary-dark
  outline probe + under-silhouette shadow-band probe (AC 3).
- **Keep green:** `SpriteCoverageTests` (27-count, 96×96 IHDR pin),
  `SpriteRegistryTests`, `SpriteQaHookTests`, `ViewNodeBindingTests`.
- **Pipeline check (manual/step 5):** `python3 tools/sprite_cut/cut.py` twice →
  identical sha256s; `dotnet build BLOOMFALL.sln`; both `dotnet test` suites.
- **Step 6b:** GUI `--sprite-qa` screenshot evidence per AC 6.