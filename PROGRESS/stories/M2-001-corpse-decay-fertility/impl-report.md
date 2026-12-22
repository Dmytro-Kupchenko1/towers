---
story-key: M2-001-corpse-decay-fertility
step: 5
subject: impl-plan.md + impl-plan-evaluation.md
subject-revision: f75cd7a + 77480cf4 + 77d3812a
produced-at: 2026-12-22T08:46:41Z
---

# Impl report — M2-001 corpse-decay-fertility (step 5, TDD)

Branch `sdlc/M2-001-corpse-decay-fertility` (from main @ f75cd7a). No commits made —
step 7 owns the final commit/PR. Uncommitted PROGRESS artifacts (story.md M2-001,
BACKLOG-004, INDEX.md, story-plan/eval, impl-plan/eval) travel with the branch.

## Cycles executed (red → green per cycle)

### Cycle 1 — EconomyConfig extension (AC 6)
- **RED:** compile errors CS0246 `CorpsePileConfig`/`MawConfig` missing.
- **GREEN:** rewrote `Economy/EconomyConfig.cs` — extended record with
  `CorpsePile`/`Maw`/`FertilityBands`; new `CorpsePileConfig` (DecaySeconds,
  RotThresholdSeconds, DecayBanksCompost, DecayFertilityGain,
  SickleBanksCompost, SickleFertilityProratedByAge, SickleFertilityCap,
  SurvivesSeasonTurnBecomesRot; `static Empty`), `MawConfig` (EatRadiusTiles,
  EatDecayRateMultiplier, EatFertilityGain; `static Empty`), `FertilityBand`;
  fail-fast loader rules `corpse_pile_missing`/`corpse_pile_key_missing`/
  `corpse_pile_key_invalid`, `maw_missing`/`maw_key_missing`/`maw_key_invalid`,
  `fertility_bands_missing`/`fertility_bands_invalid` (empty array invalid).
  3 new tests in `EconomyTests.cs` + updated `Run_TrickleRate_ReadsFromData` fixture.
  Sim.Tests 137/137.

### Cycle 2 — Fertility band lookup (AC 5)
- **RED:** CS1061 `GrowthMultiplier` missing.
- **GREEN:** `FertilityMeter.GrowthMultiplier(IReadOnlyList<FertilityBand>)` —
  first band with `Value < band.Max`, else last band's multiplier; empty bands → 1.0.
  Boundary pins: 0.19→1.0, 0.2→1.25, 0.39→1.25, 0.4→1.5, 0.59→1.5, 0.6→2.0,
  0.61→2.0, 1.0→2.0. EconomyTests 24/24. Bands live config-side only (evaluator
  note 5) — not stored on the meter or RunState.

### Cycle 3 — One-shot decay grant at 45 s (AC 1)
- **RED:** CS0103/CS1061 `CorpsePileState`/`State` missing.
- **GREEN:** `State` property + `enum CorpsePileState { Fresh, Decaying, RotTile }`
  on `CorpsePile`; new `Economy/CorpseDecaySystem.cs` (static, `Step(RunState,
  CorpsePileConfig)`, no-op when `cfg.DecaySeconds <= 0` — empty-default Sim
  convention); `Sim.CorpsePile` config property + `CorpseDecaySystem.Step` call
  after `CombatStep()` in `Step()`; `Run.cs` wires `sim.CorpsePile = economy.CorpsePile`.
  Tests: `DecayGrant_Crosses45s_OneShot_8Compost_4Pct`,
  `DecayGrant_TwoPilesSameTick_ResolvesInListOrder`. 140/140.

### Cycle 4 — Rot conversion at 90 s (AC 2)
- **RED:** CS1061/CS0246 `RotTile`/`RotTiles` missing.
- **GREEN:** new `Entities/RotTile.cs` (`Vec2i Tile` + `double AgeSeconds`,
  serializable); `RunState.RotTiles` list; rot-conversion pass (piles
  `AgeSeconds >= cfg.RotThresholdSeconds` removed, RotTile placed unless the tile
  is occupied — list-scan idempotent) + per-tick rot aging. Tests:
  `RotConversion_At90s_PileRemoved_RotTilePlaced`,
  `RotConversion_OccupiedTile_NoDuplicate`. 142/142.

### Cycle 5 — Rot poison, 10 s C.1 trigger (AC 3)
- **RED:** CS1061 `RotStandingSeconds`/`ToxicSoilTriggered` missing.
- **GREEN:** `Organism.RotStandingSeconds` + `ToxicSoilTriggered`; poison pass in
  `CorpseDecaySystem.Step` (on-tile → counter `+= TickClock.Dt`, `>= 10` latches
  trigger; off-tile → reset to 0; list order, no RNG). `ToxicSoilSeconds = 10` is
  a pinned code constant (GDD C.1 line 482; no data key — belongs to M5-001).
  Tests: `Poison_StandingOnRot_10sFiresTrigger` (590 ticks ≈9.83 s not fired,
  +11 ticks fired), `Poison_OffTile_ResetsCounter`. 144/144.

