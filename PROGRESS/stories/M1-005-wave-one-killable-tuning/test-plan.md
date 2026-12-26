---
story-key: M1-005-wave-one-killable-tuning
step: 6a
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/story-plan.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-plan.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-report.md
subject-revision: 7ef6c2e + fad69cf2 + 267ebf45 + c8338b2c
produced-at: 2026-12-26 23:34
---

# Manual Test Plan: M1-005-wave-one-killable-tuning

Data-only retune (sim-only surface): cinderling speed 3.0 → 5.0 t/s, wave-1 spawn interval
30 → 240, wave-2 `vent_north` group interval 30 → 60. No sim/view code changed; the whole
story is observable through `dotnet test` pins + the Godot headless QA harness. No "see X"
ACs → **every case is headless**; no GUI-only cases.

## Environment contract

- **Branch:** `sdlc/M1-005-wave-one-killable-tuning`, HEAD `7ef6c2e`. **Step-5 changes are
  UNCOMMITTED in the working tree** — QA runs against the working tree; do not commit, do
  not stash. `git status --short` must still show the step-5 file set (data/enemies.json,
  data/waves/heartwood.json, res/data copies, WaveOneKillabilityTests.cs untracked, 15
  re-pinned test files).
- **Stale-assembly checklist (AGENTS.md):** SyncData → `dotnet build` → run. Step 5 already
  synced; **verify** with `diff -rq data src/Bloomfall.Game/res/data` — must be EMPTY. If
  non-empty, run `dotnet run --project tools/SyncData` first and record it.
- **Build:** `dotnet build BLOOMFALL.sln` → 0 Warning(s) / 0 Error(s) expected.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`, run from
  `src/Bloomfall.Game`. **The `--` separator is REQUIRED** (step-5 finding: without it
  `OS.GetCmdlineUserArgs()` is empty → `_scriptedLoop=false` → real-time path freezes at
  the Tending park). Exit 143 (SIGTERM) is the expected termination — Boot has no
  auto-quit by design; `timeout`/`gtimeout` are not installed, use `sleep N; kill`.
- **QA harness (BACKLOG-005, merged):** `-- --qa-script <path>` with verbs
  `seed N` / `advance N` / `place frame x y` / `feed x y` / `ready` / `dump-state <path>`
  (canonical dump = `RunCheckpoint.CaptureJson`, schema v1, no timestamp fields →
  byte-diffable across runs). Script's `seed` applies pre-Run; default seed 1234.
- **Seed:** 1234 everywhere (matches every step-5 pin).
- **Evidence dir:** `PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/`
  (`mkdir -p` first). Naming: `TC-NN.<suffix>`.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 + AC 6 | headless | stale-assembly checklist done; seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveOne_ThreeBulb_FrontRow_CleanClear_Pinned` AND `--filter FullyQualifiedName~WaveOne_ClearDuration_FeelBand` | Both runs: exit 0, `Passed! - Failed: 0, Passed: 1`. Asserted content: 3 bulbs (11,7)/(12,7)/(13,7) → 6 kills / **0 leaks** / `SapLevel == 100` / clear (park) **1284 ticks = 21.4 s ∈ [1200, 2400]** | `TC-01.log` (both test outputs) |
