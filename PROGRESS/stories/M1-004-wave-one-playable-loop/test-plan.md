---
story-key: M1-004-wave-one-playable-loop
step: 6a
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/story-plan.md + PROGRESS/stories/M1-004-wave-one-playable-loop/impl-report.md
subject-revision: 70b13ba + 65786416 + 16c294dd
produced-at: 2026-12-21 22:44
---

# Manual Test Plan: M1-004-wave-one-playable-loop

Retroactive QA validation: the story is `done` (merged via PR 9, merge commit
`6bc8cfa`) and predates the manual QA stage. Cases re-verify the shipped work
on `main` with current tooling. ACs are the approved ones from
`story-plan.md` (10 ACs), not the draft in `story.md`.

## Environment contract

- **Branch/commit:** `main` at HEAD `70b13ba` (current checkout; story branch
  `sdlc/M1-004-wave-one-playable-loop` merged via PR 9 at `6bc8cfa`). All cases
  run on `main`; the story-diff cases (TC-15) diff `19c7989..6bc8cfa`.
- **Stale-assembly checklist (mandatory before any run verdict, AGENTS.md AC 3):**
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`),
  2. `dotnet build BLOOMFALL.sln`,
  3. fresh run — for GUI cases additionally restart the Godot editor or
     Build → Reload Current Project. A stale in-memory assembly invalidates any verdict.
- **Seeds:** 1234 everywhere — hardcoded in `Boot._Ready` (`new Run(seed: 1234, ...)`)
  and in every `WaveOneLoopTests`/`ClickToPlantTests` run. The sim is seeded and
  deterministic; every case is re-runnable with identical results.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
  Headless smoke: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
  run under a ~12 s kill (background + `sleep 12; kill`); timeout-kill exit 124/143
  is an accepted equivalent, the log content is the verdict.
- **Harness availability:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`,
  `dump-state`) is **not implemented** (story `todo`). Every case below uses
  current tooling only: `dotnet test --filter` probes of the pure cores, headless
  smoke log greps, scripted `RunState` pins via the existing xunit suites, and
  command checks (`git`, `shasum`, `grep`, `python3`). Cases marked "harness-upgrade"
  in the coverage map would become scripted dump-state/screenshot cases once BACKLOG-005 lands.
- **Evidence:** `PROGRESS/shared/M1-004-wave-one-playable-loop/evidence/TC-NN.<suffix>`.
- **Expected baseline (from impl-report/review, re-verified here):** Sim.Tests
  134/134, Game.Tests 37/37, build 0 errors (2 pre-existing CS8600 in untouched
  `Sim.cs` accepted), headless boot line `phase=Combat`.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | main@70b13ba; checklist done; seed 1234 (baked into test) | `dotnet test tests/Bloomfall.Sim.Tests --filter WaveOneLoopTests` | Exit 0; 2/2 passed. `WaveOne_FullPlaythrough_Pinned` asserts: spawns ticks [1,30,60,90,120,150]; kills (100,(12,5)), (160,(12,6)), (215,(12,7)), (276,(12,7)); leaks (249,2), (309,2); SapLevel 96; Sap wallet 40 (120 − 2×40, trickle never crosses 1.0); Organisms 2; Projectiles empty | TC-01.log |
