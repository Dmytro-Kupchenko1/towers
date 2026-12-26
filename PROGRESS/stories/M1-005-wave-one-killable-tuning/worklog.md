# Worklog: M1-005-wave-one-killable-tuning

## 2026-12-26 19:34 — Step 1 (plan story)

done: story-plan.md + brief.md written. Refined the 5 draft ACs into 7 numbered, mechanically
testable ACs (added explicit lane-coverage AC and 20–40 s / 1200–2400-tick feel measurement).
Key findings: all retune levers except the four GDD Appendix pins (thorn 12/1.0, bulb 40,
cinderling 20 HP/leak 2, starting Sap 120) are invented tuning free to change (M0-002/M1-003
precedent); M1-003 combat tick pins will shift and must be re-pinned in-story; flagged the
wave-1 pacing tension (~5.2 s today vs 20–40 s feel target) as the main step-3 design question;
flagged M3a-009 downstream dep (same wave table). Provenance: e59929e + f5bc02e0 (re-verified).

next: step 2 (evaluate story plan)

## 2026-12-26 19:50 — Step 2 (evaluate story)

done: story-evaluation.md written. VERDICT: APPROVED (checklist 1–5 all PASS; determinism PASS).
Verified against data/: thorn 12/1.0/rng 4, bulb 40/2 sockets, cinderling 20 HP/leak 2/3.0 t/s,
starting Sap 120/fertility 0.2, wave-1 shape (6 Cinderlings, vent_north, interval 30, +30), map
geometry (Heartwood (12,8), 8 heartwood-cluster root nodes, lane_north rows 1–6) — all match the
brief/story. Sim.cs CombatStep (band LIVE at fire time, arrival re-evaluation, no RNG) and
Targeting (Id tie-break) confirmed; PlantOrganism root-node rule confirmed.
Notes passed to step 3: (a) story context's "~2 tiles before Heartwood" coverage claim is off —
rng 4 from (12,7) already covers lane rows 3–6, so AC 4 passes today as a regression pin; (b) 20–40 s
feel target needs a compound speed+interval lever (today ~5.2 s); (c) wave-2 Sap math (no 4th bulb
affordable) must be verified; (d) pin the 3 bot root nodes in step 3.
Provenance: 8442c3f + a7f27113 (story.md) + fad69cf2 (story-plan.md), copied from dispatch.

next: step 3 (draft TDD implementation plan)

## 2026-12-26 20:20 — Step 3 (draft TDD implementation plan)

done: impl-plan.md written. SOLO mode (3 cycles ≤ 3 → sdlc-implementer full lane). Locked the
compound lever set empirically (scratch-copy probe runs, seed 1234): cinderling speed 3.0 → 5.0
t/s (96-tick north march; solo kill latency > march → structural naive leaks), wave-1 interval
30 → 240 (clear 309 → 1284 ticks = 21.4 s ∈ 20–40 s band), wave-2 vent_north interval 30 → 60
(wave-2 leaks 5 → exactly 3 ≤ budget). Probe-verified: 3-bulb (11,7)/(12,7)/(13,7) = 6 kills /
0 leaks / SapLevel 100 / clear 1284; 1-bulb (12,7) = 4 leaks / SapLevel 92 ≤ 94; wave 2 = 3
leaks / no defeat; wave-2 Sap 32 (+trickle < 40) → 4th bulb unaffordable (evaluator note 4 ✓).
Pre-tuning RED confirmed (3-bulb 5 kills/1 leak/98, clear 309 ticks). Bot root nodes pinned
(front row (11,7)/(12,7)/(13,7); naive (12,7)) — evaluator note 5 / open question 6 ✓. AC 4 is
a regression pin (geometry unchanged, evaluator note 1 ✓). No GDD-pinned lever moved → no
CONSISTENCY_AUDIT row; sim code untouched (data-only, no seam). Re-pin surface listed per cycle
(WaveScriptTests 12-wave cascade is the biggest). Wave deltas recorded for downstream M3a-009. Provenance: a2f87fa + a7f27113 (story.md) + fad69cf2 (story-plan.md) +
119c99af (story-evaluation.md), copied from dispatch.

next: step 4 (evaluate implementation plan)

## 2026-12-26 20:45 — Step 4 (evaluate implementation plan)

