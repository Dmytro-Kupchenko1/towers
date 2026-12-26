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