| TC-02 | AC 1 (regression: M0-002 undefended pins) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyMarchTests` | Exit 0; all EnemyMarchTests pass — `UndefendedMarch_LeaksTwoSapPerCinderling` (first leak tick 160, all 6 leaked by 309, SapLevel 88), `Wave1_SpawnsSixCinderlingsOnPinnedSchedule`, `SpawnQueue_ReleasesOnPinnedDueTicks` untouched and green | TC-02.log |
| TC-03 | AC 2 | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveOneLoopTests.WaveOne_FullPlaythrough_Pinned"` | Exit 0; corpse-pile merge pins pass: `CorpsePiles.Count == 2`; tile (12,5): Members 1, AgeSeconds 4.0; tile (12,7): Members **3**, AgeSeconds 64/60 (merged pile ≥3 at the trigger tile, Chebyshev rule M1-003) | TC-03.log |
| TC-04 | AC 3 | headless | same | `dotnet test tests/Bloomfall.Game.Tests --filter ViewSyncEntityTests` | Exit 0; 5/5 passed: `SpriteKey_FromEnemyTypeId_OnAcquire` ("cinderling"), `OrganismViews_KeyedByTile_FrameAndStagePassthrough` (keyed [11,8]/[13,8], frame bulb, stage 0), `OrganismView_ReleasedOnRemoval_RecycledFromPool`, `CorpsePileViews_MembersAndAgePassthrough_ReleasedOnRemoval`, `ProjectileViews_PassthroughAndReleasedOnResolution` | TC-04.log |
| TC-05 | AC 3 (pooling honesty) + M0-003 regression | headless | same | `dotnet test tests/Bloomfall.Game.Tests --filter ViewPoolTests` then `dotnet test tests/Bloomfall.Game.Tests --filter ViewSyncTests` | Both exit 0; `ViewPool.TotalCreated`/`FreeCount` bookkeeping honest (existing M0-003 suite); M0-003 `ViewSyncTests` still green after the organism/pile/projectile sync extension | TC-05.log |
| TC-06 | AC 4 (cut pass determinism) | headless | checklist done; python3 + Pillow present | `python3 tools/sprite_cut/cut.py` twice, then `shasum -a 256 src/Bloomfall.Game/res/sprites/frames/*.png src/Bloomfall.Game/res/sprites/enemies/*.png` after each run | Both runs exit 0; the two sha256 lists are byte-identical (deterministic crop); all 5 PNGs exist: `frames/{bulb_s0,stalk_s0,maw_s0}.png`, `enemies/{cinderling,husk}.png` | TC-06.sha256.txt (both runs) |
| TC-07 | AC 4 (registry on-disk) | headless | same | `dotnet test tests/Bloomfall.Game.Tests --filter SpriteRegistryTests` | Exit 0; 3/3 passed incl. `EveryWaveOneSprite_ExistsOnDisk` (every registry path resolves to a committed file under `src/Bloomfall.Game/res/sprites/`) | TC-07.log |
| TC-08 | AC 4 (GUI eyeball) | gui (best-effort) | checklist done; display available | Launch GUI run (`/Applications/Godot_mono.app/Contents/MacOS/Godot .` from `src/Bloomfall.Game`), let wave 1 march ~15 s, capture the window (`screencapture`); compare cinderling sprite against `assets/The_Ashen_Basic_Roster.jpeg` region table in `tools/sprite_cut/cut.py` | Screenshot shows the Cinderling roster sprite (not the M0 ember dot / placeholder rect); no `SCRIPT ERROR` in the run log. No display → record the reason; headless equivalents TC-06/TC-07 stand. Harness-upgrade: BACKLOG-005 `--qa-screenshot` makes this a scripted capture | TC-08.png (+ reason note if no display) |
| TC-09 | AC 5 (pure click chain) | headless | same | `dotnet test tests/Bloomfall.Game.Tests --filter ClickToPlantTests` | Exit 0; 3/3 passed: `Click_OnRootNode_PlantsBulbWithThorn` (tile (11,8), frame bulb, Sap 120→80), `Click_OnOccupiedTile_RejectsWithDetail`, `Click_OffRootNode_RejectsWithDetail` — the exact Boot `_UnhandledInput` → `TileFromWorld` → `PlantOrganism` chain | TC-09.log |
| TC-10 | AC 5 (GUI plant + rejections) | gui (best-effort) | checklist done; seed 1234 (Boot-hardcoded) | GUI run: click root node (11,8) then (13,8) → Bulb+Thorn planted (bulb sprites appear, bottom-center anchored); click (13,8) again → HUD hint `tile (13, 8) already has an organism`; click off-ring (10,8) → hint `tile (10, 8) is not a Root Node`; capture after each click | Bulb sprite visible at both planted tiles; hint line shows the exact sim `PlantOutcome.Detail` strings above; 0 script errors in log. No display → record reason; headless equivalent TC-09. Harness-upgrade: BACKLOG-005 `place` action + `dump-state` (Organisms count 2, Sap 40) | TC-10.planted.png, TC-10.occupied.png, TC-10.offroot.png |
| TC-11 | AC 6 | gui (best-effort) | checklist done; TC-10's two plants done first; run to completion (~6 s real-time at 60 Hz for tick 340) | Watch the lane after first kill (~tick 100): corpse entries render at death tiles; by tick 276+ the merged pile at (12,7) is visibly larger (mound scales by Members) than the solo at (12,5); capture at ~tick 120 and ~tick 300 | Screenshots show pile mounds at (12,5) and (12,7) with the (12,7) mound visibly larger (3 members vs 1); 0 script errors. No display → record reason; headless equivalents: TC-03 (pile state) + TC-04 (`CorpsePileViews` passthrough + `Members`-scaled render). Harness-upgrade: BACKLOG-005 scripted advance + screenshot | TC-11.before.png, TC-11.after.png |
| TC-12 | AC 7 (HUD honest, pure) | headless | same | `dotnet test tests/Bloomfall.Game.Tests --filter HudLabelTests` | Exit 0; 3/3 passed: `Wave1_Format_AfterKickoffShape` pins `Wave: 1` after the kickoff shape (Phase=Combat, Wave=1), `Labels_InitialRun`, `Labels_AfterFirstLeak` still green | TC-12.log |
| TC-13 | AC 7 (HUD on screen) | gui (best-effort) | TC-10/TC-11 run state | In the GUI capture from TC-10/TC-11: HUD labels read `Wave: 1`; Sap Level / Tick labels refresh; after the lane clears and tick > 150 with wave complete, the one-shot reward fires: hint `Wave 1 cleared — +30 Sap`, Sap wallet label 40 → 70 (once only) | Screenshot shows `Wave: 1` and the +30 hint; wallet 70 not 100/40 (one-shot, no repeat). No display → record reason; headless equivalents: TC-12 + `WaveRewardGateTests` (`dotnet test tests/Bloomfall.Game.Tests --filter WaveRewardGateTests`, exit 0, 5/5 incl. `ParseWave1Schedule_FromShippedHeartwoodJson`) | TC-13.hud.png |
| TC-14 | AC 8 (build + suites + headless smoke) | headless | checklist done | `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`; then `dotnet run --project tools/SyncData` → `dotnet build src/Bloomfall.Game` → headless Godot run under 12 s kill; grep the log | Build exit 0 (only the 2 pre-existing Sim.cs CS8600 warnings accepted); Sim.Tests exit 0 (134 passed); Game.Tests exit 0 (37 passed); smoke log: ≥1 × `Bloomfall sim tick — tick=` line, boot line contains `phase=Combat`, and **0 ×** `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script` (CI `godot-boot` gate). Best-effort extra: `gh run list --branch main --limit 5` shows the CI godot-boot job green for the merge range | TC-14.build.log, TC-14.sim.log, TC-14.game.log, TC-14.smoke.log |
| TC-15 | AC 9 (sim unchanged + determinism) | headless | same | `git diff --stat 19c7989 6bc8cfa -- src/Bloomfall.Sim data` (story diff = base..merge); `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveOneLoopTests.SameSeed_DoubleRun_IdenticalState"` | Diff output **empty** (zero sim/data changes; kickoff lives in `Boot._Ready`); test exit 0 — two seed-1234 playthroughs serialize to identical `RunState` JSON (no new RNG streams; combat RNG-free) | TC-15.diff.txt, TC-15.log |
| TC-16 | AC 10 (art decision recorded) | headless (doc) | same | `grep -c "^verified-on:" PROGRESS/knowledge/2026-12-m1-004-wave-one-playable-loop.md`; `grep -ci "billboard" PROGRESS/knowledge/2026-12-m1-004-wave-one-playable-loop.md`; check region-table/cell-convention notes present | `verified-on:` count ≥ 1; "billboard" matches ≥ 1 (D1 decision: billboard sprites on the 2D Node2D layer); entry documents the 96×96 bottom-center cell convention and the cut-pass region table reference | TC-16.log |

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC 1 — defended wave-1 loop completes | TC-01, TC-02 (regression) | Pinned empirically in `WaveOneLoopTests` (seed 1234, golden data). |
| AC 2 — merged corpse pile ≥3 | TC-03 | Merge pins live inside `WaveOne_FullPlaythrough_Pinned`; the standalone `MergedCorpsePile_Forms_AtTriggerTile` named in impl-plan was folded into it. |
| AC 3 — view sync cores | TC-04, TC-05 | Pooling bookkeeping covered by the recycle test (TC-04) + `ViewPoolTests` (TC-05). |
| AC 4 — sprite cut pass | TC-06, TC-07, TC-08 | Determinism + on-disk existence are fully mechanical; the eyeball pass (TC-08) is best-effort GUI. |
| AC 5 — click-to-plant | TC-09, TC-10 | Pure chain contract-pinned; GUI rejection hints use the exact sim detail strings. |
| AC 6 — piles visible | TC-11 | Best-effort GUI; headless equivalents TC-03/TC-04 pin the same state. |
| AC 7 — HUD honest | TC-12, TC-13 | `Wave1_Format_AfterKickoffShape` + `WaveRewardGateTests` (in TC-13 fallback) pin the pure part; on-screen labels best-effort. |
| AC 8 — build + CI green | TC-14 | Local headless smoke is the CI `godot-boot` equivalent; CI check itself best-effort via `gh`. |
| AC 9 — sim unchanged | TC-15 | Diff-empty check + same-seed identity test. |
| AC 10 — decision recorded | TC-16 | Doc grep. |