done: impl-plan-evaluation.md written. VERDICT: APPROVED (checklist 1–6 all PASS; cycle-1
strict RED→GREEN, cycles 2–3 pin-hardening with documented pre-retune RED evidence — noted
as sound adaptation for a data-only retune). Verified against repo: all re-pin surfaces exist
with the claimed pins (WaveOneLoopTests {1,30…150}/289/340, WaveScriptTests spawn+159/+219 +
289/717/1307/2047 cascade, CombatTests Within150Ticks, WaveDataTests interval-30 pin,
EnemyStatsDataTests 3.0f pin, PhaseStateMachine ~349, EnemyMarch ~137, QaScriptTests tick-258
+ no-plant timeline, Boot.cs ScriptTickBudget 4000). Arithmetic sanity-checked independently:
5.0 t/s = 12 ticks/tile → north march 96 (leak spawn+95), east 132 (spawn+131); interval 240 →
clear 1284 ∈ [1200,2400] = 21.4 s ✓; 1-bulb leaks {336,576,816,1056} = 4 ≥ 3, SapLevel 92 ✓;
wave-2 3 leaks (N 1524+96=1620, E 1464/1494+132=1596/1626), SapLevel 94 ✓; Sap 32 → wave-2
+1 trickle = 33 < 40 (4th bulb unaffordable ✓); band ×1.25 → 15 DMG/48-tick/2-hit ✓; corruptor
50 HP → 4 hits ✓. No GDD-pinned lever moved → no CONSISTENCY_AUDIT row required (correct per
AC 3); wave deltas recorded for M3a-009 ✓. Non-blocking notes passed to step 5: (a) lever-table
latency approximations (spawn+108/+60) drift from probe numbers (spawn+85/+53–84) — worklog
record should state measured latencies; (b) PhaseStateMachine ~349 is the single-spawn truncated
script (re-pin 1+95 = 96, not 1295 — that value is EnemyMarchTests line 137); (c) QaScriptTests
tick-258 golden shifts to two enemies near (12,1). Provenance: 2ca6b43 + 267ebf45, copied from dispatch.

next: step 5 (implement story, SOLO mode)

## 2026-12-26 21:30 — Step 5 cycle 1 (RED → GREEN: data levers + re-pin surface)

done: CYCLE 1 GREEN. RED (assertion-red, re-confirmed post-resume): all 3
WaveOneKillabilityTests fail pre-tuning (3-bulb 5 kills/1 leak/SapLevel 98,
clear 309; 1-bulb 0 leaks ≤ 3 pass-shaped but wrong drain; wave-2 5 leaks).

Levers applied (data-only, M3-002 precedent — no sim code touched):
| lever | before | after | file |
|---|---|---|---|
| cinderling speed (t/s) | 3.0 | 5.0 | data/enemies.json (+$comment_m1_005_tuning) |
| wave-1 spawn_interval_ticks | 30 | 240 | data/waves/heartwood.json |
| wave-2 vent_north group interval | 30 | 60 | data/waves/heartwood.json (vent_east stays 30/start_due 180) |

MEASURED latencies (seed 1234, probe-verified — evaluator note (a): these are
the numbers, not the lever-table approximations): north march 96 ticks (8
tiles × 12 ticks/tile at 5.0 t/s) → leak spawn+96 recorded at tile (12,7);
east march 132 (11 × 12) → leak spawn+132 at (13,8). Solo-kill latency:
spawn+85 (1-bulb (12,7), kill tick 86). 3-bulb kills: spawn+53 (12,4) /
+72 (12,6) / +84 (12,7) / +84 (12,7) + 2 pile-merge joins = 6 kills / 0
leaks / SapLevel 100 / 3-bulb clear (park) 1284 ticks = 21.4 s ∈ [20,40] s ✓
(leak-only wave-table completion anchor: 1296).
1-bulb: kills t86 + t1285, leaks {336,576,816,1056} = 4 ≥ 3 ✓, SapLevel 92.
Truncated single-spawn terminal = 97 (PhaseStateMachine pin).

Re-pin surface (all re-derived empirically via throwaway probe M1005RepinProbe
P1–P11, then deleted): PhaseStateMachineTests (parks 1296/1812/2402/3142/
3664/4194/4994/5734/6684/7361/8521, terminal 9403, RunCap 9411),
WaveScriptTests (176-entry spawn table, completions, grants, Wave4PressureE2E
window 1..3657: leaks 14/4/1/10, SapLevel 15, wallet 240), WaveOneLoopTests
(kills t66/t324/t576/t816, 6 kills/0 leaks), EnemyStatsDataTests (5.0f ×2),
WaveDataTests (interval 240; wave-2 N group 0/60), EnemyMarchTests (dues i×240,
5.0f; hand-built cycle fixtures keep their own 3.0/interval-30 movement pins —
documented in file header), RunDataRootTests (T160/T309), DeterminismTests
(4000-cap: wave 6, anchor 3664, SapLevel 92, 10 enemies, sap 320; transitions
parks 1296/1812/2402/3142, final tick 3172; DropSequence kill ~tick 85),
EconomyTests (T481 sap 121; T3600 sap 277/SapLevel 68; T5400 sap 446/SapLevel
80; park 1296 sap 152; accumulator emit 1441 sap 153), SoloistTests
(escort speed 5.0f, last escort leaks 750+132=882).

