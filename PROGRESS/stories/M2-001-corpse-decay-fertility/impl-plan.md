---
story-key: M2-001-corpse-decay-fertility
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: f75cd7a + bebabe36 + 197e6e45 + d82811c7
produced-at: 2026-12-22 23:58
---

# Implementation Plan: M2-001-corpse-decay-fertility

Grounded in: `src/Bloomfall.Sim/Core/Sim.cs` (pinned step order defeat-gate → spawn →
move → CombatStep → leak → defeat → trickle; `PlantOrganism` phase gate + first-failure
`PlantOutcome`/`PlantRejection` pattern; `RecordCorpseDeath` merge rule with
`formed.Max(p => p.AgeSeconds)` / 0), `Core/RunState.cs`, `Core/GameCommand.cs`,
`Entities/CorpsePile.cs` / `Organism.cs`, `Economy/EconomyConfig.cs` (ReadDouble/ReadInt
+ `MapLoadException` fail-fast) / `FertilityMeter.cs` / `CompostWallet.cs`, `Run.cs`
(load order map → enemies → waves → fertility → frames → organs), `data/fertility.json`
(all corpse_pile/maw/fertility_bands keys already present — no data edits), tests
`CorpsePileTests.cs` (`MakeIsolatedCombatRun` / `KillAndSweep` / `MakeEnemy` helpers),
`EconomyTests.cs` (`MakeTempDataRoot` temp-copy pattern), knowledge entries M1-003
(merge-age doc NIT, pinned tick arithmetic) and M1-001 (trickle rate reading, config
fail-fast, additive keys).

Pinned facts from the approved story + evaluation (step 2 APPROVED):

- **Double-dip (evaluator note 1):** kill → decay at 45 s (+8 Compost, +4% Fertility)
  → harvest at ≥45 s pays the capped full +4% *on top* → kill → decay → harvest at 60 s
  = **+20 Compost, +8% Fertility total** (0.2 start → 0.28). AC 1 "exactly once" + AC 4
  cap test pin this together.
- **Harvest phase gate (note 2):** mirror `Sim.PlantOrganism` exactly — allow Combat +
  Tending, reject Scouting **and** Victory/Defeat.
- **Poison gate (note 3):** 10 s consecutive counter fires unconditionally — the C.1
  ">60% Fertility zones" parenthetical is NOT a gate in M2-001 (ARCHITECTURE §3.4 states
  no fertility condition); record the discrepancy in the knowledge entry for M5-001.
- **Merge-age (note 4, AC 8):** code rule is formed-pile joins take `Max` of formed ages,
  young merges start at 0. Fix DOCS only (`CorpsePile.cs` class doc "merge takes the min",
  `CorpsePileTests.cs` docstring/comments "age = min of merged ages"); do not change code.
- **Bands (note 5):** from config, not `RunState` (serializability unaffected);
  first-match-wins `[min, max)`, last band inclusive of 1.0.
- **Season-turn key (note 7):** `survives_season_turn_becomes_rot` loaded/exposed, no hook
  (no season turns exist; WaveDirector lands M3-002).
- **Tick math:** 45 s = 2700 ticks, 90 s = 5400 ticks, 10 s = 600 ticks at 60 Hz
  (`TickClock.Dt`). Aging is `+= Dt` per tick (CombatStep (c)); piles placed directly
  into state start at the configured `AgeSeconds`, so crossing tests seed
  `AgeSeconds = 44.9` / `89.9` and advance ~12 ticks to cross deterministically
  (avoids float drift of 2700 × Dt accumulating to exactly 45.0).
- **Heartwood-null gate:** `Sim.Step` early-returns when `Grid.Heartwood` is null — all
  decay/poison/harvest tests use the golden map via `MakeIsolatedCombatRun` (phase set to
  Combat, `Spawns = null`, `SapTricklePerSecond = 0`) or direct state manipulation.

## Criterion → test map

