---
story-key: M1-003-projectiles-corpse-piles
step: 4
subject: impl-plan.md + story.md + story-plan.md + story-evaluation.md
subject-revision: 20f558c + aad510b7 + de56ee49 + b24e4755 + 0e215db2
evaluated-at: 2026-12-21 16:32
---

# Implementation Plan Evaluation: M1-003-projectiles-corpse-piles

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 9 story-plan ACs map to named tests in the plan's
   criterion→test table: AC 1 → `ThornJson_LoadsGoldenCombatKeys` +
   `OrganCombatKeys_Invalid_FailFast`; AC 2 → 5 `Targeting_*` tests (ground-only,
   Chebyshev ≤ rng, nearest, lowest-Id tie, flying ignored); AC 3 →
   `Projectile_HitsAndDamages` / `_PoolReuseObservable` / `_FizzlesOnDeadTarget`;
   AC 4 → 3 `DamagePipeline_*` tests (exact 12 DMG, clamp at 0, stub no-ops);
   AC 5 → `BulbThorn_KillsCinderlingWithin150Ticks`; AC 6 → 6 `CorpsePileTests`
   (solo/merge/diagonal/2-tile/join-age/same-tick-Id-order); AC 7 →
   `RunState_RoundTripsCombatState` + `RestoredState_PoolEmpty_FreshAllocation`;
   AC 8 → `Determinism_IdenticalStateSameSeed` + `CombatPath_DrawsNoRng`;
   AC 9 → Cycle 8 regression trio with the named existing suites. No AC is
   uncovered; the 6 step-2 pinned defaults are all carried into cycles.

2. **TDD ordering — PASS.** Each of the 8 cycles states failing tests before the
   minimal implementation and ends with an explicit red (`--filter`) → green
   (full suite) verify command; cycles are dependency-ordered (data → movement
   field + targeting → projectiles → pipeline + DPS timing → piles →
   serialization → determinism → regression) and each leaves the suite green.
   Minor wrinkle, not blocking: Cycle 2's targeting tests assert
   `RunState.Projectiles` is non-empty, but the `Projectile` shape formally lands
   in Cycle 3 — the plan's Cycle 2 impl note ("spawn projectile (Cycle 3 shape)")
   covers this; the implementer creates the minimal record in Cycle 2.

3. **Realism — PASS.** Every referenced file/shape verified against the repo:
   `src/Bloomfall.Sim/Combat/` exists and is empty (`.gitkeep` only);
   `OrganDef(Id, Kind, int? Dmg, double? Rate)` gains additive trailing
   `int? Rng, double? ProjectileSpeed` and `ReadOptionalInt`/`ReadOptionalDouble`
   already exist in `OrganCatalog.cs` (lines 87–105); `EnemyStats(int Hp, int
   LeakDamage, float SpeedTilesPerSec)` gains `Movement` with the two inline
   constructions at `EnemyMarchTests.cs` lines 112/242 (named args) and
   `Run.cs` line 57 (positional) identified exactly; `data/enemies.json` already
   carries `"movement": "ground"` (cinderling) / `"flying"` (ash_moth), which
   `Run.cs` currently ignores; golden map pins confirmed (vent [12,0], root nodes
   [11,7]–[13,9], Heartwood [12,8], lane_north [12,1]–[12,6]); wave 1 = 6 ×
   cinderling, interval 30. Test commands are exactly the AGENTS.md/skill form
   (`dotnet build BLOOMFALL.sln`, `dotnet test tests/Bloomfall.Sim.Tests`, plus
   the Game regression suite).

