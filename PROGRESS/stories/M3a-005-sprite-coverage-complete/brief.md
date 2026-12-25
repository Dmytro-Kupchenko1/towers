# Brief: M3a-005-sprite-coverage-complete

## Story

Cut the missing sprites so every wave-reachable enemy (7: cinderling, husk,
ash_moth, burrower, corruptor, spore_thief, soloist) and every frames.json frame
(5: bulb, stalk, maw, bloom, spire) × growth stages s0–s3 has real art under
`res/sprites/`, wire live stage-based sprite selection with an s0 fallback +
logged warning, prove coverage with a data-driven integrity test, and smoke it in
the GUI. View/assets/tools story — `Bloomfall.Sim` untouched.
Source: [story.md](story.md).

## Acceptance criteria

1. Enemy sprites for ash_moth, burrower, corruptor, spore_thief, soloist on disk
   (96×96, cut via tools/sprite_cut/cut.py); cinderling/husk unchanged.
2. Frame sprites bulb/stalk/maw/bloom/spire × s0–s3 = 20 PNGs from
   assets/Organism_Frames.jpeg (5 columns × 4 rows, top row = s0).
3. OrganismViewNode renders `_s{GrowthStage}` and swaps on stage change; missing
   stage sheet falls back to s0 with a logged GD.PrintWarn; no magenta placeholder.
4. Data-integrity test (tests/Bloomfall.Game.Tests): every enemy id in
   data/enemies.json except pinned exception {siege_bellow}, and every frame id ×
   s0–s3, resolves via SpriteRegistry to an existing file; pins 20-frame count.
5. Visual smoke (step 6b): GUI run with `--sprite-qa` shows 7 distinct enemy sprites
   + a fed s0→s2 stage change; evidence in PROGRESS/shared/M3a-005-…/evidence/.
6. Green gates: sln build, Sim+Game+Tool suites, headless boot zero SCRIPT ERROR,
   cut.py byte-identical across two runs.

## GDD excerpts

- §6 line 126: "**Growth:** Organisms planted as seeds. Between waves they grow
  stages (Sprout → Juvenile → Mature → Ancient)." (s0=Sprout … s3=Ancient cap,
  `Sim.FeedOrganism` caps at 3.)
- §7.1 line 164: "**Feeding:** 10 Compost per growth stage (Sprout → Juvenile →
  Mature → Ancient). Over-feeding trigger: >40 Compost in one tending phase."
  (= data/fertility.json `feeding.compost_per_growth_stage: 10`.)
- §10 roster (sprite subjects): Cinderling 20 Fast/2; Husk 90 armored/6; Ash Moth
  25 Fast/3 flying; Burrower 40 Medium/4; Corruptor 50 Slow/3; Spore Thief 30 Very
  fast/2; Siege Bellow 120 Slow/5 (post-MVP, never spawns); Soloist 300 Slow/25 boss.
- §12: "Art: Painterly, high-contrast. The tree and organisms are warm, saturated,
  almost too-alive; the Ashen is desaturated gray-ash with a single accent color
  (ember orange)." — the palette constraint for cut quality.
- §15 line 283 (MVP): "3 Frames / 9 Organs / 12 hand-authored grafts … 6 enemy
  types, 12-wave run … 1 Soloist boss" — the story's "7 enemy types" count.

## Architecture constraints

- §4.1: "entities as billboard sprites or 3D cutouts from the `assets/` concept
  sheets"; "Organism growth = sprite/scale stage swaps with sprout/unfurl/wilt VFX".
- §9 risk: "*2.5D art pipeline:* concept JPEGs are not sprites. Need a cut/rig pass
  … Budget it in M1, not M7." — this story is that budgeted pass, expanded.
- §10 Q2 (billboard vs 3D cutouts) resolved by M3a-003: YBillboard `Sprite3D`.
- M3a-003 pins: 64 px tile, 96 px sprite cell, `PixelSize` = world units per texel
  (`SpriteCellPx / texture.GetSize().X`), `SpriteQuadOffset (0, 48, 0)` bottom-center
  anchor, guarded `SpriteTextures.Get` (null on miss; placeholder quad must draw).