Verification: dotnet test tests/Bloomfall.Sim.Tests → 323/323 PASS (baseline
was 28 failed / 284 passed). SyncData run after data edits.

Decision record (M3-002 precedent): chose the compound speed+interval lever
set over thorn-dmg/bulb-cost alternatives because it keeps every GDD Appendix
pin untouched (thorn 12/1.0, bulb 40, cinderling 20 HP/leak 2, Sap 120), makes
wave 1 structurally killable for the 3-bulb bot (solo kill latency spawn+85 <
north march 96), and leaves wave 2 at exactly 3 leaks via the N-interval 60
lever (E squad unchanged). No GDD-pinned lever moved → no CONSISTENCY_AUDIT
row. Wave deltas for M3a-009: wave-1 clear 309→1284 (3-bulb) / 309→1296
(leak-only anchor); wave-2 arm 309→1296, completion 738→1812; wave-3
1328→2402; wave-4 2068→3142; terminal 8530→9403.

next: step 5 cycle 2 (engagement-position + wave-2/wave-4 hardening pins)

## 2026-12-26 21:55 — Step 5 cycle 2 (AC 4 regression + AC 5 wave-2/wave-4 pins)

done: CYCLE 2 GREEN. Extended WaveOneKillabilityTests with 4 tests (7 total in
the class, all green). RED evidence per impl-plan line 114: these pins encode
post-retune numbers — against pre-cycle-1 data the wave-2 pin fails (5 leaks
at interval 30, s=3.0); against cycle-1 data they are pin-hardening (green on
first run after empirical pin-fixing, two iterations: due-d-at-anchor+d spawn
convention 1344/1404 not 1345/1405; wave-2 park 1788 not 1757).

Pinned empirically (seed 1234, 3-bulb front row, chain with auto-Ready):
- AC 4 FirstEngagement: first kill t54@(12,4) on lane_north, Chebyshev 4 ≥ 3
  from Heartwood (12,8) — regression pin (geometry unchanged by retune).
- AC 5 Wave2_ThreeBulb (armed at wave-1 park 1284): spawns {1285,1344,1404,
  1464,1464,1494,1524,1584,1644,1704} (8 N dues 0–420 @60 + 2 E dues 180/210
  @30); EXACTLY 3 leaks {1596 E, 1620 N(spawn 1524), 1626 E} ≤ budget; 7 of 8
  N cinderlings killed by the volley; SapLevel 94 > 0; park 1788 (last N
  spawn 1704 dies at +84, pile-merge join, before its 1800 leak).
- AC 5 Wave2_FourthBulb: wallet 32 at wave-2 arm (0 + 30 reward + 2 trickle);
  4th bulb (40) on free root node (11,8) → PlantRejection.InsufficientSap;
  wallet < 40 through every wave-2 Combat tick (32 → 33 at tick 1429 from the
  carried trickle accumulator); completion wallet 68 = 32 + 1 trickle + 35
  wave-2 reward. Wave 2 provably carried by the same 3 bulbs (evaluator note 4).
- AC 5 Wave4_Pressure_Smoke: chain w1→w4 (raw loop — waves 3/4 carry husks
  (leak 6)/corruptors (leak 3) whose damage breaks DriveUntilPark's
  cinderling-only gone accounting); wave 4 arms at the wave-3 park anchor,
  spawns exactly 11 at vent_east (23,8): 8 cinderlings anchor+1/30/…/210 +
  3 corruptors anchor+240/270/300; no crash, no soft-lock (wave 4 parks
  Tending), SapLevel > 0 (no defeat).

Verification: dotnet test tests/Bloomfall.Sim.Tests → 316/316 PASS (323 − 11
probe tests deleted + 4 new). No data changes this cycle (pins only).

next: step 5 cycle 3 (finish: QaScriptTests re-pin + full verification + smoke gate + impl-report)

