---
story-key: M2-003-corruptor-rot-wave-four
step: 6a
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: 08a22ea + 0faeb0b9 + 13429e6c + b2e05959
produced-at: 2026-12-22 17:34
---

# Manual Test Plan: M2-003-corruptor-rot-wave-four

Step 6b executes this plan against the story's working tree. ACs are the
approved ones from `story-plan.md` (10 ACs), not the draft in `story.md`.
Empirical pins quoted below come from `impl-report.md` Cycle 7 (probe run,
seed 1234, planted Bulb+Thorn): completions 289/717/1307/2047, SapLevel 52,
wallet 190, wave-4 releases 1308–1517 + 1547/1577/1607.

## Environment contract

- **Branch/commit:** `sdlc/M2-003-corruptor-rot-wave-four` at HEAD `08a22ea`
  (= `main`). All story changes are **uncommitted in the working tree** (step-5
  contract; step 7 commits). QA runs against the working tree — verify with
  `git status --porcelain` (non-empty expected) and `git rev-parse --short HEAD`
  = `08a22ea` before each case batch.
- **Stale-assembly checklist (mandatory before any run verdict, AGENTS.md AC 3):**
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`),
  2. `dotnet build BLOOMFALL.sln`,
  3. fresh run — for GUI cases additionally restart the Godot editor or
      Build → Reload Current Project. A stale in-memory assembly invalidates any verdict.
- **Seeds:** 1234 everywhere — hardcoded in every new test
  (`WaveScriptTests`, `DeterminismTests`, `CorruptorPoisonTests`, `RotBloomTests`,
  `HarvestSourceTests` all construct `Run(seed: 1234, ...)`) and in
  `Boot._Ready`. The sim is seeded and deterministic; every case is re-runnable
  with identical results.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
  Headless smoke: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
  run under a ~15 s kill (background + `sleep 15; kill`); timeout-kill exit 124/143
  is an accepted equivalent, the log content is the verdict.
- **Harness availability:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`,
  `dump-state`) is **not implemented** (story `todo`). Every case below uses
  current tooling only: `dotnet test --filter` probes of the pure core, headless
  smoke log greps, scripted `RunState` pins via the existing xunit suites, and
  command checks (`git`, `grep`, `screencapture`). Test names are compact/contiguous
  (M2-002 knowledge), so `--filter ClassName` works; single tests use
  `--filter "FullyQualifiedName~Class.Method"`.
- **Evidence:** `PROGRESS/shared/M2-003-corruptor-rot-wave-four/evidence/TC-NN.<suffix>`
  (directory does not exist yet — step 6b creates it).
- **Expected baseline (from impl-report, re-verified here):** build 0 errors
  (5 pre-existing xUnit2013 warnings in test projects accepted: RotBloomTests.cs:133,
  ToolBeltTests.cs:571); Sim.Tests **197/197**, Game.Tests **32/32** (37 − 5 retired
  `WaveRewardGateTests`), Tool.Tests **57/57**; headless boot line `phase=Combat`.