- Sim untouched; numbers from data/; view mutates sim only via commands (QA seed hook
  is a sanctioned test exception, M3-004 probe precedent).

## Consistency notes

- N2: Soloist art prompt reconciled to "squat, bulbous Bulb-frame body" — but
  assets/Soloist_Combat_Phases.jpeg depicts a tall scythe warrior. Sheet is canonical
  source art; readable-silhouette bar governs. Flagged, not blocking.
- No sprite/palette resolutions otherwise.

## Knowledge

- 2026-12-m3a-003-25d-view-conversion — D1–D4 + loop-1 pins: YBillboard Sprite3D,
  PixelSize world-units-per-texel trap, ortho size = full height, lighting/WorldEnv,
  suite counts Game 107 / Sim 284 / Tool 57.
- 2026-12-m1-004-wave-one-playable-loop — cut.py pipeline (Pillow only, committed
  region table, trim tol 28, 96×96 cell + 4 px pad, deterministic sha256); Risk 2:
  generous boxes caught neighbors — tighten after eyeballing; GUI clicks need JXA
  CoreGraphics injection, screenshots via `screencapture`.
- 2026-12-m3a-001-playable-loop-input — `--scripted-loop` cmdline hook pattern
  (`OS.GetCmdlineUserArgs`, args after `--`); InputMapper: `F` cycles frames in
  frames.json order (all 5), right-click = Feed (amount = fertility.json value).
- 2026-12-m3-004-enemy-roster-behaviors — movement dispatch per enemy type; enemy Ids
  cumulative across waves; throwaway QA probes sanctioned, revert/record pattern.
- 2026-12-m3a-004-soloist-minimal-boss — wave 12 = soloist + escorts; QaProbe pattern;
  GUI TC-13: SyncData + build, direct binary launch, full-screen screencapture.
- 2026-12-m3a-002-hud-fertility-soil — pure HudModel core; Godot Controls don't
  auto-size (irrelevant here but the HUD hint line surfaces feed rejections).

## Touchpoints

- tools/sprite_cut/cut.py — extend SHEETS (+Soloist_Combat_Phases.jpeg) and REGIONS
  (grid-derived: 20 frame cells, roster bodies 3–6, soloist left third).
- src/Bloomfall.Game/res/sprites/{frames,enemies}/ — 22 new PNGs + .import files.
- src/Bloomfall.Game/View/SpriteTextures.cs — frame fallback s{stage}→s0 + warn.
- src/Bloomfall.Game/View/ViewSyncNode.cs — OrganismViewNode stage re-pick; wrapper
  assigns GrowthStage each sync.
- src/Bloomfall.Game/Scenes/Boot.cs — `--sprite-qa` seed hook.
- tests/Bloomfall.Game.Tests/ — SpriteCoverageTests (new), SpriteRegistryTests
  (extend), ViewNodeBindingTests (source-text pins).
- Read-only data: enemies.json (8 ids), frames.json (5 frames), fertility.json
  (feed 10/stage), waves/heartwood.json (wave reachability; siege_bellow absent).

## Verification commands

- `python3 tools/sprite_cut/cut.py` (run twice; sha256s must match).
- `dotnet build BLOOMFALL.sln`
- `dotnet test tests/Bloomfall.Game.Tests` and `dotnet test tests/Bloomfall.Sim.Tests`
- Headless import/boot: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (kill after a few seconds; grep zero SCRIPT ERROR).
- GUI smoke: SyncData (`dotnet run --project tools/SyncData`) → build → launch GUI
  (`/Applications/Godot_mono.app/Contents/MacOS/Godot --path src/Bloomfall.Game -- --sprite-qa` or direct binary, stale-assembly checklist first) → `screencapture`.