| AC | Test(s) | File |
|----|---------|------|
| 1. Decay grant (45 s, one-shot, list order) | `DecayGrant_Crosses45s_OneShot_8Compost_4Pct`; `DecayGrant_TwoPilesSameTick_ResolvesInListOrder` | `tests/Bloomfall.Sim.Tests/CorpseDecayTests.cs` (new) |
| 2. Rot conversion (90 s, idempotent occupied tile) | `RotConversion_At90s_PileRemoved_RotTilePlaced`; `RotConversion_OccupiedTile_NoDuplicate` | `CorpseDecayTests.cs` |
| 3. Rot poison (10 s consecutive, C.1 trigger, reset) | `Poison_StandingOnRot_10sFiresTrigger`; `Poison_OffTile_ResetsCounter` | `CorpseDecayTests.cs` |
| 4. Sickle harvest seam (proration C4, phase gate, double-dip) | `Harvest_FreshPile_ProratedFertility_Age0_15_44`; `Harvest_DecayingPile_CappedAt4Pct_Age45_90`; `Harvest_RotTile_12Compost_NoFertility`; `Harvest_EmptyTile_Rejected`; `Harvest_PhaseGate_ScoutingAndVictoryDefeatRejected`; `DecayThenHarvest_DoubleDip_20Compost_8Pct` | `CorpseDecayTests.cs` |
| 5. Fertility band multipliers (boundaries) | `FertilityMeter_GrowthMultiplier_BandBoundaries` | `tests/Bloomfall.Sim.Tests/EconomyTests.cs` (extend) |
| 6. Config load, fail-fast (corpse_pile/maw/bands/season-turn key) | `EconomyConfig_LoadsGoldenData_CorpsePileMawBands`; `EconomyConfig_MissingCorpsePileKey_FailFast`; `EconomyConfig_MissingMawOrBands_FailFast` | `EconomyTests.cs` |
| 7. Maw eating stub (1.5× decay compost, no Fertility, radius) | `MawEat_InRadius_PilesAndRot_12Compost_NoFertility`; `MawEat_OutOfRadius_Untouched` | `CorpseDecayTests.cs` |
| 8. Merge-age doc fix + pin (formed join → Max; young merge → 0) | `FormedJoin_MultipleFormedPiles_TakesMaxAge`; docstring/comment fixes (verified by existing `ThirdDeath_MergesAdjacentEntries` young-merge-0 pin + `LaterDeath_JoinsFormedPile_AgeUnchanged` continuation pin) | `tests/Bloomfall.Sim.Tests/CorpsePileTests.cs` (extend + doc fix), `src/Bloomfall.Sim/Entities/CorpsePile.cs` (doc fix) |
| 9. Determinism (twin runs, no RNG drawn, serializable RunState) | `TwinRuns_SameSeed_ScriptedEvents_IdenticalRunState` | `CorpseDecayTests.cs` |
| 10. Build + existing suite green | every cycle's `dotnet build BLOOMFALL.sln` + `dotnet test tests/Bloomfall.Sim.Tests` (filtered per cycle; full suite at Cycle 10) | both test projects |

## TDD cycles

### Cycle 1: EconomyConfig extension — corpse_pile / maw / fertility_bands (AC 6)