## 2026-12-26 22:40 — Step 5 cycle 3 (finish: Game.Tests re-pin + full verification)

done: CYCLE 3 re-pin complete. Game.Tests carried six pre-retune pins the sim-suite
pass didn't cover; all re-pinned empirically (seed 1234, shipped data):

- QaScriptTests.Fixture_WaveCombat: tick-258 golden → tick-52 dump (script restructured:
  seed/place/advance 52/feed/dump). Probe-mapped the post-retune combat window: spawns
  {1,240,…,1200} at 5.0 t/s leave exactly ONE cinderling on the lane at a time; the
  first hit lands at tick 54 (hp 20→5) and the second cinderling's hit resolves
  same-tick at distance 0 (no in-flight projectile ever appears for it). Tick 52 is
  the only combat-juice frame: cinderling at (12,4) hp 20 + 1 thorn projectile in
  flight. Pins: tick 52, Phase Combat, Wave 1, capture convention 52 ≥ 0+1, 1 enemy
  cinderling@(12,4), 1 organism, Projectiles ≥ 1, feed rejection InsufficientCompost
  (line 4), log lines 2/3/4/5 renumbered.
- QaScriptTests.WaveCombatDump_SatisfiesCaptureAssert: still passes (advance 60, no
  plants); stale due-150 comment → due-1200.
