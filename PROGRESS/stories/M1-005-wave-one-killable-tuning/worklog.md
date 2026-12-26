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