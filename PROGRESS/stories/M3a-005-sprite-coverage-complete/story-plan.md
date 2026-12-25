---
story-key: M3a-005-sprite-coverage-complete
step: 1
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/story.md
subject-revision: c0e08ca + a91f3ffa
produced-at: 2026-12-25 09:36
---

# Story Plan: M3a-005-sprite-coverage-complete

## Restated story

Audit finding D6: `src/Bloomfall.Game/res/sprites/` holds only 5 sprites — frames
bulb/maw/stalk at stage **s0 only** and enemies cinderling/husk. The other five
wave-reachable enemies (ash_moth, burrower, corruptor, spore_thief, soloist) have
no art, and growth-stage sprite swaps (ARCH §4.1) are unrenderable because only
s0 exists and `OrganismViewNode` never re-picks the sprite after `_Ready`. This
story cuts the missing sprites from the git-tracked concept sheets via the
existing deterministic `tools/sprite_cut/cut.py` pipeline, wires live stage-based
sprite selection with an s0 fallback + logged warning, and proves coverage with a
data-driven integrity test plus a GUI visual smoke. Sim stays untouched (view +
assets + tools story).

## Pinned decisions (for step 2/3 to consume)

- **D1 production pipeline:** extend `tools/sprite_cut/cut.py` (python3 + Pillow,
  committed region table, crop → flat-bg trim → 96×96 normalize → PNG; deterministic).
  Add `Soloist_Combat_Phases.jpeg` to `SHEETS`; replace the 5-entry `REGIONS` with a
  grid-derived table: frames sheet = 5 columns (bulb, stalk, maw, bloom, spire) ×
  4 stage rows (top row = s0) → 20 regions; roster sheet bottom row = 6 full bodies
  → cut ash_moth (3rd), burrower (4th), corruptor (5th), spore_thief (6th) (cinderling =
  1st, husk = 2nd already committed, unchanged); soloist = left third of
  Soloist_Combat_Phases.jpeg (base phase). M1-004 Risk-2 lesson applies: generous
  boxes + trim, then tighten after eyeballing; keep the sha256 printout.
- **D2 naming/layout:** `res/sprites/frames/<frame>_s<stage>.png` and
  `res/sprites/enemies/<id>.png` — exactly what `SpriteRegistry` already emits; no
  registry stem changes. 96×96 cell, 4 px pad (existing `CELL`/`PAD`).
- **D3 frame set = all 5 frames.json frames** (bulb, stalk, maw, bloom, spire) × s0–s3
  = 20 PNGs. GDD §15 MVP says "3 Frames" but `data/frames.json` carries 5, `F` cycles
  all 5 (`Boot.cs` AC 3 comment), and `Sim.PlantOrganism` accepts any catalog frame —
  the AC-4 walk over frames.json must cover 5×4. Superset of the story's 12-sheet
  minimum; bloom/spire columns exist on the sheet.
- **D4 siege_bellow exception:** `data/enemies.json` has 8 ids; the story counts
  "7 enemy types (6 + Soloist)" (GDD §15 MVP wording). siege_bellow never spawns in
  any of the 12 waves (verified against `data/waves/heartwood.json`), is post-MVP
  (ARCH §8 M3b: "Siege Bellow's knockback roar is post-MVP"), and has no figure in
  any concept sheet. The coverage test pins an explicit exception list
  `{ "siege_bellow" }` with that comment. Flagged for step 2.
- **D5 stage-swap wiring:** `SpriteTextures` gains a frame lookup that tries
  `_s{stage}`, and on miss (stage ≠ 0) retries `_s0` with a `GD.PrintWarn`
  (cache per (frame, stage) — fallback must not poison the s{stage} cache entry);
  `OrganismViewNode` re-picks its `Sprite3D` child when `GrowthStage` changes
  (`ViewSyncNode.SyncViews` sets `node.GrowthStage = view.GrowthStage` every sync;
  the node compares and swaps children on change). `SpriteRegistry` unchanged
  (already stage-suffixed). Enemies stay unsuffixed until M3b.
- **D6 PNG location / .import:** cut PNGs stay in `src/Bloomfall.Game/res/sprites/`
  (existing convention; SyncData owns only `data/` → `res/data` — sprites are art,
  not data). After the cut, run one headless Godot import pass so `.import` files
  exist for the new PNGs (existing sprites commit `.import` files); commit them.
- **D7 QA hook:** `Boot` gains a `--sprite-qa` cmdline hook mirroring the sanctioned
  `--scripted-loop` pattern (`OS.GetCmdlineUserArgs()`, user args after `--`): on
  `_Ready` seed one of each of the 7 wave-reachable enemy types (cinderling, husk,
  ash_moth, burrower, corruptor, spore_thief, soloist) at the vents, plant a bulb on
  the root ring, grant ≥ 20 Compost and issue two real `GameCommandFeedOrganism`s
  (10/stage, `data/fertility.json`) so one organism renders at s2; log a pinned line.
  Step 6b launches the GUI with this arg and `screencapture`s (M3a-004 TC-13 pattern:
  direct binary launch, no editor).
