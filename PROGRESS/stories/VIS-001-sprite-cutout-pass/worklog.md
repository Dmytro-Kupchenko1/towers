# Worklog: VIS-001-sprite-cutout-pass

## 2026-12-25 — step 1 (plan story)

Fresh run (no prior worklog/brief). Read story.md (frontmatter: state new,
lane full, depends-on []). Verified repo state by grep/pixel-probe, not
assumption:

- All 27 sheets (`res/sprites/enemies/*.png` ×7, `res/sprites/frames/*_s*.png`
  ×20) are 96×96 RGBA (`file` check). Corners are ALREADY alpha 0 — the
  story's "opaque backgrounds" is really: content is a solid rectangular card
  (cinderling bbox (5,4,90,92), constant 85 opaque px/row, zero partial alpha).
  Cause: `tools/sprite_cut/cut.py` trims only pixels within BG_TOL=28 of the
  corner pixel color; textured painterly JPEG backgrounds survive the trim.
- Generator convention confirmed: `tools/sprite_cut/cut.py` (python3 + Pillow
  only, "no ImageMagick on this machine"), committed REGIONS table over
  `assets/Organism_Frames.jpeg` / `The_Ashen_Basic_Roster.jpeg` /
  `Soloist_Combat_Phases.jpeg` (all three present in assets/); normalize()
  currently CENTER-anchors in the 96×96 cell (PAD=4) — AC 2 changes this to
  bottom-center.
- View contract confirmed in code: `SpriteTextures.cs` (guarded cache, s0
  fallback), `SpriteRegistry.cs` (pure path math), `ViewSyncNode.cs`
  EnemyViewNode/OrganismViewNode → `Sprite3D { Billboard = FixedY, PixelSize =
  SpriteCellPx / texture width, Position = ViewMath.SpriteQuadOffset }`;
  `ViewMath.cs:91` `SpriteQuadOffset = (0, SpriteCellPx * 0.5f, 0)`. Math
  unchanged by this story.
- `--sprite-qa` hook: `Boot.cs:243` (`OS.GetCmdlineUserArgs().Contains`),
  seeds the 7 enemies at vents (12,0)/(23,8), plants bulb (11,8), feeds ×2 →
  s2, LeakDamage 0; pinned log lines per M3a-007 test-report. Established
  launch: `Godot --path src/Bloomfall.Game -- --sprite-qa`.
- Tests: `tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs` pins 27 files +
  96×96 via raw IHDR byte reads (no PIL in xunit) — new cutout test needs a
  minimal pure-C# PNG RGBA decode (IHDR + DeflateStream inflate + defilter);
  siege_bellow is the pinned no-sprite exception. SpriteQaHookTests/Sprite-
  RegistryTests/SpriteWiringTests/ViewNodeBindingTests exist and must stay
  green.
- Docs: GDD §Art at BLOOMFALL_GDD.md:250 (painterly/high-contrast; Ashen =
  gray-ash + ember accent); ARCHITECTURE.md:228/292/316/325 (§9 open question
  2 — concept sheets exist, production sheets don't; this story closes it for
  the 27 sprites). CONSISTENCY_AUDIT.md: no sprite entries.
- Knowledge filtered: m3a-003-25d-view-conversion (D3 anchor pin),
  m3a-007-25d-depth-pass (y=0 ground plane, SSAO — shadow context),
  m1-004-wave-one-playable-loop (cell convention + cut pipeline). Carried in
  brief.md.
- Provenance: dispatch values copied verbatim (HEAD 0f50201, story.md
  sha256[0:8] 944578fe).

done: story-plan.md + brief.md written
next: step 2 (evaluate story plan)

## 2026-12-25 — step 3 (draft TDD implementation plan)

Resume: worklog/brief read first; steps 1–2 done (story-evaluation.md
APPROVED). Read story.md, story-plan.md (7 ACs), story-evaluation.md,
brief.md; targeted code reads: tools/sprite_cut/cut.py (trim_background
BG_TOL=28 flat trim + normalize center-anchor, PAD=4, CELL=96, REGIONS
table, sha256 printout), tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs
(IHDR byte-read convention, DiskPathFor/SpriteRegistry.PathFor walk,
siege_bellow pin), ViewMath.cs:91 (SpriteQuadOffset), Boot.cs:243–273
(--sprite-qa hook + pinned log lines).

- Verified current state by probe (Pillow 11.3.0 present): cinderling
  bbox (5,4,89,91) constant 85 opaque px/row; bulb_s0 constant 82;
  bloom_s3 constant 88, bbox (4,20,91,74) — bottom row 74 fails AC 2's
  bottom-anchor today; corners already alpha 0 on all sampled sheets.
