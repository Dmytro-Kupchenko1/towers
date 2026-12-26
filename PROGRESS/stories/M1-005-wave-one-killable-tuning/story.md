---
story-key: M1-005-wave-one-killable-tuning
state: in test
lane: full
surface: sim-only
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (data/organs.json + data/enemies.json + data/fertility.json + Sim combat/targeting seams + new headless bot-feasibility tests in Bloomfall.Sim.Tests). Q2–Q5 yes (no GDD rewrite — Appendix B re-pin recorded worklog/audit-style per M3-002 precedent; sim rules unchanged, only data + test harness)."
branch: sdlc/M1-005-wave-one-killable-tuning
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/29
---

# User Story: Wave 1 is actually killable — a clean clear is achievable play

As a player, I want a competent wave-1 play (3 bulbs on sensible root nodes) to kill **all six**
Cinderlings with zero leaks, while naive play (1 bulb) still bleeds Sap Level — so the first wave
is a tense, winnable fight instead of a watched leak parade.

## Context

- Verified numbers (2026-12-26): thorn = 12 DMG, rate 1.0 (period 1.0 s; ×1.25 band at starting
  fertility 0.2 → 0.8 s), rng 4 tiles (`data/organs.json`); cinderling = 20 HP, 3.0 tiles/s,
  leak 2, spawn interval 30 ticks (`data/enemies.json`, `data/waves/heartwood.json`);
  starting Sap 120 = exactly 3 bulbs at 40 (`data/fertility.json`); bulb = 40 Sap, 2 sockets.
- Geometry pin: the north lane (column 12, rows 1–6) only enters thorn range ~2 tiles before the
  Heartwood at (12,8) — all 8 root nodes sit in the heartwood cluster, none on the lane. One bulb
  exposes each cinderling ≈1.7 s (rows 3–8) ≈ 2 hits ≈ 1 kill/1.6 s vs 2 spawns/s inflow →
  leaks are structural, not skill. Baseline captures: Sap Level 100→96→90 with one bulb
  (`PROGRESS/shared/WAVE1-SLICE/baseline/`).
- Hit math is reliable (Sim.cs CombatStep (b): arrival re-evaluates current Chebyshev distance —
  marching targets shorten their own flight), so the fix is numbers/geometry, not projectile logic.
- GDD Appendix B is the number source of truth; M3-002 set the precedent for recorded re-tunes
  (wave rewards) — same pattern here: worklog decision record + CONSISTENCY_AUDIT-style table row.

## Acceptance criteria (draft — refined in step 1)

- [ ] Mechanical feasibility test (Bloomfall.Sim.Tests, headless, deterministic): a bot plants
      3 bulbs on the chosen nodes and runs wave 1 → **0 leaks, all 6 killed, Sap Level 100**;
      a bot with 1 bulb leaks ≥ 3 (tension preserved). Test is RED before tuning lands.
- [ ] Re-tune levers (record chosen set + rationale in worklog; keep GDD deltas small):
      starting Sap, bulb sap_cost, thorn dmg/rate/rng, cinderling hp/speed, and/or a wave-1
      lane-coverage geometry fix (e.g. root-node or lane-path adjustment in `data/maps/heartwood.json`)
      so thorn range actually covers the lane approach, not just the heartwood doorstep.
- [ ] Waves 2–4 stay feasible: same bot harness extends to wave 2 (and wave 4 pressure check as
      smoke) — no regression that makes later waves impossible.
- [ ] Wave-1 feel target recorded: clean clear takes ~20–40 s with 1–2 close calls under naive
      play; numbers table (before/after) in worklog.
- [ ] `dotnet build BLOOMFALL.sln` + all three test suites green; headless `--scripted-loop`
      wave-1 clear stays green.

## Constraints / notes

- Sim rule code unchanged unless the geometry fix requires a seam (record if so).
- Determinism preserved: bot inputs are commands, no RNG in the feasibility path.
- M3a-009 (choreography) edits the same wave table — sequence after this story (declared dep).