- Failing test: `tests/Bloomfall.Sim.Tests/EconomyTests.cs`
  - `EconomyConfig_LoadsGoldenData_CorpsePileMawBands`: loads
    `data/fertility.json`, asserts exact values — `DecaySeconds = 45`,
    `RotThresholdSeconds = 90`, `DecayBanksCompost = 8`, `DecayFertilityGain = 0.04`,
    `SickleBanksCompost = 12`, `SickleFertilityProratedByAge = true`,
    `SickleFertilityCap = 0.04`, `SurvivesSeasonTurnBecomesRot = true` (evaluator note 7
    — the key must not be dropped); maw: `EatRadiusTiles = 1`,
    `EatDecayRateMultiplier = 1.5`, `EatFertilityGain = 0.0`; five bands with
    (min, max, multiplier) = (0.0,0.2,1.0), (0.2,0.4,1.25), (0.4,0.6,1.5), (0.6,0.8,2.0),
    (0.8,1.0,2.0). Existing M1-001 pins (rate 0.125, 120, 0.2) stay asserted.
  - `EconomyConfig_MissingCorpsePileKey_FailFast`: `MakeTempDataRoot` with a
    `fertilityOverrideJson` that strips `decay_seconds` → `MapLoadException` with the
    M0-001 message contract `{path}: [{rule_id}] {field} — {detail}` (rule e.g.
    `corpse_pile_key_missing`).
  - `EconomyConfig_MissingMawOrBands_FailFast`: same temp-copy pattern stripping the
    `maw` object and the `fertility_bands` array → `MapLoadException` (rules
    `maw_missing` / `fertility_bands_missing`); a band entry missing `growth_multiplier`
    → `fertility_bands_invalid`.
- Minimal implementation: `src/Bloomfall.Sim/Economy/EconomyConfig.cs` — extend the
  record: `sealed record EconomyConfig(double SapTricklePerSecond, int StartingSap,
  double StartingFertility, CorpsePileConfig CorpsePile, MawConfig Maw,
  IReadOnlyList<FertilityBand> FertilityBands)`. New records in the same file (or
  `Economy/CorpsePileConfig.cs`): `CorpsePileConfig(double DecaySeconds,
  double RotThresholdSeconds, int DecayBanksCompost, double DecayFertilityGain,
  int SickleBanksCompost, bool SickleFertilityProratedByAge, double SickleFertilityCap,
  bool SurvivesSeasonTurnBecomesRot)` with `static Empty` (all zeros/false) for the
  no-config default Sim; `MawConfig(int EatRadiusTiles, double
  EatDecayRateMultiplier, double EatFertilityGain)` + `Empty`; `FertilityBand(double
  Min, double Max, double GrowthMultiplier)`. Add a `ReadBool` helper beside the
  existing `ReadDouble`/`ReadInt`; reuse the `MapLoadException` missing/invalid contract.
  Parse `corpse_pile` / `maw` objects and the `fertility_bands` array fail-fast; empty
  or malformed band array → `fertility_bands_invalid`. No C# numeric literals for the
  values themselves (all from data).
- Data changes: none — `data/fertility.json` already carries every key (verified).
- Verify: `dotnet build BLOOMFALL.sln` (red: record members missing → compile error);
  `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~EconomyTests`
  red → green (new tests pass, M1-001 loader pins unaffected).

### Cycle 2: Fertility band lookup (AC 5)

- Failing test: `EconomyTests.cs` → `FertilityMeter_GrowthMultiplier_BandBoundaries`:
  build a `FertilityMeter` (or plain lookup) against the golden `fertility_bands` and
  assert first-match-wins `[min, max)` with last band inclusive of 1.0: 0.19 → ×1.0,
  0.2 → ×1.25, 0.39 → ×1.25, 0.4 → ×1.5, 0.59 → ×1.5, 0.6 → ×2.0, 0.61 → ×2.0,
  0.8 → ×2.0, 1.0 → ×2.0 (exact boundary pins from AC 5).