- impl-plan.md written: 3 TDD cycles (solo implementer feasible).
  Cycle 1: new SpriteCutoutTests.cs (pure-C# PNG decode: IHDR +
  DeflateStream inflate + defilter, 8-bit RGBA non-interlaced fail-loudly;
  27-sheet walk via SpriteRegistry) with AC 1 (corners/bbox-inside/
  row-count-variation) + AC 2 (center-x ±6 of 48, opaque bottom ≥ 88)
  tests red → rewrite cut.py trim+normalize to edge flood-fill cutout
  (adaptive tolerance clamp 28–80, leak guards 0.92/0.97) + bottom-center
  anchoring (content bottom row pinned to 88), regenerate 27 sheets.
  Cycle 2: AC 3 tests (outline boundary-darkness margin −25 luminance;
  shadow band alpha [20,200] luminance ≤110 below opaque bottom) red →
  MaxFilter(5) 2px dark outline (16,14,20) + GaussianBlur(3) ellipse
  shadow bake (alpha peak 110 < 128, excluded from opaque bbox), regenerate.
  Cycle 3: AC 4 double-run sha256 idempotency + Risk-3 full-bleed per-sheet
  probe (bloom_s2/s3, bulb_s2/s3, maw_s3, spire_s3) + full build/both suites.
- Provenance: dispatch values copied verbatim (HEAD 0f50201; subjects
  story.md 944578fe + story-plan.md 84ebaeb4 + story-evaluation.md
  174ddac2).

done: impl-plan.md written
next: step 4 (evaluate implementation plan)

## 2026-12-25 — step 4 (evaluate implementation plan)

Resume: brief/worklog read first; steps 1–3 done (story-evaluation.md APPROVED,
impl-plan.md written). Read impl-plan.md, story-plan.md, story-evaluation.md,
story.md; verified repo claims by direct read: tools/sprite_cut/cut.py (BG_TOL=28
flat trim, center-anchor normalize, CELL=96/PAD=4, sorted REGIONS, sha256
printout), SpriteRegistry.PathFor signature, SpriteCoverageTests (IHDR byte-read,
DiskPathFor, siege_bellow pin), all five named test suites present, 7 enemy +
20 frame PNGs on disk, all three concept JPEGs in assets/, ViewMath.cs:39/91
(SpriteCellPx=96, SpriteQuadOffset=(0,48,0)), Boot.cs:271–272 pinned QA log
lines, data/enemies.json 8 ids.

- Checklist: coverage PASS (all 7 ACs mapped), realism PASS, boundaries PASS
  (sim/data untouched, view math unchanged), determinism PASS (RNG-free,
  double-run sha256 pin), size PASS (one PR).
- TDD ordering FAIL — one defect: pinned geometry is internally inconsistent.
  Cycle 1 pins content bottom row 88 + thumbnail((88,88)) → full-height
  (portrait) silhouettes occupy rows 1..88 (y0=1); cycle 2's uniform MaxFilter(5)
  2px outline puts ring pixels at row 0 → opaque bbox min_y = 0 → breaks cycle 1's
  AC 1 strictly-inside probe (min_y ≥ 1) in cycle 2's "all 5 tests green" state.
  Portrait crops (soloist 896×1512, ash_moth 530×720, spore_thief 473×570,
  corruptor 430×650, burrower 360×620, husk 360×520) are height-constrained at
  thumbnail → h=88, so most enemies hit this.
- Required revision 1: pin content bottom row to 90 (y0 = 90 − h + 1, keep
  thumbnail (88,88)) → full-height content rows 3..90, outline ring rows 1..92
  (min_y=1, max_y=92), AC 2 bottom 90 ≥ 88; update cycle-1 geometry bullets,
  cycle-2 bake_shadow center example (48, 89), shadow-probe row range (93–95),
  and Risk 4 pin.
- Verdict: REVISE (impl-plan-evaluation.md).

done: impl-plan-evaluation.md written (REVISE)
next: step 3 re-run (revise impl-plan.md per required revision 1)

## 2026-12-25 — step 3 re-run (revise impl-plan.md, revise loop 1 of 2)

Resume: worklog/brief read first; step 4 returned REVISE with one required
revision (pinned cell geometry inconsistent across cycles). Read
impl-plan-evaluation.md "Required revisions" and revised impl-plan.md in place
(no cycle restructure — still 3 cycles, solo implementer feasible):

