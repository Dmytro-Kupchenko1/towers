# Brief: M1-005-wave-one-killable-tuning

## Story

Wave 1 must be winnable: a competent 3-bulb play kills all 6 Cinderlings with 0 leaks (Sap Level
100), while a naive 1-bulb play still bleeds (≥ 3 leaks). Leaks today are structural — thorn rng 4
covers the north lane only ~2 tiles before the Heartwood, all 8 root nodes sit in the heartwood
cluster (none on the lane), starting Sap 120 caps play at 3 bulbs, and 1 bulb exposes each
Cinderling ≈1.7 s ≈ 2 hits vs a 2-spawns/s inflow. Fix = recorded data re-tune (M3-002 precedent)
+ a deterministic bot-feasibility test harness. Full story: `story.md` in this dir.

## Acceptance criteria

1. Bot feasibility: 3 bulbs on chosen root nodes via `PlantOrganism` commands → wave 1: **0 leaks,
   all 6 killed, Sap Level 100**. RED before tuning lands.
2. Tension: 1-bulb bot → **≥ 3 leaks** (Sap Level ≤ 94).
3. Levers re-tuned and recorded in worklog (before/after table + rationale); GDD-pinned numbers
   change only with a CONSISTENCY_AUDIT-style row.
4. Lane coverage real: first thorn engagement on lane_north ≥ 3 tiles before Heartwood (12,8)
   (i.e. at/above lane tile (12,5)).
5. Waves 2–4 feasible: wave 2 completes without defeat, ≤ 3 leaks; wave 4 pressure smoke completes
   without crash/soft-lock.
6. Feel target: clean clear 20–40 s (1200–2400 ticks), measured value recorded in worklog.
7. Gates: build + both test suites green; headless `--scripted-loop` wave-1 clear green.

## GDD excerpts

- §10 C.2 (line 211): `| **Cinderling** | 20 | Fast | 2 | Fast swarm, leaves small corpse piles | AoE, Lash organisms |` — HP 20, leak 2 are GDD-pinned.
- §10 leak rule (line 220): "an enemy that reaches the Heartwood deals its leak damage to Sap Level and is consumed… Heartwood starts at 100 Sap Level. Reference scale: one Bulb+Thorn (~12 DPS) kills a Cinderling in ~2s."
- Appendix B starting state (line 413): "**Starting state:** 120 Sap, 0 Compost, Heartwood 100 Sap Level, Fertility 20%." — starting Sap 120 pinned.
- Appendix B wave table (line 428): "| 1 | **First Ash** | 6 Cinderlings | North | Planting, single-target damage | +30 Sap wave reward |" — wave-1 shape pinned.
- Appendix A baseline (line 304): "a bare Bulb frame with one Thorn organ ≈ 12 DMG at 1.0 RATE ≈ 12 DPS for 40 Sap." — thorn 12/1.0 and bulb 40 pinned.
- §7 (line 140): Sap trickle 1/8 s during combat (~7–11 Sap/wave) + wave rewards; Sap ≠ Sap Level.
- §7 (line 166): wave rewards +30 (wave 1) → +90 (wave 11).

**Invented tuning (free to change, M0-002/M1-003 precedent):** thorn rng 4 + projectile_speed 10
(`data/organs.json` comment), Cinderling speed 3.0 t/s (`data/enemies.json` comment), spawn
interval 30-tick convention + wave dues (`data/waves/heartwood.json` comment), root-node placement
and lane path (`data/maps/heartwood.json`).

## Architecture constraints

- `src/Bloomfall.Sim` = net8.0, **zero Godot deps**; numbers live in `data/` JSON, never C#
  constants (ARCHITECTURE §1/§2). `Bloomfall.Game` is a thin shell (Boot.cs entrypoint).
- Fixed 60 Hz tick (`TickClock`); `RunState` fully serializable — bot inputs are commands only.
- M1-002 rule: organisms plant on **Root Nodes only** (`Sim.PlantOrganism`, Sim.cs:524+).
- Sim.cs CombatStep pins: (a) charged cooldown, fertility band multiplier looked up LIVE at fire
  time scaling rate AND dmg (starting fertility 0.2 → ×1.25 band → thorn period 0.8 s);
  (b) projectile arrival re-evaluates current Chebyshev distance (marching targets shorten their
  own flight — hit math verified sound, don't touch); order: spawn → move → combat → leak →
  defeat → trickle (M1-003 knowledge #4).
- MapGridLoader invariants (`data/maps/heartwood.json`): exactly 8 root nodes, tile_distinct
  (Heartwood → root_nodes → vents), in-bounds 24×16.
- Determinism: no RNG in the combat/feasibility path (M1-003 knowledge #5).

## Consistency notes

None directly on wave-1 killability. Relevant context rows: **M3** (wave-2 "2 split spawns" =
2 pairs, 2 Cinderlings from opposite vents converging mid-map — wave-2 harness must respect this
pin) and **M1** (pressure waves are 4, 8, 10 — wave 4 is the pressure smoke target). Retune deltas
get a new CONSISTENCY_AUDIT-style row per M3-002 precedent (worklog decision record too).

## Knowledge

Filtered by systems tags (combat, economy, waves, balance):
- `2026-12-m1-003-projectiles-corpse-piles.md` — combat tick arithmetic pinnable: golden-map pins
  (range entry tick 60, first hit 84, death 126 for 20 HP at 12 DMG/1.0); six tuning defaults are
  non-canon (retune = balance pass, not bug fix); combat step order pinned; no RNG in combat.
- `2026-12-m1-004-wave-one-playable-loop.md` — wave-1 loop E2E works headless; Boot kickoff
  pattern; wave-reward gate approximation from SpawnQueue dues.
- `2026-12-m3-002-wave-director.md` — wave-table pins (wave-5 completion tick 2677 etc.);
  reward-curve precedent for recorded re-tunes; soft-lock guard +5/600 ticks capped at reward.
- `2026-12-m3-004-enemy-roster-behaviors.md` — husk armor 3 / roster stats are invented tuning.

## Touchpoints

- `data/organs.json` — thorn dmg/rate/rng (rng 4 free).
- `data/enemies.json` — cinderling hp/speed/leak (speed 3.0 free; hp 20/leak 2 pinned).
- `data/fertility.json` — `starting_sap` 120 (pinned), `starting_fertility` 0.2.
- `data/frames.json` — bulb `sap_cost` 40 (pinned), sockets 2.
- `data/waves/heartwood.json` — wave 1 pacing (interval 30 free); waves 2/4 shapes pinned.
- `data/maps/heartwood.json` — root_nodes (8-ring) + lane_north path (free geometry).
- `src/Bloomfall.Sim/Core/Sim.cs` — CombatStep/PlantOrganism (read; seam only if geometry needs).
- `tests/Bloomfall.Sim.Tests/` — new `WaveOneKillabilityTests.cs`; update `CombatTests.cs`,
  `WaveOneLoopTests.cs`, `WaveDataTests.cs` pins if numbers shift.
- `PROGRESS/stories/M1-005-wave-one-killable-tuning/worklog.md` + `CONSISTENCY_AUDIT.md` row.

## Verification commands

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop
```
(Stale-assembly checklist per AGENTS.md: SyncData → build → restart/reload editor → GUI run;
scripted-loop log must show `Bloomfall sim tick` lines, no SCRIPT ERROR.)