All 10 ACs covered. Harness upgrades once BACKLOG-005 lands: TC-08/TC-10/TC-11/TC-13
become scripted (`--qa-script` with `seed 1234` / `place bulb thorn 11 8` / `advance 340` /
`dump-state` + `--qa-screenshot`), replacing GUI eyeballing with mechanical
screenshot/state-dump criteria; TC-01/TC-03's wave-1 pins could additionally be
verified against a headless `dump-state` JSON instead of only the xunit suite.

## Out of scope

- Audio, music, SFX; performance/framerate; memory profiling.
- Waves 2–11, WaveDirector, tending phase, wave-completion detection beyond the
  wave-1 one-shot reward (M3-001/M3-002).
- Husk spawning (sprite-only until M3b — never spawns in wave 1 by design).
- Stalk/Maw planting or organ-choice UI (Bulb+Thorn only; M4 rack/graft).
- Sickle, corpse decay → Compost/Fertility, rot tiles, fertility meter (M2-001/M2).
- Growth-stage sprite content beyond stage 0 (Sprout; M2-002).
- 2.5D angled camera / MultiMesh tile art (post-M1, §4.1).
- Sprite art quality judgment beyond "region matches the concept-sheet cell" —
  the eyeball pass is bounded by the committed region table, not taste.
- Multi-platform/CI-matrix runs (single macOS Godot 4.8.stable.mono + .NET 10 SDK).