- Required revision 1 applied: content bottom row pinned to **90** (was 88),
  `y0 = 90 - h + 1`, `thumbnail((88, 88))` kept. Full-height (portrait-crop)
  sheets (h = 88 — soloist/husk/burrower/corruptor/spore_thief/ash_moth and
  near-square cinderling) now occupy rows 3..90; cycle 2's 2 px MaxFilter(5)
  outline ring spans rows 1..92 → min_y = 1 ≥ 1, max_y = 92 ≤ 94, so cycle 1's
  AC 1 strictly-inside probe stays green in cycle 2's all-green state.
- Dependent geometry bullets updated:
  - Cycle 1 AC 1 probe: added the geometry-pin note (rows 3..90 content, ring
    rows 1..92).
  - Cycle 1 AC 2 probe: threshold stays ≥ 88; noted cycle 1 yields opaque
    bottom 90, cycle 2's ring extends it to 92 — both satisfy; center-x
    unchanged (`x0 = (96 − w) // 2`).
  - Cycle 1 normalize bullet: bottom row 88 → 90; outline extends to row 92
    (was 90); shadow band ~rows 83–95 (was 82–94).
  - Cycle 2 shadow probe: pinned row range rows 93–95 (opaque bottom = 92 after
    outline); ellipse (~rows 83..94) + GaussianBlur(3) tail keeps ≥ 3 px alpha
    ∈ [20, 200] luminance ≤ 110 there — probe remains satisfiable.
  - Cycle 2 bake_shadow: pinned example recomputed — content bottom row 90 →
    ellipse center (48, 89).
  - Cycle 3 full-bleed probe: noted pinned geometry gives rows 1..92 after
    cycle 2's outline (strictly inside 1..94).
  - Risk 4 pin: content bottom row 90, opaque bottom after outline ≈ 92
    (≥ 88 AC 2, ≤ 94 AC 1), top ring ≥ 1 for full-height content (y0 = 3),
    shadow alpha peak 110 < 128 out of opaque bbox.
- Provenance: dispatch values copied verbatim (HEAD 0f50201 re-verified via
  git rev-parse; subject-revision 0f50201 + 944578fe + 84ebaeb4 + 174ddac2,
  subjects unchanged); produced-at refreshed to 2026-12-25 15:49.

done: impl-plan.md revised per required revision 1
next: step 4 re-run (re-evaluate impl-plan.md)

## 2026-12-25 — step 4 re-run (re-evaluate impl-plan.md, gate after revise loop 1)

Resume: worklog/brief read first. Read revised impl-plan.md (produced-at
2026-12-25 15:49) and previous impl-plan-evaluation.md (REVISE, required
revision 1 = pinned geometry inconsistency). Verified the revision is fully
applied: content bottom row pinned to **90** with `y0 = 90 - h + 1` and
`thumbnail((88, 88))` kept (cycle 1 normalize bullet); portrait h = 88 → rows
3..90; cycle 2 ring rows 1..92 → AC 1 min_y = 1 ≥ 1, max_y = 92 ≤ 94; AC 2 opaque
bottom 90 (cycle 1) / 92 (after outline) ≥ 88; cycle 2 shadow probe pinned to rows
93–95 with satisfiability note; bake_shadow center recomputed to (48, 89); Risk 4
pin updated; cycle 3 full-bleed probe carries rows 1..92. The previous defect
(ring at row 0 breaking cycle 1's AC 1 in cycle 2's green state) is resolved by
the 2 px headroom from the 90 pin.

- Repo claims re-verified by direct read: cut.py (CELL=96, PAD=4, BG_TOL=28 flat
  trim, center-anchor normalize), ViewMath.cs:39/91 (SpriteCellPx=96,
  SpriteQuadOffset=(0,48,0)), all five named test suites present, Boot.cs:271–272
  pinned QA log lines.
- Checklist: coverage PASS, TDD ordering PASS (geometry now consistent), realism
  PASS, boundaries PASS (Sim/data untouched, view math unchanged), determinism PASS,
  size PASS (3 cycles, one PR).
- Verdict: APPROVED (impl-plan-evaluation.md overwritten; provenance
  0f50201 + e7c4b2c2, evaluated-at 2026-12-25 15:54).

done: impl-plan-evaluation.md written (APPROVED)
next: step 5 (implement story on sdlc/VIS-001-sprite-cutout-pass)
## 2026-12-25 — step 5 cycle 1 (cutout + bottom-center anchoring, AC 1–2)

Branch `sdlc/VIS-001-sprite-cutout-pass` created from main HEAD 0f50201
(step 1–4 uncommitted artifacts carried over, untouched).

