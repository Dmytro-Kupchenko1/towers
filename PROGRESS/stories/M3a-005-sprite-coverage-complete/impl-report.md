---
story-key: M3a-005-sprite-coverage-complete
step: 5
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-plan.md
subject-revision: c0e08ca + 9eeadd9d
produced-at: 2026-12-25 11:11
---

# Implementation Report: M3a-005-sprite-coverage-complete

## Summary

Shipped sprite coverage complete: 20 frame sheets (5 frames × s0–s3) + 7 wave-reachable
enemy bodies (cinderling, husk committed; ash_moth, burrower, corruptor, spore_thief,
soloist new), SpriteTextures s0-fallback with warning, OrganismViewNode growth-stage
sprite re-pick wired through SyncViews, and a Boot `--sprite-qa` screenshot hook.
4 TDD cycles (split-orchestrator mode), each RED-confirmed then GREEN-confirmed and
independently re-verified by the orchestrator. Sim and data/ untouched.

## Branch

`sdlc/M3a-005-sprite-coverage-complete` (from main @ c0e08ca). No commits — step 7
owns the commit; all changes uncommitted.

## Cycles executed

| Cycle | Test (RED) | RED evidence | GREEN evidence | Verify (orchestrator re-run) |
|---|---|---|---|---|
| 1 | `SpriteCoverageTests` (5 tests) | assertion-red: 5 failed / 0 passed — exactly the plan's 22 missing PNGs (17 frames + ash_moth/burrower/corruptor/spore_thief/soloist) + count pin 3≠20 frame PNGs | cut.py extended (soloist sheet + 22 grid-derived/eyeball-tightened regions); 22 PNGs + 22 `.import` via headless Godot import pass; Game suite 112/112, filter 5/5; 5 committed PNGs byte-stable; cut.py double-run sha256 identical | 112/112 pass re-run; artifacts + byte-stability + sha256 diff independently verified |
| 2 | `SpriteWiringTests.SpriteTextures_FrameFallbackToS0_WithWarn` | assertion-red: 1 failed / 0 passed — no `growthStage > 0` guard, no fallback, no `GD.PrintWarn` | SpriteTextures.cs D5 s0 fallback (frame miss at stage>0 → `PathForFrame(id,0)` retry, warn, cache under requested key); Game suite 113/113, filter 1/1 | fallback per D5 verified; 113/113 re-run; sln build 0 errors |
| 3 | `SpriteWiringTests` +3 pins, `ViewSyncTests` +1 regression | assertion-red: 2 failed (plain-field pin; SyncViews creation-only pin) / 2 passed; ViewSync 11/11; full suite 117 = 113 + 4 new | ViewSyncNode.cs: change-detecting `GrowthStage` property (CorpsePileViewNode.Members mirror, `_ready` guard) + `ApplySprite()` re-pick with placeholder guard; SyncViews per-sync `(OrganismViewNode)view.Node` assignment; ViewSync core untouched; 117/117, SpriteWiring 4/4, ViewSync 11/11 | diff clean; 117/117 + 4/4 + 11/11 re-run; warning parity proven (38 pre-existing, identical with/without) |
| 4 | `SpriteQaHookTests` (3 tests) | assertion-red: 3 failed / 0 passed — no `--sprite-qa`, no enemy ids, no Compost grant | Boot.cs hook: 7 enemies seeded at heartwood vents (12,0)/(23,8), bulb planted via mapper seam at (11,8), `Compost.Grant(20)` + 2× `FeedOrganism` (10 each) = s2, literal pinned log line; Game suite 120/120, filter 3/3; headless boot with flag: 0 SCRIPT ERROR, pinned line verbatim | hook clean; 120/120 + 3/3 re-run; flagged headless boot re-run by orchestrator: pinned line verbatim, plant ok=True |

## Files changed

- `tools/sprite_cut/cut.py` — soloist sheet added; 22 regions (17 frames + 4 roster bodies + soloist); grid-derived boxes eyeball-tightened; trim/normalize/sha256 machinery untouched (5 committed boxes byte-stable).
- `src/Bloomfall.Game/View/SpriteTextures.cs` — D5 s0 fallback on frame miss (stage>0), warn via `SpriteWarnLog` shim → `Godot.GD.PushWarning`, cache under requested `{kind}/{id}/s{stage}` key (D5 cache-poisoning rule); enemy branch unchanged.
- `src/Bloomfall.Game/View/ViewSyncNode.cs` — `OrganismViewNode.GrowthStage` plain field → change-detecting property with `ApplySprite()` re-pick (placeholder quad preserved); `SyncViews` assigns GrowthStage every sync via the sanctioned `(OrganismViewNode)view.Node` mirror.
- `src/Bloomfall.Game/Scenes/Boot.cs` — `--sprite-qa` hook (independent flag; 7-enemy seed at vents, bulb plant, compost grant + 2 feeds to s2, pinned log line).
- `tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs` (new, 5), `SpriteWiringTests.cs` (new, 4), `SpriteQaHookTests.cs` (new, 3); `ViewSyncTests.cs` (+1 regression pin).
- `src/Bloomfall.Game/res/sprites/frames/` — 17 new PNGs + `.import` (bloom_s0–s3, bulb_s1–s3, maw_s1–s3, spire_s0–s3, stalk_s1–s3); `enemies/` — 5 new PNGs + `.import` (ash_moth, burrower, corruptor, spore_thief, soloist). Disk totals: 20 frame PNGs + 20 `.import`, 7 enemy PNGs + 7 `.import` (27 + 27).
- Bookkeeping: `PROGRESS/INDEX.md`, `story.md` modified; story docs (brief/story-plan/impl-plan/evaluations/worklog/pipeline.json) untracked.

