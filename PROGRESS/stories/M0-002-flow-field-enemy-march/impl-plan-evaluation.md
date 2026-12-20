# Implementation Plan Evaluation: M0-002-flow-field-enemy-march

**Gate:** SDLC step 4 — TDD implementation plan evaluation (re-gate, loop 2).
**Reviewed:** revised `impl-plan.md` (cycle 7 re-sealed) against `story.md`, `story-plan.md` (10 ACs),
`story-evaluation.md` (APPROVED, notes 1–7), prior `impl-plan-evaluation.md` (REVISE, required revision 1),
`ARCHITECTURE.md` §2/§3.1/§3.3/§3.4/§3.14/§5/§8, `BLOOMFALL_GDD.md` §10 + Appendix B, `CONSISTENCY_AUDIT.md`,
`PROGRESS/knowledge/2026-12-m0-001-data-driven-map-load.md`, and the actual repo: `src/Bloomfall.Sim`
(`Run.cs`, `Core/Sim.cs`, `Core/RunState.cs`, `Core/TickClock.cs`, `Core/Vec2i.cs`, `Core/RunPhase.cs`,
`Pathing/FlowField.cs`, `Grid/MapGrid.cs`, `Grid/Heartwood.cs`, `Grid/Vent.cs`, `Grid/MapGridLoader.cs`,
csproj), `tests/Bloomfall.Sim.Tests` (`ArchitectureTests.cs`, `SimTests.cs`, `MapGridLoaderTests.cs`),
`data/enemies.json`, `data/waves/heartwood.json`, `data/maps/heartwood.json`, `src/Bloomfall.Game/Scenes/Boot.cs`.

## Verdict: APPROVED

Prior required revision 1 is resolved: cycle 7 now adopts option (a) — the 3-column seal
(x ∈ {11,12,13}, y 0–7) — and every pinned number was independently re-derived against the repo.

## Checklist results

1. **Coverage — PASS.** All 10 story-plan ACs still map to ≥1 named test (criterion→test map unchanged).
   AC 2 (sealed-lane beeline) is now genuinely exercised: cycle 7 pre-asserts
   `Distance([12,0]) == int.MaxValue` (truly isolated vent), so the beeline path — not the gradient —
   is what the integration test measures. Evaluator notes 1–7 remain honored (note 1 low seeded
   SapLevel in cycle 5; note 2 pinned 0-indexed due ticks; note 3 SapLevel default 100; note 4 plain
   Enemy + Vec2i round-trip; note 5 reachable-adjacent-to-seal case in cycle 3; note 6 rewards nit
   explicitly out of scope; note 7 loader exception wrapping in cycle 6).

2. **TDD ordering — PASS.** Every cycle states its failing test(s) before the minimal implementation and
   ends with red→green verification; the full suite is re-run between cycles (cycles 1–8), cycle 9 is a
   test-free full re-verification. Per-cycle commits via `sdlc-commit` keep the branch green.