4. **Boundaries — PASS.** All new code lives in `Bloomfall.Sim` (net8.0, zero Godot
   refs): `Combat/Targeting.cs`, `Combat/DamagePipeline.cs`, `Entities/Projectile.cs`,
   `Entities/CorpsePile.cs`, `Vec2i.ChebyshevDistance` in `Core/` — matching
   ARCHITECTURE §2 layout and §3.4/§3.5 entity contracts. Numbers stay in `data/`
   (`rng`/`projectile_speed` on thorn, `$comment`-flagged tuning defaults per M1-002
   knowledge #2); `Bloomfall.Game` untouched (views are M1-004); pools stay Sim-side
   while `RunState` keeps `Projectiles`/`CorpsePiles`/`Organism.Cooldown` serializable
   (§1 mercy-checkpoint contract). `RunState`/`Sim` wiring changes are additive to the
   existing `Run.cs` load order (map → enemies → waves → fertility → frames → organs).

5. **Determinism — PASS.** The combat path draws no RNG: ties break to lowest enemy
   Id, same-tick deaths resolve in Id order, cooldown/travel are pure `+ − × ÷`
   (Chebyshev is abs/max — no transcendentals, so the `ArchitectureTests`
   `SimSource_UsesNoTranscendentals` scan stays green). Cycle 7 tests both
   dual-sim identity and stream-independence (`CombatPath_DrawsNoRng`), and the plan
   carries the M1-002 knowledge #5 rule: any future stochastic targeting needs a new
   named §3.14 stream. `RunState` stays fully serializable (Cycle 6 round-trip test).

6. **Size — PASS.** One coherent M1-scope change (ARCHITECTURE §8 M1 row: "Bulb+Thorn,
   projectiles, corpse piles"): ~17 new tests across two new files, 5 new/edited Sim
   files + 2 additive data keys, one PR on `sdlc/M1-003-projectiles-corpse-piles`.
   Out-of-scope list is explicit and matches story-plan (decay/harvest M2-001, samples
   M4, statuses M3b+, views M1-004). Committable as one change.

## Repo verification notes

- **Tick arithmetic (AC 5) independently recomputed and confirmed:** Cinderling
  spawns at vent [12,0] (due-0 entry releases tick 1), moves 3.0 tiles/s = exactly
  20 ticks/tile (M0-002 pin; corroborated by `EnemyMarchTests` first-leak-at-160).
  Planted at Root Node [12,7], the enemy enters Chebyshev-4 range at tile [12,3] at
  tick 60 (exact, not ≈). Charged cooldown (full 60-tick period from plant) aligns:
  first shot tick 60; projectile at 10 tiles/s = 1/6 tile/tick travels 4 tiles in
  ≤24 ticks → first hit tick 84 (20→8 HP); second shot tick 120, enemy at [12,6]
  (distance 1, nearest — enemy 2 at [12,4]/distance 3, enemy 3 at [12,2]/distance 5),
  travel 6 ticks → second hit tick 126, HP 8−12 → clamped 0 → death. Death − first
  shot = 66 ticks ≤ 150 (plan's conservative ≤84 bound also holds). Risk 1's float
  drift fallback (60 × `Dt` accumulation; pin observed first-shot tick, keep ≤150)
  correctly covers the 60×(1/60) rounding ambiguity.
- **GDD alignment re-verified:** §7.1 line 146 corpse-pile rule ("die within 1 tile
  of 2+ others", 45s timer) — the plan's Chebyshev-1 / members-sum-≥3 / merge-at-
  trigger-tile / age-from-formation reading is the step-2-confirmed formalization;
  §10 line 211 (Cinderling 20 HP / leak 2) and line 220 ("~2s" Bulb+Thorn kill);
  Appendix A line 304 (12 DMG / 1.0 RATE baseline) matches `data/organs.json` thorn.
  Thorn `rng`/`projectile_speed` are genuinely GDD-unpinned → `$comment`-flagged
  tuning defaults (rng 4, speed 10) follow M1-002 knowledge #2 precedent.
- **ARCHITECTURE alignment:** §3.5 DamagePipeline stub hooks match exactly (armor
  Husk, DoT ×3 Acidgill, crit +100% additive cap A.9, Leech 8 Sap/wave A.9); §3.4
  CorpsePile = position/member count/age timer, Projectile pooled straight; §2 folder
  layout (`Combat/DamagePipeline.cs`, `Combat/Targeting.cs`, `Entities/Projectile.cs`,
  `Entities/CorpsePile.cs`). No CONSISTENCY_AUDIT resolutions apply (C10 Lantern is
  M5 scope).
- **Knowledge carry-over honored:** M1-002 #1 (temp-data-root helpers must copy all
  golden files incl. the new organs.json keys — plan Cycle 1 copies the
  `PlantingTests.MakeTempDataRoot` shape, verified to copy maps/enemies/waves/
  fertility/frames/organs), #2 (tuning-default `$comment`), #4 (golden-map geometry
  used in Cycle 4), #5 (named-stream rule), #6 (uncommitted PROGRESS files untouched —
  plan Risk 7); M1-001 #2 (phase set directly in tests). M1-001 #7 (CS8600 nit at
  `Sim.cs:109`) is pre-existing and out of scope; the plan's Sim.cs combat-step edit
  need not fix it.
- **Regression surface confirmed:** `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape`
  only pins the top-level `organs` key (additive per-organ keys stay green); the six
  named regression suites all exist in `tests/Bloomfall.Sim.Tests`; the only expected
  existing-test edit is the two `EnemyStats` constructions in `EnemyMarchTests.cs`.

VERDICT: APPROVED — PROGRESS/stories/M1-003-projectiles-corpse-piles/impl-plan-evaluation.md