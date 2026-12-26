---
story-key: M1-005-wave-one-killable-tuning
step: 1
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/story.md
subject-revision: e59929e + f5bc02e0
produced-at: 2026-12-26 19:34
---

# Story Plan: M1-005-wave-one-killable-tuning

## Restated story

As a player, I want a competent wave-1 play (3 bulbs on sensible root nodes) to kill **all six**
Cinderlings with zero leaks, while naive play (1 bulb) still bleeds Sap Level — so the first wave
is a tense, winnable fight instead of a watched leak parade. Today the leaks are structural:
thorn rng 4 only covers the north lane ~2 tiles before the Heartwood, all 8 root nodes sit in the
heartwood cluster (none on the lane), starting Sap 120 caps the player at 3 bulbs, and one bulb
exposes each Cinderling ≈1.7 s ≈ 2 hits ≈ 1 kill/1.6 s against a 2-spawns/s inflow (spawn interval
30 ticks). Baseline: Sap Level 100→96→90 with one bulb (`PROGRESS/shared/WAVE1-SLICE/baseline/`).

## Acceptance criteria

1. **Bot feasibility — competent play clears clean.** A deterministic headless test in
   `Bloomfall.Sim.Tests` drives a bot that plants 3 Bulbs (40 Sap each) on the chosen root nodes
   via `PlantOrganism` commands and runs wave 1 to completion: **0 leaks, all 6 Cinderlings
   killed, Sap Level 100** at wave clear. The test is RED before the tuning lands (TDD cycle 1).
2. **Tension preserved — naive play still bleeds.** Same harness with 1 bulb: **≥ 3 leaks**
   (Sap Level ≤ 94 after wave 1), proving a single bulb is not a free clear.
3. **Levers re-tuned and recorded.** The chosen delta set — from {starting Sap
   (`data/fertility.json`), Bulb `sap_cost` (`data/frames.json`), thorn dmg/rate/rng
   (`data/organs.json`), Cinderling hp/speed (`data/enemies.json`), wave-1 spawn pacing
   (`data/waves/heartwood.json`), geometry fix in `data/maps/heartwood.json`} — is recorded in
   the worklog as a before/after table with rationale (M3-002 precedent). GDD-pinned numbers
   (thorn 12 DMG / 1.0 RATE, Bulb 40 Sap, Cinderling 20 HP / leak 2, starting Sap 120) may only
   change with a CONSISTENCY_AUDIT-style row; invented tuning (thorn rng 4, projectile speed 10,
   Cinderling speed 3.0 t/s, spawn interval 30, root-node placement, lane path) is free to change.
4. **Lane coverage is real.** After the fix, thorn range from planted root nodes covers the north
   lane approach, not just the heartwood doorstep — mechanically asserted: a bot-planted bulb's
   first thorn engagement on lane_north happens ≥ 3 tiles before the Heartwood tile (12,8), i.e.
   at or above lane tile (12,5) going north.
5. **Waves 2–4 stay feasible.** The same bot harness extends: wave 2 (10 Cinderlings, both vents)
   completes without run defeat and with ≤ 3 leaks (strictly better than the all-leak baseline);
   wave 4 (pressure: 8 Cinderlings + 3 Corruptors, vent_east) runs to completion as a smoke check
   with no crash and no soft-lock. No regression makes later waves impossible.
6. **Wave-1 feel target met and recorded.** Clean clear duration lands in **20–40 s** (1200–2400
   ticks at 60 Hz), measured by the bot harness; the measured value is recorded in the worklog
   alongside the before/after numbers table.
7. **Gates green.** `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests` and
   `dotnet test tests/Bloomfall.Game.Tests` (existing combat pins — M1-003 tick arithmetic,
   WaveOneLoopTests, WaveDataTests — updated in the same story if numbers shift); headless
   `--scripted-loop` wave-1 clear stays green.

## Scope

**In:**
- Data re-tune: `data/organs.json`, `data/enemies.json`, `data/fertility.json`,
  `data/frames.json`, `data/waves/heartwood.json` (wave 1 pacing only unless a global interval
  change is chosen and recorded), `data/maps/heartwood.json` (root-node / lane geometry).
- New bot-feasibility harness + tests in `tests/Bloomfall.Sim.Tests` (wave 1 competent/naive,
  waves 2/4 smoke).
- Worklog decision record + CONSISTENCY_AUDIT-style table row for any GDD-pinned delta (M3-002
  precedent).
- `src/Bloomfall.Sim` combat/targeting seam **only if** the geometry fix requires it (e.g. a
  coverage query); record if touched.

**Out:**
- Wave-1 staging/choreography (both lanes, telegraphed groups) — M3a-009, which depends on this
  story and edits the same wave table afterwards.
- GDD rewrite; new organs/enemies/frames; projectile hit logic (arrival re-evaluation is verified
  sound — Sim.cs CombatStep (b)); view-layer changes; waves 5–12 balance.

## Touchpoints