- Minimal implementation: `src/Bloomfall.Sim/Economy/FertilityMeter.cs` — add
  `public double GrowthMultiplier(IReadOnlyList<FertilityBand> bands)`: iterate bands in
  order, return the first band's `GrowthMultiplier` where `Value < band.Max` (bands are
  ordered, `[min, max)` first-match-wins); if no band matches (Value = 1.0 exactly),
  return the last band's multiplier. Pure table lookup, no transcendentals. Bands are
  passed in (config-side), not stored on the meter — `RunState` serializability
  unaffected (evaluator note 5). Nothing consumes it yet (M2-002 growth / Maw later).
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~EconomyTests` red → green.

### Cycle 3: CorpsePile.State + one-shot decay grant at 45 s (AC 1)

- Failing test: new `tests/Bloomfall.Sim.Tests/CorpseDecayTests.cs` (helpers copied from
  `CorpsePileTests`: `RepoRoot`/`GoldenDataDir`/`MakeIsolatedCombatRun`/`AdvanceTicks`):
  - `DecayGrant_Crosses45s_OneShot_8Compost_4Pct`: place a pile directly
    (`State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(12, 5), Members = 3,
    AgeSeconds = 44.9 })`, phase Combat), advance 12 ticks (0.2 s → age ≈ 45.1) →
    `Compost.Amount = 8`, `Fertility.Value ≈ 0.24` (0.2 + 0.04, precision 5), pile
    `State = Decaying` and still present (persists — ARCHITECTURE §3.4 three-state
    machine). Advance 30 more ticks (age ≈ 45.6 < 90) → still +8 / +0.04 (grant fires
    exactly once; state transition is the one-shot latch).
  - `DecayGrant_TwoPilesSameTick_ResolvesInListOrder`: two piles at adjacent tiles both
    seeded at `AgeSeconds = 44.9` (Members 3 each), advance 12 ticks → Compost +16,
    Fertility +0.08, both Decaying; resolution iterates `State.CorpsePiles` in list
    order (deterministic pin — no RNG, no reordering).
- Minimal implementation:
  - `src/Bloomfall.Sim/Entities/CorpsePile.cs`: add `public CorpsePileState State { get;
    set; } = CorpsePileState.Fresh;` + `public enum CorpsePileState { Fresh, Decaying,
    RotTile }` (ARCHITECTURE §3.4).
  - `src/Bloomfall.Sim/Economy/CorpseDecaySystem.cs` (new): `public static class
    CorpseDecaySystem` with `Step(RunState state, CorpsePileConfig cfg)` — no-op when
    `cfg.DecaySeconds <= 0` (empty default Sim convention, mirrors
    `SapTricklePerSecond = 0`); for each pile in `State.CorpsePiles` list order:
    `AgeSeconds += TickClock.Dt` is already done by CombatStep (c) — the decay step only
    checks crossings: Fresh pile with `AgeSeconds >= cfg.DecaySeconds` →
    `State.Compost.Grant(cfg.DecayBanksCompost)`,
    `State.Fertility.Add(cfg.DecayFertilityGain)`, `State = Decaying` (one-shot latch).
    Pure arithmetic (+ − × ÷), no RNG drawn (§3.14).
  - `src/Bloomfall.Sim/Core/Sim.cs`: add `public CorpsePileConfig CorpsePile { get;
    set; } = CorpsePileConfig.Empty;` (plus `MawConfig Maw` / `IReadOnlyList<
    FertilityBand> FertilityBands` properties here or in Cycle 7); call
    `CorpseDecaySystem.Step(State, CorpsePile)` in `Step()` **after `CombatStep()`**
    (piles aged + new deaths recorded) **and before leak resolution** — pinned slot per
    story-plan touchpoints. Decay ticks every tick with the existing Defeat-only early
    return (Combat-only freeze is M3-001 — risk #8 pin).
  - `src/Bloomfall.Sim/Run.cs`: wire `sim.CorpsePile = economy.CorpsePile;` (and
    bands/maw when introduced) at the existing fertility load site — load order
    unchanged (map → enemies → waves → fertility → frames → organs).
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~CorpseDecayTests` red → green; full suite still green (existing
  CorpsePileTests aging pins unaffected — decay only reads crossings).

### Cycle 4: Rot conversion at 90 s (AC 2)

- Failing test: `CorpseDecayTests.cs`
  - `RotConversion_At90s_PileRemoved_RotTilePlaced`: pile seeded `AgeSeconds = 89.9`,
    advance 12 ticks (crosses 90) → pile removed from `State.CorpsePiles`, exactly one
    `RotTile` at the same tile in `State.RotTiles`. (The 45 s decay grant already fired
    on the way: Compost +8, Fertility +0.04 — assert as part of the lifecycle.)
  - `RotConversion_OccupiedTile_NoDuplicate`: a `RotTile` already exists at the pile's
    tile; conversion past 90 s removes the pile but adds no second rot tile (idempotent
    on an occupied tile).