- **Known view gaps (affect TC-14 only):** `src/Bloomfall.Game` has **zero RotTile
  references** — rot tiles/bloom trails are not rendered in this build; `res/sprites/enemies/`
  holds only `cinderling.png` + `husk.png` — the Corruptor renders via the guarded
  `SpriteTextures` fallback (null on miss → placeholder, no crash). These are
  harness/view-upgrade items (BACKLOG-005 + view TODO), not story defects.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 (enemy stats data) | headless | working tree @08a22ea; seed 1234 (baked into tests) | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~EnemyStatsDataTests` | Exit 0; 2/2 passed: `Run_LoadsHuskCorruptorStats` pins husk {hp 90, leak_damage 6, speed 1.5, movement "ground"} and corruptor {hp 50, leak_damage 3, speed 1.5, movement "ground", soil_poison true} from shipped `data/enemies.json`; `Run_WaveEnemyIdsHaveStats` pins data integrity (every wave-2–4 enemy id has stats) | TC-01.log |
| TC-02 | AC 2 (walk-poison happy) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorruptorPoisonTests.CorruptorPoison_LaysRotOnTileTransition"` | Exit 0; 1/1 passed: Corruptor (seed 1234) laid rot tiles with `Source = "corruptor"` on each traversed-tile transition | TC-02.log |
| TC-03 | AC 2 (boundary/negative) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorruptorPoisonTests.CorruptorPoison_IdempotentOnRotTile"` then `--filter "FullyQualifiedName~CorruptorPoisonTests.CorruptorPoison_NoCompostNoFertility"` | Both exit 0, 1/1 each: re-entering an already-rot tile lays nothing new (idempotent); poisoning grants **0 Compost and 0 Fertility** (pure hazard, GDD §10) | TC-03.log |
| TC-04 | AC 3 (harvest source branch) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~HarvestSourceTests` | Exit 0; 3/3 passed: `Harvest_CorpseRotPays12` (corpse-source rot → +12 Compost, +0 Fertility), `Harvest_CorruptorRotPays0` (corruptor-source rot → +0 Compost), `Harvest_CorruptorRotCleared` (tile removed) | TC-04.log |
| TC-05 | AC 4 (bloom fires, happy) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~RotBloomTests.RotBloom_AboveThreshold_ConvertsPile"` then `--filter "FullyQualifiedName~RotBloomTests.RotBloom_BypassesDecayTimers"` | Both exit 0, 1/1 each: Fertility 0.65 > threshold 0.6 → fresh pile converts to Rot tile (source "corpse") on the next `CorpseDecaySystem` tick, Compost +0 / Fertility +0, `FirstRotBloomFired` latch set; conversion bypasses the 45 s decay and 90 s rot timers (fresh age-0 pile blooms) | TC-05.log |
| TC-06 | AC 4 (boundary/negative) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~RotBloomTests.RotBloom_AtOrBelowThreshold_PileSurvives"` then `--filter "FullyQualifiedName~RotBloomTests.RotBloom_LatchFiresOnce"` | Both exit 0, 1/1 each: Fertility ≤ 0.6 (strict `>` boundary — 0.6 exactly) → pile survives as a pile, no bloom, latch unset; latch fires exactly once across repeated above-threshold ticks | TC-06.log |
| TC-07 | AC 8 (bloom via decay grants, unit pin) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~RotBloomTests.RotBloom_DriveFertilityViaDecayGrants"` | Exit 0; 1/1 passed: 11 fresh piles decay at 45 s → +0.44 Fertility → 0.64 > 0.6 → bloom conversion driven purely by decay grants (no manual fertility set). Empirical crossing wave in a natural run is a QA observation, not asserted here (story-plan Risk 2; impl-report pins fertility stayed 0.2 / bloom never fired in the planted seed-1234 run) | TC-07.log |
| TC-08 | AC 5 (waves 2–4 data pinned) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveDataTests`; then `grep -c '"pressure": true' data/waves/heartwood.json`; `grep -o '"sap_reward": [0-9]*' data/waves/heartwood.json`; `grep -c 'vents_by_wave' data/waves/heartwood.json` | Test exit 0; 1/1 passed (`Run_LoadsWaves2To4_FromData`: vents per group, wave-2 dues 0/30/…/150 + pairs 180/210, wave-3 husks 180/210/240/270, wave-4 corruptors 240/270/300). Greps: `pressure: true` count = **1** (wave 4 only); sap_rewards include 35/40/45 (waves 2–4) alongside wave 1's 30; `vents_by_wave` present | TC-08.log |
| TC-09 | AC 6 (wave script) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveScriptTests` | Exit 0; 5/5 passed (4 script tests + `Wave4PressureE2E`): `WaveScript_Waves1To4_ExactSpawns` (wave 1 ticks [1,30,60,90,120,150] vent_north; waves 2–4 per AC 5 relative dues, per-vent queues), `WaveScript_RewardsOnceEach` (+30/+35/+40/+45 each exactly once), `WaveScript_WaveProgression` (`State.Wave` 1→2→3→4 at completions), `WaveScript_Wave4Terminal` (stays 4, no wave 5, no re-grant) | TC-09.log |
| TC-10 | AC 7 (wave-4 pressure E2E) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveScriptTests.Wave4PressureE2E"` | Exit 0; 1/1 passed. Empirical pins (impl-report Cycle 7, seed 1234, planted Bulb+Thorn east lane): wave-4 spawn set = 8 cinderlings (dues 0–210) + 3 corruptors (dues 240/270/300), all vent_east [23,8], released at ticks 1308–1517 + 1547/1577/1607 (activation 1307); completions 289/717/1307/2047; leaks 12 cinderlings (×2) + 3 husks (×6) + 2 corruptors (×3) → SapLevel = 100 − 24 − 18 − 6 = **52**; Sap wallet = 120 − 80 planting + 150 rewards = **190**; +45 granted exactly once at terminal tick 2047 (`LastRewardedWave = 4`); `Enemies` empty at completion | TC-10.log |
| TC-11 | AC 9 (determinism) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~DeterminismTests` | Exit 0; 1/1 passed (`Determinism_TwoRunsWaves1To4_IdenticalState`): two seed-1234 leak-only runs to wave-4 terminal (SapLevel drain 12+20+36+25 = 93 → 7, no defeat) serialize to identical `RunState` JSON — spawn history, rot tiles + sources, wallets, SapLevel, `WaveActiveSinceTick`, `LastRewardedWave`, `FirstRotBloomFired` | TC-11.log |
| TC-12 | AC 6/10 regression (blast radius: `Sim.Spawns` removal, WaveRewardGate retirement, updated pins) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Tool.Tests`; `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveOneLoopTests` | All exit 0: Sim **197/197**, Game **32/32**, Tool **57/57**; `WaveOneLoopTests` 2/2 with Cycle-6-updated wave-1 pins: `WaveOne_FullPlaythrough_Pinned` (spawnTicks [1,30,60,90,120,150,290,320]; at tick 340 `Enemies.Count = 2`; wallet 70; SapLevel 98; wave 1 completes at tick 289 → `State.Wave = 2`) and `SameSeed_DoubleRun_IdenticalState` green after the script-shaped wave-1 rewiring (Risk 5) | TC-12.sim.log, TC-12.game.log, TC-12.tool.log, TC-12.wave1.log |
| TC-13 | AC 10 (build + suites + headless smoke) | headless | checklist done (SyncData → build) | `dotnet build BLOOMFALL.sln`; `dotnet run --project tools/SyncData`; `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` under ~15 s kill; grep the log for `Bloomfall boot`, `Bloomfall sim tick`, `Bloomfall wave advance`, and the error canaries | Build exit 0 (only the 5 pre-existing xUnit2013 warnings); SyncData exit 0; smoke log: boot line contains `phase=Combat`; ≥1 × `Bloomfall sim tick — tick=` line; ≥1 × `Bloomfall wave advance — wave N cleared, wave M active` line (waves progress past 1 as the script advances — impl-report saw wave 1→2 and 2→3 beats in 15 s); **0 ×** `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script` | TC-13.build.log, TC-13.smoke.log |
| TC-14 | AC 10 (GUI progression + sprites, best-effort) | gui (best-effort) | checklist done; editor restarted/reloaded (fresh assembly); display available | Launch GUI run (`/Applications/Godot_mono.app/Contents/MacOS/Godot .` from `src/Bloomfall.Game`, seed 1234 Boot-hardcoded); let it run ~30 s real-time (wave-2 advance lands ~tick 717 ≈ 12 s); capture the window (`screencapture` of the Godot window); grep the run log | GUI run log: ≥1 × `Bloomfall sim tick` line, ≥1 × `Bloomfall wave advance` line (wave 1→2 observed in impl-report Cycle 10), **0 ×** error canaries; screenshot file exists and is non-zero bytes. Visual notes (bounded, not taste): HUD `Wave:` label honest per `HudLabels.Format`; husk renders the on-disk sprite, corruptor renders the guarded placeholder (no `corruptor.png` on disk); rot trail/bloom are **not rendered** (zero RotTile references in the view) — state-level observation stands via TC-02/TC-05/TC-10. No display → record the reason; headless equivalents TC-12/TC-13 stand. Harness-upgrade: BACKLOG-005 `--qa-screenshot` + view rot rendering make this a scripted capture | TC-14.log, TC-14.png (+ reason note if no display) |

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC 1 — enemy stats in data | TC-01 | Data-integrity half (`Run_WaveEnemyIdsHaveStats`) included; the "slow = 1.5 invented tuning" is documented in the data `$comment`, not testable further. |
| AC 2 — corruptor walk-poison | TC-02 (happy), TC-03 (boundary) | Tile-transition trigger, idempotence, zero Compost/Fertility all pinned headless. |
| AC 3 — RotTile.Source + sickle branch | TC-04 | Both branches (corpse→12, corruptor→0 + cleared) pinned. |
| AC 4 — rot bloom rule | TC-05 (happy), TC-06 (boundary) | Strict `>` boundary at exactly 0.6, timer bypass, latch one-shot, no payout all pinned. |
| AC 5 — waves 2–4 data | TC-08 | Loader test + on-disk greps (pressure flag count, rewards, `vents_by_wave`). Wave 1 unchanged is covered by TC-12's `WaveOneLoopTests` regression. |
| AC 6 — minimal WaveScript | TC-09, TC-12 (regression) | Exact spawns, one-shot rewards, progression, wave-4 terminality; wave-1 pins survive the `Sim.Spawns` removal (Risk 5). |
| AC 7 — wave-4 pressure E2E | TC-10 | Empirical pins from impl-report Cycle 7 re-asserted verbatim (SapLevel 52, wallet 190, release ticks). |
| AC 8 — fertility crosses 60% → bloom | TC-07 (unit pin) | **Gap:** the empirical crossing wave in a natural run is unobservable with current tooling — no planted run ever crosses 0.6 (impl-report: fertility stayed 0.2). Needs BACKLOG-005 `--qa-script` (drive a banking run, `dump-state` Fertility + `FirstRotBloomFired`) or a view fertility meter. Mechanics are fully pinned by TC-05/TC-06/TC-07. |
| AC 9 — determinism | TC-11 | Two-run `RunState` JSON equality, seed 1234. |
| AC 10 — Boot/GUI progression | TC-12, TC-13, TC-14 | Build/suites/headless smoke fully mechanical (TC-12/TC-13); GUI is best-effort with log-grep pass criteria (TC-14). Rot-trail/bloom visuals impossible in this build (view gap noted in environment contract). |

