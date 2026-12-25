---
story-key: VIS-001-sprite-cutout-pass
step: 4
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/impl-plan.md
subject-revision: 0f50201 + e7c4b2c2
evaluated-at: 2026-12-25 15:54
---

# Implementation Plan Evaluation: VIS-001-sprite-cutout-pass

## Verdict: APPROVED

Gate re-run after revise loop 1 (previous verdict REVISE, one required revision:
pinned cell geometry inconsistent across cycles). The revised `impl-plan.md`
(produced-at 2026-12-25 15:49) applies the revision fully; all checklist items
now PASS.

## Revision verification (required revision 1 — fully applied)

- **Content bottom row pinned to 90** across cycles 1–3: cycle 1 normalize bullet
  pins bottom row to **90** with `y0 = 90 - h + 1`; `thumbnail((88, 88), LANCZOS)`
  kept unchanged. ✓
- **Full-height (portrait-crop) sheets h = 88 → rows 3..90** (`y0 = 90 − 88 + 1 = 3`).
  Stated in both the AC 1 geometry-pin note and the normalize bullet. ✓
- **Cycle 2 outline ring rows 1..92**: MaxFilter(5) 2 px dilation of rows 3..90
  spans rows 1..92 → AC 1 strictly-inside probe holds in cycle 2's all-green state:
  `min_y = 1 ≥ 1`, `max_y = 92 ≤ 94` (and x bounds unchanged/symmetric). ✓
- **AC 2 anchor probe**: opaque bottom = 90 in cycle 1, extended to 92 by cycle 2's
  alpha-255 ring — both satisfy the ≥ 88 threshold; center-x unchanged
  (`x0 = (96 − w) // 2`); shadow alpha peak 110 < 128 keeps the shadow out of the
  opaque bbox, so no special case needed. ✓
- **Cycle 2 shadow probe rows 93–95**: pinned for full-height sheets (`bottom` = 92
  after outline → probe rows 93–95); ellipse centered (48, 89), height 12 (~rows
  83..94) plus GaussianBlur(3) tail still yields ≥ 3 px of alpha ∈ [20, 200] with
  luminance ≤ 110 there — satisfiability argument retained in the plan. ✓
- **bake_shadow center recomputed**: content bottom row 90 → ellipse center
  **(48, 89)** via the generic `(48, content_bottom_row − 1)` formula. ✓
- **Risk 4 pin updated**: content bottom row 90, opaque bottom after outline ≈ 92
  (≥ 88 AC 2, ≤ 94 AC 1), top ring ≥ 1 for full-height content (y0 = 3, ring row 1),
  shadow alpha peak 110 < 128 out of opaque bbox. ✓
- Cycle 3 full-bleed probe also carries the updated pin (rows 1..92 after cycle 2's
  outline, strictly inside 1..94). ✓

The internal inconsistency from the previous run (bottom row 88 + y0 = 1 → ring at
row 0 → min_y = 0 breaking AC 1 in cycle 2's green state) is resolved: the 2 px
headroom from pinning to 90 absorbs the ring exactly.

## Checklist results

1. **Coverage — PASS.** All 7 ACs map to a cycle or an explicit manual step:
   AC 1/2 → cycle 1 tests (`All27Sheets_CornersTransparent_And_Silhouette_NotCard`,
   `All27Sheets_Anchored_BottomCenter`, `All27Sheets_PngRgba8_NonInterlaced` format
   pin); AC 3 → cycle 2 outline + shadow probes; AC 4 → cycle 3 double-run sha256
   idempotency check; AC 5 → the pure-C# decoder in `SpriteCutoutTests.cs` with
   `SpriteCoverageTests` (27-count / 96×96 IHDR pin) kept green; AC 6 → explicitly
   manual step 6b (screenshot in `PROGRESS/shared/VIS-001/evidence/`, pinned log
   lines verified present at `Boot.cs:271–272`); AC 7 → cycle 3 build + both suites.

2. **TDD ordering — PASS.** Each cycle states the failing test before the minimal
   implementation. Cycle 1 is genuinely red (constant per-row opaque counts —
   cinderling 85 everywhere — and bloom_s3 bottom row 74 < 88, per the step-1/step-3
   probes); cycle 2's AC 3 tests are red on the current sheets (no outline ring, no
   sub-threshold-alpha shadow pixels); cycle 3's idempotency check runs first. The
   pinned geometry is now consistent across cycles (see revision verification above),
   so cycle 1's AC 1/AC 2 probes stay green in cycle 2's stated "all 5 tests green"
   state; existing suites are untouched throughout.

3. **Realism — PASS.** Re-verified by direct read in this run: `tools/sprite_cut/cut.py`
   (CELL = 96, PAD = 4, BG_TOL = 28 flat `trim_background` vs corner pixel,
   center-anchoring `normalize()` with `thumbnail((inner, inner), LANCZOS)`, sorted
   REGIONS, sha256 printout), `ViewMath.cs:39` (`SpriteCellPx = 96f`) and `:91`
   (`SpriteQuadOffset = (0, 48, 0)`), all five named test suites present
   (`SpriteCoverageTests`, `SpriteQaHookTests`, `SpriteRegistryTests`,
   `SpriteWiringTests`, `ViewNodeBindingTests`), Boot.cs QA log lines at 271–272.
   Previous run additionally verified 7 enemy + 20 frame PNGs on disk and all three
   concept JPEGs in `assets/`. Verification commands are the repo-standard
   `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests` /
   `dotnet test tests/Bloomfall.Game.Tests` (plus standard xunit `--filter` runs for
   red confirmation). Pillow presence only affects Risk 5, already scoped via the
   double-run pin.

4. **Boundaries — PASS.** `src/Bloomfall.Sim` and `data/` untouched (cycle 3 pins
   empty diffs via the git-diff check); no game numbers introduced — the new
   constants (tolerance clamp 28–80, leak guards 0.92/0.97, outline RGB (16, 14, 20),
   shadow alpha peak 110) are tool/test constants, not sim data; the view contract is
   unchanged (`PixelSize = SpriteCellPx / texture width` (= 1 at 96 px) and
   `SpriteQuadOffset = (0, 48, 0)` re-verified in `ViewMath.cs`; `SpriteTextures.cs`/
   `SpriteRegistry.cs`/`ViewSyncNode.cs` explicitly out of scope); pipeline is
   python3 + Pillow only; no new sim system, so no `Run.cs` wiring; no Godot
   references added to Sim.

5. **Determinism — PASS.** The pipeline is RNG-free: fixed BFS seed order, adaptive
   tolerance computed deterministically from pixels, deterministic Pillow ops
   (LANCZOS thumbnail, MaxFilter, GaussianBlur, fixed save params); AC 4 pins
   idempotency as run-to-run sha256 byte identity, with Risk 5 correctly scoping
   Pillow-version drift; no sim changes, so `RunState` serializability is unaffected.

6. **Size — PASS.** One coherent change committable as a single PR on
   `sdlc/VIS-001-sprite-cutout-pass`: rewrite cut.py's trim+normalize stage, regenerate
   the 27 committed PNGs, add one test file beside `SpriteCoverageTests`. 3 cycles →
   solo implementer (`sdlc-implementer`, full lane ≤3 cycles) is feasible.