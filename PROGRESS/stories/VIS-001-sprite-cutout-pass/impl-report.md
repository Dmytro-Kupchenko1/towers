---
story-key: VIS-001-sprite-cutout-pass
step: 5
head-sha-at-dispatch: 0f50201
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/impl-plan.md (sha256[0:8] e7c4b2c2)
subject-revision: 0f50201 + e7c4b2c2
produced-at: 2026-12-25 (solo mode, full lane, 3 cycles)
---

# Implementation Report: VIS-001-sprite-cutout-pass

## Branch

`sdlc/VIS-001-sprite-cutout-pass` — created from main HEAD `0f50201` (verified
via `git rev-parse`). Step 1–4 uncommitted artifacts (story-plan.md, brief.md,
impl-plan.md, evaluations, worklog.md, pipeline.json, story.md state bump,
INDEX.md) were carried over the checkout untouched; nothing committed by this
step (step 7 owns commits).

## Cycles executed

| Cycle | Tests | RED confirmed | GREEN confirmed |
|-------|-------|---------------|-----------------|
| 1 — cutout + bottom-center anchoring (AC 1–2) | `SpriteCutoutTests.All27Sheets_CornersTransparent_And_Silhouette_NotCard`, `All27Sheets_Anchored_BottomCenter`, `All27Sheets_PngRgba8_NonInterlaced` (new file `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs`) | yes — assertion-red: all 27 sheets solid cards (constant per-row opaque counts), 7 sheets opaque bottom < 88 (bloom_s3 at 74); format-pin test green from the start as planned | yes — 3/3 cutout tests green; full Game suite 132/132 |
| 2 — dark outline + baked contact shadow (AC 3) | `All27Sheets_DarkOutline_BoundaryDarkerThanInterior`, `All27Sheets_BakedContactShadow_BelowBottom` (added to the same file) | yes — assertion-red: no outline ring (boundary == interior luminance), zero sub-128-alpha shadow pixels | yes — 5/5 cutout tests green; full Game suite 134/134 |
| 3 — idempotency + full-bleed probe + full verification (AC 4, AC 7) | double-run sha256 compare + PIL per-sheet probe | n/a (checks, not xunit tests) | yes — see Full verification |

## Files changed

- `tools/sprite_cut/cut.py` — rewritten trim+normalize stage: edge flood-fill
  cutout (corner-patch bg mean; adaptive tolerance
  `clamp(24 + 2·stddev(border-ring luminance), 28, 80)` Euclidean RGB;
  fixed-order border-seeded 4-connected BFS; leak guards 0.92 → widen tol to
  96, 0.97 → sanctioned chroma fallback), tight opaque-bbox crop, bottom-center
  normalize (`thumbnail((88, 88))` LANCZOS + alpha binarization ≥ 4 → 255,
  paste `x0 = (96−w)//2`, content bottom row pinned to 90 via `y0 = 90−h+1`),
  baked contact shadow (ellipse center (48, 89), width `max(24, content width)`,
  height 12, fill (20,16,24,110), GaussianBlur(3), alpha tail floored < 20 → 0,
  composited under content), 2 px dark outline (MaxFilter(5) dilation, ring =
  dilated − original, fill (16,14,20) alpha 255). `SHEETS`, `REGIONS`,
  `CELL = 96`, `PAD = 4`, sorted iteration, sha256 printout kept. No RNG.
- `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` (new) — pure-C# PNG RGBA
  decode (signature + IHDR byte 16/20; fail-loudly on bit depth ≠ 8 / color
  type ≠ 6 / interlace ≠ 0; IDAT concat + DeflateStream inflate with 2-byte
  zlib-header skip; scanline defilter bpp = 4, all 5 filter types) + 5 AC 1–3
  probes over the 27-sheet walk (SpriteRegistry paths, data/ JSON ids,
  siege_bellow exception). `SpriteCoverageTests` untouched.
- `src/Bloomfall.Game/res/sprites/enemies/*.png` (7) +
  `src/Bloomfall.Game/res/sprites/frames/*_s*.png` (20) — regenerated: true
  alpha silhouettes, bottom-center anchored (content bottom row 90), dark
  outline ring, baked contact shadow.