## Data changes

None — `data/` untouched (verified: empty diff vs c0e08ca). No SyncData needed in step 5; step 6b GUI run will need it.

## Full verification (finish-run, fresh)

- `dotnet build BLOOMFALL.sln` → Build succeeded, 0 errors, 0 warnings.
- `dotnet test tests/Bloomfall.Sim.Tests` → **308 passed, 0 failed** (see deviation: pack expected 284; Sim untouched here).
- `dotnet test tests/Bloomfall.Game.Tests` → **120 passed, 0 failed** (baseline 107 + 13 new: SpriteCoverage 5, SpriteWiring 4, SpriteQaHook 3, ViewSync +1) — matches plan exactly.
- `dotnet test tests/Bloomfall.Tool.Tests` → **57 passed, 0 failed** (unchanged).

## Determinism gate (AC 6)

`python3 tools/sprite_cut/cut.py` run twice → outputs byte-identical (54 lines: 27 cut
+ 27 sha256; `diff` clean; saved `/tmp/bloomfall-m3a005-finish/sha1.txt` vs `sha2.txt`).
The 5 committed PNGs (bulb_s0/stalk_s0/maw_s0/cinderling/husk) remain byte-stable
(no tracked-PNG modifications after the re-runs).

## Godot smoke gate (AC 1 — active, diff touches src/Bloomfall.Game/**)

Headless boots from `src/Bloomfall.Game`, background + kill (~8s; macOS has no `timeout`), exit 143 (SIGTERM, expected):

- **Plain** (`--headless .`): 0 `SCRIPT ERROR`, 0 `Invalid set index`, 0 `null instance`, 0 `Cannot instantiate C# script`; `Bloomfall sim tick` present (ticks 60–300).
- **Flagged** (`--headless . -- --sprite-qa`): same canaries 0; sim ticks present; pinned line verbatim: `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2`; plus `Bloomfall sprite QA — plant (11,8) ok=True`.

Logs: `/tmp/bloomfall-m3a005-finish/smoke-plain.log`, `smoke-qa.log`.

## Montage verdict (22 new PNGs, ~64px tile scale)

Contact sheet `/tmp/bloomfall-m3a005-finish/montage-22-new.png` reviewed: all 22
silhouettes readable at tile scale. Growth ladder bulb→stalk→maw→bloom→spire s0→s3
reads clean (glowing-eye bulb → leafy stalk → toothed maw → lotus bloom → spiked
ember-node spire). GDD §12 palette consistent: Ashen roster desaturated gray-ash +
ember-orange accents (spore_thief spore, soloist coat); organisms warm/saturated
green-gold. Known accepted bleed: maw_s3 right / bloom_s3 left root interlace (per
plan; perfectionism is M7). Enemy crops carry the same opaque gray-blue sheet-bg
box as the committed cinderling/husk convention (transparent border) — consistent.

## Deviations from plan / notes

- **Sim suite count 308, not the pack's 284.** 284 is the pre-M3a-004 count (verified at af365c7); the M3a-004 soloist commit (7f4e1d7) added 24 Sim tests before this story branched. Sim is untouched by this story (empty diff vs c0e08ca). Bookkeeping follows the M3a-004 pattern: record raw counts (Sim 308 / Game 120 / Tool 57).
- **7 new untracked `.uid` files** (script uids from cycle 1's headless import pass: GameCommand, InputMapper, DreamModal, HudModel, RotDecalLayout, RotTileView, SoilTintView). Repo tracks 14 `.uid` by convention — step 7 should commit them alongside the sprites.
- **Orchestrator reverted accidental whitespace-only churn in View/EnemyView.cs** during cycle 2 (not in the diff now).
- **GodotSharp gotcha:** `Godot.GD` has no `PrintWarn` (CS0117); the `SpriteWarnLog` shim (`PrintWarn` → `Godot.GD.PushWarning`) with a file-local `using GD = ...` alias avoids a CS0104 collision in Boot.cs.
- **Soloist D8 divergence:** sheet art (tall scythe warrior) governs over CONSISTENCY_AUDIT N2 wording (squat-bulbous). Non-blocking knowledge follow-up for M6-001.

## Open issues

- Step 7: commit the 7 `.uid` files alongside sprites/imports.
- Step 6b: run SyncData before the GUI run (stale-assembly checklist).
- M6-001: record the soloist N2-vs-sheet (D8) knowledge entry.
- M7: maw_s3/bloom_s3 root interlace cleanup.