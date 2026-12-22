---
story-key: M1-004-wave-one-playable-loop
step: 6b
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/test-plan.md
subject-revision: 70b13ba + 6b2bb3a3
produced-at: 2026-12-21 22:52
---

# Manual QA Report: M1-004-wave-one-playable-loop

## Verdict: PASS

## Environment

- **Branch/commit:** `main` at `70b13ba` (retroactive QA: story is `done`, merged
  via PR 9 at `6bc8cfa`; story branch no longer carries the diff — see Deviations).
- **Godot:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` —
  `4.8.stable.mono.official.6b1d9928d`, OpenGL 4.1 Metal (Apple M1 Max).
- **Seed:** 1234 everywhere (hardcoded in `Boot._Ready` and in the xunit runs).
- **Stale-assembly checklist:** `dotnet run --project tools/SyncData` (data/ →
  res/data synced), `dotnet build BLOOMFALL.sln` (0 errors), `dotnet build
  src/Bloomfall.Game` (Debug clean) — all done before any run verdict.
- **Tooling:** .NET 10 SDK, xunit, python3 + Pillow 11.3.0, `screencapture`,
  `osascript` System Events (window bounds/position) + JXA CoreGraphics
  (`CGEventPost` raw click injection), `shasum`, `gh` (best-effort CI).

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 | headless | PASS | evidence/TC-01.log |
| TC-02 | AC 1 | headless | PASS | evidence/TC-02.log |
| TC-03 | AC 2 | headless | PASS | evidence/TC-03.log |
| TC-04 | AC 3 | headless | PASS | evidence/TC-04.log |
| TC-05 | AC 3 | headless | PASS | evidence/TC-05.log |
| TC-06 | AC 4 | headless | PASS | evidence/TC-06.log, TC-06.sha256.run1.txt, TC-06.sha256.run2.txt |
| TC-07 | AC 4 | headless | PASS | evidence/TC-07.log |
| TC-08 | AC 4 | gui (best-effort) | PASS | evidence/TC-08.png, TC-08.log |
| TC-09 | AC 5 | headless | PASS | evidence/TC-09.log |
| TC-10 | AC 5 | gui (best-effort) | PASS | evidence/TC-10.planted.png, TC-10.occupied.png, TC-10.offroot.png, TC-10.log |
| TC-11 | AC 6 | gui (best-effort) | PASS | evidence/TC-11.before.png, TC-11.after.png, TC-11.zoom.png |
| TC-12 | AC 7 | headless | PASS | evidence/TC-12.log |
| TC-13 | AC 7 | gui (best-effort) | PASS | evidence/TC-13.hud.png, TC-13.tests.log |
| TC-14 | AC 8 | headless | PASS | evidence/TC-14.build.log, TC-14.sim.log, TC-14.game.log, TC-14.smoke.log, TC-14.summary.log |
| TC-15 | AC 9 | headless | PASS | evidence/TC-15.diff.txt, TC-15.log |
| TC-16 | AC 10 | headless (doc) | PASS | evidence/TC-16.log |

### Per-case detail

- **TC-01 (AC 1):** `WaveOneLoopTests` 2/2 passed. `WaveOne_FullPlaythrough_Pinned`
  pins spawns [1,30,60,90,120,150]; kills (100,(12,5)), (160,(12,6)), (215,(12,7)),
  (276,(12,7)); leaks (249,2), (309,2); SapLevel 96; wallet 40 (120 − 2×40);
  Organisms 2; Projectiles empty.
- **TC-02 (AC 1 regression):** `EnemyMarchTests` 8/8 passed, incl.
  `UndefendedMarch_LeaksTwoSapPerCinderling` and `Wave1_SpawnsSixCinderlingsOnPinnedSchedule`.
- **TC-03 (AC 2):** pinned playthrough green with corpse-pile pins: `CorpsePiles.Count == 2`;
  (12,5) Members 1 / Age 4.0 s; (12,7) Members **3** / Age 64/60 s (merge at trigger tile).
- **TC-04 (AC 3):** `ViewSyncEntityTests` 5/5 — sprite key "cinderling", organism views
  keyed [11,8]/[13,8] frame bulb stage 0, pile passthrough + release, projectile passthrough.
- **TC-05 (AC 3):** `ViewPoolTests` 2/2 + `ViewSyncTests` 4/4 — pooling bookkeeping honest,
  M0-03 sync suite still green after the entity-sync extension.
- **TC-06 (AC 4):** `tools/sprite_cut/cut.py` run twice; the two sha256 manifests are
  byte-identical (deterministic crop); all 5 PNGs committed under
  `src/Bloomfall.Game/res/sprites/{frames,enemies}/`.
- **TC-07 (AC 4):** `SpriteRegistryTests` 3/3 incl. `EveryWaveOneSprite_ExistsOnDisk`.
- **TC-08 (AC 4, GUI):** live window capture at tick 68 shows three Cinderling roster
  sprites (actual cut sprites, not M0 ember dots) marching the north lane toward the root
  ring; HUD `Sap Level: 100 / Wave: 1 / Tick: 68`; 0 script errors in TC-08.log.
- **TC-09 (AC 5):** `ClickToPlantTests` 3/3 — root-node plant (Sap 120→80), occupied and
  off-root rejections with exact detail strings.
- **TC-10 (AC 5, GUI):** canonical GUI run (PID 70650) with CGEvent-injected clicks at
  the root ring: TC-10.planted.png @tick 141 shows SapLevel 100 (no leaks yet), two
  Bulb+Thorn cut sprites planted at (11,8)/(13,8) flanking the heartwood, and four
  Cinderling roster sprites marching down the north lane; TC-10.occupied.png @tick 196
  shows the hint `tile (13, 8) already has an organism`; TC-10.offroot.png @tick 251
  shows `tile (10, 8) is not a Root Node` (SapLevel 96 — first kill landed). TC-10.log
  boot line `phase=Combat`, 0 script errors.
- **TC-11 (AC 6, GUI + headless pins):** GUI captures show corpse-pile mounds rendering
  on the north lane at kill tiles (TC-11.before.png @tick 278 with SapLevel 96 — three
  kills, cinderlings still marching; TC-11.after.png @tick 16594 with the pile mound on
  the lane above the ring). The merged-vs-solo **size** contrast is evidenced headlessly:
  TC-03 pins (12,5) Members 1 / Age 4.0 s vs (12,7) Members **3** (merge at trigger
  tile), and TC-04's `ViewSyncEntityTests` covers pile view passthrough while
  `ViewSyncNode` scales the mound by Members. 0 script errors in the GUI run.
- **TC-12 (AC 7):** `HudLabelTests` 3/3 incl. `Wave1_Format_AfterKickoffShape` (`Wave: 1`).
- **TC-13 (AC 7, GUI):** TC-13.hud.png @tick 16611 shows the HUD `Wave: 1` and the
  one-shot `Wave 1 cleared — +30 Sap` hint (fires once after the lane clears, still on
  screen at capture); `WaveRewardGateTests` 5/5 incl.
  `ParseWave1Schedule_FromShippedHeartwoodJson`. Wallet-label deviation noted below.
- **TC-14 (AC 8):** rebuild exit 0 with exactly the 2 accepted pre-existing CS8600
  (Sim.cs 225/332); Sim.Tests 134/134; Game.Tests 37/37; headless smoke: boot line
  `phase=Combat`, 9 tick lines, 0 × SCRIPT ERROR/Invalid set index/null instance/
  Cannot instantiate C# script; best-effort CI: `gh run list --branch main --limit 5`
  5/5 success incl. the PR #9 merge.
- **TC-15 (AC 9):** `git diff --stat 19c7989 6bc8cfa -- src/Bloomfall.Sim data` is
  **empty** (zero sim/data changes); `SameSeed_DoubleRun_IdenticalState` green.
- **TC-16 (AC 10):** knowledge file has `verified-on:` ×1, `billboard` ×1 (D1 decision),
  and documents the 96×96 bottom-center cell convention + cut region table.

## Bugs found

None.

## Deviations

1. **Retroactive QA on `main`:** the plan itself specifies `main`@`70b13ba` (story already
   merged); the skill's "branch with diff vs default" precondition is waived — TC-15 covers
   the story diff via `19c7989..6bc8cfa`.
2. **GUI click injection:** no cliclick/Quartz/pyobjc on this machine, and System
   Events `click at {x,y}` provably never reaches the Godot window (five no-op
   captures in runs E/F). Clicks were injected as raw CoreGraphics events via JXA
   (`CGEventCreateMouseEvent` + `CGEventPost(kCGHIDEventTap)`), which work — rejection
   hints appear on screen. The window is pinned to (740,446) 576×356 via AX and the
   heartwood is calibrated from a live screenshot (center (1037,649), tile 22.6 px),
   giving clicks (1014,649)/(1060,649)/(991,649) = tiles (11,8)/(13,8)/(10,8) — the
   plan's exact tiles.
3. **TC-10 tile row:** the plan's raw coordinates (1016,663)/(1061,663)/(994,663)
   assumed a different window origin; with the window pinned at (740,446) the
   self-calibrated screen→tile mapping reproduces the plan's tiles exactly, and the
   on-screen hints name (13,8) and (10,8) verbatim.
4. **TC-13 wallet label:** the HUD exposes `Sap Level` (heartwood level), not the sap
   wallet; the on-screen wallet 40→70 is therefore evidenced by the one-shot
   `Wave 1 cleared — +30 Sap` hint (observed once) plus `WaveRewardGateTests` 5/5
   (the plan's own headless equivalent), with the boot wallet pinned at 40 in TC-01
   (120 − 2×40) and SapLevel 96 in the pinned playthrough.
5. **GUI run volatility (6 runs, C–H):** the Godot window repeatedly vanished from the
   AX layer while the sim kept ticking (runs C/D/E), and in run H a YouTube browser
   window occluded the crop between the before/after captures — Godot was re-raised and
   after+hud recaptured. Planting timing also took three tries: runs E–G clicked too
   late for the wave schedule (0–1 kills, no piles), run H clicked ~0.9 s after launch
   and reproduced the pinned 4-kill trajectory (SapLevel 96 at tick 278). The GUI
   captures prove piles render as mounds on the kill tiles; the merged-vs-solo size
   contrast (Members 3 vs 1 at (12,7) vs (12,5)) is pinned headlessly in TC-03, with
   TC-04 covering pile view passthrough. Headless equivalents (TC-09 / TC-03+TC-04 /
   TC-12+WaveRewardGateTests) back every GUI verdict.