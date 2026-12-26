---
story-key: M1-005-wave-one-killable-tuning
step: 2
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/story.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/story-plan.md
subject-revision: 8442c3f + a7f27113 + fad69cf2
evaluated-at: 2026-12-26 19:50
---

# Story Evaluation: M1-005-wave-one-killable-tuning

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story statement, verified-numbers context, draft ACs,
   and constraints; story-plan.md restates, refines to 7 numbered ACs, and supplies scope in/out,
   touchpoints, dependencies, 6 risks, and a test strategy. Nothing missing for a step-3 TDD plan.
2. **Testability — PASS.** ACs 1/2/4/5/6 map to deterministic xunit tests in `Bloomfall.Sim.Tests`
   (bot-driven `Sim`/`Run`, command inputs); AC 3 is an explicit worklog record check; AC 7 is the
   build + both suites + headless `--scripted-loop` gate. AC 1 is explicitly RED-before-tuning (TDD).
3. **GDD alignment — PASS.** Verified against `data/` and the brief's GDD excerpts: thorn 12 DMG /
   1.0 RATE / rng 4 (`data/organs.json`), Bulb 40 Sap / 2 sockets (`data/frames.json`), cinderling
   20 HP / leak 2 / 3.0 t/s (`data/enemies.json`), starting Sap 120 / fertility 0.2
   (`data/fertility.json`), wave 1 = 6 Cinderlings / vent_north / interval 30 / +30 reward
   (`data/waves/heartwood.json`), Heartwood (12,8), 8 root nodes in the heartwood cluster, lane_north
   (12,1)–(12,6) (`data/maps/heartwood.json`). Pinned-vs-invented split matches the data comments
   (M0-002/M1-003/M2-003/M3-002 precedent rows). Pinned changes require a CONSISTENCY_AUDIT-style
   row; no existing audit row conflicts (grep found none on wave-1 killability).
4. **Architecture alignment — PASS.** Retune is data-only (JSON), harness lives in
   `tests/Bloomfall.Sim.Tests` (pure net8.0 Sim, no Node2D); `PlantOrganism` root-node rule confirmed
   in Sim.cs:554–567 and the geometry fix works within it (move nodes / extend range); CombatStep /
   band-lookup semantics confirmed in Sim.cs:1271–1355 (band looked up LIVE at fire time, scales rate
   AND dmg; arrival re-evaluates current Chebyshev distance; no RNG); Sim seam optional and recorded.
5. **Scope — PASS.** One task: 6 data files + 1 new test file + worklog/audit record. Waves 2/4 are
   smoke checks only; choreography, GDD rewrite, new content, and waves 5–12 balance are explicitly
   out. No hidden mega-feature; full-lane rationale (WP-6 Q1: >2 source files) is sound.
6. **Determinism — PASS (informational).** No RNG in the combat/feasibility path — verified:
   `Targeting.SelectTarget` breaks ties by lowest Id (Targeting.cs:56–57), CombatStep is RNG-free
   (Sim.cs:1268–1269), bot inputs are commands, reproducible from a fixed seed.

Feasibility math spot-check (dispatch context): 3 bulbs × thorn at starting fertility 0.2 → ×1.25
band → 15 DMG/hit at 0.8 s period → 2 hits kill a 20 HP Cinderling → ~1 kill/0.8–1.0 s per thorn,
sequential single-target → 3 thorns ≈ 3 kills/s vs 2-spawns/s (30-tick interval) inflow → clean
clear is achievable; 1 bulb ≈ 1 kill/s vs 2/s inflow → structural
leaks (baseline 100→96→90 = 5 leaks confirms). AC 2's ≥ 3 leaks (Sap Level ≤ 94, leak 2 each) is
consistent and conservative. Wave 2 shape (8 N + 2 E = 10 cinderlings) and wave 4 shape (8
cinderlings + 3 corruptors, vent_east) match the wave table exactly.

## Notes for implementer

1. **Coverage arithmetic is slightly off in the story context, not in the ACs.** From front-row node
   (12,7), rng 4 Chebyshev already covers lane rows 3–6 plus doorstep tiles (12,7)/(12,8) — first
   engagement today is at lane tile (12,3), i.e. 5 tiles before Heartwood, not "~2 tiles". AC 4's
   (12,5) threshold therefore passes today with front-row nodes; keep it as a regression pin after
   the retune (it bites if the fix moves nodes or cuts rng). The structural problem is kill-rate vs
   inflow, not lane coverage per se — don't let step 3 over-spend on geometry if a pacing/speed lever
   suffices.
2. **Band arithmetic:** starting fertility 0.2 is the min-inclusive edge of the [0.2, 0.4) band →
   ×1.25 (first-match-wins). Effective thorn: 15 DMG / 0.8 s period. All retune arithmetic must use
   banded numbers (plan already states this — keep it).
3. **Feel-target tension (Risk 2) is real and is the main step-3 design question.** Today's wave 1
   runs ~5.2 s end-to-end (last spawn tick 150 + 8-tile march at 3.0 t/s ≈ 2.7 s). Hitting 20–40 s
   (1200–2400 ticks) requires a compound lever — e.g. cinderling speed down AND spawn interval up —
   not one lever. Pin a self-consistent combination in step 3 and re-pin the M1-003 golden-map tick
   arithmetic (range entry 60 / first hit 84 / death 126) in the same story.
4. **Wave-2 economics:** after 3 bulbs, wave 1 leaves ~0 Sap (120 − 120); wave-1 reward (+30) +
   trickle (~7–11) cannot afford a 4th bulb (40). Wave 2's ≤ 3-leak budget must therefore come from
   the same 3 bulbs — verify in step-3 arithmetic before locking AC 5.
5. **Open question 6 (which 3 root nodes the competent bot uses) must be pinned in step 3** so ACs
   1/2 are deterministic; front row (11,7)/(12,7)/(13,7) is the natural pick for lane_north.
6. **Downstream sequencing:** M3a-009 edits the same wave table after this story merges — keep wave
   deltas recorded (before/after + rationale) so choreography can build on the pinned numbers.
7. **Gate hygiene:** stale-assembly checklist per AGENTS.md (SyncData → build → editor reload) before
   the GUI/scripted-loop run; scripted-loop log must show `Bloomfall sim tick` lines, no SCRIPT ERROR.