### Cycle 6 — Sickle harvest seam (AC 4)
- **RED:** CS1061/CS0246 `HarvestCorpsePile`/`HarvestOutcome`/`HarvestRejection` missing.
- **GREEN:** `GameCommand.cs` — `GameCommandHarvestCorpsePile(Vec2i)`,
  `enum HarvestRejection { None, PhaseIllegal, NothingToHarvest }`,
  `record struct HarvestOutcome` mirroring the Plant trio. `Sim.HarvestCorpsePile(Vec2i)`:
  phase gate first (Combat/Tending only — mirrors `PlantOrganism`, evaluator note 2),
  then Fresh/Decaying pile → `SickleBanksCompost` (12) Compost + age-prorated
  Fertility (`min((age/45)×0.04, 0.04 cap)` when `SickleFertilityProratedByAge`),
  pile removed; rot tile → 12 Compost, +0 Fertility, rot removed; neither →
  `NothingToHarvest`. Tests: proration ages 0/15/44 (+0 / +0.01333 / +0.03911),
  decay cap at ages 45/90 (both → +0.04), rot tile, empty tile, phase gate
  (Scouting/Victory/Defeat reject, Tending succeeds), and the double-dip pin
  `DecayThenHarvest_DoubleDip_20Compost_8Pct` (kill → decay +8/+0.04 at 45 s →
  harvest at ≈60 s +12/+0.04 cap = +20 Compost, Fertility 0.2→0.28). 156/156.

### Cycle 7 — Maw eating stub (AC 7)
- **RED:** CS1061 `Sim.Maw`/`Sim.MawEat` missing.
- **GREEN:** `Sim.Maw` config property (`MawConfig.Empty` default);
  `Sim.MawEat(Vec2i position)` removes piles and rot tiles within Chebyshev
  `Maw.EatRadiusTiles` (1), granting `(int)(DecayBanksCompost × EatDecayRateMultiplier)`
  = `(int)(8 × 1.5)` = 12 Compost + `EatFertilityGain` (+0) per target — payout
  computed from data, not a literal. Terrain only; organisms never eaten.
  `Run.cs` wires `sim.Maw = economy.Maw`. Tests:
  `MawEat_InRadius_PilesAndRot_12Compost_NoFertility` (pile + diagonal rot eaten,
  organism on the Maw tile untouched), `MawEat_OutOfRadius_Untouched` (Chebyshev 2).
  158/158.

### Cycle 8 — Merge-age doc fix + Max-age pin (AC 8)
- Docs-only code change (evaluator note 4): the code rule was already correct
  (`formed.Max(p => p.AgeSeconds)` for formed joins, 0 for young merges). Fixed
  the wrong "min" docs: `CorpsePile.cs` AgeSeconds docstring and the
  `CorpsePileTests.cs` class docstring.
- New pin `FormedJoin_MultipleFormedPiles_TakesMaxAge`: two formed piles (3
  members each, ages pinned 8 s / 5 s) + one death → merged pile Members 7,
  age = max(8, 5) + the death tick's own aging (step (c) ages piles before step
  (d) records the merge — precision tolerance 1e-4, not exact equality, per
  evaluator note 1).
- **Green-on-first-run deviation (approved, M1-003 knowledge item 6):** the pin
  went green after one test-geometry fix (trigger tile [12,4] was Chebyshev 1
  from the first formed pile, sweeping it into cluster 1; moved cluster 2 to
  [11,4]). The sim rule itself never needed a code change. 159/159.

### Cycle 9 — Determinism twin-run (AC 9/10)
- `TwinRuns_SameSeed_ScriptedEvents_IdenticalRunState`: two Runs (seed 1234,
  golden data), identical scripted sequence — kill → advance 5412 ticks (decay
  grant + rot conversion) → organism stands on rot 601 ticks (poison latch) →
  sickle harvest of the rot tile → second kill → Maw eat. Asserts
  `JsonSerializer.Serialize(a.Sim.State) == JsonSerializer.Serialize(b.Sim.State)`
  (byte-identical whole RunState) plus equal tick counts.
- **Green-on-first-run deviation (approved):** passed first run. M2-001 draws no
  RNG anywhere; the twin also proves the scripted path never consumes the shared
  stream. 160/160.

### Cycle 10 — Full verification
- `dotnet build BLOOMFALL.sln` — succeeded, no new warnings (the CS8600 at
  Sim.cs:109 is pre-existing, out of scope).
- `dotnet test tests/Bloomfall.Sim.Tests` — **160/160 passed**.
- `dotnet test tests/Bloomfall.Game.Tests` — **37/37 passed**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **57/57 passed**.

## Files changed

Sim (new): `Economy/CorpseDecaySystem.cs`, `Entities/RotTile.cs`.
Sim (modified): `Core/GameCommand.cs`, `Core/RunState.cs`, `Core/Sim.cs`,
`Economy/EconomyConfig.cs`, `Economy/FertilityMeter.cs`, `Entities/CorpsePile.cs`,
`Entities/Organism.cs`, `Run.cs`.
Tests (new): `tests/Bloomfall.Sim.Tests/CorpseDecayTests.cs` (21 tests).
Tests (modified): `CorpsePileTests.cs` (Max-age pin + doc fix),
`EconomyTests.cs` (config/bands tests).

