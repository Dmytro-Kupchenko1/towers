---
story-key: M3a-005-sprite-coverage-complete
step: 4
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-plan.md
subject-revision: c0e08ca + 9eeadd9d
evaluated-at: 2026-12-25 10:02
---

# Implementation Plan Evaluation: M3a-005-sprite-coverage-complete

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 6 ACs map to ≥1 test cycle via the plan's criterion→test
   table: AC1/AC2 → `SpriteCoverageTests` (C1, disk existence + 20/7 count pins +
   IHDR 96×96); AC3 → `SpriteWiringTests` (C2 fallback+warn, C3 re-pick + per-sync
   assignment + placeholder-quad pin) + `ViewSyncTests.OrganismView_GrowthStageUpdatesOnFeed`
   core regression; AC4 → `SpriteCoverageTests.DataDrivenWalk` over canonical
   `data/enemies.json`/`data/frames.json` with the pinned `{siege_bellow}` exception;
   AC5 → `SpriteQaHookTests` (C4 headless half) + step-6b GUI screenshot (explicitly
   manual); AC6 → finish cycle (3 suites, cut.py double-run sha256, headless boot).
2. **TDD ordering — PASS.** Every cycle states the failing test before the minimal
   implementation; RED states are real (C1: 17 frame + 5 enemy PNGs missing on disk
   today — verified `res/sprites/` holds exactly 5 PNGs; C2: SpriteTextures has no
   fallback/warn today; C3: `OrganismViewNode.GrowthStage` is a plain field picked
   once in `_Ready` and `SyncViews` assigns only at creation — verified at
   ViewSyncNode.cs lines 77–82, 229–233; C4: no `--sprite-qa` hook today). New tests
   land in new files (SpriteCoverageTests/SpriteWiringTests/SpriteQaHookTests) plus
   one extension (ViewSyncTests), so the suite stays green between cycles; the C3
   core regression pin is explicitly declared passes-today (ViewSync.cs line 185
   sets `view.GrowthStage` every sync — verified).
3. **Realism — PASS.** All referenced files exist: `tools/sprite_cut/cut.py` (SHEETS
   2 entries, REGIONS exactly the 5 committed boxes the plan pins — bulb_s0
   (220,120,380,300), stalk_s0 (720,80,300,300), maw_s0 (1160,120,340,320),
   cinderling (112,980,376,400), husk (552,860,360,520); stride 552−112=440 checks
   out), `View/SpriteTextures.cs` (cache key `{kind}/{id}/s{stage}`, ResourceLoader
   guard, null-on-miss, no fallback — verified), `View/SpriteRegistry.cs` (stem
   convention matches D2), `View/ViewSyncNode.cs` (CorpsePileViewNode.Members
   change-detecting property at lines 269–280 is the real precedent), `Scenes/Boot.cs`
   (`--scripted-loop` at line 205, mapper plant seam lines 208–211,
   `LoadCompostPerGrowthStage` line 466, feed seam lines 416–417), `Economy/CompostWallet.cs`
   `Grant(int)` line 13, `Core/Sim.cs` enemy-seed shape lines 989–1007 and
   `FeedOrganism` line 808 (stage cap 3, cost/stage from data, overfeed latch >40 —
   two 10-feed grants = 20 FedCompost, safely under the latch), `RunState.cs`
   `Compost`/`Enemies` (lines 44/71), `MapGrid.cs` `Vents` (line 21), heartwood.json
   vents exactly (12,0)/(23,8), enemies.json 8 ids, frames.json 5 frames, fertility.json
   10/40, all three test projects, and the SpriteRegistryTests RepoRoot /
   ViewNodeBindingTests ClassBody / SceneBindingTests Boot.cs-text-pin patterns the
   plan mirrors. Game.Tests csproj references the Game project (verified). Test
   commands are exactly `dotnet build BLOOMFALL.sln` / `dotnet test <suite>`.
   `assets/Soloist_Combat_Phases.jpeg` exists; the three sheets render as 2688×1512
   16:9 grids consistent with the pinned dims (frames sheet visually confirmed as
   5 cols × 4 rows, top = smallest sprout; roster bottom row = the 6 MVP bodies).
4. **Boundaries — PASS.** `Bloomfall.Sim` untouched (plan's out-of-scope states it;
   all code changes are Game/tools/tests); no Godot refs added to Sim; the feed amount
   comes from `data/fertility.json` via the existing `LoadCompostPerGrowthStage` (not
   hardcoded); the QA hook's direct `State.Enemies` seed is the sanctioned M3-004/M3a-004
   probe exception and the growth step goes through the real `GameCommandFeedOrganism`.
5. **Determinism — PASS.** No new sim RNG or rule code; cut.py stays deterministic with
   the double-run sha256 gate (AC6); the QA hook seeds a fixed enemy set with fixed
   Ids/Progress offsets (no RNG); seeded `Enemy` fields keep `RunState` serializable.
6. **Size — PASS.** One coherent PR: cut.py extension + 22 PNGs + `.import` files
   (verified committed for existing sprites and not gitignored — `.gitignore` ignores
   only `.godot/`), two small View fixes, one Boot hook, ~9 new Game tests. Matches
   the story scope arithmetic (20 frames − 3 existing s0 + 5 enemies = 22 new; 27
   total on disk after C1).

## Notes for the implementer (non-blocking)

- **Roster box offset:** the pinned `x = 112 + i*440` sits ~30–60 px right of the
  actual art left edges (art left ≈ 80 + i·440 on the sheet), so the 4 new enemy boxes
  will clip left edges on the first cut (ash_moth wingtip, corruptor left side,
  spore_thief left side), and spore_thief's `w=440` overhangs the 2688 px sheet by 64 px
  (Pillow pads out-of-bounds with black, which trim will keep as a black band). The
  plan's eyeball-and-tighten loop (Risk 1, Cycle 1) is the designed catch — expect to
  shift x by ~−32..−60 and clamp w to `2688 − x` on first pass.
- **Frames column 0:** the bulb art (~x 340–640) is right-shifted relative to the
  uniform 537 px grid, so the grid cells for bulb s1–s3 clip the bulb's right edge
  (~100 px). Same adjust loop: widen/shift the column-0 boxes.
- **C4 uniform `Movement = "ground"`** for all 7 seeded enemies is fine for the
  screenshot (ground gradient march renders every sprite; "ground" is a known
  dispatch key) — soloist's normal "boss"/ash_moth's "flying"/burrower's "burrower"
  aren't needed for sprite coverage.
- The plan's grounding says "Sim.cs lines 989–1007"; the actual path is
  `src/Bloomfall.Sim/Core/Sim.cs` (verified at those exact lines) — cosmetic only.
- Pillow availability, suite counts (Game 107 / Sim 284 / Tool 57), and git-tracking
  of the existing `.import` files were verified in steps 1–3 (worklog) and are not
  re-runnable read-only here; accepted on that basis.

VERDICT: APPROVED — PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-plan-evaluation.md