- RED: new `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` (pure-C# PNG
  decode: signature + IHDR byte 16/20, fail-loudly on bit depth ≠ 8 / color
  type ≠ 6 / interlace ≠ 0, IDAT concat + DeflateStream inflate with 2-byte
  zlib header skip, scanline defilter bpp=4 all 5 filter types; 27-sheet walk
  via SpriteRegistry.PathFor + data/ JSON ids, siege_bellow exception).
  Assertion-red as predicted: all 27 solid cards (constant per-row counts) +
  7 sheets bottom < 88 (bloom_s3 at 74); format-pin test green from the start.
- GREEN: rewrote `tools/sprite_cut/cut.py` — edge flood-fill cutout
  (corner-patch bg mean, adaptive tol clamp(24+2·border-ring-lum-stddev,
  28, 80), fixed-order border-seeded 4-connected BFS, leak guards 0.92→96 /
  0.97 raise), tight opaque-bbox crop (old trim convention), bottom-center
  normalize: thumbnail((88,88)) LANCZOS + paste x0=(96−w)//2, y0=90−h+1.
  All 27 sheets regenerated.
- Deviations (recorded):
  1. **stalk_s0 + stalk_s3 → sanctioned chroma fallback** (AC 4): Euclidean
     flood leaked (0.982 flooded at tol 96) — warm-toned stalk art on cool
     gray-green vignetted background is continuous in RGB distance. Fallback
     `fallback_cutout`: cool/neutral (r−b ≤ 12) pixels within Euclidean 96 of
     the corner-bg estimate flood from the border; warm art = foreground.
     Deterministic; both sheets cut cleanly (warm-mask ASCII-verified).
  2. **Alpha binarization in normalize** (≥ 4 → 255, < 4 → 0): LANCZOS
     softened thin roots/limb edges below alpha 128, breaking the bottom-row-90
     pin (ash_moth opaque bottom 83) and shifting opaque center-x on
     asymmetric silhouettes (stalk_s3 center-x 38). Binarization restores
     opaque bottom = paste-box bottom = row 90 for every sheet.
- Verify: `--filter FullyQualifiedName~SpriteCutoutTests` → 3/3 green;
  full `tests/Bloomfall.Game.Tests` → 132/132 green; `dotnet build
  BLOOMFALL.sln` → 0 errors.

done: cycle 1 green (SpriteCutoutTests 3/3; Game suite 132/132)
next: cycle 2 (AC 3 outline + baked contact shadow, red → green)

## 2026-12-25 — step 5 cycle 2 (dark outline + baked contact shadow, AC 3)

- RED: added `All27Sheets_DarkOutline_BoundaryDarkerThanInterior` (boundary =
  alpha ≥ 128 with a 4-neighbor alpha < 128, out-of-cell counts transparent;
  boundary mean L ≤ interior mean − 25, integer fixed-point luminance) and
  `All27Sheets_BakedContactShadow_BelowBottom` (row in (opaque_bottom, 96) with
  ≥ 3 px alpha ∈ [20, 200], L ≤ 110) to SpriteCutoutTests.cs. Assertion-red:
  no outline ring (boundary == interior on the cutout cards), no sub-128-alpha
  shadow pixels anywhere.
- GREEN: enabled the cycle-2 stages in cut.py main — `bake_shadow` (ellipse
  center (48, content_bottom − 1) = (48, 89) pinned, width max(24, content
  width), height 12, fill (20,16,24,110), GaussianBlur(3), composited under
  content) + `add_outline` (MaxFilter(5) 2 px dilation, ring = dilated −
  original mask, fill (16,14,20) alpha 255). Regenerated all 27 sheets.
- Deviation (recorded): shadow blur tail reached the bottom cell corners with
  alpha 4–11 (bloom/spire sheets), breaking AC 1's exact corner-alpha-0 probe
  → floored the shadow layer's alpha < 20 → 0 after the blur; the ~110-alpha
  core still lands in rows 93–95 for the AC 3 band probe (verified green).
- Verify: `--filter FullyQualifiedName~SpriteCutoutTests` → 5/5 green; full
  `tests/Bloomfall.Game.Tests` → 134/134 green; `dotnet build BLOOMFALL.sln`
  → 0 errors. No rim-light fallback needed (Risk 2): the dark-outline probe
  passed on all 27 sheets including the gray-ash family.

done: cycle 2 green (SpriteCutoutTests 5/5; Game suite 134/134)
next: cycle 3 (idempotency + full-bleed probe + full verification)

## 2026-12-25 — step 5 cycle 3 (idempotency + full-bleed probe + full verification, AC 4/AC 7)

- AC 4 idempotency pin: `python3 tools/sprite_cut/cut.py` run twice → all 27
  sha256 pairs byte-identical (sorted sha listings diff empty). Deterministic.
