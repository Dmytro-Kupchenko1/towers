---
story-key: M3a-005-sprite-coverage-complete
step: 3
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/story.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/story-plan.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/story-evaluation.md
subject-revision: c0e08ca + 5a17c00b + ed7dc537 + 961523aa
produced-at: 2026-12-25 09:51
---

# Implementation Plan: M3a-005-sprite-coverage-complete

## Repo facts verified for this plan (grounding)

- `tools/sprite_cut/cut.py`: python3 + Pillow only (Pillow confirmed available on
  this machine — `python3 -c "from PIL import Image"` works); `SHEETS` = frames +
  roster (2 entries); `REGIONS` = 5 committed hand-measured boxes (bulb_s0
  (220,120,380,300), stalk_s0 (720,80,300,300), maw_s0 (1160,120,320→340,320 as
  committed), cinderling (112,980,376,400), husk (552,860,360,520)); `CELL=96`,
  `PAD=4`, `BG_TOL=28`; crop → flat-bg trim → 96×96 normalize → PNG; sha256
  printout at the end. Run command: `python3 tools/sprite_cut/cut.py`.
- Sheet dimensions (verified): `Organism_Frames.jpeg` = 2688×1512,
  `The_Ashen_Basic_Roster.jpeg` = 2688×1512, `Soloist_Combat_Phases.jpeg` =
  2688×1512.
- `SpriteRegistry` (View/SpriteRegistry.cs): `PathForFrame` →
  `res://res/sprites/frames/{id}_s{stage}.png`; `PathForEnemy` →
  `res://res/sprites/enemies/{id}.png`. D2 stems already emitted — no registry
  change.
- `SpriteTextures` (View/SpriteTextures.cs): caches per key
  `{kind}/{id}/s{stage}`, `ResourceLoader.Exists` guard, null on miss, **no
  fallback today**.
- `ViewSyncNode.cs`: `ViewSync.Sync` (pure core, View/ViewSync.cs lines
  184–186) already sets `view.GrowthStage = organism.GrowthStage` **every sync**
  — the core is fine. The defect is wrapper-side: `SyncViews` sets
  `node.GrowthStage` only at node creation (lines 77–82), and
  `OrganismViewNode` is a plain `int GrowthStage` field picked once in `_Ready`
  (no re-pick). `CorpsePileViewNode.Members` (change-detecting property, lines
  269–280) is the in-file precedent for the setter pattern.
- `Boot.cs`: `--scripted-loop` hook at line 205 —
  `OS.GetCmdlineUserArgs().Contains("--scripted-loop")`, user args follow `--`.
  Plant seam: `_mapper.ResolveClick(new Vec2i(11, 8), ...)` →
  `Sim.PlantOrganism(new GameCommandPlantOrganism(tile, frameId, new[]{"thorn"}))`.
  Feed seam: `Sim.FeedOrganism(new GameCommandFeedOrganism(tile, amount))`.
  Compost grant: `State.Compost.Grant(int)` (CompostWallet.cs line 13).
  `LoadCompostPerGrowthStage(_run.DataDir)` already exists in Boot (= 10 from
  fertility.json).
- Sim spawn precedent (Sim.cs lines 989–1007): `State.Enemies.Add(new Enemy {
  Id, TypeId, Hp, LeakDamage, SpeedTilesPerSec, Movement, Armor, IsBoss, Tile,
  Progress })` — direct seeding is the sanctioned QA-probe pattern (M3-004 /
  M3a-004). `data/maps/heartwood.json` vents: north (12,0), east (23,8) — only
  2 vents, so the QA hook spreads enemies across both vent tiles with Progress
  offsets.
- `data/enemies.json`: 8 ids (cinderling, husk, ash_moth, burrower, corruptor,
  spore_thief, siege_bellow, soloist). `data/frames.json`: 5 frames (bulb,
  stalk, maw, bloom, spire).
- Tests: `SpriteRegistryTests.RepoRoot()` walks up to `BLOOMFALL.sln`;
  `res://` maps to `src/Bloomfall.Game/` (disk = `root/src/Bloomfall.Game/<path
  after res://>`). `ViewNodeBindingTests` source-text pin pattern: read
  `src/Bloomfall.Game/View/*.cs` as text, brace-matched `ClassBody`, regex
  contains — no Godot instantiation. Game.Tests references the Game project
  (SpriteRegistryTests imports `Bloomfall.Game.View`).