| TC-02 | AC 2 | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveOne_OneBulb_FrontRow_LeakFloor_Pinned` | Exit 0, `Passed! - Failed: 0, Passed: 1`. 1 bulb (12,7) → **4 leaks ≥ 3** at ticks {336, 576, 816, 1056}; `SapLevel == 92 ≤ 94`; 2 kills (t86, t1285) | `TC-02.log` |
| TC-03 | AC 4 | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~FirstEngagement_AtLeast3TilesBeforeHeartwood_Pinned` | Exit 0, `Passed! - Failed: 0, Passed: 1`. First thorn engagement on lane_north at **(12,4)** (t54): Chebyshev distance **4 ≥ 3** from Heartwood (12,8) — regression pin (geometry unchanged) | `TC-03.log` |
| TC-04 | AC 5 (wave 2) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~Wave2_ThreeBulb_AtMostThreeLeaks_Pinned` AND `--filter FullyQualifiedName~Wave2_FourthBulb_Unaffordable_Pinned` | Both: exit 0, `Passed: 1`. Wave-2 chained from park 1284: spawns {1285, 1344, 1404, 1464, 1464, 1494, 1524, 1584, 1644, 1704}; **exactly 3 leaks** {1596 E, 1620 N, 1626 E} ≤ 3; `SapLevel == 94 > 0` (no defeat); park 1788. Wallet 32 at arm, < 40 through every Combat tick (→33 at tick 1429) → 4th bulb rejected `InsufficientSap`; completion wallet 68 | `TC-04.log` |
| TC-05 | AC 5 (wave 4 smoke) | headless | same | `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~Wave4_Pressure_Smoke_NoCrash_NoSoftlock` | Exit 0, `Passed! - Failed: 0, Passed: 1`. Chain w1→w4 (auto-Ready): wave 4 arms at the wave-3 park anchor, spawns exactly 11 at vent_east (23,8) (8 cinderlings dues anchor+1/30/…/210 + 3 corruptors anchor+240/270/300); no crash, no soft-lock (wave 4 parks Tending); `SapLevel > 0` (no defeat) | `TC-05.log` |
| TC-06 | AC 3 | headless (doc/data audit) | same | (a) grep the worklog + impl-report for the before/after lever table and rationale; (b) verify the three levers in `data/`: cinderling `speed_tiles_per_sec` == 5.0 in `data/enemies.json`; wave-1 `spawn_interval_ticks` == 240 and wave-2 `vent_north` group interval == 60 in `data/waves/heartwood.json`; (c) verify GDD-pinned values UNCHANGED: thorn 12 DMG / 1.0 RATE (`data/organs.json`), bulb `sap_cost` 40 (`data/frames.json`), cinderling HP 20 / leak 2 (`data/enemies.json`), `starting_sap` 120 (`data/fertility.json`) | (a) worklog cycle-1 entry + impl-report "Decision record" contain the 3-row lever table (3.0→5.0, 30→240, 30→60) with rationale; (b)+(c) all greps match the exact values above. No GDD-pinned lever moved → **no CONSISTENCY_AUDIT row required** (state explicitly) | `TC-06.audit.txt` (grep outputs) |
| TC-07 | AC 7 (suites) | headless | stale-assembly checklist done | `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Tool.Tests` | Build: 0 errors. Sim: **316/316 PASS**; Game: **205/205 PASS**; Tool: **58/58 PASS** — each run ends `Passed! - Failed: 0` (or `Failed: 0, Passed: N` with N matching the counts; any failed count is FAIL) | `TC-07.log` (all four outputs concatenated) |
| TC-08 | AC 7 (Godot scripted-loop smoke) | headless (Godot) | TC-07 green; res/data verified in sync | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop > log 2>&1 &` then `sleep 60; kill %1` (exit 143 expected). Grep the log | Contains ALL of: `Bloomfall scripted loop — planted (11,8) ok=True`, `Ready issued (ok=True)`, `wave 2 active`, `Bloomfall wave advance — wave 1 cleared, wave 2 active`; ≥ 20 `Bloomfall sim tick` lines; **0** `SCRIPT ERROR` / `null instance` / `Cannot instantiate`; **0** `FAILED (` lines. Exit 143 (SIGTERM) is the pass condition, not a failure | `TC-08.log` |
| TC-09 | AC 1/2/5 via Godot harness (canonical dump) | headless (Godot) | TC-07 green; res/data in sync | Write two QA scripts, run each `--headless . -- --qa-script <path>` with sleep+kill: **A (competent chain):** `seed 1234` / `place bulb 11 7` / `place bulb 12 7` / `place bulb 13 7` / `advance 1300` / `ready` / `advance 600` / `dump-state <TC-09.chain.json>`. **B (naive):** `seed 1234` / `place bulb 12 7` / `advance 1300` / `dump-state <TC-09.naive.json>` | Log greps: A shows `place ok` ×3, `advance ok` ×2, `ready ok`, `dump-state ok`; B likewise. **Dump A** (`run_state`): `Wave == 2`, `Phase == Tending`, `tick == 1788`, `SapLevel == 94`, `Sap.Amount == 68`; 3 leaks occurred (SapLevel 100 − 3×2 = 94). **Dump B**: `Wave == 1`, `Phase == Tending`, `tick == 1296`, `SapLevel == 92` (4 leaks × 2 = 8 Sap lost) | `TC-09.log`, `TC-09.chain.json`, `TC-09.naive.json` |
| TC-10 | Determinism re-run | headless (Godot) | TC-09 done | Re-run QA script A verbatim into `TC-10.chain2.json`; `cmp TC-09.chain.json TC-10.chain2.json` | `cmp` exit 0 — dumps **byte-identical** (envelope carries no timestamp; same seed 1234 → identical RunState + RNG sections) | `TC-10.chain2.json` + `cmp` exit code in `TC-10.log` |
| TC-11 | Regression: M3a-004 shared evidence (impl-report open issue 1) | headless | same | (a) `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~Wave12_EscortSquads_DuesCountsAndStatsPin`; (b) inspect `PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/TC-01.spawn-log.txt` and `TC-01.state.json`; (c) if stale, re-capture: re-run the M3a-004 TC-01 probe pattern (wave-12 armed at tick T, record spawns + RunCheckpoint dump; see `PROGRESS/stories/M3a-004-soloist-minimal-boss/test-plan.md` TC-01) into the M1-005 evidence dir as `TC-11.spawn-log.txt` / `TC-11.state.json` | (a) exit 0, `Passed: 1` (SoloistTests re-pinned: escort speed 5.0f, last escort leak 882). (b) Current working-tree evidence is STALE: spawn-log shows escort `speed=3` (pre-retune) and state `Sap Amount 122`. (c) After re-capture: escort cinderlings show `speed=5`; Sap at the M3a-004 TC-01 capture point == **121** (impl-report open issue 1: 122 → 121 under retuned data). If re-capture is not reproducible, record the staleness explicitly and rely on (a) | `TC-11.log`, `TC-11.spawn-log.txt`, `TC-11.state.json` |