- Minimal implementation:
  - `src/Bloomfall.Sim/Entities/RotTile.cs` (new): `public sealed class RotTile { public
    Vec2i Tile { get; set; } public double AgeSeconds { get; set; } }` — plain
    serializable entity matching the `Organisms`/`CorpsePiles` convention (list-scan, no
    dictionary keys).
  - `src/Bloomfall.Sim/Core/RunState.cs`: add `public List<RotTile> RotTiles { get;
    set; } = new();` (fully serializable — mercy checkpoint/replay, AC 9).
  - `CorpseDecaySystem.Step`: after the decay-grant pass, for each pile in list order
    with `AgeSeconds >= cfg.RotThresholdSeconds` → remove from `State.CorpsePiles`; add a
    `RotTile` at the pile's tile unless one already exists there (list-scan; idempotent).
    Rot tile ages `+= TickClock.Dt` per tick in the same step.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~CorpseDecayTests` red → green; full suite green.

### Cycle 5: Rot-tile poison — 10 s consecutive C.1 toxic-soil trigger (AC 3)

- Failing test: `CorpseDecayTests.cs`
  - `Poison_StandingOnRot_10sFiresTrigger`: place a `RotTile` directly in
    `State.RotTiles` and an `Organism` directly in `State.Organisms` at the same tile
    (direct state manipulation — organisms are static Sprouts in M1-002, risk #9);
    advance 590 ticks (≈9.83 s) → `ToxicSoilTriggered == false`,
    `RotStandingSeconds > 9.7`; advance 11 more ticks (total 601 ≈ 10.02 s) →
    `ToxicSoilTriggered == true`. No mutation, no HP damage (organisms have no HP —
    risk #3; mutation is M5-001).
  - `Poison_OffTile_ResetsCounter`: organism standing on rot, counter partway (advance
    300 ticks), then remove the rot tile (or move the organism's tile) and tick once →
    `RotStandingSeconds == 0` (counter resets; C.1 step-off rule). Re-standing restarts
    the count from 0.
- Minimal implementation:
  - `src/Bloomfall.Sim/Entities/Organism.cs`: add `public double RotStandingSeconds {
    get; set; }` (consecutive seconds on a rot tile; resets to 0 when off-tile) and
    `public bool ToxicSoilTriggered { get; set; }` (latches true at ≥10 s — exposure for
    M5-001, mirroring the §3.7 `CravingKind`/`MutationCountdown` exposure pattern).
    Remaining-seconds exposure is derived: `ToxicSoilSeconds − RotStandingSeconds`.
  - `CorpseDecaySystem.Step`: poison pass after the decay/rot pass, per tick, per
    organism in list order: if a `RotTile` exists at `organism.Tile` (list-scan) →
    `RotStandingSeconds += TickClock.Dt`; when `RotStandingSeconds >= ToxicSoilSeconds`
    → `ToxicSoilTriggered = true` (latch). Off-tile → `RotStandingSeconds = 0`.
    `ToxicSoilSeconds = 10` is a pinned code constant in `CorpseDecaySystem` (GDD C.1
    line 482; no data key exists — see Risks). No RNG.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~CorpseDecayTests` red → green; full suite green (existing
  planting/combat tests untouched — counter defaults 0/false).

### Cycle 6: Sickle harvest seam — proration C4, phase gate, double-dip (AC 4)