- Existing `.import` files are committed (cinderling.png.import, bulb_s0.png.import
  etc.), default texture params (`compress/mode=0`, `mipmaps/generate=false`,
  `process/fix_alpha_border=true`); `.import` is NOT gitignored (verified via
  `git check-ignore`). `.godot/` is gitignored — only `.import` + `.png` commit.
- Current suite counts: Game 107, Sim 284, Tool 57.

## D1 region-table pin (grid-derived, committed in cut.py)

Grid math (integer division of the 2688×1512 sheets), generous full-cell boxes +
existing flat-bg trim (M1-004 Risk-2 lesson: tighten after eyeballing):

- **Frames sheet** (5 cols × 4 rows): `colW = 2688 // 5 = 537`, `rowH = 1512 // 4
  = 378`. Cell (col c, row r) = `(x = c*537, y = r*378, w = 537, h = 378)`.
  Columns: bulb=0, stalk=1, maw=2, bloom=3, spire=4. Rows: s0 = top (row 0) …
  s3 = row 3.
  - Keep the 3 committed hand-measured s0 boxes unchanged (bulb_s0, stalk_s0,
    maw_s0 — byte-stable, story scope counts them as existing).
  - Add 17 grid cells: bulb/stalk/maw × s1–s3 (9) + bloom/spire × s0–s3 (8).