- **D8 soloist art note:** CONSISTENCY_AUDIT N2 reconciles the prompt to a "squat,
  bulbous Bulb-frame" Soloist, but `Soloist_Combat_Phases.jpeg` depicts a tall
  scythe warrior. The sheet is the canonical source art per the story; the
  readable-silhouette bar governs. Not a blocker; flagged for step 2.

## Acceptance criteria

1. **Enemy sprite coverage:** `src/Bloomfall.Game/res/sprites/enemies/` contains
   `ash_moth.png`, `burrower.png`, `corruptor.png`, `spore_thief.png`, `soloist.png`
   (96×96 RGBA, transparent, cut via `tools/sprite_cut/cut.py`); existing
   `cinderling.png`/`husk.png` unchanged.
2. **Frame stage coverage:** `src/Bloomfall.Game/res/sprites/frames/` contains
   `bulb/stalk/maw/bloom/spire` × `s0/s1/s2/s3` = 20 PNGs cut from
   `assets/Organism_Frames.jpeg` (5 columns × 4 rows, top row = s0).
3. **Stage-swap wiring:** `OrganismViewNode` renders `SpriteRegistry.PathForFrame`
   for the sim's current `GrowthStage` and swaps the sprite when the stage changes;
   a missing stage sheet falls back to s0 with a logged `GD.PrintWarn`; guarded
   `SpriteTextures` load means no magenta/missing-texture placeholder in a normal run.
4. **Data-integrity test** (`tests/Bloomfall.Game.Tests`, headless xunit): walks the
   canonical `data/enemies.json` + `data/frames.json` and asserts every enemy id
   except the pinned exception `{siege_bellow}`, and every frame id × stages 0–3,
   resolves through `SpriteRegistry` paths to an existing file on disk; pins the
   20-frame count on disk.
5. **Visual smoke (step 6b):** GUI run with `--sprite-qa` shows the 7 distinct enemy
   sprites and at least one growth-stage change (planted s0 bulb fed to s2 through
   the real feed path); screenshot + log evidence under
   `PROGRESS/shared/M3a-005-sprite-coverage-complete/evidence/`.
6. **Green gates:** `dotnet build BLOOMFALL.sln`; `dotnet test` on Sim + Game suites
   (Game.Tests currently 107/107 — new tests add to it); headless Godot boot with
   zero SCRIPT ERROR; `cut.py` run twice yields byte-identical sha256s.

## Scope

**In:** `tools/sprite_cut/cut.py` extension (sheets + region table); 22 new PNGs
(20 frames − 3 existing s0 + 5 enemies) + their `.import` files; `SpriteTextures`
frame fallback + warning; `OrganismViewNode`/`ViewSyncNode` stage re-pick; `Boot`
`--sprite-qa` hook; new/extended tests in `tests/Bloomfall.Game.Tests`.

**Out:** cinderling/husk re-cut (optional, keeps diff small); corpse-pile and
projectile sprites (M3a-007/M7); organ-graft visual variants per socket load (M4);
feral sprites (M5); soloist phase-variant swaps (sheet has 3 phases; cut base phase
only — phase swaps are M6-001); bloom/spire balance tuning; M7 juice/perfectionism
(GDD §12 breathing/idle animation).

## Touchpoints

- `tools/sprite_cut/cut.py` — extend `SHEETS` (+soloist) and `REGIONS` (grid-derived
  20 frame + 4 enemy + 1 soloist entries); keep determinism + sha256 printout.
- `src/Bloomfall.Game/res/sprites/frames/`, `.../enemies/` — 22 new PNGs + `.import`.
- `src/Bloomfall.Game/View/SpriteTextures.cs` — frame fallback (s{stage} → s0 + warn).
- `src/Bloomfall.Game/View/ViewSyncNode.cs` — `OrganismViewNode` stage-change re-pick;
  `ViewSyncNode` passes `GrowthStage` to the node each sync.
- `src/Bloomfall.Game/Scenes/Boot.cs` — `--sprite-qa` seed hook (mirrors
  `--scripted-loop`).
- `tests/Bloomfall.Game.Tests/` — new `SpriteCoverageTests.cs` (AC 4 walk + count
  pins); source-text pins for AC 3 (ViewNodeBindingTests pattern); extend
  `SpriteRegistryTests` stem pins for bloom/spire/s1–s3.
- Read-only: `data/enemies.json`, `data/frames.json`, `data/fertility.json`
  (feeding.compost_per_growth_stage = 10), `data/waves/heartwood.json` (wave
  reachability), `assets/*.jpeg` (source art, stays git-tracked).