## Data changes

**None.** All required keys (`corpse_pile`, `maw`, `fertility_bands`) were already
present in `data/fertility.json`; the loader extension is additive (verified via
`git diff --name-only -- data/` → empty). ArchitectureTests' fertility guard
(presence-only) stays green.

## Godot smoke gate (skill AC 1)

**Inactive.** The story touches `Bloomfall.Sim` + tests only — no `data/` edits,
no `src/Bloomfall.Game/` scene/code edits (verified via `git diff --name-only`).
`Run.cs` wiring is Sim-side; Game.Tests (37/37) cover the Godot-shell boundary.

## Deviations from the approved plan

1. **Cycles 8/9 green-on-first-run** — approved deviation (M1-003 knowledge item
   6; contract pins, shape already forced). Cycle 8 needed one test-geometry fix
   (cluster placement), not a code change.
2. **Cycle 8 merge-age tolerance** — `8.0 + TickClock.Dt` with 1e-4 precision,
   per evaluator note 1 (step (c) ages piles before step (d) records the merge).

## Open issues / post-merge knowledge entry (not this step's job)

- rot-feed named-stream doc drift: single unnamed `Rng` stream today; named
  streams land M5-002.
- >60% rot-bloom deferral: GDD C.1's ">60% Fertility zones" parenthetical is NOT
  a gate for the 10 s poison trigger (fires unconditionally, evaluator note 3);
  discrepancy with ARCHITECTURE §3.4 to record.
- `ToxicSoilSeconds = 10` is a pinned code constant (no data key — M5-001 scope).
- M2-001 draws no RNG anywhere — keep it that way.

---

step: 5 (loop 2)
subject: impl-plan.md + impl-plan-evaluation.md + test-report.md + bugs/BUG-01.md
subject-revision: f75cd7a + 77480cf4 + 77d3812a + ef4fcb9b + cbf07186
produced-at: 2026-12-22T09:01:08Z

---

# Impl report addendum — M2-001 corpse-decay-fertility (step 5, loop 2)

Re-dispatch after manual QA FAIL (14/15; TC-12 part (b)) — BUG-01 fix only.
Branch `sdlc/M2-001-corpse-decay-fertility` @ `f75cd7a`, prior uncommitted work
kept intact; no commits (step 7 owns them).

## BUG-01 fix — merge-age doc comments (AC8 / TC-12b)

Cycle 8 fixed the `CorpsePile.cs` AgeSeconds docstring and the
`CorpsePileTests.cs` class docstring, but two inline comments inside
`ThirdDeath_MergesAdjacentEntries` still stated the wrong "min" rule. Both now
document the shipped Max/0 behavior (oldest pile's age wins; 0 when merging
young/fresh piles) — comments-only change, no behavior or test edits:

- `tests/Bloomfall.Sim.Tests/CorpsePileTests.cs` line ~104 (test-body comment):
  `// Members = 3, age timer starts (formation age = min of merged ages).` →
  `// Members = 3, age timer starts (formation age = max of the formed piles'
  ages; 0 for young merges).`
- Same file, line ~121 (assert inline comment):
  `Assert.Equal(0, pile.AgeSeconds); // formation age = min of merged ages` →
  `Assert.Equal(0, pile.AgeSeconds); // formation age = max of formed ages;
  0 here (all piles young)`

The asserted value (0) is unchanged — behaviorally correct under both readings,
as BUG-01 notes; only the comment text changed.

## TC-12(b) criterion re-run

- `grep -rn "min of merged" src/Bloomfall.Sim/Entities/CorpsePile.cs tests/Bloomfall.Sim.Tests/CorpsePileTests.cs`
  → **exit 1** (no matches). Also repo-wide (`grep -rn "min of merged" --include="*.cs" .`
  → exit 1): the wrong rule is documented nowhere in C# code.

## Full verification (loop 2)

- `dotnet build BLOOMFALL.sln` — succeeded, 0 warnings, 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — **160/160 passed** (incl.
  `CorpsePileTests` 7/7 and `FormedJoin_MultipleFormedPiles_TakesMaxAge`).
- `dotnet test tests/Bloomfall.Game.Tests` — **37/37 passed**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **57/57 passed**.

Counts match the QA report's TC-14 regression exactly; comment-only delta.

## Files changed (loop 2)

- `tests/Bloomfall.Sim.Tests/CorpsePileTests.cs` — two inline comments in
  `ThirdDeath_MergesAdjacentEntries` reworded to the Max/0 merge-age rule
  (comments-only; no code/test-behavior change).

## Data changes (loop 2)

**None.**

## Deviations from plan (loop 2)

None — this is the BUG-01 fix the approved plan's TC-12(b) criterion demanded.

## Open issues (loop 2)

None new. All prior open issues from loop 1 stand (unchanged).