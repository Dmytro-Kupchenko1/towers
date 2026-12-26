---
story-key: M1-005-wave-one-killable-tuning
step: 3
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/story.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/story-plan.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/story-evaluation.md
subject-revision: a2f87fa + a7f27113 + fad69cf2 + 119c99af
produced-at: 2026-12-26 20:20
---

# Implementation Plan: M1-005-wave-one-killable-tuning (TDD)

## Step-5 mode: SOLO implementer (3 cycles ≤ 3 → full lane, `sdlc-implementer`)

## Locked lever set (empirically probed in a scratch copy, seed 1234)

The AC-6 feel target (1200–2400 ticks) and AC-2 leak floor pull in opposite directions on
speed/interval alone. The self-consistent compound solution — verified by running the actual
sim with candidate data before locking this plan:

| Lever | File | Before | After | Why |
|---|---|---|---|---|
| cinderling `speed_tiles_per_sec` | `data/enemies.json` | 3.0 | **5.0** | North march 8 tiles = 96 ticks (leak at spawn+95). At 5.0 t/s a solo thorn kill (contact+72 ≈ spawn+108) lands *after* the leak tick → naive play leaks structurally; a 3-bulb volley (contact+24 ≈ spawn+60) still beats the march. |
| wave 1 `spawn_interval_ticks` | `data/waves/heartwood.json` | 30 | **240** | Clear stretches 309 → **1284 ticks (21.4 s)** ∈ [1200, 2400] (AC 6). Spacing ≥ volley cadence (~55 ticks empirically) lets each cinderling die to a single volley → 3-bulb clean clear. |
| wave 2 vent_north group `spawn_interval_ticks` | `data/waves/heartwood.json` | 30 | **60** | At 5.0 t/s (96-tick march, 36-tick slack) interval 30 backlogs into 5 leaks; interval 60 (≥ cadence) lands wave 2 at exactly **3 leaks** (AC 5 budget). Wave 2 vent_east group stays 30 (E pair: march 132, slack 24 > backlog gain 18 → no leaks). |

No other levers move. GDD-pinned numbers untouched: thorn 12 DMG / 1.0 RATE, Bulb 40 Sap,
Cinderling 20 HP / leak 2, starting Sap 120, fertility 0.2 (×1.25 band → 15 DMG / 48-tick
period, 2-hit kill). **No GDD-pinned delta → no CONSISTENCY_AUDIT row required** (stated
explicitly in the worklog record). Map geometry, thorn rng 4, projectile_speed 10 unchanged —
AC 4 is a regression pin (evaluator note 1: rng 4 from (12,7) already covers lane rows 3–7).

### Probe results (scratch run, `Run(seed: 1234)`, golden data dir, auto-Ready on Tending)

Pre-tuning (s=3.0, w1 interval 30) — the RED state:
- 3 bulbs (11,7)/(12,7)/(13,7): wave 1 = 5 kills / **1 leak** (t309) / SapLevel 98 / clear tick 309 (5.1 s) → AC 1 RED (not clean), AC 6 RED (309 < 1200).
- 1 bulb (12,7): wave 1 = 3 kills / **5 leaks** (t189/219/249/279/309) / SapLevel 90 → AC 2 already green today (regression pin).

Post-tuning (s=5.0, w1 interval 240, w2 N interval 60):
- 3 bulbs: spawns {1, 240, 480, 720, 960, 1200}; kills t54@(12,4), t312@(12,6), t564@(12,7),
  t804@(12,7) + 2 pile-merge joins = **6 kills, 0 leaks, SapLevel 100**, completion tick
  **1284** (21.4 s), Sap = 32 (120 − 120 + 30 reward + 2 trickle). AC 1 ✓ AC 6 ✓.
- 1 bulb (12,7): kills t86@(12,7), t1285@(12,7) = 2 kills; **4 leaks** (t336, t576, t816,
  t1056) → SapLevel **92 ≤ 94**. AC 2 ✓ (≥ 3 leaks).
- Wave 2 (chained, 3 bulbs, N interval 60): spawns {1285, 1344, 1404, 1464, 1524, 1584,
  1644, 1704} (N ×8) + {1464, 1494} (E pair); **3 leaks** (t1596 E, t1620 N, t1626 E)
  ≤ 3 ✓; no defeat (SapLevel 94); wave 2 completes ~1788. AC 5 (wave 2) ✓.