## Dependencies & constraints

- `depends-on: M3a-003-25d-view-conversion` = `state: done` ✓ — its pins govern:
  YBillboard (`BillboardModeEnum.FixedY`) `Sprite3D`, `PixelSize` = world units per
  texel (`SpriteCellPx / texture width`), `SpriteQuadOffset (0, 48, 0)` bottom-center
  anchor, 96 px cell / 64 px tile, guarded `SpriteTextures` load (M0-003 bug-1 trap).
- GDD §6 (frames table; growth Sprout→Juvenile→Mature→Ancient, line 126), §7.1
  (feeding 10 Compost/stage, line 164), §10 (roster), §12 (palette: warm saturated
  organisms vs desaturated Ashen + ember-orange accent), §15 (MVP: 3 frames /
  6 enemies + Soloist).
- ARCHITECTURE §4.1 ("Organism growth = sprite/scale stage swaps"; entities as
  billboard sprites from `assets/`), §9 art-pipeline risk ("concept JPEGs are not
  sprites"), §10 Q2 (resolved by M3a-003: billboard).
- Boundaries: `Bloomfall.Sim` untouched (zero Godot deps, determinism); numbers live
  in `data/` (no hardcoded stage costs); view never mutates sim except via commands
  (the QA hook seeds state directly as a sanctioned test hook, M3-004 probe precedent).
- Stale-assembly checklist for every GUI run: SyncData → `dotnet build` → launch
  (direct binary / fresh Debug assembly), AGENTS.md AC 3.

## Risks & open questions

1. **Region boxes on concept sheets** — M1-004 Risk 2 materialized (generous boxes
   caught row-2 neighbors). Mitigation: generous boxes + flat-bg trim (existing
   pipeline), tighten after eyeballing, and a PIL contact-sheet montage reviewed in
   step 6b as the readability gate (bar: readable silhouettes at 64 px tile scale).
2. **siege_bellow exception** — AC-4 wording says "every enemy id"; enemies.json has
   8 ids. Pinned exception `{siege_bellow}` (never spawns in any wave, post-MVP per
   ARCH §8 M3b, no concept art). Flagged for step 2 to confirm.
3. **Soloist silhouette vs N2** — sheet art is a tall scythe warrior; audit N2 says
   squat bulbous. Sheet is canonical source art; readability bar governs. Flagged.
4. **`.import` generation** — new PNGs need `.import` files to match the committed
   convention; one headless import pass (`Godot --headless --path src/Bloomfall.Game
   --import`, or first headless boot) generates them; commit alongside PNGs. CI
   `godot-boot` imports headless anyway, but drift between committed and generated
   imports is a step-7 review trap.
5. **QA seed mechanics** — seeding 7 enemy types + a fed organism needs a concrete
   sim seam (vent loader spawn path vs direct `State.Enemies` seed; Compost wallet
   grant + two `FeedOrganism` calls). `--scripted-loop` and M3a-004's throwaway probes
   are the precedents; step 3 pins the exact calls.
6. **Suite-count churn** — Game.Tests 107/107 today; new tests raise the count. Record
   raw vs probe-excluded counts (M3a-004 deviation pattern) if probes are used.
7. **Frame-cycle vs coverage** — `F` cycles bulb→stalk→maw→bloom→spire; with D3 all 5
   frames have full s0–s3 art, so no frame can render the placeholder in a normal run.

## Suggested test strategy

- `tests/Bloomfall.Game.Tests` (Godot-side suite, headless xunit):
  - New `SpriteCoverageTests.cs`: RepoRoot walk (SpriteRegistryTests pattern) — parse
    canonical `data/enemies.json` + `data/frames.json`; assert disk existence per
    `SpriteRegistry` path for all enemy ids minus `{siege_bellow}` and all frames ×
    s0–s3; pin 20 frame PNGs + 7 enemy PNGs on disk; assert the 96×96 cell size of
    the new PNGs (PIL-free: read PNG IHDR width/height bytes or trust cut.py's
    normalize — step 3 decides).
  - Extend `SpriteRegistryTests`: stem pins for `bloom_s3`, `spire_s1` etc.
  - Source-text pins (ViewNodeBindingTests pattern — no Godot instantiation):
    `SpriteTextures` frame fallback calls s0 retry + `GD.PrintWarn`; `OrganismViewNode`
    swaps sprite on GrowthStage change; `ViewSyncNode` assigns `GrowthStage` to the node.
- Existing suites stay green: Sim 284/284, Game 107/107 (+ new), Tool 57/57.
- `cut.py` determinism: run twice, compare sha256s (script already prints them).
- Step 6b manual: GUI launch with `--sprite-qa`, `screencapture` window, contact-sheet
  montage review; headless boot grep for zero SCRIPT ERROR (stale-assembly checklist
  first).