- **Roster sheet** bottom row, stride derived from the 2 committed boxes:
  `stride = 552 − 112 = 440`; body i (0-based) = `(x = 112 + i*440, y = 860,
  w = 440, h = 520)` (husk's box shape). Add: ash_moth i=2 → (992,860,440,520),
  burrower i=3 → (1432,860,440,520), corruptor i=4 → (1872,860,440,520),
  spore_thief i=5 → (2312,860,440,520). cinderling/husk boxes unchanged.
- **Soloist sheet**: 3 phases across 2688 px → left third = base phase:
  `(0, 0, 896, 1512)` → `enemies/soloist`.
- `SHEETS` gains `"soloist": "Soloist_Combat_Phases.jpeg"`.
- New PNGs total: 17 frames + 4 enemies + 1 soloist = **22** (matches story
  scope: 20 frames − 3 existing s0 + 5 enemies, of which cinderling/husk already
  exist → 22 new files).
- After the cut, the implementer eyeballs a PIL contact sheet of the 22 new PNGs
  (one throwaway `python3 -c` montage or opening the PNGs) before committing;
  tighten boxes if row/column bleed appears. The step-6b montage is the final
  readability gate (bar: readable silhouettes at 64 px tile scale, GDD §12
  palette — no perfectionism, that's M7).

## Criterion → test map

| AC | Test(s) |
|----|---------|
| AC 1 enemy sprites on disk (5 new, 96×96) | `SpriteCoverageTests.EnemySprites_AllWaveReachable_ExistOnDisk` + `…_ArePadded96x96` (new file `tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs`) |
| AC 2 frame sprites 5×4 = 20 on disk | `SpriteCoverageTests.FrameSprites_AllFramesAllStages_ExistOnDisk` + `…_PinTwentyFramePngs` |
| AC 3 stage-swap wiring + s0 fallback + warn | `SpriteWiringTests` (new file, source-text pins, ViewNodeBindingTests pattern): `SpriteTextures_FrameFallbackToS0_WithWarn`; `OrganismViewNode_RepicksSpriteOnGrowthStageChange`; `SyncViews_AssignsGrowthStageEverySync`; `OrganismViewNode_PlaceholderQuadPreserved`; plus headless `ViewSyncTests.OrganismView_GrowthStageUpdatesOnFeed` (pure-core regression pin) |
| AC 4 data-integrity test | `SpriteCoverageTests.DataDrivenWalk` — parses canonical `data/enemies.json` + `data/frames.json`, asserts disk existence per `SpriteRegistry` path for every enemy id except pinned `{siege_bellow}` (comment: never spawns in any of the 12 waves, post-MVP per ARCH §8 M3b, no concept art) and every frame × s0–s3 |
| AC 5 visual smoke (`--sprite-qa`) | `SpriteQaHookTests` (source-text pins on Boot.cs): hook detected via `OS.GetCmdlineUserArgs()`, seeds 7 enemy types, grants Compost + two `GameCommandFeedOrganism`s; GUI screenshot evidence is step 6b manual |
| AC 6 green gates | finish cycle: `dotnet build BLOOMFALL.sln`; `dotnet test` ×3 suites; `python3 tools/sprite_cut/cut.py` run twice → identical sha256s; headless Godot boot zero SCRIPT ERROR |

96×96 pin without PIL in xunit: read the PNG IHDR width/height (big-endian
uint32 at byte offsets 16/20 of the file, after the 8-byte signature) in
`SpriteCoverageTests` — pin this convention in the test's doc comment.

Test path convention (pinned): tests walk to repo root via `BLOOMFALL.sln`
(SpriteRegistryTests pattern); canonical data is repo-root `data/*.json` (this
story changes no data/, so res/data and data/ are identical — tests read
repo-root `data/`); sprite disk path = `<root>/src/Bloomfall.Game/` + registry
path minus `res://`.

## TDD cycles

4 cycles → **step 5 runs in split-orchestrator mode** (≥4 cycles). Binary asset
generation is a legitimate cycle: RED = integrity test fails on missing files,
GREEN = cut.py run + PNG/.import commit.

- [ ] **Cycle 1: sprite asset cuts (AC 1, AC 2, AC 4, cut determinism)**
  - Failing test: new `tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs` —
    data-driven walk (AC 4): parse `data/enemies.json` (8 ids) and
    `data/frames.json` (5 frames); assert `res/sprites/enemies/<id>.png` exists
    for all ids except pinned `{ "siege_bellow" }`; assert
    `res/sprites/frames/<frame>_s<0..3>.png` exists for all 5 frames; pin exactly
    20 frame PNGs + 7 enemy PNGs on disk; pin 96×96 via PNG IHDR bytes on all 27
    sprites. RED today: 17 frame PNGs (bloom/spire × s0–s3, bulb/stalk/maw ×
    s1–s3) + 5 enemy PNGs (ash_moth, burrower, corruptor, spore_thief, soloist)
    are missing.
  - Minimal implementation: extend `tools/sprite_cut/cut.py` per the D1 pin
    above (SHEETS + soloist; REGIONS += 22 grid-derived entries; keep the 5
    committed boxes and the trim/normalize/sha256 machinery unchanged). Run
    `python3 tools/sprite_cut/cut.py`; eyeball the 22 new PNGs (contact sheet);
    commit the 22 PNGs. Then run one headless Godot import pass
    (`cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot
    --headless .`, kill after a few seconds) to generate `.import` files for the
    new PNGs and commit them (default texture params — verified committed imports
    use defaults; `.import` files are not gitignored). Do NOT commit `.godot/`.
  - Data changes: none (data/ untouched → no SyncData needed for tests/headless).
  - Verify: `dotnet test tests/Bloomfall.Game.Tests --filter SpriteCoverage`
    RED → GREEN; `dotnet test tests/Bloomfall.Game.Tests` full suite green;
    `python3 tools/sprite_cut/cut.py` twice → sha256 lists identical (AC 6
    determinism pin).

- [ ] **Cycle 2: SpriteTextures s0 fallback + warn (AC 3, part 1)**
  - Failing test: new `tests/Bloomfall.Game.Tests/SpriteWiringTests.cs` —
    source-text pins (ViewNodeBindingTests pattern, read
    `src/Bloomfall.Game/View/SpriteTextures.cs` as text):
    `SpriteTextures_FrameFallbackToS0_WithWarn` asserts the frame branch retries
    `SpriteRegistry.PathForFrame(id, 0)` (or `PathFor("frame", id, 0)`) on a
    stage>0 miss and contains `GD.PrintWarn`. RED today: no fallback, no warn.
  - Minimal implementation: `SpriteTextures.Get` frame branch — on miss with
    `growthStage > 0`, try the s0 path; if found, `GD.PrintWarn`
    (e.g. `"sprite fallback: {frameId} s{stage} missing → s0"`) and cache the
    result **under the requested key** `{kind}/{id}/s{stage}` (cache-poisoning
    rule from story-evaluation: the fallback texture caches under its own s{stage}
    key; the s0 entry keeps independent semantics; a missing s0 still caches null
    → placeholder path). Enemy branch unchanged (stage ignored).
  - Data changes: none.
  - Verify: `dotnet test tests/Bloomfall.Game.Tests --filter SpriteWiring`
    RED → GREEN; full Game suite green (Sim untouched).

- [ ] **Cycle 3: OrganismViewNode stage re-pick + wrapper assignment (AC 3, part 2)**
  - Failing test: extend `SpriteWiringTests` (same file):
    `OrganismViewNode_RepicksSpriteOnGrowthStageChange` — source pin on
    `ViewSyncNode.cs`: `OrganismViewNode` declares a change-detecting
    `GrowthStage` property (CorpsePileViewNode.Members pattern) that swaps the
    sprite child on change; `SyncViews_AssignsGrowthStageEverySync` — the
    organism sync loop assigns `node.GrowthStage = view.GrowthStage` every sync
    (not only at creation); `OrganismViewNode_PlaceholderQuadPreserved` — the
    null-texture placeholder quad path still exists (M0-003 bug-1 trap). Plus
    headless regression pin in `tests/Bloomfall.Game.Tests/ViewSyncTests.cs`:
    `OrganismView_GrowthStageUpdatesOnFeed` — build a Run, plant a bulb, feed it
    to s2 via `FeedOrganism`, `ViewSync.Sync` → assert `view.GrowthStage == 2`
    (passes today — the pure core already propagates; it pins the contract the
    wrapper fix depends on). RED today: OrganismViewNode is a plain field,
    SyncViews assigns only at creation.
  - Minimal implementation: `ViewSyncNode.cs` — convert `OrganismViewNode.GrowthStage`
    to a change-detecting property; on change, remove the old sprite child and
    re-run the `SpriteTextures.Get("frame", FrameId, GrowthStage)` pick (sprite
    or placeholder); in `ViewSyncNode.SyncViews`'s organism loop, set
    `node.GrowthStage = view.GrowthStage` every sync (mirroring the
    `pileNode.Members = view.Members` line). `ViewSync` core untouched.
  - Data changes: none.
  - Verify: `dotnet test tests/Bloomfall.Game.Tests --filter SpriteWiring`
    RED → GREEN; `dotnet test tests/Bloomfall.Game.Tests --filter ViewSync`
    green; full Game suite green.

- [ ] **Cycle 4: Boot `--sprite-qa` hook (AC 5, headless half)**
  - Failing test: new `tests/Bloomfall.Game.Tests/SpriteQaHookTests.cs` —
    source-text pins on `src/Bloomfall.Game/Scenes/Boot.cs` (SceneBindingTests
    pattern): `SpriteQaHook_DetectedFromCmdlineUserArgs` asserts
    `OS.GetCmdlineUserArgs().Contains("--sprite-qa")` (mirrors the
    `--scripted-loop` line); `SpriteQaHook_SevensSevenEnemyTypes` asserts the 7
    wave-reachable ids (cinderling, husk, ash_moth, burrower, corruptor,
    spore_thief, soloist) are seeded; `SpriteQaHook_FeedsBulbToS2` asserts a
    Compost grant + two `GameCommandFeedOrganism` calls at the fertility.json
    per-stage amount and a pinned log line. RED today: no hook.
  - Minimal implementation: `Boot._Ready` (after the `--scripted-loop` block,
    independent flag `_spriteQa`): detect the arg; seed 7 enemies directly into
    `_run.Sim.State.Enemies` (M3-004/M3a-004 sanctioned probe pattern — the sim
    spawn code at Sim.cs 989–989 is the shape): `new Enemy { Id = 9001+i, TypeId
    = <id>, Tile = alternating Grid.Vents tiles ((12,0)/(23,8) on heartwood),
    Progress = (i % 4) * 0.5f, Hp = 100, LeakDamage = 0 (no defeat during the
    screenshot window), SpeedTilesPerSec = 0.5f (slow march keeps sprites
    on-screen), Movement = "ground" }`; plant a bulb through the real mapper
    seam (`_mapper.ResolveClick(new Vec2i(11, 8), ...)` →
    `PlantOrganism(..., "bulb", new[]{"thorn"})`, same tile as scripted-loop);
    `_run.Sim.State.Compost.Grant(20)`; two
    `_run.Sim.FeedOrganism(new GameCommandFeedOrganism(tile,
    LoadCompostPerGrowthStage(_run.DataDir)))` calls (10+10 = s2; 20 ≤ the >40
    over-feed latch, safe); log the pinned line
    `GD.Print("Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2")`
    (step 6b greps it). No `_Process` scripting — the hook seeds once in
    `_Ready` and the normal real-time path runs (GUI smoke).
  - Data changes: none.
  - Verify: `dotnet test tests/Bloomfall.Game.Tests --filter SpriteQa` RED →
    GREEN; headless boot with the flag: `cd src/Bloomfall.Game &&
    /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --sprite-qa`
    (kill after a few seconds) → pinned line present, zero SCRIPT ERROR; full
    Game suite green.

- [ ] **Finish (split-orchestrator finish dispatch):** full verification +
  `impl-report.md`:
  - `dotnet build BLOOMFALL.sln`
  - `dotnet test tests/Bloomfall.Sim.Tests` (expect 284, unchanged — Sim
    untouched), `dotnet test tests/Bloomfall.Game.Tests` (107 + ~9 new),
    `dotnet test tests/Bloomfall.Tool.Tests` (57, unchanged).
  - `python3 tools/sprite_cut/cut.py` twice → byte-identical sha256s (AC 6).
  - Headless boot (no flag and with `-- --sprite-qa`) → zero SCRIPT ERROR;
    confirm all 27 sprite PNGs + their `.import` files are committed and
    `.godot/` is not.
  - Contact-sheet montage review of the 22 new PNGs (readable silhouettes at
    64 px, GDD §12 palette sanity).
  - Suite-count bookkeeping: record raw Game count (M3a-004 deviation pattern).
  - GUI smoke with `--sprite-qa` + `screencapture` is **step 6b** (sdlc-manual-
    test), not step 5 — the hook exists and is headless-verified here.

## Branch

`sdlc/M3a-005-sprite-coverage-complete` (4 cycles → split-orchestrator mode:
sdlc-test-implementer RED / sdlc-code-implementer GREEN per cycle).

## Verification commands (full list)

- `dotnet build BLOOMFALL.sln`
- `dotnet test tests/Bloomfall.Sim.Tests`
- `dotnet test tests/Bloomfall.Game.Tests`
- `dotnet test tests/Bloomfall.Tool.Tests`
- `python3 tools/sprite_cut/cut.py` (twice; compare sha256 output)
- Headless: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (kill after a few seconds; grep zero SCRIPT ERROR); with flag: append `. -- --sprite-qa`
- SyncData (`dotnet run --project tools/SyncData`): **not needed in step 5** —
  the plan touches no `data/` files; required only for the step-6b GUI run
  (stale-assembly checklist: SyncData → build → fresh assembly/binary launch,
  AGENTS.md AC 3).
- Godot smoke gate: **ACTIVE** (diff touches View/ + res/sprites/ + Boot.cs).

## Out of scope for this task

- cinderling/husk re-cut (optional per story; keeps the diff small — their
  committed boxes stay byte-stable).
- Corpse-pile and projectile sprites (M3a-007/M7); organ-graft visual variants
  per socket load (M4); feral sprites (M5).
- Soloist phase-variant swaps (sheet has 3 phases; cut base phase only — phase
  swaps are M6-001); bloom/spire balance tuning; M7 juice/perfectionism (GDD §12
  breathing/idle animation).
- Any `Bloomfall.Sim` change (growth stage already exists; determinism contract
  untouched — no new RNG, no transcendentals; this story is view + assets +
  tools + tests only).

## Risks / fallbacks

1. **Region-box bleed (M1-004 Risk 2, materialized once):** grid boxes are
   full-cell (537×378 frames / 440×520 roster / 896×1512 soloist third) + the
   existing flat-bg trim; if a cell catches a neighbor, tighten that box in
   `REGIONS` and re-run — the cut is deterministic, so re-running is cheap.
   Eyeball before commit; step-6b montage is the final gate.
2. **`.import` drift (story Risk 4):** commit the `.import` files generated by
   the headless import pass alongside the PNGs; step 7 review checks committed
   vs generated imports match. `.godot/` stays gitignored.
3. **Cache poisoning (D5):** the s0 fallback for key (frame, sN) caches under
   its own s{stage} key; the s0 entry keeps independent semantics; a missing s0
   still falls through to the placeholder quad (guarded load, M0-003 bug-1).
4. **QA seed mechanics:** only 2 vents on heartwood — enemies alternate vent
   tiles with Progress offsets and slow speed (0.5 t/s) + LeakDamage 0 so the
   screenshot window shows 7 distinct sprites without a defeat. If overlap
   reads poorly in 6b, spread Progress further (hook-only tweak).
5. **Suite-count churn:** Game.Tests 107 → ~116; record raw counts in
   impl-report (M3a-004 deviation pattern).
6. **Soloist silhouette vs N2 (D8):** sheet-governs approved; non-blocking
   follow-up — record the N2-vs-sheet divergence in `PROGRESS/knowledge/` (and
   optionally a CONSISTENCY_AUDIT row) so M6-001 phase swaps don't re-litigate.
   Not a step-5 blocker.
7. **Frame-cycle vs coverage:** `F` cycles all 5 frames and D3 cuts 5×4, so no
   frame can render the placeholder in a normal run — the AC-3 "no magenta"
   claim holds by construction.