- ViewSyncTests (3 tests + header): leak-only wave-1 pins 1/30/150/160/309 →
  1/97/240/336/1296 (first leak spawn 1+96; sixth leak spawn 1200+96 = completion).
  Pool-reuse discovery: with one enemy on the lane at a time, TotalCreated stays 1
  (the leaked enemy's view is reacquired) — ViewCount pins TC 1 / FreeCount 0↔1;
  RenderPositions + RepeatedSync tick-30 enemy count 2 → 1.
- WavePreviewHudTests.Preview_Tending_Wave2 + HudLabelTests.Hud_PhaseLabelUpdatesOnTransition:
  leak-only park 309 → 1296.
- ToolBeltHudTests.Belt_Cooldowns_FrozenInTending: park 309 → 1296, but the 7s
  attuned sickle cooldown (420 ticks) burns out before the longer park — added a
  late re-spend at tick ≥ 1000 (ready again at 420; re-spent cooldown runs to 1420,
  frozen ≈ 2.07s > 0 at the 1296 park). Freeze-window assertions unchanged.

Verification so far: Sim.Tests 316/316 PASS, Game.Tests 205/205 PASS.

next: full verification (build + all suites) + Godot smoke gate + impl-report.md

## 2026-12-26 23:20 — Step 5 finish (full verification + smoke gate + impl-report)

done: FULL VERIFICATION GREEN.

- `dotnet build BLOOMFALL.sln`: 0 Warning(s) / 0 Error(s).
- `dotnet test tests/Bloomfall.Sim.Tests`: 316/316 PASS.
- `dotnet test tests/Bloomfall.Game.Tests`: 205/205 PASS.
- `dotnet test tests/Bloomfall.Tool.Tests`: 58/58 PASS (in sln — ran it too).

Godot smoke gate (stale-assembly checklist honored: SyncData → build → run):
- First scripted-loop runs (no `--` separator) stalled at tick 1260 every time.
  Root cause (diagnosed via CPU sampling + QA-script cross-probe): without `--`,
  `OS.GetCmdlineUserArgs()` is empty → `_scriptedLoop=false` → the run took the
  real-time-delta path; `Sim.Advance` is Combat-gated, so the sim parked Tending
  at 1296 and froze (last 60-tick log boundary = 1260; CPU idle ~2%). Not a
  retune bug — a harness invocation bug. The QA-script probe (`-- --qa-script`
  seed 1234 / advance 1296 / ready / dump-state) proved the sim layer green:
  tick 1296, Combat, wave 2, SapLevel 88 (wave-1 leak drain 6×2=12), dump valid.
- Re-run `-- --scripted-loop` (60 s window): PASS —
  `Bloomfall scripted loop — planted (11,8) ok=True`,
  `Bloomfall scripted loop — Ready issued (ok=True)`,
  `Bloomfall scripted loop — wave 2 active`,
  `Bloomfall wave advance — wave 1 cleared, wave 2 active`,
  21× `Bloomfall sim tick` lines, 0 SCRIPT ERROR / null-instance / Cannot-instantiate.
  Exit 143 (SIGTERM kill — Boot has no auto-quit after `_scriptDone` by design;
  `timeout`/`gtimeout` not installed on this machine, sleep+kill is the equivalent).
- ScriptTickBudget stays 4000 — wave-1 leak-only park 1296 (and the scripted
  loop's own plant+ready terminal ≈ 1300) fit without a bump.
- Evidence log saved: PROGRESS/shared/m1005-smoke-gate.log.

impl-report.md written (provenance dea1457 + 267ebf45 + 95f837eb). Working tree
left uncommitted for step 7.

next: step 7 (review, commit, PR)

## 2026-12-26 23:36 — Step 6a (draft manual test plan)

done: test-plan.md written. 11 mechanical cases covering all 7 ACs — all headless
(sim-only surface, no "see X" ACs → no GUI-only cases): TC-01 AC1+AC6 (3-bulb clean clear
+ 1284-tick feel band, xunit filter WaveOneKillability tests), TC-02 AC2 (1-bulb 4 leaks /
SapLevel 92), TC-03 AC4 (first engagement (12,4), Chebyshev 4 ≥ 3), TC-04 AC5 wave-2
(exactly 3 leaks {1596,1620,1626} / SapLevel 94 / wallet 32→68 4th-bulb rejection),
TC-05 AC5 wave-4 smoke, TC-06 AC3 doc/data audit (3 levers + GDD pins unchanged → no
CONSISTENCY_AUDIT row), TC-07 AC7 build + Sim 316 / Game 205 / Tool 58 suites, TC-08 AC7
Godot `-- --scripted-loop` smoke (`--` separator required; exit 143 expected), TC-09
BACKLOG-005 QA harness canonical dumps (3-bulb chain → tick 1788/Wave 2/Tending/SapLevel
94/wallet 68; 1-bulb naive → tick 1296/Wave 1/SapLevel 92), TC-10 determinism re-run
(byte-identical dumps — verified CaptureJson envelope has no timestamp fields), TC-11
regression: M3a-004 shared evidence re-capture (impl-report open issue 1 — verified
working-tree evidence is STALE: spawn-log speed=3, Sap Amount 122; post-retune targets
speed=5 / Sap 121). Environment contract records: working tree UNCOMMITTED (HEAD 7ef6c2e),
res/data sync verification (`diff -rq data src/Bloomfall.Game/res/data` empty), seed 1234,
evidence dir PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/. Provenance:
7ef6c2e + fad69cf2 + 267ebf45 + c8338b2c, copied from dispatch (shas re-verified).

next: step 6b (execute manual QA)
## 2026-12-26 — Step 6b (execute manual QA)

Environment: branch sdlc/M1-005-wave-one-killable-tuning, HEAD 247b690 (step-5 changes uncommitted,
verified via git status). Stale-assembly checklist: SyncData run + `diff -rq data
src/Bloomfall.Game/res/data` EMPTY. `dotnet build BLOOMFALL.sln` 0 Error(s) (19 pre-existing
CS8619 nullability warnings in untouched test files — recorded as deviation). Editor-PID
pre-flight: no Godot editor running. Seed 1234 everywhere. Evidence dir
PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/.

done: TC-01 PASS (WaveOne_ThreeBulb_FrontRow_CleanClear_Pinned + WaveOne_ClearDuration_FeelBand
both `Passed! - Failed: 0, Passed: 1`, exit 0).
done: TC-02 PASS (WaveOne_OneBulb_FrontRow_LeakFloor_Pinned, exit 0).
done: TC-03 PASS (FirstEngagement_AtLeast3TilesBeforeHeartwood_Pinned, exit 0).
done: TC-04 PASS (Wave2_ThreeBulb_AtMostThreeLeaks_Pinned + Wave2_FourthBulb_Unaffordable_Pinned,
both exit 0, Passed 1).
done: TC-05 PASS (Wave4_Pressure_Smoke_NoCrash_NoSoftlock, exit 0, Passed 1).

next: TC-06 (doc/data audit)
done: TC-06 PASS (audit TC-06.audit.txt: worklog+impl-report lever table 3.0→5.0/30→240/30→60 +
Decision record rationale; data levers verified in data/enemies.json (5.0) + waves/heartwood.json
(240 / 60); GDD pins unchanged: thorn 12/1.0, bulb 40, cinderling hp 20/leak 2, starting_sap 120;
no GDD-pinned lever moved → no CONSISTENCY_AUDIT row required, stated explicitly).

next: TC-07 (build + all three suites)
done: TC-07 PASS (build 0 Error(s); Sim 316/316, Game 205/205, Tool 58/58 — all `Failed: 0`).

next: TC-08 (Godot -- --scripted-loop smoke)
done: TC-08 PASS (Godot 4.8.stable.mono, `-- --scripted-loop`, exit 143 SIGTERM expected; log has
planted (11,8) ok=True ×1, Ready issued (ok=True) ×1, wave 2 active ×2, wave advance line ×1,
21× `Bloomfall sim tick`, 0 SCRIPT ERROR / null instance / Cannot instantiate / FAILED ().

next: TC-09 (QA harness canonical dumps A/B)
done: TC-09 PASS (chain dump A: tick 1788 / Wave 2 / Phase Tending(2) / SapLevel 94 / Sap.Amount
68 / schema v1; naive dump B: Wave 1 / Tending / SapLevel 92 (4 leaks {336,576,816,1056} ×2,
kills t86+t1285). DEVIATION: dump B tick = 1285, plan said 1296 — 1296 is the leak-only
completion anchor; with the bulb planted the 6th cinderling dies at 1285 (plan's own TC-02 pins
that kill), so the wave parks at 1285. Canonical xunit pin (WaveOne_OneBulb_FrontRow_LeakFloor_
Pinned) passes with the identical schedule → plan artifact error, not a product bug.
next: TC-10 (determinism re-run)
done: TC-10 PASS (script A verbatim re-run → cmp TC-09.chain.json vs TC-10.chain2.json exit 0,
byte-identical dumps; seed 1234, no timestamp fields in envelope).

next: TC-11 (M3a-004 evidence regression + re-capture)
done: TC-10 PASS (script A verbatim re-run → cmp TC-09.chain.json vs TC-10.chain2.json exit 0,
byte-identical dumps; seed 1234, no timestamp fields in envelope).
done: TC-11 PASS ((a) Wave12_EscortSquads_DuesCountsAndStatsPin exit 0 Passed 1 — escorts pinned
5.0f; (b) committed HEAD baseline STALE as plan says (speed=3, Sap 122), working tree already
re-captured by step 5 (speed=5, Sap 121); (c) independent re-capture via throwaway probe
(golden wave-12 arm seed 1234, 970 ticks) → TC-11.spawn-log.txt / TC-11.state.json BYTE-IDENTICAL
to step-5's re-capture; trickle arithmetic 122→121 explained (completion ~970→882 drops one
trickle pulse). M3a-004 evidence files untouched by 6b beyond step-5's recorded re-capture.
next: test-report.md
done: test-report.md written. VERDICT: PASS — all 11 cases green, no bugs. Deviations recorded:
TC-09 dump-B tick 1285 (plan artifact — 1296 is the leak-only anchor; xunit pin passes with the
t1285 kill), 19 pre-existing build warnings (0 errors; incremental rebuild 0), TC-04b.log split,
TC-11 working-tree M3a-004 evidence already re-captured by step 5 (6b verified byte-identical via
independent probe; committed HEAD baseline remains stale pre-retune).

next: step 7 (review, commit, PR)

## 2026-12-26 23:59 — Step 7 (review, commit, PR)

done: review.md written. VERDICT: APPROVED — no BLOCKER/MAJOR. Re-ran verification
independently: build 0 Error(s) (19 pre-existing CS8619 warnings), Sim 316/316, Game
205/205, Tool 58/58; WaveOneKillabilityTests spot-check 7/7. Godot smoke gate re-run
(`-- --scripted-loop`, exit 143 expected): 21× `Bloomfall sim tick`, planted/Ready/wave-2
markers, 0 SCRIPT ERROR — matches step-5 evidence. GDD pins verified untouched (thorn
12/1.0, bulb 40, cinderling 20 HP/leak 2, Sap 120); res/data sync empty; no sim code
touched; CONSISTENCY_AUDIT untouched (no pinned lever moved). QA PASS 11/11 with all
evidence files present; no bugs. NIT fixed in-review: Wave2_ThreeBulb doc-comment spawn
ticks corrected to the 1344/1404/… convention (suite re-run green). NIT recorded:
`.local/` + `Library/` editor caches untracked and not gitignored (backlog item).
Committed 562c0c6 (21 files: data + res/data + 16 tests + pipeline.json); pushed and
opened PR https://github.com/Dmytro-Kupchenko1/towers/pull/29. CI (build-test/data-sync/
godot-boot) pending at review time — best-effort recorded, not blocking. Board state set
to `in test` with the PR link. M3a-009 wave deltas recorded in the PR body (wave-1 clear
1284/1296, terminal 9403, RunCap 9411).

next: none (step 7 complete)