## Data changes

None — `data/` untouched (`git diff --stat -- src/Bloomfall.Sim data` empty);
`tools/SyncData` run at the smoke gate re-synced `res/data` identically.

## Full verification

- `dotnet build BLOOMFALL.sln` → 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` → 309/309 green.
- `dotnet test tests/Bloomfall.Game.Tests` → 134/134 green (incl. new
  SpriteCutoutTests 5/5; SpriteCoverageTests/SpriteRegistryTests/
  SpriteQaHookTests/SpriteWiringTests/ViewNodeBindingTests unchanged and green).
- `dotnet test tests/Bloomfall.Tool.Tests` → 58/58 green.
- AC 4 idempotency: `python3 tools/sprite_cut/cut.py` run twice → all 27
  sha256 pairs byte-identical (diff of sorted sha listings empty).
- Risk-3 full-bleed probe (PIL, per sheet): bloom_s2 bbox (2,16)-(93,92)
  5452 px; bloom_s3 (2,33)-(93,92) 3585 px; bulb_s2 (2,26)-(93,92) 4360 px;
  bulb_s3 (2,24)-(93,92) 4464 px; maw_s3 (2,26)-(93,92) 4189 px; spire_s3
  (2,3)-(93,92) 5656 px — all strictly inside the cell and ≥ 400 opaque px.
  PASS, no fallback sheets beyond the two chroma-cut sheets below.
- Diff scope check: only `tools/sprite_cut/cut.py`,
  `src/Bloomfall.Game/res/sprites/**` (27 PNGs), and the new test file
  (+ PROGRESS artifacts). `src/Bloomfall.Sim` and `data/` diffs empty.
- **Godot smoke gate** (diff touches `src/Bloomfall.Game/**`): SyncData →
  `dotnet build src/Bloomfall.Game` → headless
  `Godot --headless .` (macOS has no `timeout`; engine killed after 8 s while
  still running — the expected timeout-kill state). Criteria: (1) process ran
  until kill, no crash ✓; (2) log free of `SCRIPT ERROR` / `Invalid set index`
  / `null instance` / `Cannot instantiate C# script` — 0 matches ✓; (3) log
  contains `Bloomfall sim tick` — 5 matches (ticks 60–300) ✓. PASS.

## Deviations from plan

1. **stalk_s0 + stalk_s3 → sanctioned chroma fallback** (AC 4 allows this per
   sheet): the pinned Euclidean flood leaked (0.982 flooded at tol 96) — the
   warm-toned stalk art on the cool gray-green vignetted background is
   continuous in RGB distance, so no Euclidean tolerance separates them.
   Fallback `fallback_cutout`: cool/neutral pixels (r − b ≤ 12) within
   Euclidean 96 of the corner-bg estimate flood from the border; warm-toned
   art (brown/ember, r − b > 12) = foreground. Deterministic; silhouette
   ASCII-verified on both sheets. Recorded per AC 4's worklog requirement.
2. **Alpha binarization in normalize** (≥ 4 → 255, < 4 → 0): LANCZOS softened
   thin roots/limb edges below alpha 128, breaking the pinned bottom-row-90
   geometry on ash_moth (opaque bottom 83) and shifting opaque center-x on
   asymmetric silhouettes (stalk_s3 center-x 38). Binarization restores
   opaque bottom = paste-box bottom = row 90 for every sheet; the sheet is
   binary-alpha anyway after cutout.
3. **Shadow blur-tail floor** (alpha < 20 → 0 after GaussianBlur): the blur
   tail reached the bottom cell corners with alpha 4–11 on bloom/spire sheets,
   breaking AC 1's exact corner-alpha-0 probe. The ~110-alpha shadow core
   still lands in rows 93–95 (AC 3 band probe verified green).
4. **Tight opaque-bbox crop before normalize**: the plan's normalize bullet
   implies the old trim convention (crop-to-content); without it, sheets whose
   art doesn't fill the crop box (bulb_s0) had opaque bottoms far above the
   pinned row 90. Crop-to-opaque-bbox makes the pin hold universally.

No rim-light fallback needed (Risk 2): the dark-outline probe passed on all 27
sheets, including the gray-ash family (husk, soloist, ash_moth).

## Open issues

- AC 6 (GUI `--sprite-qa` screenshot evidence in `PROGRESS/shared/VIS-001/
  evidence/`) is step 6b — manual QA, out of scope for step 5.
- Visual quality of the painterly cutouts (esp. the two chroma-fallback stalk
  sheets and the gray-ash enemies) is eyeball territory for step 6b.

---

# QA-FAIL loop 1 (2026-12-25, solo re-run)

QA step 6b returned TC-06 FAIL (f) + TC-07 FAIL with two bugs filed. This loop
fixes both on the same branch (still `sdlc/VIS-001-sprite-cutout-pass` @
`0f50201`, uncommitted), view layer only — `src/Bloomfall.Sim` and `data/`
diffs remain empty.

## BUG-01 fix — confirmed root cause + change

**Root cause (empirically confirmed, two forensic rounds).** The entity
`Sprite3D` quads were created with **no MaterialOverride** → Godot's default
material: opaque pass, RenderPriority 0. In the row-8 region (z ≈ 544, where
ventE's 15-tile `Ground_Lane` MultiMesh box batch sits) the sprite quads lose
the opaque-pass sort/depth fight against the lane boxes and are **fully
swallowed** — QA's forensic matrix and my round-2 isolation matrix agree:

- `onlylane` (lanes + sprites, everything else hidden): ventE sprites still
  mask = 0 → the lane batch alone is the occluder.
- `sprite_opaque` / `sprite_scissor` overrides: still mask = 0 → the sprite's
  own alpha mode alone doesn't fix it.
- `prio0_ctrl` (Transparency=Alpha, RenderPriority=0): ventE mask = 973–4670 →
  **moving the quads into the transparent pass is the visibility switch**: the
  transparent pass draws after the opaque ground batches with a per-fragment
  depth test, and the billboard fragments sit in front of the lane boxes along
  the pitched ortho rays.
- ventN column sprites rendered but bottom-clipped ~8 px (lane box top faces
  eat the sprite's bottom rows in the opaque pass); the transparent pass fixes
  that too.

**Change** (`src/Bloomfall.Game/View/ViewSyncNode.cs`): new shared
`ViewSpriteMaterial` — `StandardMaterial3D { AlbedoTexture = texture,
Transparency = Alpha, RenderPriority = 10 }` — bound via `MaterialOverride` on
both sprite creation sites (`EnemyViewNode._Ready`, `OrganismViewNode.
ApplySprite`; the material is rebuilt per stage swap so the texture binding
always matches). Sprite contract unchanged: `Billboard = FixedY`,
`PixelSize = SpriteCellPx / width`, offset `(0, 48, 0)`. Lit shading mode
untouched (default): a vertical billboard gets N·L = 0 from the straight-down
NightLight, so sprites keep their existing ambient-only read.

**Verification (QF3 forensic run, harness `QaForensics.cs` +
`qa_forensics.tscn`, `-- --sprite-qa`, self-quitting, exit 0):**

| Window | QA baseline (TC-06.pil.log) | QF3 baseline (fix) |
|--------|---------------------------|--------------------|
| ventE husk | mask 1137, strict ring **0** | mask **2115**, ring **1527** |
| ventE burrower | mask 1357, ring **0** | mask **1967**, ring **1406** |
| ventE spore_thief | ring **0** | mask **2115**, ring **1527** |
| ventN cinderling | mask 1855, ring 158 (bottom-clipped) | mask **2378**, ring **1807** |
| bulb_s2 (fed) | ring **0** | mask **3509**, ring **798** |

All 8 windows ≥ 200 mask px (TC-06 (c) threshold) with strict L≤40 rings far
past the ≥ 10 threshold.

## BUG-02 choice + why

**Chosen: neither (a) raise the pin nor (b) reduce/offset the tint** — the
same fix resolves it. The SoilTint quad is a priority-0 transparent material
(alpha 0.5) that blends 50/50 over anything drawn before it, washing the
(16,14,20) ring (L ≈ 15) to L ≈ 40–45 — just past the strict L≤40 pin.
`RenderPriority = 10` sorts the sprites **after** the tint in the transparent
pass, so ring pixels blend over the tint+ground composite and keep their own
luminance. Control variant `prio0_ctrl` (identical material at priority 0)
confirms the pin matters: ventE husk ring = **0** at prio 0 vs **1527** at
prio 10; round-1 `prio` variant measured dark 1442–2293 px vs baseline 0.

The strict L≤40 pin lives in the QA probe/test-plan (TC-06(f)), not in
`tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` (the C# outline test uses a
−25 boundary-vs-interior margin and is unaffected), so no test pin was raised.
Tint alpha 0.5 / TintLift 2 unchanged — QA's TC-10 lane-vs-base contrast fix
(M3a-003-25d loop-1 L1-B) stays intact.

## TC-07 editor churn — actions recorded

- `src/Bloomfall.Game/View/EnemyView.cs` (whitespace-only re-indent) and
  `src/Bloomfall.Game/project.godot` (desktop `renderer/rendering_method="
  forward_plus"` stripped) — both reverted via `git checkout --` at loop start.
- The QF3 **GUI** forensic run rewrote `project.godot` on exit and stripped the
  desktop renderer key again → `ProjectConfigTests.Renderer_IsForwardPlus`
  failed (133/134). Line restored; final `git diff -- src/Bloomfall.Game/
  project.godot` is **empty** (matches HEAD exactly). The subsequent headless
  smoke run does not rewrite it.
- Temporary forensic harness `QaForensics.cs` + `qa_forensics.tscn` deleted
  after the final QF3 run (untracked, never committed).

## Full verification (loop 1)

- `dotnet build BLOOMFALL.sln` → 0 warnings / 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` → **309/309** green.
- `dotnet test tests/Bloomfall.Game.Tests` → **134/134** green (after the
  project.godot restore; first run was 133/134 on the editor-churn failure
  above).
- `dotnet test tests/Bloomfall.Tool.Tests` → **58/58** green.
- **Godot smoke gate** (diff touches `src/Bloomfall.Game/**`): SyncData →
  `dotnet build BLOOMFALL.sln` → headless `Godot --headless .`, killed after
  8 s (exit 143, expected timeout-kill). Criteria: (1) ran until kill, no
  crash ✓; (2) 0 matches for `SCRIPT ERROR` / `Invalid set index` / `null
  instance` / `Cannot instantiate C# script` ✓; (3) `Bloomfall sim tick` ×5
  (ticks 60–300) ✓. PASS.

## Evidence (PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/)

- `QF-run.log` + `qf_probe.py` + `QF-probe.log` + `QF-0..6-*.png` — forensic
  round 1 (baseline/nolane/nobase/nomarkers/nodepthtest/prio/notint_nolane).
- `QF2-run.log` + `qf2_probe.py` + `QF2-probe.log` + `QF2-0..6-*.png` —
  forensic round 2, decisive isolation matrix (baseline/onlylane/
  sprite_opaque/sprite_scissor/prio0_ctrl/nobillboard/lane_nomat), 72 pos lines.
- `QF3-run.log` + `qf3_probe.py` + `QF3-*.png` — fix verification (baseline /
  onlylane / notint / prio0_ctrl), numbers in the BUG-01 table above.
- QA's original artifacts unchanged: `TC-06.png`, `TC-06.pil.log`,
  `TC-06.scene-dump.log`, v5/v6/v7 dumps, `TC-07.log`, `TC-08.log`.

## Loop-1 files changed

- `src/Bloomfall.Game/View/ViewSyncNode.cs` — `ViewSpriteMaterial` +
  MaterialOverride on both Sprite3D sites (the only source change of this loop).
- `src/Bloomfall.Game/project.godot` — restored to HEAD (churn repair).
- No test changes; no Sim/data changes; no cut.py changes (the 27 PNGs remain
  exactly as cycle 1–3 produced them — QA TC-04 idempotency stays valid).