- Failing test: `CorpseDecayTests.cs`
  - `Harvest_FreshPile_ProratedFertility_Age0_15_44`: fresh pile (`State = Fresh`),
    phase Combat, set `AgeSeconds` directly and call `sim.HarvestCorpsePile(tile)`:
    age 0 → Compost +12, Fertility +0 (0.2); age 15 → +12 Compost, Fertility
    0.2 + (15/45)×0.04 = 0.21333 (precision 5) — the C3 tutorial beat (~+1%, 20%→21%);
    age 44 → 0.2 + (44/45)×0.04 = 0.23911. Pile cleared from `State.CorpsePiles` each
    time.
  - `Harvest_DecayingPile_CappedAt4Pct_Age45_90`: Decaying pile at age 45 → +12
    Compost, Fertility +0.04 (cap; (45/45)×0.04 = 0.04); at age 90 → +0.04 cap as well
    ((90/45)×0.04 = 0.08 clamped by `sickle_fertility_cap`). Pile cleared.
  - `Harvest_RotTile_12Compost_NoFertility`: `RotTile` at tile → +12 Compost, Fertility
    +0 (§7.1 line 149 — Sickle clears rot for 12, no Fertility; risk #2 pin); rot tile
    removed.
  - `Harvest_EmptyTile_Rejected`: no pile/rot at tile → `Ok == false`,
    `Rejected == HarvestRejection.NothingToHarvest`, wallets untouched.
  - `Harvest_PhaseGate_ScoutingAndVictoryDefeatRejected`: phase Scouting and phases
    Victory/Defeat → `Rejected == HarvestRejection.PhaseIllegal` (mirror
    `PlantOrganism`'s gate exactly — evaluator note 2); Combat and Tending succeed
    (commands apply immediately in Tending, ARCHITECTURE §3.1).
  - `DecayThenHarvest_DoubleDip_20Compost_8Pct`: golden-map run; kill a stationary enemy
    (`KillAndSweep`), seed the formed pile to decay (advance past 45 s → +8 Compost,
    +0.04 Fertility), then advance to age ≈ 60 s and harvest → +12 Compost, +0.04 cap →
    totals **+20 Compost, Fertility 0.2 → 0.28 (+8%)** (evaluator note 1 pin).
- Minimal implementation:
  - `src/Bloomfall.Sim/Core/GameCommand.cs`: add `public readonly record struct
    GameCommandHarvestCorpsePile(Vec2i Tile);` (M1-004 InputMapper will emit it),
    `public enum HarvestRejection { None, PhaseIllegal, NothingToHarvest }`, and
    `public readonly record struct HarvestOutcome(bool Ok, HarvestRejection Rejected,
    string? Detail)` mirroring the `PlantOutcome` shape.
  - `src/Bloomfall.Sim/Core/Sim.cs`: `public HarvestOutcome HarvestCorpsePile(Vec2i
    tile)` with pinned first-failure order: (1) phase gate — reject unless Combat or
    Tending (`PhaseIllegal`); (2) target — Fresh/Decaying pile at tile →
    `Compost.Grant(cfg.SickleBanksCompost)` +
    `Fertility.Add(Math.Min((pile.AgeSeconds / cfg.DecaySeconds) * cfg.DecayFertilityGain,
    cfg.SickleFertilityCap))` when `sickle_fertility_prorated_by_age` is true, pile
    removed; rot tile at tile → `Compost.Grant(cfg.SickleBanksCompost)`, no Fertility,
    rot removed; neither → `NothingToHarvest`. No RNG.
- Data changes: none (`sickle_banks_compost: 12`, `sickle_fertility_cap: 0.04`,
  `sickle_fertility_prorated_by_age: true` already present).
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~CorpseDecayTests` red → green; full suite green.

### Cycle 7: Maw eating stub (AC 7)

- Failing test: `CorpseDecayTests.cs`
  - `MawEat_InRadius_PilesAndRot_12Compost_NoFertility`: place a pile and a rot tile
    within Chebyshev ≤1 of a Maw position (plus one organism tile untouched by eating —
    Maw eats terrain, not organisms); call `sim.MawEat(mawTile)` → each eaten target
    pays `decay_banks_compost × eat_decay_rate_multiplier` = 8 × 1.5 = **12 Compost**
    (computed from data, not a literal), `+eat_fertility_gain` = **+0 Fertility**, and
    the pile/rot are cleared.
  - `MawEat_OutOfRadius_Untouched`: pile at Chebyshev 2 from the Maw position →
    untouched (still in `State.CorpsePiles`, no Compost change).
- Minimal implementation:
  - `src/Bloomfall.Sim/Core/Sim.cs`: `public int MawEat(Vec2i position)` — stub seam
    (no Maw enemy/frame exists; frames land M6). Removes every pile in
    `State.CorpsePiles` and rot tile in `State.RotTiles` with
    `Vec2i.ChebyshevDistance(tile, position) <= cfg.Maw.EatRadiusTiles` (list-scan,
    pinned metric), granting
    `(int)(cfg.CorpsePile.DecayBanksCompost * cfg.Maw.EatDecayRateMultiplier)` Compost
    and `cfg.Maw.EatFertilityGain` Fertility per eaten target. Deterministic list order;
    no RNG.
  - Wire `sim.Maw = economy.Maw;` in `Run.cs` (Cycle 1 config already loaded).
- Data changes: none (`eat_radius_tiles: 1`, `eat_decay_rate_multiplier: 1.5`,
  `eat_fertility_gain: 0.0` present).
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~CorpseDecayTests` red → green; full suite green.

### Cycle 8: Merge-age doc fix + pins (AC 8)

- Failing test: `tests/Bloomfall.Sim.Tests/CorpsePileTests.cs`
  - `FormedJoin_MultipleFormedPiles_TakesMaxAge`: form two piles (each ≥3 members) at
    Chebyshev-adjacent tiles, age one for ~1.0 s and the other ~0.5 s (advance
    selectively or seed `AgeSeconds` directly), kill a third enemy adjacent to both →
    merged pile `Members` = summed, `AgeSeconds ≈ max(formed ages) + Dt` (formed-join
    Max pin; code rule `formed.Max(p => p.AgeSeconds)` — do not change it, evaluator
    note 4).
  - Existing pins stay: `ThirdDeath_MergesAdjacentEntries` (young merge → age 0) and
    `LaterDeath_JoinsFormedPile_AgeUnchanged` (single formed pile continues its clock).
- Doc fixes (no behavior change):
  - `src/Bloomfall.Sim/Entities/CorpsePile.cs` class doc: "merge takes the min of
    merged ages" → formed-pile joins keep the formation clock (`Max` of formed ages —
    never reset by joins); young merges (no formed pile) start the timer at 0.
  - `tests/Bloomfall.Sim.Tests/CorpsePileTests.cs` docstring line "age = min of merged
    ages" and the `ThirdDeath_MergesAdjacentEntries` comment "formation age = min of
    merged ages" → same corrected rule.
- Minimal implementation: the new test only (code rule already correct); docs corrected
  in the same commit.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~CorpsePileTests` red → green (new Max pin fails against current
  docs-untouched code only if the rule were wrong — it isn't; the test passes immediately
  and the value is the doc-fix regression gate).

### Cycle 9: Determinism twin-run (AC 9)

- Failing test: `CorpseDecayTests.cs`
  - `TwinRuns_SameSeed_ScriptedEvents_IdenticalRunState`: two `Run`s (same seed 1234,
    golden data root), identical scripted events — same stationary enemies killed on the
    same ticks, same harvest calls at the same ages, same tick counts advanced →
    serialize both `RunState`s with `System.Text.Json` and assert identical JSON
    (compost, fertility, piles incl. `State`, rot tiles, poison counters). Proves no RNG
    drawn and full serializability of the new `RotTiles` list / `CorpsePileState`.
- Minimal implementation: none expected — pure arithmetic paths should already be
  deterministic; if the twin runs diverge, fix the diverging step (list-order iteration
  is the usual suspect). No `Rng` stream touched (named rot-feed stream lands M5-002 —
  risk #6 doc drift noted for the knowledge entry).
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~CorpseDecayTests` green (first run may pass — that is the expected
  outcome; red only on drift).

### Cycle 10: Full-suite gate (AC 10)

- No new tests. Verification gate: `dotnet build BLOOMFALL.sln` succeeds and
  `dotnet test tests/Bloomfall.Sim.Tests` passes in full — including all pre-existing
  `CorpsePileTests` (M1-003 formation/merge pins) and `EconomyTests` (M1-001
  wallet/meter/loader pins) and `ArchitectureTests` (zero Godot, no unseeded Random, no
  transcendentals, data shapes — new `RotTile.cs`/`CorpseDecaySystem.cs` must comply).
  Fix any regression before declaring done.

## Branch

`sdlc/M2-001-corpse-decay-fertility`

## Out of scope for this task

- Maw enemy entity/frame (frames land M6; this story ships the `MawEat` seam only).
- Rot poison mutation / organism HP damage (organisms have no HP; mutation is M5-001).
- Season-turn rot survival hook (`survives_season_turn_becomes_rot` is loaded/exposed
  only — no season turns exist; WaveDirector lands M3-002).
- Combat-only decay freeze (defeat-gate only here; M3-001).
- Growth consumption of fertility band multipliers (lookup ships; M2-002 consumes).
- InputMapper binding for the harvest command (M1-004).
- `data/fertility.json` edits — every required key is already present.
- The `starting_fertility: 0.2` value and M1-001 trickle pins (untouched, per knowledge
  carry-forward).

## Risks / fallbacks

1. **Float drift on exact-boundary crossings.** `2700 × Dt` accumulating to exactly
   45.0 is not guaranteed; tests seed `AgeSeconds = 44.9 / 89.9` and advance ~12 ticks
   so crossings happen deterministically inside the window. Never assert exact-equal
   tick counts for threshold crossings — assert "crossed within N ticks".
2. **Double-dip arithmetic.** The +8% total (0.2 → 0.28) is the pin for evaluator note
   1; if decay grants fire twice (no one-shot latch), the double-dip test catches it.
3. **Sickle rot payout vs Fertility.** §7.1 line 149: rot harvest pays 12 Compost, +0
   Fertility. Do not conflate with pile harvest proration.
4. **Poison gate discrepancy.** GDD C.1 mentions ">60% Fertility zones" as a parenthetical;
   ARCHITECTURE §3.4 states no fertility condition. M2-001 ships the unconditional
   counter (evaluator note 3); record the discrepancy in the post-merge knowledge entry
   for M5-001.
5. **No data keys for poison duration.** `ToxicSoilSeconds = 10` is a pinned code constant
   (GDD C.1 line 482) — no `data/fertility.json` key exists. If a data key is desired,
   it belongs to M5-001.
6. **Rng stream doc drift.** M1-003 knowledge notes `Rng.cs` is a single unnamed stream;
   the named `rot-feed` stream (§3.14) lands M5-002. M2-001 draws no RNG — keep it that
   way; note the drift in the knowledge entry.
7. **Heartwood-null early return.** `Sim.Step` no-ops on the default empty map; all
   tests use the golden map via `MakeIsolatedCombatRun` (phase Combat, `Spawns = null`,
   `SapTricklePerSecond = 0`) or direct state manipulation, mirroring existing
   `CorpsePileTests`.
8. **Decay phase gating.** Decay ticks every tick with the existing Defeat-only early
   return; the Combat-only freeze is M3-001. Do not add a phase gate to the decay step.
9. **Organisms are static Sprouts (M1-002).** Poison tests place organisms directly in
   `State.Organisms`; no movement/behavior is exercised.
10. **Config fail-fast contract.** New keys must follow the M1-001 `MapLoadException`
    pattern (`{path}: [{rule_id}] {field} — {detail}`); missing `corpse_pile`/`maw`/
    `fertility_bands` or a malformed band entry must throw, not default.