- `data/organs.json` — thorn dmg/rate/rng (rng 4 is an M1-003 tuning default, free to change).
- `data/enemies.json` — cinderling hp/speed/leak (speed 3.0 is M0-002 invented tuning).
- `data/fertility.json` — `starting_sap` 120 (GDD Appendix B-pinned).
- `data/frames.json` — bulb `sap_cost` 40 (GDD Appendix A-pinned).
- `data/waves/heartwood.json` — wave 1 spawn pacing (interval 30 is the M0-002 convention).
- `data/maps/heartwood.json` — root_nodes (8, GDD ring) / lane_north path; MapGridLoader
  invariants: exactly 8 root nodes, tile_distinct, in-bounds.
- `src/Bloomfall.Sim/Core/Sim.cs` — CombatStep / PlantOrganism (read; seam only if needed).
- `tests/Bloomfall.Sim.Tests/` — new `WaveOneKillabilityTests.cs` (or extend `WaveOneLoopTests.cs`);
  update pins in `CombatTests.cs` / `WaveOneLoopTests.cs` / `WaveDataTests.cs` if numbers shift.
- `PROGRESS/stories/M1-005-wave-one-killable-tuning/worklog.md` + `CONSISTENCY_AUDIT.md` row.

## Dependencies & constraints

- **GDD is the number source of truth:** Appendix B (starting state line 413; wave table line 428),
  §10 C.2 (Cinderling 20 HP / Fast / leak 2; leak rule + "~2 s kill" reference scale line 220),
  Appendix A line 304 (Bulb+Thorn 12 DMG / 1.0 RATE / 40 Sap). Keep deltas small; record pinned
  changes audit-style (M3-002 precedent).
- **ARCHITECTURE:** `Bloomfall.Sim` is net8.0, zero Godot; numbers live in `data/` JSON; fixed
  60 Hz tick; `RunState` fully serializable — bot inputs are commands, no hidden state.
- **Determinism:** no RNG in the feasibility path (M1-003 knowledge #5); bot runs are
  command-driven and reproducible from a fixed seed.
- **M1-002 rule:** organisms plant on Root Nodes only (`Sim.PlantOrganism`); the geometry fix
  works within that rule (move nodes / extend range, not plant-on-lane).
- **Fertility band interplay:** band multiplier is looked up LIVE at fire time and scales rate and
  dmg (Sim.cs CombatStep (a)); starting fertility 0.2 → ×1.25 band → thorn period 0.8 s. Retune
  arithmetic must use the effective (banded) numbers.
- **Downstream dep (flag):** M3a-009-wave-one-choreography depends on this story (same wave table
  + feasibility numbers) — sequence after M1-005 merges (WAVE1-SLICE-PLAN §3).

## Risks & open questions

1. **Existing combat pins shift.** M1-003 pinned tick arithmetic (range entry tick 60, first hit
   84, death 126 for the golden-map vent) and WaveOneLoop/WaveData pins will move with any
   rng/speed/HP change — they must be updated in the same story, not left red.
2. **Feel target vs. current pacing tension.** Wave 1 today ends ~5.2 s end-to-end (last spawn at
   tick 150 + 8-tile march at 3.0 t/s). Hitting the 20–40 s clean-clear target requires a slower
   march and/or a wider spawn window — step 3 must pick a self-consistent combination (e.g.
   cinderling speed down + interval up) rather than patching one lever.
3. **GDD-pinned levers.** Starting Sap 120 / Bulb 40 / thorn 12-1.0 / Cinderling 20-2 are
   Appendix-pinned; prefer invented-tuning levers (rng, speed, interval, geometry). If a pinned
   lever must move, the audit-style row is mandatory.
4. **MapGridLoader invariants.** Geometry edits must keep exactly 8 root nodes, distinct tiles,
   in-bounds, and the Heartwood→root→vent distinctness check green.
5. **Wave 2/4 interaction.** Cinderling speed/HP changes also move wave 2 (split-pair pin, M2-003)
   and wave 4 (Corruptors); the smoke harness must run after the wave-1 numbers settle.
6. **Open question for step 3:** which root nodes does the "competent" bot use (the 3-node ring
   front row (11,7)/(12,7)/(13,7) vs. spread incl. (12,9))? Pin the choice so AC 1/2 are
   deterministic.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, headless, pure `Bloomfall.Sim` — no Node2D).
- **New file:** `WaveOneKillabilityTests.cs` — deterministic `Sim`/`Run` runs driven by
  `GameCommandPlantOrganism` commands; helper advances ticks until wave-1 resolution.
- **Tests:** AC 1 (3-bulb bot: 0 leaks / 6 kills / Sap Level 100, written RED first), AC 2
  (1-bulb bot: ≥ 3 leaks), AC 4 (first engagement tile ≥ 3 tiles before Heartwood), AC 5
  (wave 2 completion ≤ 3 leaks; wave 4 smoke completes), AC 6 (clear duration 1200–2400 ticks).
- **Updated pins:** `CombatTests.cs` tick arithmetic, `WaveOneLoopTests.cs`, `WaveDataTests.cs`
  wave-1 pacing — re-pinned in the same story with the new numbers.
- **Gates:** full build + both test suites + headless `--scripted-loop` smoke (AC 7).