- Wave-2 economics (evaluator note 4): Sap at wave-2 arm = 32; trickle over wave 2
  (~500 ticks ≈ 8.3 s × 0.125/s ≈ +1) → 33 < 40 → **4th bulb unaffordable**; wave 2 is
  carried by the same 3 bulbs. ✓
- Wave 4 smoke (chained w1→w4, no data change needed beyond the levers above): corruptors
  (1.5 t/s, 50 HP, armor 0 → 4 hits) leak ~3×3; cinderling backlog at interval 30 leaks
  ~5×2; cumulative SapLevel stays > 0 (≈46) → no defeat, no crash. Smoke passes.

### Pinned bot configuration (evaluator note 5 / open question 6)

- **Competent bot (AC 1/6):** 3 Bulbs+Thorn on the front row root nodes **(11,7), (12,7), (13,7)**
  (already in the map's 8 root nodes — no geometry edit, no MapGridLoader risk).
- **Naive bot (AC 2):** single Bulb+Thorn on **(12,7)** (lane-facing front node).
- Seed 1234 everywhere; bot inputs are `GameCommandPlantOrganism` commands; auto-Ready on
  Tending park (WaveOneLoopTests `AdvanceTicks` pattern) for chained waves.

## Criterion → test map

| AC | Test(s) | Cycle |
|---|---|---|
| 1 (3-bulb clean clear, RED first) | `WaveOne_ThreeBulb_FrontRow_CleanClear_Pinned` | 1 |
| 2 (1-bulb ≥ 3 leaks, Sap ≤ 94) | `WaveOne_OneBulb_FrontRow_LeakFloor_Pinned` | 1 |
| 3 (levers recorded before/after) | worklog table deliverable (no test) | 3 |
| 4 (first engagement ≥ 3 tiles before Heartwood) | `FirstEngagement_AtLeast3TilesBeforeHeartwood_Pinned` | 2 |
| 5 (wave 2 ≤ 3 leaks + no defeat; wave 4 smoke) | `Wave2_ThreeBulb_AtMostThreeLeaks_Pinned`, `Wave2_FourthBulb_Unaffordable_Pinned`, `Wave4_Pressure_Smoke_NoCrash_NoSoftlock` | 2 |
| 6 (clear 20–40 s recorded) | `WaveOne_ClearDuration_FeelBand` + worklog record | 1 (+3) |
| 7 (gates: build + both suites + scripted-loop) | full verification cycle | 3 |

## Cycle 1 — RED→GREEN: data retune + wave-1 pins + full Sim-suite re-pin

**RED — new file `tests/Bloomfall.Sim.Tests/WaveOneKillabilityTests.cs`** (harness: `Run(seed: 1234, dataRoot: <repo>/data)`, `BeginWave()`, plant commands, tick loop with auto-Ready on Tending, per-tick gone accounting `pileDelta + sapDelta/2 == gone` per WaveOneLoopTests):

1. `WaveOne_ThreeBulb_FrontRow_CleanClear_Pinned` — bulbs (11,7),(12,7),(13,7); run to wave-1 completion (window ~1700 ticks):
   - spawns == {1, 240, 480, 720, 960, 1200} (dues 0/240/…/1200, due-0 → tick 1);
   - 6 kills (gone accounting; age-0 formations t54@(12,4), t312@(12,6), t564@(12,7), t804@(12,7) + 2 merge joins — pin exact ticks empirically on first GREEN run);
   - 0 leaks; `SapLevel == 100`; `Sap.Amount == 32` (120 − 3×40 + 30 reward + 2 trickle — pin empirically);
   - wave-1 completion tick == 1284 (pin empirically), `LastRewardedWave == 1`.
2. `WaveOne_OneBulb_FrontRow_LeakFloor_Pinned` — bulb (12,7):
   - leaks ≥ 3 — exactly 4 at ticks {336, 576, 816, 1056} (pin empirically);
   - `SapLevel == 92` (≤ 94); 2 kills (t86@(12,7), t1285@(12,7) — empirical).
3. `WaveOne_ClearDuration_FeelBand` — completion tick ∈ [1200, 2400] (measured 1284 = 21.4 s); assert the exact tick too.

RED check against today's data: test 1 fails (5 kills / 1 leak / SapLevel 98 / clear 309), test 3 fails (309 < 1200). Test 2 passes today (5 leaks / 90) — it is the AC-2 regression floor and must stay green through the retune (4 leaks / 92 after).

**GREEN — data-only changes (verified: no sim code seam needed; CombatStep/PlantOrganism/wave loader untouched):**

- `data/enemies.json`: cinderling `"speed_tiles_per_sec": 3.0 → 5.0`; extend `$comment_m0_tuning` (or add `$comment_m1_005_tuning`): "M1-005 retunes cinderling speed to 5.0 t/s (96-tick north march; solo thorn kill latency > march → naive leaks structural; 3-bulb volley still pre-march). GDD §10 'Fast' qualitative only — invented tuning, M0-002 precedent."
- `data/waves/heartwood.json`: wave 1 `"spawn_interval_ticks": 30 → 240`; wave 2 vent_north group `"spawn_interval_ticks": 30 → 60` (vent_east group stays 30); update the wave-table `$comment` (wave-1 pacing M1-005: interval 240 → clear 1284 ticks ≈ 21.4 s; wave-2 N interval 60 → 3-leak budget at 5.0 t/s). Waves 3–12 untouched.

**Re-pin in the same cycle (suite must be green at cycle end — all empirical, run-and-read):**

- `WaveOneLoopTests.cs`: spawn pins {1,30,…,150} → {1,240,…,1200}; wave-1 completion 289 → ~1284; wave-2 activation/spawn pins (interval 60: 1285, 1345, …); kill/leak/economy pins for the test's (11,8)+(13,8) bulbs (contact row 4 = 48 ticks at 5.0 t/s; all 6 die solo, 0 leaks, SapLevel 100, Sap 70 + trickle); pile-chain pins (formation tiles/ages shift); window 340 → ~1750. `SameSeed_DoubleRun_IdenticalState` window extends likewise.
- `WaveDataTests.cs`: wave-1 interval/dues pins (30 → 240, dues 0–1200), wave-2 N-group interval pin (30 → 60).
- `EnemyStatsDataTests.cs`: cinderling speed pin 3.0 → 5.0.
- `CombatTests.cs`: march 20 → 12 ticks/tile; M1-003 golden-map arithmetic (range entry 60 / first hit 84 / death 126) shifts with speed 5.0 — re-pin empirically; `BulbThorn_KillsCinderlingWithin150Ticks` (kill latency ≈ 60 ticks at 5.0 — still < 150, keep the bound); Determinism pins.
- `PhaseStateMachineTests.cs` (~line 349): "last spawn (tick 150) + 159" → last spawn 1200 + 95 = 1295 (empirical).
- `EnemyMarchTests.cs` (~line 137): same last-leak re-pin.
- `WaveDirectorTests.cs`: wave-arm/due pins at the new intervals.
- `WaveScriptTests.cs`: **biggest re-pin surface** — the 12-wave back-to-back leak-only cascade. North march pins spawn+159 → spawn+95; east spawn+219 → spawn+131 (cinderlings only; husk 1.5 / burrower 2.0 / ash_moth 3.5 / spore_thief 4.0 / soloist 1.0 march unchanged); wave-1 spawns now span ticks 1–1200 and wave-2 N dues shift to the 60-interval → every wave's arm tick and the completion timeline (289/717/1307/2047) shifts. Re-derive the full schedule empirically.

**Verify (cycle gate):** `dotnet build BLOOMFALL.sln` && `dotnet test tests/Bloomfall.Sim.Tests` → GREEN.

## Cycle 2 — AC 4 regression + AC 5 wave-2/wave-4 smoke (extend `WaveOneKillabilityTests.cs`)

1. `FirstEngagement_AtLeast3TilesBeforeHeartwood_Pinned` (AC 4): first thorn engagement on lane_north at tile ≤ (12,5) — empirically the first kill/hit lands at (12,4) (~t54–60); assert Chebyshev distance from Heartwood (12,8) ≥ 3 tiles. Regression pin (passes today and after — evaluator note 1; bites only if rng/nodes move).
2. `Wave2_ThreeBulb_AtMostThreeLeaks_Pinned` (AC 5): chain wave 1 → wave 2 via auto-Ready; wave-2 spawns {1285, 1344, 1404, 1464, 1524, 1584, 1644, 1704} N + {1464, 1494} E (pin empirically); **exactly 3 leaks** (t1596, t1620, t1626) ≤ 3; `SapLevel == 94 > 0` (no defeat); wave-2 completion ~1788 (pin empirically). Note: the pin sits exactly on the budget boundary — deterministic (no RNG in combat path), stable across runs.
3. `Wave2_FourthBulb_Unaffordable_Pinned` (AC 5 economics, evaluator note 4): `Sap.Amount == 32` at wave-2 arm and `< 40` through wave 2 (trickle +1) → wave 2 is carried by the same 3 bulbs; assert a 4th `PlantOrganism` at wave-2 arm is rejected for Sap (or simply assert the wallet bound — pin the sim's actual rejection behavior empirically).
4. `Wave4_Pressure_Smoke_NoCrash_NoSoftlock` (AC 5): chain w1→w2→w3→w4 (auto-Ready); assert wave 4 arms and its spawns appear (8 vent_east cinderlings dues 0–210 + 3 vent_east corruptors dues 240–300, interval 30 — observed via the spawn-diff harness); sim keeps ticking past wave-4 arm (no soft-lock); `SapLevel > 0` (no defeat; cumulative leaks ≈ 54 < 100 HP budget).

RED note: these pins encode post-retune numbers; against pre-cycle-1 data the wave-2 pin fails (5 leaks at interval 30, s=3.0) — documented. Against cycle-1 data they are pin-hardening/regression (green on first run is acceptable for this cycle; the RED evidence is the pre-retune probe).

**Verify:** `dotnet build BLOOMFALL.sln` && `dotnet test tests/Bloomfall.Sim.Tests` → GREEN.

## Cycle 3 — AC 7 gates + records (finish cycle)

1. **Re-pin `tests/Bloomfall.Game.Tests/QaScriptTests.cs`** for 5.0 t/s + interval 240: wave-1 arm tick, first-death tick, the tick-258-arm pin, and the no-plant timeline (6 leaks × 2 = 12 Sap damage → SapLevel 88; spawns {1,240,…,1200}, leaks at spawn+95) — all empirical.
2. **Gates:** `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`.
3. **Headless scripted-loop (AC 7):** stale-assembly checklist per AGENTS.md — `dotnet run --project tools/SyncData` → `dotnet build` → Godot restart/reload → run: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . --scripted-loop`. Log must show `Bloomfall sim tick` lines, no SCRIPT ERROR. Wave-1 clear is now 1284 ticks — verify the scripted scenario fits `ScriptTickBudget = 4000` (wave 1 alone 1284 ✓; if the scenario chains waves 1–2+ and overruns, bump the budget and record it — data-only constant in Boot.cs, note in worklog).
4. **Worklog record (AC 3 + AC 6 deliverables):** the before/after lever table (above) with rationale + measured clear **1284 ticks = 21.4 s**; explicit statement that no GDD-pinned lever moved (no CONSISTENCY_AUDIT row needed); wave-table deltas recorded for downstream **M3a-009** (evaluator note 6): wave-1 interval 240, wave-2 N interval 60, cinderling 5.0 t/s.

**Verify:** build + both suites + scripted-loop green.

## Constraints honored

- **Sim rule code unchanged** — no seam needed (probe confirmed the entire retune is data-only); record stands.
- **Determinism:** seed 1234; no RNG in the combat/feasibility path (Targeting Id tie-break, CombatStep RNG-free); bot inputs are commands; `RunState` serializable.
- **`data/` is the number source**; SyncData before any Godot run.
- **Fertility band:** all arithmetic uses banded numbers (×1.25 → 15 DMG / 48-tick period / 2-hit kill) — evaluator note 2.
- Writes confined to `PROGRESS/stories/**` for planning artifacts; step 5 touches `data/`, `tests/`, and (cycle 3 only, if budget bump) `src/Bloomfall.Game/Boot.cs`.
- Story frontmatter `state` / `PROGRESS/INDEX.md` untouched (orchestrator domain).

## Risks

1. **WaveScriptTests cascade re-pin** is the largest surface (12-wave arm-tick cascade + march pins) — empirical run-and-read; budget time for it in cycle 1.
2. **Wave-2 3-leak pin sits exactly on the budget boundary** (3 ≤ 3) — deterministic, but any future cadence drift breaks it; the test comment should say so.
3. **WaveOneLoopTests window (340 ticks)** no longer contains wave-1 completion (~1284) — extend to ~1750 and re-derive its kill/leak/economy/pile pins.
4. **Scripted-loop budget 4000** vs the re-pinned wave 1 (1284) + any chained waves — verify fit in cycle 3; bump only if the scenario overruns (record).
5. **Trickle accounting in long windows:** 0.125 Sap/s combat-only; wave-1 window (1284 ticks ≈ 21.4 s) adds +2 Sap → Sap pins (32 / 70-style) must be computed over the actual window, not the old 340-tick assumption.
