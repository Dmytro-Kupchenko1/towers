---
story-key: VIS-001-sprite-cutout-pass
step: 3
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/story.md + PROGRESS/stories/VIS-001-sprite-cutout-pass/story-plan.md + PROGRESS/stories/VIS-001-sprite-cutout-pass/story-evaluation.md
subject-revision: 0f50201 + 944578fe + 84ebaeb4 + 174ddac2
produced-at: 2026-12-25 15:49
---

# Implementation Plan: VIS-001-sprite-cutout-pass

## Criterion → test map

| AC | Test / check | Where |
|----|--------------|-------|
| AC 1 (true alpha cutout, all 27) | `SpriteCutoutTests.All27Sheets_CornersTransparent_And_Silhouette_NotCard` + `All27Sheets_PngRgba8_NonInterlaced` (format pin) | `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` (new) |
| AC 2 (bottom-center anchoring) | `SpriteCutoutTests.All27Sheets_Anchored_BottomCenter` | same file |
| AC 3 (outline + baked contact shadow) | `SpriteCutoutTests.All27Sheets_DarkOutline_BoundaryDarkerThanInterior` + `All27Sheets_BakedContactShadow_BelowBottom` | same file |
| AC 4 (repeatable, idempotent pipeline) | not a unit test — cycle 3 check: `python3 tools/sprite_cut/cut.py` twice, sha256 lists compared byte-identical (the tool already prints sha256 per output) | `tools/sprite_cut/cut.py` |
| AC 5 (headless test, pure-C# decode) | the `SpriteCutoutTests` file itself (IHDR + `DeflateStream` inflate + defilter, no PIL in xunit); `SpriteCoverageTests` (27-count, 96×96 IHDR pin) stays green unchanged | `tests/Bloomfall.Game.Tests/` |
| AC 6 (QA evidence) | manual, step 6b — GUI `--sprite-qa` screenshot in `PROGRESS/shared/VIS-001/evidence/`; out of scope for step-5 cycles | — |
| AC 7 (build + both suites green) | cycle 3 verification commands | — |

Verified current state (2026-12-25 probe, Pillow 11.3.0): all sampled sheets are
solid opaque cards — cinderling bbox (5,4,89,91) with a *constant* 85 opaque px
on all 88 opaque rows; bulb_s0 constant 82; bloom_s3 constant 88, bbox (4,20,91,74)
(bottom row 74 — fails AC 2's bottom-anchor today). Corners are already alpha 0.
So AC 1 (row-count variation) and AC 2 (bloom_s3 bottom) are genuinely red before
any implementation; AC 3 (no outline ring, no shadow band anywhere) is red for all
27.

## TDD cycles

3 cycles → solo implementer (`sdlc-implementer`, full lane ≤3 cycles) is feasible.
Suite stays green between cycles: cycle 1 ends with all new AC 1/2 tests green and
the existing suites untouched; cycle 2 adds the AC 3 tests (red) then greens them.

### Cycle 1: Cutout + bottom-center anchoring (AC 1–2, red → green)

- **Failing test:** new file `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs`.
  - Helper `PngRgba.Decode(string diskPath) -> (int W, int H, byte[] Rgba)`, pure C#:
    - PNG signature check (89 50 4E 47 0D 0A 1A 0A); IHDR big-endian uint32 width/
      height at bytes 16/20 (same convention as `SpriteCoverageTests.PngSize`).
    - Fail loudly (Risk 6): bit depth (byte 24) must be 8, color type (byte 25)
      must be 6 (RGBA), interlace (byte 28) must be 0 — otherwise throw with the
      filename.
    - Chunk walk (4-byte length + type + data); concatenate all IDAT; inflate via
      `System.IO.Compression.DeflateStream` into `H * (1 + W*4)` bytes.
    - Scanline defilter, bpp = 4, all 5 filter types (0 None, 1 Sub, 2 Up,
      3 Average, 4 Paeth) → flat RGBA array. (CRC checks skipped — not needed.)
  - Walk: the same 27 paths as `SpriteCoverageTests` — 7 enemies via
    `SpriteRegistry.PathFor("enemy", id, 0)` from `data/enemies.json` minus the
    pinned `siege_bellow` exception, and 5 frames × s0–s3 via
    `SpriteRegistry.PathFor("frame", frame, stage)`; `DiskPathFor` maps
    `res://` → `<repo>/src/Bloomfall.Game/...`. Reuse the file-walk pattern, not
    duplicated path logic.
  - Test `All27Sheets_CornersTransparent_And_Silhouette_NotCard` per sheet:
    - four corner pixels alpha == 0 exactly;
    - opaque := alpha ≥ 128; opaque bbox **strictly inside** the cell:
      min_x ≥ 1, min_y ≥ 1, max_x ≤ 94, max_y ≤ 94. Geometry pin that keeps this
      probe green in cycle 2's all-green state: content bottom row is pinned to
      **90** with `thumbnail((88, 88))`, so full-height (portrait-crop) sheets
      (h = 88) occupy rows 3..90 (y0 = 90 − 88 + 1 = 3); cycle 2's 2 px outline
      ring then spans rows 1..92 → min_y = 1 ≥ 1 and max_y = 92 ≤ 94.
    - silhouette-not-card: ≥ 2 distinct per-row opaque-pixel counts across opaque
      rows, and the topmost opaque row's count < the widest row's count.
  - Test `All27Sheets_PngRgba8_NonInterlaced`: decode succeeds for all 27
    (decoder's own asserts); pins the decode scope — green from the start.
  - Test `All27Sheets_Anchored_BottomCenter` per sheet:
    - bbox center-x = (min_x + max_x) / 2 within ±6 px of 48 (i.e. 42–54) —
      unchanged by the bottom-row pin (`x0 = (96 − w) // 2`);
    - opaque bottom row (max y with alpha ≥ 128) ≥ 88 — silhouette bottom within
      8 px of the cell bottom. Pinned geometry: cycle 1 yields opaque bottom
      90; cycle 2's outline ring extends it to 92 — both satisfy ≥ 88. The baked
      shadow (alpha peak ~110 < 128 threshold) is excluded from the opaque bbox
      by design, so the AC 2 probe tolerates it without a special case
      (evaluator note / Risk 4).
  - **Red now:** constant per-row counts (cinderling 85 everywhere) and
    bloom_s3 bottom row 74 < 88.
- **Minimal implementation:** rewrite the trim+normalize stage of
  `tools/sprite_cut/cut.py` (python3 + Pillow only; keep `SHEETS`, `REGIONS`,
  `CELL = 96`, `PAD = 4`, sorted-REGIONS iteration, and the sha256 printout):
  - Replace `trim_background` (flat BG_TOL=28 vs corner pixel — defeated by the
    textured painterly JPEG backgrounds) with `cutout(region)`:
    - bg estimate = mean color of the four 3×3 corner patches of the crop;
    - adaptive tolerance (deterministic, computed from pixels):
      `tol = clamp(24 + 2 * stddev(border-ring luminance), 28, 80)` Euclidean
      RGB distance;
    - edge flood-fill: seed a BFS queue (fixed order: top row L→R, bottom row
      L→R, left col T→B, right col T→B, deduped) with every border pixel within
      `tol` of the bg estimate; flood 4-connected; reached pixels → alpha 0,
      rest → alpha 255.
    - leak guard: if the flooded fraction of the crop > 0.92, widen tol once to
      96 and re-flood; if still > 0.97, raise — that sheet takes the sanctioned
      transparent-bg regeneration fallback (record in worklog).
  - Replace `normalize` center-anchoring with bottom-center:
    - `thumbnail((88, 88), LANCZOS)` (inner = CELL − 2×PAD);
    - paste onto a transparent 96×96 RGBA canvas at
      `x0 = (96 - w) // 2`, with the content's **bottom row pinned to row 90**
      (`y0 = 90 - h + 1`). Full-height (portrait-crop) sheets (h = 88) occupy
      rows 3..90; cycle 2's 2 px outline extends 2 px below to row 92 (ring
      rows 1..92 for full-height sheets, inside the 1..94 strictly-inside limit);
      shadow band occupies ~rows 83–95; all inside the cell.
  - Regenerate all 27 sheets: `python3 tools/sprite_cut/cut.py`.
- **Data changes:** none (`data/` untouched; `src/Bloomfall.Sim` untouched).
- **Verify:**
  - `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~SpriteCutoutTests`
    → red before implementation (silhouette + bloom_s3 anchoring), green after
    regeneration.
  - `dotnet test tests/Bloomfall.Game.Tests` → green (`SpriteCoverageTests`,
    `SpriteRegistryTests`, `SpriteQaHookTests`, `SpriteWiringTests`,
    `ViewNodeBindingTests` unchanged — 27-count / 96×96 pins still hold because
    outputs stay 96×96 PNGs).
  - `dotnet build BLOOMFALL.sln` → green.

### Cycle 2: Dark outline + baked contact shadow (AC 3, red → green)

- **Failing test:** add to `SpriteCutoutTests.cs`:
  - `All27Sheets_DarkOutline_BoundaryDarkerThanInterior` per sheet:
    - boundary := pixels with alpha ≥ 128 that have at least one 4-neighbor with
      alpha < 128 (the outline ring sits exactly here after dilation);
    - boundary must be non-empty;
    - luminance `L = 0.299R + 0.587G + 0.114B` (integer): mean L of boundary
      pixels ≤ mean L of interior pixels − 25, where interior := alpha ≥ 128
      pixels whose 4-neighbors are all alpha ≥ 128 and which are not boundary.
    - Dark outline (fixed RGB (16, 14, 20), L ≈ 15) satisfies the margin against
      any sprite interior; gray-ash family (husk, soloist, ash_moth — Risk 2) is
      verified visually at step 6b, with rim-light fallback recorded in the
      worklog only if this probe fails on a sheet.
  - `All27Sheets_BakedContactShadow_BelowBottom` per sheet:
    - let `bottom` = opaque bottom row (max y, alpha ≥ 128); there must exist a
      row `r` in `(bottom, 96)` with ≥ 3 pixels of alpha ∈ [20, 200] and
      luminance ≤ 110 — a soft dark shadow band below the content's bottom edge.
      Pinned geometry: for full-height sheets `bottom` = 92 after cycle 2's
      outline, so the shadow must land in rows 93–95 — the ellipse (~rows
      83..94) plus the `GaussianBlur(3)` tail still yields ≥ 3 px of alpha ∈
      [20, 200] with luminance ≤ 110 there, so the probe remains satisfiable.
  - **Red now:** no sheet has an outline ring (boundary == interior luminance on
    solid cards) or any sub-threshold-alpha shadow pixels.
- **Minimal implementation:** extend `tools/sprite_cut/cut.py` (same file, cycles
  stay small):
  - `add_outline(cell)`: take the alpha channel, dilate with
    `ImageFilter.MaxFilter(5)` (2 px); ring = dilated − original mask; set ring
    pixels to RGB (16, 14, 20), alpha 255. Applied to all 27 (no per-family
    branching — the probe pins it uniformly).
  - `bake_shadow(layer, content_bottom_row, content_width)`: separate RGBA layer;
    ellipse centered (48, content_bottom_row − 1) — pinned example: content
    bottom row 90 → center **(48, 89)** — width `max(24, content_width)`,
    height 12, fill (20, 16, 24, 110), `GaussianBlur(3)`; composite shadow first,
    content on top — shadow peeks out below/around the bottom edge (rows ~83–95,
    inside the cell; alpha peak 110 < 128 keeps it out of the opaque bbox).
  - Deterministic: no RNG anywhere; BFS fixed order; fixed filters/blur radius;
    fixed PNG save params.
  - Regenerate all 27 sheets again.
- **Data changes:** none.
- **Verify:**
  - `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~SpriteCutoutTests`
    → red before, green after regeneration (all 5 tests).
  - `dotnet test tests/Bloomfall.Game.Tests` → green.
  - `dotnet build BLOOMFALL.sln` → green.

### Cycle 3: Idempotency + full-bleed post-cut check + full verification (AC 4, AC 7)

- **Failing check first:** run the pipeline twice and compare:
  - `python3 tools/sprite_cut/cut.py` (capture the sha256 listing), run again,
    compare byte-identical sha256 lists → AC 4 idempotency pin (run-to-run byte
    identity, not committed hashes — Risk 5: Pillow version drift is acceptable,
    the double-run check is the pin). Red only if the tool is nondeterministic.
- **Full-bleed post-cut verification (Risk 3):** PIL probe per sheet for
  bloom_s2, bloom_s3, bulb_s2, bulb_s3, maw_s3, spire_s3 (the sheets whose
  concept boxes touch cell/sheet edges): opaque bbox strictly inside the 96×96
  cell (rows/cols 1..94 — pinned geometry gives rows 1..92 after cycle 2's
  outline for full-height sheets) and opaque pixel count ≥ 400 (flood-fill must
  not have eaten roots/limbs). Any failing sheet → sanctioned
  transparent-background regeneration fallback, recorded per-sheet in the story
  worklog.
- **Full verification (AC 7):**
  - `dotnet build BLOOMFALL.sln`
  - `dotnet test tests/Bloomfall.Sim.Tests`
  - `dotnet test tests/Bloomfall.Game.Tests`
  - Confirm `git diff` touches only `tools/sprite_cut/cut.py`,
    `src/Bloomfall.Game/res/sprites/**`, `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs`
    (+ PROGRESS artifacts): `src/Bloomfall.Sim` and `data/` diffs empty.
- **Data changes:** none.
- **Verify:** all commands above green; worklog updated with any fallback sheets.

## Branch

`sdlc/VIS-001-sprite-cutout-pass` (orchestrator sets up; no commits by this step).

## Out of scope for this task

- `src/Bloomfall.Sim` (net8.0, zero Godot — untouched), `data/` (untouched).
- View code: `SpriteTextures.cs`, `SpriteRegistry.cs`, `ViewSyncNode.cs`,
  `ViewMath.cs` — `PixelSize = SpriteCellPx / texture width` (= 1 at 96 px) and
  `SpriteQuadOffset = (0, 48, 0)` unchanged (M3a-003-25d D3 pin); only sheet
  contents change.
- `.import` files (stay as-is, no mipmap changes).
- Re-authoring the painterly art; corpse-pile/projectile sprites (no sheets);
  `siege_bellow` (pinned no-sprite exception, no concept art).
- AC 6 GUI QA evidence (step 6b, `sdlc-manual-test`): SyncData → build → Godot
  editor restart/reload (stale-assembly checklist) →
  `Godot --path src/Bloomfall.Game -- --sprite-qa`, screenshot via screencapture
  (System Events window-bounds, not JXA CGWindowList) to
  `PROGRESS/shared/VIS-001/evidence/`; pinned log lines
  "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2" and
  "Bloomfall sprite QA — plant (11,8) ok=True" (Boot.cs:271–272).

## Risks / fallbacks

1. **Flood-fill leak into dark-gray Ashen enemies** (husk, soloist, ash_moth on
   gray-ish backgrounds): adaptive tolerance (border-ring stddev, clamp 28–80) +
   the 0.92/0.97 coverage guards. Fallback: per-sheet transparent-bg regeneration
   (story-sanctioned), recorded in the worklog.
2. **Outline contrast on already-dark sprites:** dark outline RGB (16,14,20)
   against interior-mean − 25 probe margin; if a sheet's interior mean luminance
   is too low for the margin, rim-light fallback for that sheet only, recorded
   (AC 3 allows outline *or* rim light; the test probe is dark-outline-pinned and
   would need a recorded per-sheet exception).
3. **Full-bleed sheets clipping limbs/roots** (bloom_s2/s3, bulb_s2/s3, maw_s3,
   spire_s3): cycle 3 per-sheet probe (bbox inside cell, ≥ 400 opaque px);
   fallback = transparent-bg regeneration, recorded.
4. **Shadow/anchor interaction (Risk 4):** pinned geometry — content bottom row
   **90**, opaque bottom after outline ≈ **92** (≥ 88 AC 2 threshold, ≤ 94 AC 1
   limit), top ring ≥ 1 for full-height content (y0 = 3, ring row 1), shadow
   alpha peak 110 < 128 so it stays out of the opaque bbox; AC 2 probe needs no
   shadow special case.
5. **Pillow version drift (Risk 5):** idempotency = run-to-run sha256 identity
   (double-run), not committed hashes. Pillow 11.3.0 confirmed present.
6. **Decoder scope (Risk 6):** pure-C# decoder asserts 8-bit RGBA
   non-interlaced and throws loudly with the filename on any deviation — no
   silent pass if a regenerated sheet changes color type.
7. **Green-between-cycles:** cycle 1 greens AC 1/2 with AC 3 tests not yet
   written; cycle 2 adds them red→green. Existing suites (`SpriteCoverageTests`
   et al.) are untouched and stay green throughout — outputs remain 96×96 PNGs
   at the same 27 paths.