### Godot invocation snippets (copy-paste)

```bash
mkdir -p PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence
cd src/Bloomfall.Game
# TC-08 scripted loop (60 s window; exit 143 expected)
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop \
  > ../../PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/TC-08.log 2>&1 &
GPID=$!; sleep 60; kill $GPID
# TC-09 QA scripts (script runs synchronously on the first processed frame;
# advancement stops after capture — still needs the kill, no auto-quit)
printf 'seed 1234\nplace bulb 11 7\nplace bulb 12 7\nplace bulb 13 7\nadvance 1300\nready\nadvance 600\ndump-state ../../PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/TC-09.chain.json\n' > /tmp/m1005-chain.txt
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --qa-script /tmp/m1005-chain.txt \
  > ../../PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/TC-09.log 2>&1 &
GPID=$!; sleep 30; kill $GPID
```

## Coverage map

| AC | Cases | Note |
|----|-------|------|
| 1 (3-bulb clean clear: 0 leaks / 6 kills / SapLevel 100) | TC-01, TC-09 | xunit pin + Godot harness dump (Wave 2 chained proves the clean clear carried) |
| 2 (1-bulb ≥ 3 leaks, SapLevel ≤ 94) | TC-02, TC-09 (dump B) | measured 4 leaks / SapLevel 92 |
| 3 (levers recorded; GDD pins audit) | TC-06 | doc/data audit — no runtime test possible; grep-able |
| 4 (first engagement ≥ 3 tiles before Heartwood) | TC-03 | regression pin; geometry unchanged by the retune |
| 5 (waves 2–4 feasible) | TC-04, TC-05, TC-09 (dump A) | wave-2 exactly-3-leak boundary pin + wave-2 economics + wave-4 smoke |
| 6 (feel 20–40 s / 1200–2400 ticks) | TC-01 | measured 1284 ticks = 21.4 s; band asserted in-test |
| 7 (gates: build + suites + scripted-loop) | TC-07, TC-08 | plus TC-09/TC-10 harness-level confirmation |

All 7 ACs covered. No AC needs GUI execution (sim-only surface; every outcome is
observable in sim state or logs).

## Out of scope

- **Aesthetic/visual grading** — none required (no view-ux ACs; step 6c not applicable to
  this story).
- **Audio, performance, frame rate** — no AC touches them.
- **Waves 5–12 balance** beyond the wave-4 smoke (story scope ends at wave 4; wave-12
  soloist pins are covered by TC-11's regression check only).
- **M3a-009 choreography** (downstream dep, same wave table) — its own story re-derives pins
  from the recorded deltas (wave-1 clear 1284/1296, terminal 9403, RunCap 9411).
- **Editor-GUI run** — no "see X" ACs; headless equivalents exist for everything (TC-08/09/10).
- **RED-state re-proof** — the pre-retune RED evidence (3-bulb 5 kills/1 leak/98, clear 309;
  wave-2 5 leaks) lives in the worklog/impl-report, not re-run against reverted data
  (impl-report deviation 4).