3. **Realism — PASS (prior FAIL resolved).** All referenced files exist and the claims verified against
   code/data this pass:
   - **Seal geometry:** golden map is 24×16 (`data/maps/heartwood.json`; `MapGrid.Blocked` is
     `bool[width, height]`, so `Blocked[x,y]` indexing is correct). x ∈ {11,12,13} × y 0–7 = 24 tiles;
     every in-grid orthogonal neighbor of vent_north [12,0] — [11,0], [13,0], [12,1] — is blocked, and
     [12,-1] is out of grid → BFS sentinel `int.MaxValue`. The plan's counterfactual (single-column
     x=12 seal leaves [11,0]/[13,0] open at distance 9 → [12,0] at distance 10 via tie→+X→column 13)
     is also correct.
   - **Beeline math:** from [12,0] toward Heartwood [12,8], `|dx| >= |dy|` is 0 ≥ (8−y) → false for all
     y < 8 → pure Y steps down column 12 through sealed tiles [12,1]–[12,7], 8 tiles to [12,8]. Matches
     the pinned axis rule and cycle 3's 7×5 unit test (8-step path [1,0],[2,0],[3,0],[4,0],[5,0],[5,1],
     [6,1],[6,2] re-derived step-by-step, including the dx=dy=2 tie→X at [4,0] and dy-larger→Y at [5,0]).
   - **Tick numbers:** `TickClock.Consume` increments `Tick` before returning steps (verified);
     `Advance(Dt)` is accumulator-exact (verified). Due ticks 0/30/60/90/120/150 with `DueTick <= tick`
     → spawns at ticks 1, 30, 60, 90, 120, 150. 3.0 × (1f/60) = 0.050000004… tiles/tick → exactly
     20 ticks/tile (float accumulation re-checked: 19 ticks = 0.950000166893 < 1; 20 = 1.00000011921 ≥ 1).
     Spawn-then-move ordering → leak at S + 159: ticks 160, 189, 219, 249, 279, 309. At tick 160:
     1 leak → SapLevel 98, count 5 (6 spawned by tick 150); `AdvanceTicks(…, 149)` → tick 309: all 6
     leaked → SapLevel 88, count 0. Total damage 6 × 2 = 12 (GDD §10 leak dmg 2). All cycle-7 pins hold.
   - **Cross-cycle consistency:** cycles 5/6 use the same 160/…/309 pins on the unsealed map (gradient
     distance is also 8 tiles there — open Manhattan grid), so no drift between cycles. Cycle 5 defeat
     test (SapLevel 4 → leaks at 160 and 189 → Defeat) and cycle 6 schedule assertions (tick 1 → 1 enemy;
     +29 → tick 30 → 2; +120 → tick 150 → 6; +30 → tick 180 → count 5, SapLevel 98) re-verified.
   - Golden-map distances ([12,0]=8, [23,8]=11, [12,4]=4, [0,0]=20, [23,0]=19), `Vec2i.Orthogonals`
     order (+X, −X, +Y, −Y), `RunPhase.Defeat`, `Vent.Id`, full `MapGrid` ctor, `MapGridLoader.Load` +
     `MapLoadException` contract, `Run(int seed)` / `Boot.cs` `new Run(seed: 1234)` signature, zero
     FlowField call sites, csproj net8.0 zero-Godot — all re-verified. Commands are exactly
     `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests`.

4. **Boundaries — PASS (unchanged).** New systems in `Pathing/`, `Entities/`, `Waves/` per ARCHITECTURE
   §2, wired from `Run.cs` (cycle 6); all numbers in `data/` JSON (Cinderling hp 20 / leak_damage 2 /
   speed_tiles_per_sec 3.0 in `data/enemies.json` — hp 20 and leak 2 trace to GDD §10's table, 3.0 is the
   flagged M0 tuning for "Fast"; interval 30 + wave-1 composition in `data/waves/heartwood.json` trace to
   Appendix B wave 1); additive-only edits keep top-level `enemies`/`waves` keys (ArchitectureTests guard
   verified); `Bloomfall.Game` untouched.

5. **Determinism — PASS (unchanged).** No RNG at all (fixed schedule + deterministic gradient/beeline);
   movement is + − × ÷ / int axis signs only — no transcendentals (ArchitectureTests guard verified).
   `RunState` gains `SapLevel` (int, default 100) + `List<Enemy>` (plain public-get/set; `Vec2i` positional
   record struct round-trips via constructor binding — cycle 8 permits visibility fixes if needed).
   Immutable `Heartwood` record not mutated; live value in `RunState` per the story-plan risk pin.

6. **Size — PASS (unchanged).** One coherent M0 change (flow field + Ground movement + minimal SpawnQueue
   + leak/defeat + `Sim.Step` wiring + wave-1 data + tests) as one PR on
   `sdlc/M0-002-flow-field-enemy-march`; out-of-scope list defers phase machine, WaveDirector, branch/Maw
   APIs, combat, and the Godot view to their named milestones.

### Non-blocking notes (implementation-time, no plan change needed)

- **Vec2i JSON round-trip:** System.Text.Json deserializes the positional record struct via its
  (X, Y) constructor — verify in cycle 8's extended round-trip test; the cycle already allows the
  needed visibility fixes.
- **`Sim.Step` stays `private`** (as today); tests drive through `Advance`/`AdvanceTicks` only.
- **Pre-existing `SameSeed_Advance_IdenticalState` stays green** after cycle 6 wiring: `Run(seed:)`
  now spawns (2 spawns by tick 30), but the test asserts only Tick/Phase/Wave/Sap/Compost/Fertility —
  none change (first leak is tick 160; Phase stays Scouting; SapLevel is not asserted).

All prior checklist items that passed remain passing; the sole prior FAIL (cycle 7 tick math) is fixed
and internally consistent. The plan is ready for implementation.