All 10 ACs covered. Harness upgrades once BACKLOG-005 lands: TC-07's empirical
crossing becomes a scripted banking run with `dump-state` (Fertility > 0.6,
`FirstRotBloomFired = true`); TC-14 becomes a scripted `--qa-screenshot` with
state-dump criteria; TC-02's rot trail becomes a `dump-state` tile scan.

## Out of scope

- Audio, music, SFX; performance/framerate; memory profiling.
- Waves 5–11, WaveDirector, inter-wave pacing, pressure-wave scaling, dream
  triggers, phase state machine (Scouting/Tending/Victory) — M3-001/M3-002/M3-005.
- Husk armor reduction in `DamagePipeline` (husk is a 90 HP sponge here), Ash
  Moth/Burrower/Spore Thief stats — M3-004.
- Spit seed-pool unlock (wave-3 scripted tutorial exception) — M4-002.
- Feral mutations, toxic-soil Feral outcome, nightmare guard — M5-001/M5-003.
- View rendering of rot tiles / bloom patches / fertility meter (zero RotTile
  references in `src/Bloomfall.Game`; `corruptor.png` absent from the sprite
  registry) — view/harness upgrade, not a story defect.
- Maw behavior (eats all rot for 12 × 1.5 regardless of source — existing M2-001
  pin, untouched by this diff).
- Multi-platform/CI-matrix runs (single macOS Godot 4.8.stable.mono + .NET 10 SDK).