- Risk-3 full-bleed probe (PIL per sheet): bloom_s2 (2,16)-(93,92) 5452 px;
  bloom_s3 (2,33)-(93,92) 3585 px; bulb_s2 (2,26)-(93,92) 4360 px; bulb_s3
  (2,24)-(93,92) 4464 px; maw_s3 (2,26)-(93,92) 4189 px; spire_s3
  (2,3)-(93,92) 5656 px — all strictly inside the cell, all ≥ 400 opaque px.
  PASS; no additional fallback sheets. Fallback sheets overall: stalk_s0,
  stalk_s3 (chroma cut, cycle 1).
- Full verification (AC 7): `dotnet build BLOOMFALL.sln` 0 errors;
  Sim 309/309; Game 134/134; Tool 58/58 — all green.
- Diff scope: only tools/sprite_cut/cut.py, 27 res/sprites PNGs, new
  SpriteCutoutTests.cs (+ PROGRESS artifacts); src/Bloomfall.Sim and data/
  diffs empty.
- Godot smoke gate (diff touches src/Bloomfall.Game/**): SyncData → build →
  headless `Godot --headless .` (no `timeout` on macOS; engine killed after 8 s
  while still running). 0 error canaries (SCRIPT ERROR / Invalid set index /
  null instance / Cannot instantiate C# script); "Bloomfall sim tick" ×5
  (ticks 60–300). PASS.

done: full verification + impl-report.md
next: step 6a via orchestrator

## 2026-12-25 — step 6a (draft manual test plan)

Resume: worklog/brief read first; steps 1–5 done (impl-report.md: 3 cycles green,
deviations recorded — stalk_s0/stalk_s3 chroma fallback, alpha binarization, shadow
blur-tail floor; smoke gate PASS). Read story-plan.md (7 ACs), impl-plan.md,
impl-report.md; repo state re-verified by probe (branch sdlc/VIS-001-sprite-cutout-pass
@ 0f50201, dirty tree: cut.py M, 27 PNGs M, SpriteCutoutTests.cs ??, PROGRESS M;
`git diff --stat -- src/Bloomfall.Sim data` empty). M3a-007 test-plan TC-06 reused
as the GUI capture template (--sprite-qa + System Events bounds + screencapture -R in
points + titlebar crop rows 64..712 → 1152×648 + PIL ViewMath-port probes; host quirks
carried: no timeout(1), exit 143 expected, caffeinate). Boot.cs:243–273 re-read for
the hook's exact seeding (7 enemies at vents (12,0)/(23,8), Progress (i%4)*0.5,
speed 0.5, LeakDamage 0; bulb (11,8) fed ×2 → s2) and pinned log lines.

- test-plan.md written: 8 cases. TC-01/02/03 = AC 1/2/3 headless SpriteCutoutTests
  filters (corner-alpha-0 + strictly-inside bbox + row-count variation; center-x 42–54
  + opaque bottom ≥ 88 with bloom_s3-74 boundary pin; outline margin −25 + shadow band
  rows 93–95 alpha [20,200] L ≤ 110). TC-04 = AC 4 idempotency: disk sha256 snapshot →
  two cut.py runs → all 27 pairs byte-identical AND matching the snapshot (never
  git-checkout the sprites — HEAD holds the old cards) + worklog chroma-fallback grep
  (stalk_s0/stalk_s3). TC-05 = AC 5 + AC 7 gate sweep (build 0 errors; Sim/Game/Tool
  Failed: 0; SpriteCutoutTests 5/5; SpriteCoverageTests green). TC-06 = AC 6 GUI:
  --sprite-qa capture + 6 mechanical sub-checks (pinned log lines verbatim + 0 canaries;
  PNG exactly 1152×648; ≥ 200 mask px in each of 8 sprite windows; screen-scale
  silhouette-not-card row-count variation; mask-bbox fill ratio ≤ 0.75 vs old-card
  ≈ 0.81+ / new full-bleed 0.59–0.61; ≥ 10 outline px L ≤ 40 per window). TC-07 =
  regression diff-scope gate (Sim/data diff empty; allowed changed-file set). TC-08 =
  regression headless smoke (new PNGs import + boot, 0 canaries, ≥ 1 tick line).
- Evidence dir: PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/ (story-key dir per
  dispatch + PROGRESS/README; mapping from the story's PROGRESS/shared/VIS-001/evidence/
  noted in the plan for step 6b to record).
- Provenance: dispatch values copied verbatim (HEAD 0f50201; subjects story-plan.md
  84ebaeb4 + impl-plan.md e7c4b2c2 + impl-report.md 68d7f50b).

done: test-plan.md written
next: step 6b (manual QA execution via sdlc-manual-test)

## 2026-12-25 — step 6b (execute manual QA) — in progress

Env: SyncData synced; `dotnet build BLOOMFALL.sln` 0 warnings/0 errors; Debug build
clean; HEAD 0f50201 on sdlc/VIS-001-sprite-cutout-pass (dirty tree as-is).

done: TC-01 PASS (SpriteCutoutTests corners/silhouette 1/1, 32 ms)
done: TC-02 PASS (bottom-center anchor 1/1, 21 ms)
done: TC-03 PASS (outline + shadow 2/2, 92 ms)
done: TC-04 PASS (idempotency: run1==run2 27/27 sha pairs; disk snapshot==tool output;
  worklog chroma fallback ×2 names stalk_s0/stalk_s3; cut.py re-run twice, exit 0/0)
done: TC-05 PASS (build 0W/0E; Sim 309, Game 134, Tool 58 all Failed: 0 — exact step-5
  counts; SpriteCutoutTests 5/5; SpriteCoverageTests 5/5 green)
next: TC-06 (GUI --sprite-qa capture + PIL probes)

done: TC-06 FAIL — (a) PASS hook lines verbatim + 0 canaries (ticks 60..420);
  (b) PASS PNG 1152×648; (c) PASS all 8 windows ≥ 200 mask px (ventE windows
  count ground-lane texture — masks non-empty, so the empty-mask re-projection
  rule does not apply); (d) PASS row-count variation; (e) PASS fill ≤ 0.75;
  (f) FAIL strict L≤40 ring: ventN cinderling 158 PASS, ventE husk/spore_thief/
  burrower ring 0, bulb ring 0. Forensic layer-hiding matrix (v5/v6/v7 GUI dumps
  + scene dump): Ground_Lane MultiMesh batch is the necessary occluder — hiding
  it reveals ventE + bulb; hiding only tint or pushing lanes down 40 or lifting
  sprites to y=248 changes nothing; ventN renders through both but bottom-clipped
  ~8 px. Scene tree/textures/positions/transforms all verified correct
  (TC-06.scene-dump.log, ≤ 0.1 px vs projection formula). Bugs: BUG-01 (MAJOR,
  lane occlusion + ventN clipping), BUG-02 (MINOR, tint washes ring past L≤40).
  Evidence: TC-06.png (real screencapture, same defect), TC-06.gui-tick402..408/
  456_notint/474_notint_nolane, TC-06.v5/v6/v7 dumps + logs, TC-06.scene-dump.log,
  TC-06.pil.log. Temporary forensic scene tc06_dump.gd/.tscn deleted after runs.
done: TC-07 FAIL — `git diff --stat -- src/Bloomfall.Sim data` EMPTY (hard gate
  PASS). Porcelain classification: 27 sprite PNGs M + cut.py M +
  SpriteCutoutTests.cs ?? + PROGRESS/** = allowlisted PASS. Violations:
  src/Bloomfall.Game/View/EnemyView.cs M (whitespace-only re-indent,
  --ignore-all-space diff empty) and src/Bloomfall.Game/project.godot M (removes
  renderer/rendering_method="forward_plus"); both mtimes 16:58–16:59 — DURING
  step 6b, attributed to the long-open Godot editor (PID 81649); neither in
  impl-report files-changed. Editor left running per dispatch. Evidence TC-07.log.
done: TC-08 PASS — headless smoke exit 143 (SIGTERM, expected), `Bloomfall boot —
  run seeded` ×1, 5 `Bloomfall sim tick` lines, 0 canaries. Evidence TC-08.log.

done: step 6b execution complete — 6/8 cases PASS (TC-01..05, TC-08), TC-06 FAIL
  (f) + TC-07 FAIL (editor-induced scope violations); 2 bugs filed.
next: test-report.md written (step 6b artifact), then step 7 (sdlc-review)

## 2026-12-25 — step 5 QA-FAIL loop 1 (BUG-01 + BUG-02 fix, solo re-run)

Resume: worklog/brief read first. QA step 6b: TC-06 FAIL (f) + TC-07 FAIL;
BUG-01 (MAJOR, ventE cluster + bulb occluded by Ground_Lane, ventN bottom-
clipped), BUG-02 (MINOR, SoilTint washes ring past strict L≤40). Branch
unchanged (sdlc/VIS-001-sprite-cutout-pass @ 0f50201, dirty tree, nothing
committed).

- TC-07 churn: EnemyView.cs (whitespace re-indent) + project.godot (desktop
  renderer key stripped) reverted via git checkout at loop start.
- Forensic round 1 (QF-0..6, harness QaForensics.cs + qa_forensics.tscn,
  -- --sprite-qa): baseline/nolane/nobase/nomarkers/nodepthtest/prio/
  notint_nolane + qf_probe.py. Round 2 (QF2-0..6): baseline/onlylane/
  sprite_opaque/sprite_scissor/prio0_ctrl/nobillboard/lane_nomat + qf2_probe.py
  (72 pos lines; Godot 4.8 API fix AlphaScissor → AlphaScissorThreshold).
- Root cause confirmed: Sprite3D quads had NO MaterialOverride → default
  opaque priority-0 material loses the opaque-pass sort vs the Ground_Lane
  MultiMesh box batch in the row-8 region (onlylane: ventE mask=0; opaque/
  scissor overrides: mask=0). Transparency=Alpha moves quads to the transparent
  pass (drawn after opaque batches, per-fragment depth test) → prio0_ctrl
  ventE mask=973–4670. RenderPriority=10 additionally sorts sprites after the
  priority-0 SoilTint quad → ring wash fixed (round-1 prio dark 1442–2293 vs
  baseline 0).
- Fix (src/Bloomfall.Game/View/ViewSyncNode.cs only): new shared
  ViewSpriteMaterial = StandardMaterial3D { AlbedoTexture=texture,
  Transparency=Alpha, RenderPriority=10 } bound via MaterialOverride on both
  Sprite3D sites (EnemyViewNode._Ready, OrganismViewNode.ApplySprite). Sprite
  contract unchanged (FixedY, PixelSize, offset (0,48,0)).
- BUG-02 choice: neither (a) raise pin nor (b) reduce tint — prio 10 in the
  same fix restores the ring (QF3 baseline: husk ring 1527, burrower 1406,
  bulb 798, cinderling 1807 vs QA's 0/0/0/158; prio0_ctrl control husk ring 0).
  Strict L≤40 pin lives in QA probe/test-plan, not C# tests — pin untouched.
- QF3 fix-verification run: all 8 windows ≥ 200 mask px with strict rings;
  ventN bottom-clip resolved (dark 93→1807). Harness deleted after run.
- Editor churn recurred: QF3 GUI run stripped project.godot desktop renderer
  key again → ProjectConfigTests.Renderer_IsForwardPlus failed (133/134);
  line restored, git diff vs HEAD empty, headless run doesn't rewrite it.
- Full verification: build 0W/0E; Sim 309/309; Game 134/134; Tool 58/58.
  Smoke gate: SyncData → build → headless killed after 8 s (exit 143), 0
  canaries, "Bloomfall sim tick" ×5. PASS.
- impl-report.md appended with QA-FAIL loop 1 section (provenance header
  unchanged: 0f50201 + e7c4b2c2).

done: QA-FAIL loop 1 — BUG-01 + BUG-02 fixed, TC-07 churn repaired, full
  verification + smoke gate green
next: step 6b re-run (QA TC-06/TC-07 re-verification via orchestrator)

## 2026-12-25 — step 6b re-run (QA-FAIL loop 1 verification)

Resume: worklog/brief/test-plan/impl-report(QA-FAIL loop 1)/BUG-01/BUG-02 read
first. Env: SyncData synced; `dotnet build BLOOMFALL.sln` 0W/0E; Debug build
clean; HEAD 0f50201 on sdlc/VIS-001-sprite-cutout-pass (dirty tree as-is).
Fix verified in tree: ViewSyncNode.cs ViewSpriteMaterial (Transparency=Alpha,
RenderPriority=10) on both Sprite3D sites; EnemyView.cs + project.godot diffs
vs HEAD empty (TC-07 churn reverted by step 5).

done: TC-01 PASS (SpriteCutoutTests corners/silhouette 1/1, 29 ms)
done: TC-02 PASS (bottom-center anchor 1/1, 20 ms)
done: TC-03 PASS (outline + shadow 2/2, 36 ms)
next: TC-04 (idempotency double-run)
done: TC-04 PASS (idempotency: run1==run2 27/27 sha pairs; disk snapshot==tool
  output 27/27; worklog chroma fallback grep 3 hits, names stalk_s0/stalk_s3;
  cut.py re-run twice, exit 0/0)
done: TC-05 PASS (build 0W/0E; Sim 309, Game 134, Tool 58 all Failed: 0 — exact
  step-5 counts; SpriteCutoutTests 5/5; SpriteCoverageTests 5/5 green)
done: TC-06 PASS — TC-06R GUI capture (get_texture().get_image() via temp
  tc06_dump.tscn harness, elapsed 7.50 s, exit 0): (a) hook lines verbatim +
  0 canaries (ticks 60..420 logged); (b) PNG 1152x648; (c) all 8 windows
  >= 200 mask px (min husk/spore_thief ventE 1394); (d) row-count variation all
  windows; (e) fill <= 0.75 (max bulb 0.647); (f) strict L<=40 rings:
  cinderling 749, husk 758, ash_moth 749, burrower 771, corruptor 749,
  spore_thief 758, soloist 749, bulb 561, clusters 1310/842 — ventE cluster
  renders over lanes (BUG-01 fixed), ventN bottom-clip gone (mask 2944 vs
  1855 pre-fix), rings no longer tint-washed (BUG-02 fixed). Evidence
  TC-06R.png/.log/.pil.log + tc06r_probe.py. Harness deleted after run
  (tc06_dump.gd.uid leftover removed).
done: TC-07 PASS — git diff --stat -- src/Bloomfall.Sim data EMPTY (hard gate);
  EnemyView.cs + project.godot diffs vs HEAD EMPTY (step-5 churn repair holds;
  editor PID 84979 stripped the desktop renderer key at 20:18:25 mid-session —
  restored via git checkout, GUI run did not re-strip). Porcelain classification:
  allowlisted set + ViewSyncNode.cs M (sanctioned QA-FAIL loop-1 fix, impl-report
  §Loop-1 files changed) + addons/ ?? tooling junk (xo Xogot addon re-created by
  the running editor at 20:22 after deletion; GodotApplePlugins* engine-generated;
  untracked, exclude from step-7 commit). Evidence TC-07.log.
done: TC-08 PASS — headless smoke exit 143 (SIGTERM, expected), boot line ×1,
  5 sim tick lines (60–300), 0 canaries. Evidence TC-08.log.
next: test-report.md written (step 6b re-run artifact, verdict PASS), BUG-01/BUG-02 closed fixed-verified

## 2026-12-25 — step 7 (review, commit, PR)

Resume: worklog/brief/impl-plan/impl-report(incl. QA-FAIL loop 1)/test-report
(PASS 8/8)/bugs (both CLOSED fixed-verified)/story-plan (7 ACs) read first.
No prior commits on the branch (git log: HEAD 0f50201 = main base) — fresh
step-7 commit, no duplication.

- Re-verification (stale-assembly checklist): SyncData (res/data diff empty)
  → `dotnet build BLOOMFALL.sln` 0W/0E → Sim **309/309**, Game **134/134**
  (incl. SpriteCutoutTests 5/5 + ProjectConfigTests.Renderer_IsForwardPlus),
  Tool **58/58** — all Failed: 0.
- project.godot: the open editor had stripped the desktop renderer key again
  (same churn as QA 20:18); restored via `git checkout` before staging — diff
  vs HEAD empty; headless smoke run did not re-strip it.
- Headless smoke gate (diff touches src/Bloomfall.Game/**): Godot --headless
  killed after 8 s (expected timeout-kill); 0 canaries, `Bloomfall sim tick`
  ×5 (ticks 60–300). PASS.
- Boundaries: `git diff -- src/Bloomfall.Sim data` empty; no .import diffs;
  no stray forensic harness files; addons/ (xo 31 MB + GodotApplePlugins*,
  414 MB editor tooling junk) left untracked, excluded from the commit.
- Review findings: no BLOCKER/MAJOR. MINOR-1 sanctioned ViewSyncNode.cs
  deviation (QA-FAIL loop-1 fix, impl-report §Loop-1 + test-report allowlist);
  MINOR-2 recurring project.godot editor churn (repaired); NITs: cut.py no
  trailing newline, evidence-dir naming (story-key dir, mapping in
  test-report). All 7 ACs met per artifacts + re-verified probes.
- Committed: `17e668f` feat(sprites): alpha cutout pass … (120 files —
  cut.py, 27 PNGs, SpriteCutoutTests.cs, ViewSyncNode.cs, PROGRESS artifacts
  + evidence); `fa02392` docs(progress): record review commit SHA. Pushed
  `sdlc/VIS-001-sprite-cutout-pass` to origin.
- PR: https://github.com/Dmytro-Kupchenko1/towers/pull/25 (base main). CI
  best-effort check: build-test/data-sync/godot-boot pending (not blocking).
- review.md written (provenance 0f50201 + e7c4b2c2 + 2f224138 + b9ad3025,
  produced-at 2026-12-25 20:33); verdict APPROVED.
- Storyboard: state `code review` → `in test` with --pr set via
  `storyboard set` (orchestrator protocol).

done: review verdict APPROVED — commit 17e668f (+fa02392), PR #25 opened
next: none (step 7 complete)
