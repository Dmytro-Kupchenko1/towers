---
story-key: M2-002-sickle-feeding-growth
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: b0f5432 + 98810c17 + 465baf0c + d65aacfd
produced-at: 2026-12-22T10:26:12Z
---

# Implementation Plan: M2-002-sickle-feeding-growth

Tests-first TDD plan for the seven-tool belt, Sickle harvest, feeding growth,
fertility-band fire multiplier, and the over-feed flag. Night-shift mode: all
ambiguities decided (story-plan R-1..R-8 honored verbatim; two additional
night-shift decisions D-1/D-2 recorded in Risks). Every cycle: write the failing
test first, run it red, implement minimally, run green, keep the full suite green
between cycles.

**Grounded shapes (verified against the repo at plan time):**

- Charged cooldown convention (M1-003, `Sim.CombatStep` (a), `Sim.cs:442–469`):
  `Organism.Cooldown` is seconds, planted at the full baseline period
  (`Sim.PlantOrganism` sets `Cooldown = max(1/RATE)` = 1.0 for thorn,
  `Sim.cs:170–190`); fires when `Cooldown >= period − 1e-6`, resets to 0, counts
  up by `TickClock.Dt` only while a target is eligible; no target → untouched
  (stays at full period).
- `FireProjectile` (`Sim.cs:575–594`) sets `projectile.Dmg = organ.Dmg ?? 0` —
  the AC-10 hook. Period math lives in `CombatStep` (a):
  `period = Rate > 0 ? 1/Rate : 1.0`.
- Command pattern to mirror (`GameCommand.cs`): readonly record structs +
  first-failure rejection enums + outcome records; sufficiency checked BEFORE
  spend (`PlantOrganism` step 7, `Sim.cs:163–168`) because `CompostWallet.Spend`
  clamps at balance.
- `FertilityMeter.GrowthMultiplier(bands)`: first-match-wins `Value < band.Max`,
  bands `[min, max)`, last-band fallback 1.0 (EconomyTests pins: 0.19→1.0,
  0.2→1.25, 0.4→1.5, 0.6→2.0). Starting Fertility is 0.2 (Appendix B) → every
  golden-data combat run fires at ×1.25 after C10.
- Cinderling (data/enemies.json): hp 20, speed 3.0 tiles/s, leak 2. Thorn at
  ×1.25: Dmg 15 (still 2 hits per cinderling: 15 < 20 ≤ 30), RATE 1.25 →
  period 0.8 s = 48 ticks (was 60).
- `EconomyConfig.Load` order: rate → starting → corpse_pile → maw → bands;
  C8 appends the `feeding` check LAST (after bands) so every existing fail-fast
  pin fires first (`starting_sap_missing` at EconomyTests:382, corpse-pile rule
  ids, empty-bands). `data/fertility.json` already ships the `feeding` block
  (10 / 40) — loader exposure only, no data change.
- Run load order (C1): map → enemies → waves → fertility → frames → organs →
  **tools (LAST)** — keeps every RunDataRootTests/EconomyTests partial-root pin
  intact (those roots never reach tools.json).
- Three `MakeTempDataRoot` helpers copy golden files and construct `Run`:
  CombatTests.cs:49, EconomyTests.cs:36, PlantingTests.cs:39 — all three must
  copy `tools.json` in C1 (M1-002 knowledge #1 precedent). WaveOneLoopTests and
  the Run-wiring EconomyTests use the golden `data/` root directly (tools.json
  present automatically).
- Pre-M3-001 pattern: tests construct `Run`/`Sim` with the golden map and set
  `RunPhase` directly (WaveOneLoopTests.MakeWaveOneRun precedent).

## Criterion → test map

| AC | Test (class.method) | File |
|---|---|---|
| AC-1 Belt loads seven slots | `ToolBeltTests.Belt_LoadsSevenTools_InOrder` | ToolBeltTests.cs (new) |
| AC-2 Cooldowns tick combat-only | `ToolBeltTests.Cooldowns_TickOnlyInCombat` | ToolBeltTests.cs |
| AC-3 Maren attunement | `ToolBeltTests.Attunement_AppliesToSickleAndShears Only` (note the space — verbatim pinned name) | ToolBeltTests.cs |
| AC-4 Sickle harvest yields | `ToolBeltTests.Sickle_HarvestsPilesInRadius_Yields12` + `ToolBeltTests.Sickle_AttunedYieldIs18` | ToolBeltTests.cs |
| AC-5 Sickle cooldown gating | `ToolBeltTests.Sickle_CooldownBlocksImmediateReuse` | ToolBeltTests.cs |
| AC-6 Prune Shears stub | `ToolBeltTests.PruneShears_StubOk_SpendsCooldown` | ToolBeltTests.cs |
| AC-7 Five live stubs | `ToolBeltTests.StubTools_LiveCommands` | ToolBeltTests.cs |
| AC-8 Feeding cost/stage math | `FeedingTests.Feed_AdvancesStage_Costs10PerStage` + `FeedingTests.Feed_Rejections` | FeedingTests.cs (new) |
| AC-9 Stage cap | `FeedingTests.Feed_AncientIsCap` | FeedingTests.cs |
| AC-10 Band multiplier on RATE/DMG | `ToolBeltTests.BandMultiplier_ScalesThornDmgRate` | ToolBeltTests.cs |
| AC-11 Over-feed flag | `FeedingTests.Overfeed_LatchesAbove40_ResetsOnSeam` | FeedingTests.cs |
| AC-12 Serialization + determinism | `ToolBeltTests.RunState_RoundTrips_BeltAndOverfeed` + `FeedingTests.Determinism_SameSeedSameCommands` | both new files |
| AC-13 Tests green | full `dotnet test tests/Bloomfall.Sim.Tests` + `tests/Bloomfall.Game.Tests` | suite-level |

Night-shift file split (D-1): ToolBeltTests.cs owns the belt/attunement/sickle/
stub/band/round-trip tests; FeedingTests.cs owns feed math/rejections/cap/
overfeed/determinism. Both follow the CorpseDecayTests/PlantingTests shape.

## TDD cycles

### Cycle 1 — ToolBelt state + tools.json loader + Run wiring (AC-1)

**Failing test (write first):**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Belt_LoadsSevenTools_InOrder"
```

`ToolBeltTests.cs` (new file, CorpseDecayTests/PlantingTests shape):
construct `Run(seed: 1234, dataRoot: GoldenDataDir)`; assert `RunState` carries a
belt with exactly seven slots in `data/tools.json` order (sickle, prune_shears,
graft_knife, lantern, wheelbarrow, rain_calling, seed_cache), all ready
(cooldown 0); assert the loader fails fast (M0-001 contract
`{path}: [{rule_id}] {field} — {detail}`) on a temp root whose tools.json drops
a tool / renames an id (`tool_unknown` or `tool_missing` — pin the exact rule id
in the test).

**Minimal implementation:**

- New `src/Bloomfall.Sim/Tools/Tool.cs` — `ToolDef` record (Id, CooldownSeconds,
  Radius nullable) mirroring the catalog-record pattern.
- New `src/Bloomfall.Sim/Economy/ToolCatalog.cs` (story-plan touchpoint: loader
  lives in Economy/) — `ToolCatalog.Load(path)`: seven required tools in file
  order, required `cooldown_seconds` per tool (`tool_cooldown_missing` /
  `tool_cooldown_invalid`), sickle `radius` required for sickle
  (`tool_radius_missing` / `tool_radius_invalid`); `MapLoadException` throughout.
- `RunState`: `ToolCooldowns` — `Dictionary<string, double>` keyed by tool id,
  `{ get; set; }`, default seven entries at 0 (System.Text.Json serializes it
  natively; mercy-checkpoint contract).
- `Run.cs`: load tools.json LAST (after organs, line ~129), wire a
  `Sim.ToolCatalog` property (mirrors the `sim.CorpsePile`/`sim.Maw` wiring).
- `Sim`: expose `ToolCatalog` property; belt cooldowns read/write
  `State.ToolCooldowns`.

**Data change:** `data/tools.json` — add `"cooldown_seconds"` per tool (R-1:
sickle 10, prune_shears 15, wheelbarrow 20, graft_knife 30, seed_cache 30,
rain_calling 45, lantern 90 — C.9-anchored), `"radius": 2` for sickle
(Chebyshev; tuning default — unpinned in GDD §9, flagged for the §15 balance
pass), and the R-4 hero mapping `"mvp_hero": {"id": "maren", "attuned":
["sickle", "prune_shears"]}`. Existing attunement block (0.7 / 1.5 /
grove_trim_max / combined_cooldown_cap) untouched.

**Also in C1 (temp-root hazard):** add `File.Copy(tools.json)` to all three
`MakeTempDataRoot` helpers (CombatTests.cs:49, EconomyTests.cs:36,
PlantingTests.cs:39). Verify `RunDataRootTests` partial-root tests stay green
(tools loads last — they fail earlier on map/enemies/waves).

**Verify:** `dotnet build BLOOMFALL.sln` → filtered test green →
`dotnet test tests/Bloomfall.Sim.Tests` fully green.

### Cycle 2 — Combat-only cooldown ticking (AC-2)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Cooldowns_TickOnlyInCombat"
```

Seed `sim.State.ToolCooldowns["sickle"] = 5`; Combat phase: advance 60 ticks →
sickle cooldown ≈ 4.0 (exactly `5 − 60×(1/60)`), untouched tools stay 0. Flip
`State.Phase = RunPhase.Tending` → advance 120 ticks → cooldown frozen at 4.0
(zero advancement, ARCHITECTURE §3.1). Same for Scouting.

**Minimal implementation:** `Sim.Step` — decrement every nonzero
`State.ToolCooldowns` entry by `TickClock.Dt` (clamp at 0) inside a strict
`State.Phase == RunPhase.Combat` gate, pinned position after `CombatStep()`,
next to the Sap trickle gate (`Sim.cs:405`, replacing the TODO at `Sim.cs:415`).

**Data change:** none. **Verify:** filtered green → full suite green.

### Cycle 3 — Maren attunement (AC-3, R-4)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Attunement_AppliesToSickleAndShears Only"
```

Note the space in the method name — verbatim pinned. Assert: attuned set is
exactly {sickle, prune_shears} (read from `mvp_hero`, never hardcoded);
attuned cooldown on use = base × 0.7 (sickle 7, prune_shears 10.5); non-attuned
(graft_knife) = base × 1.0 (30); effect multiplier 1.5 exposed for attuned
tools. Data-driven proof: mutate the temp root's attunement multipliers (e.g.
0.5/2.0) → wired values change (no hardcoded constants). Unknown hero id in
`mvp_hero` → fail fast (`tool_hero_unknown`).

**Minimal implementation:** new `src/Bloomfall.Sim/Tools/Attunement.cs` —
record/struct holding the attuned id set + `CooldownMultiplier` (0.7) +
`EffectMultiplier` (1.5) loaded from the tools.json attunement block and
`mvp_hero`; `Sim.Attunement` property wired by Run. Grove trim / −50% combined
cap: formula noted, NOT applied (M7).

**Data change:** none (mvp_hero landed in C1). **Verify:** filtered green →
full suite green.

### Cycle 4 — Sickle harvest: radius + yields (AC-4, R-2)

**Failing tests:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Sickle_HarvestsPilesInRadius_Yields12"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Sickle_AttunedYieldIs18"
```

`Sickle_HarvestsPilesInRadius_Yields12`: stage corpse piles at fresh (age 0) and
aged (age 45 s → +0.04 cap; age 22.5 s → +0.02 proration) inside the sickle
radius (Chebyshev 2 of the target tile), plus one pile outside the radius.
Combat phase, Maren run: `sim.UseTool(new GameCommandUseTool("sickle", tile))`
→ each in-radius pile cleared, Compost += 12 each, Fertility +=
min(age/45 × 0.04, 0.04) per pile (unscaled — R-2); out-of-radius pile untouched.
`Sickle_AttunedYieldIs18`: same setup with attunement → Compost += 18 per pile
(12 × 1.5), Fertility formula unchanged.

**Minimal implementation:**

- `GameCommand.cs`: `GameCommandUseTool(string ToolId, Vec2i Tile)` record
  struct + `ToolRejection` enum (None, PhaseIllegal, UnknownTool,
  ToolOnCooldown) + `ToolOutcome(bool Ok, ToolRejection Rejection, string? Detail)`
  — mirroring the M1-002/M2-001 pattern.
- `Sim.UseTool(cmd)`: phase check (Combat/Tending legal, Scouting →
  PhaseIllegal) → catalog lookup (missing → UnknownTool) → cooldown gate (C5) →
  tool behavior. Sickle: iterate `State.CorpsePiles`, select Fresh/Decaying
  piles with `Vec2i.ChebyshevDistance(pile.Tile, cmd.Tile) <= radius` (radius
  from `ToolDef`, data-driven); per pile reuse the M2-001
  `Sim.HarvestCorpsePile` per-pile math (compost 12 × attunement effect for
  sickle; fertility proration + cap from `corpse_pile` keys) — no second harvest
  rule; clear the pile.
- `ToolBelt` cooldown write: `State.ToolCooldowns["sickle"] = 10 × 0.7 = 7`
  (attuned; C5 pins the gate).

**Data change:** none (radius landed in C1). **Verify:** both filters green →
full suite green (CorpseDecayTests regression: harvest math untouched).

### Cycle 5 — Sickle cooldown gating (AC-5)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Sickle_CooldownBlocksImmediateReuse"
```

Use sickle → ok; immediate second use → rejected `ToolOnCooldown`. Flip to
Tending: cooldown frozen (C2), second use still rejected. Back to Combat,
advance 7 s worth of ticks (420 ticks; attuned cooldown 7 s) → cooldown elapses
→ sickle usable again (fresh pile staged).

**Minimal implementation:** `Sim.UseTool` cooldown check —
`State.ToolCooldowns[id] > 0` → `ToolOnCooldown` rejection before any behavior;
cooldown set on every successful tool use (base × attunement multiplier).

**Data change:** none. **Verify:** filtered green → full suite green.

### Cycle 6 — Prune Shears stub (AC-6)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.PruneShears_StubOk_SpendsCooldown"
```

Combat phase with a planted organism:
`sim.PruneOrganism(new GameCommandPruneOrganism(tile))` → ok with detail naming
M5-001 as the behavior landing point; prune_shears cooldown spent
(15 × 0.7 = 10.5 attuned); Scouting phase → PhaseIllegal; empty tile →
NoOrganism. No Compost refund asserted (50%/100% is M5-001).

**Minimal implementation:** `GameCommand.cs`: `GameCommandPruneOrganism(Vec2i
Tile)` + `PruneRejection` (None, PhaseIllegal, NoOrganism) + `PruneOutcome`.
`Sim.PruneOrganism`: phase → organism existence → spend prune_shears cooldown →
ok + M5-001 detail. No organism state change yet.

**Data change:** none. **Verify:** filtered green → full suite green.

### Cycle 7 — Five live stub tools (AC-7)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.StubTools_LiveCommands"
```

For each of graft_knife, lantern, wheelbarrow, rain_calling, seed_cache
(Combat phase): `UseTool` → ok with detail "behavior lands M4/M5/M7", cooldown
spent at base × attunement (all non-attuned → base: 30/90/20/45/30); second
immediate use → ToolOnCooldown. Unknown id `"nope"` → UnknownTool. Scouting →
PhaseIllegal for one stub.

**Minimal implementation:** `Sim.UseTool` behavior switch: the five stubs share
one ok path (phase + cooldown already checked); sickle keeps its C4 behavior;
prune_shears routes to the C6 stub (or stays a no-op ok — pin: prune_shears via
UseTool spends cooldown and returns ok, PruneOrganism remains the typed seam).

**Data change:** none. **Verify:** filtered green → full suite green.

### Cycle 8 — Feeding math + rejections + EconomyConfig feeding exposure (AC-8)

**Failing tests:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Feed_AdvancesStage_Costs10PerStage"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Feed_Rejections"
```

`Feed_AdvancesStage_Costs10PerStage`: seed Compost (e.g. grant 100 via wallet);
plant Sprout (stage 0). Feed amount 10 → stage 1, wallet −10 exactly,
`FedCompost` 10. Feed amount 20 → +2 stages (stage 3? no — from stage 1:
+2 → stage 3 would hit the cap; use amount 20 from stage 0 → stage 2, spend 20,
FedCompost cumulative). Feed amount 25 → floor(25/10) = 2 stages, spend exactly
20 (no partial 5). Amount 5 → 0 stages, spend 0, ok. Tending phase legal;
Combat legal.

`Feed_Rejections` (pinned first-failure order): Scouting → PhaseIllegal; empty
tile → NoOrganism; feral organism (`IsFeral = true`, set directly) → IsFeral;
Ancient (stage 3) → StageCapReached; wallet short (compost 5, feed 10) →
InsufficientCompost with NO spend (wallet untouched — sufficiency checked
before spend, `CompostWallet.Spend` clamps). Order proof: feral + insufficient
compost simultaneously → IsFeral wins.

**Minimal implementation:**

- `GameCommand.cs`: `GameCommandFeedOrganism(Vec2i Tile, int Amount)` +
  `FeedRejection` (None, PhaseIllegal, NoOrganism, IsFeral, StageCapReached,
  InsufficientCompost) + `FeedOutcome`.
- `Sim.FeedOrganism(cmd)`: phase (Combat/Tending ok) → organism → feral → cap
  (`3 − GrowthStage`, uniform R-3) → compost sufficiency (`Amount >= 10 ×
  stages`; wallet ≥ spend) → advance `GrowthStage += stages`, spend exactly
  `10 × stages` (`feeding.compost_per_growth_stage`, data-driven),
  `FedCompost += spend`, `State.CompostFedThisPhase += spend` (field added C8,
  latched C11).
- `EconomyConfig.cs`: new `FeedingConfig(double CompostPerGrowthStage, double
  OverfeedTriggerCompostPerTendingPhase)` record + `Empty` default; `Load`
  validates the `feeding` block LAST (after fertility_bands): missing block →
  `feeding_missing`, missing/invalid key → `feeding_key_missing` /
  `feeding_key_invalid` (ReadDouble helpers). Expose `Config.Feeding`; Run wires
  it to a `Sim` property.

**Data change:** none — `data/fertility.json` already ships `feeding` (10 / 40).

**Test-fixture updates (same cycle):** EconomyTests.cs:419
`Run_TrickleRate_ReadsFromData` override JSON gains
`"feeding": {"compost_per_growth_stage": 10, "overfeed_trigger_compost_per_tending_phase": 40}`
(otherwise the required-block check kills the test). Extend the golden
`EconomyConfig_Load` pin test (~line 230) to assert feeding 10 / 40 from golden
data. Verify `Run_MissingStartingKeys_FailFast` (line 377, expects
`starting_sap_missing`) and the empty-bands/corpse-pile fail-fast pins stay
green — feeding validates last.

**Verify:** both filters green → full suite green (EconomyTests included).

### Cycle 9 — Uniform stage cap (AC-9, R-3)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Feed_AncientIsCap"
```

Set an organism `GrowthStage = 3` (Ancient) with ample Compost → feed →
`StageCapReached`, no stage change, no spend. From stage 2, feed amount 50 →
`min(floor(50/10), 3−2) = 1` stage, spend exactly 10 (cap truncates, not the
amount). Cap is uniform across frames (R-3: frames.json has no stage ladder) —
assert with the bulb frame only (no per-frame data exists to vary).

**Minimal implementation:** cap math already in C8's `FeedOrganism`
(`3 − GrowthStage`); this cycle pins it via the test. If C8's implementation
lacks the truncation, add it here.

**Data change:** none. **Verify:** filtered green → full suite green.

### Cycle 10 — Fertility band multiplier on effective DMG/RATE (AC-10, R-7)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.BandMultiplier_ScalesThornDmgRate"
```

Isolated combat run (MakeIsolatedCombatRun shape), thorn planted, stationary
enemy: set `State.Fertility.Value = 0.25` → fire → `proj.Dmg == 15` (12 × 1.25);
measure the fire interval between consecutive launches == 48 ticks (0.8 s at
RATE 1.25; baseline 60). Boundary first-match-wins: Fertility 0.19 → ×1.0 →
Dmg 12; 0.2 → ×1.25 (EconomyTests band pins are the lookup contract).

**Minimal implementation:**

- `Sim`: new `FertilityBands` config property (IReadOnlyList<FertilityBand>),
  wired by Run from `EconomyConfig.FertilityBands` (mirror the
  CorpsePile/Maw wiring).
- `CombatStep` (a): effective rate = `organ.Rate × GrowthMultiplier(State.Fertility.Value, FertilityBands)`
  (live lookup at fire time, R-7); `period = effRate > 0 ? 1/effRate : 1.0`;
  fire condition unchanged (`Cooldown >= period − 1e-6`).
- `FireProjectile`: `projectile.Dmg = organ.Dmg × multiplier` (same lookup —
  compute once per organism per tick, pass down).
- Planting untouched: initial `Cooldown` stays the baseline full period (1.0 for
  thorn); since every band multiplier ≥ 1.0 gives period ≤ 1.0, the M1-003
  "fires on the first eligible tick" contract is preserved under all bands.

**Existing pin updates (golden data → starting Fertility 0.2 → ×1.25 fires
everywhere):**

- CombatTests.cs:207 `Assert.Equal(12, proj.Dmg)` → 15
  (Targeting_FiresAtGroundEnemyInRange; launch tick unchanged — fires first
  eligible tick).
- CombatTests.cs:223 `Assert.Equal(1.0, org.Cooldown)` → UNCHANGED (no target →
  cooldown untouched at baseline full period; design pin above). Stale comment
  at :221 "well past the 60-tick period" → "48-tick period" (comment only).
- CombatTests.cs:389 comment "launch ~1 + ~61, hits ~19 + ~79" → "launch ~1 +
  ~49, hits ~19 + ~67" (DamagePipeline_StubHooksAreNoOps; hp 20 still dies on
  second hit: 15+15 = 30 ≥ 20; assertions are bounds — green).
- CombatTests.cs:491 `Assert.Equal(12, p.Dmg)` → 15
  (RunState_RoundTripsCombatState; cooldown >0/<1.0 pins hold — fires tick 2,
  counts up 5 ticks → ≈0.083).
- BulbThorn_KillsCinderlingWithin150Ticks (lines 397–451): line 430
  `if (e1.Hp == 8)` → `e1.Hp == 5` (20 − 15 = 5); line 441 assert message
  "8 HP" → "5 HP"; comments lines 402–405: "dmg 12" → effective 15 (×1.25),
  "20 → 8" → "20 → 5", "second shot ~tick 121 (recharged)" → "~tick 109
  (recharged at 48-tick period)". Bounds green: first shot ~61 (enemy enters
  Chebyshev-4 range ~tick 60; charged cooldown 1.0 ≥ 0.8 fires on first
  eligible tick), second shot ~109, death ~115 − 61 = 54 ≤ 150.
- WaveOneLoopTests.WaveOne_FullPlaythrough_Pinned: fire period 60 → 48 ticks
  shifts every kill/leak/pile-age tick. Update procedure: run the test, capture
  actuals, rewrite pins. Structural invariants that must hold: spawn ticks
  {1,30,60,90,120,150} unchanged (spawn schedule untouched); hp 20 vs Dmg 15 →
  still 2 hits per kill (15 < 20 ≤ 30), so 4 kills / 2 leaks is the expected
  structure — verify (the faster rate can change the targeting split; if kill
  counts shift, capture and pin the new values); pile merge contract (Chebyshev-2
  merge rule) unchanged; pile ages shift with kill ticks
  (age = (340 − killTick)/60); Sap pins: SapLevel 96 (100 − 2 leaks × 2) if two
  leaks remain, Sap.Amount 40 unchanged (trickle 0.125 × 340/60 ≈ 0.71 < 1.0).
  SameSeed_DoubleRun_IdenticalState untouched.

**Data change:** none. **Verify:** filtered green →
`dotnet test tests/Bloomfall.Sim.Tests` fully green (all shifted pins updated
in-cycle).

### Cycle 11 — Over-feed latch + reset seam (AC-11, R-6)

**Failing test:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Overfeed_LatchesAbove40_ResetsOnSeam"
```

Feed 4 × 10 Compost (counter 40) → `OverfeedTriggered` false (trigger is
"exceeds 40", strictly greater). One more feed (counter 50) → latch true;
monotonic within the phase (further feeds keep it true).
`sim.ResetOverfeedCounter()` → `CompostFedThisPhase == 0` and latch cleared
(D-2: reset starts a fresh phase instance — counter AND latch; M3-001 wires it
on transition). Threshold read from data (`overfeed_trigger_compost_per_tending_phase`
= 40), not hardcoded.

**Minimal implementation:** `RunState.CompostFedThisPhase` (int) /
`OverfeedTriggered` (bool) fields exist from C8; C11 adds the latch rule in
`Sim.FeedOrganism` (after spend: `CompostFedThisPhase += spend; if
(CompostFedThisPhase > trigger) OverfeedTriggered = true;`) and the
`Sim.ResetOverfeedCounter()` seam (counter → 0, latch → false). No consumption
logic (M5-001).

**Data change:** none. **Verify:** filtered green → full suite green.

### Cycle 12 — Serialization + determinism (AC-12)

**Failing tests:**

```
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.RunState_RoundTrips_BeltAndOverfeed"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Determinism_SameSeedSameCommands"
```

`RunState_RoundTrips_BeltAndOverfeed`: build a mid-run state — nonzero tool
cooldowns (use sickle + a stub), `CompostFedThisPhase` > 0, `OverfeedTriggered`
true — `JsonSerializer.Serialize` → `Deserialize<RunState>` → assert every new
field identical (belt cooldowns, counter, latch; extends the
RunState_RoundTripsCombatState pattern).

`Determinism_SameSeedSameCommands`: two `Run(seed: 1234, GoldenDataDir)` with
the identical scripted sequence (plant thorn+bulb, set phase, use sickle/prune/
one stub, feed twice, advance 340 ticks) → `JsonSerializer.Serialize(a.Sim.State)`
byte-identical to b (WaveOneLoopTests precedent). No RNG is drawn anywhere in
this story — the test proves the belt/feeding math stays pure.

**Minimal implementation:** none expected (fields serialize natively); fix only
if a field misses the round-trip (e.g. dictionary default init).

**Data change:** none. **Verify:** both filters green → full suite green.

### Final verification (AC-13)

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests"   # regression: M2-001 harvest math untouched
dotnet test tests/Bloomfall.Game.Tests                                                          # regression: game suite green
```

Godot headless smoke: **optional** — this story touches no `src/Bloomfall.Game`
code (Boot constructs `Run`; the belt is sim-side state the future HUD reads).
If a smoke run is done anyway, the R-8 stale-assembly checklist applies:
SyncData (`dotnet run --project tools/SyncData`) → `dotnet build` → restart/reload
the Godot editor → run.

## Branch

`sdlc/M2-002-sickle-feeding-growth` (created from main at step 5; conventional
commits per cycle via the sdlc-commit helper).

## Out of scope

- Feral organisms + Feral revert behavior, Shears 50%/100% refunds (M2-003/M5-001).
- Over-feed consumption → Feral mutation (M5-001); toxic soil/rot Feral triggers
  (M2-001) untouched.
- Passive growth progress × fertility multiplier; combat↔tending boundary growth
  resolution; `ResetOverfeedCounter` wiring into phase transitions (M3-001 —
  not landed; tests drive the seam directly, R-5/R-6).
- Spontaneous mutation / cravings / kill ledger (M5).
- Tool behaviors: Graft Knife field-graft combos (M4), Lantern zone
  slow/reveal/Feral-block (M5-002), Wheelbarrow corpse drag (M4/M7), Rain
  Calling hazard clear (M5/M7), Seed Cache seed banking (M4/M7).
- Meta-Grove cooldown trims + −50% combined cap (M7; formula recorded, not applied).
- Maw pile-eating at 1.5× (M2-003); HUD tool-belt view (game view layer).
- `src/Bloomfall.Game` changes: none.
- Per-frame stage ladders (R-3: uniform Ancient cap; balance-pass ask).

## Risks / fallbacks

- **R-1 (cooldowns)** — values are tuning defaults (C.9-anchored lantern 90 s);
  required at load, fail-fast. Balance pass may retune `data/tools.json` without
  code changes.
- **R-2 (+50% effect)** — scales Sickle Compost yield only (12 → 18); fertility
  proration unscaled (C4 contract). Moot for stubs until M4/M5.
- **Sickle radius unpinned (D-3)** — GDD §9 says only "instant AoE harvest ... in
  radius"; no number exists anywhere. Decision: `radius: 2` (Chebyshev) in
  `data/tools.json`, data-driven, flagged for the §15 balance pass. Fallback:
  retune the JSON value only.
- **D-2 (reset seam semantics)** — AC-11 says "reset seam clears the counter";
  night-shift decision: `ResetOverfeedCounter()` clears counter AND latch (a new
  phase instance starts clean; "monotonic within a phase" then holds per phase).
  Recorded for M3-001/M5-001.
- **C10 wave-pin shift** — the ×1.25 band multiplier at starting Fertility 0.2
  reshapes WaveOne_FullPlaythrough_Pinned (period 60 → 48 ticks). Procedure:
  capture actuals, rewrite pins, verify the structural invariants listed in C10.
  If the targeting split changes kill/leak counts, the captured values are the
  new contract (M1-004's wave pins move with data — precedent exists).
- **CompostWallet.Spend clamps at balance** — feed checks sufficiency BEFORE
  spending (PlantOrganism step-7 precedent); InsufficientCompost never partially
  spends.
- **EconomyConfig load order** — `feeding` validates LAST (after fertility_bands)
  so every existing fail-fast pin (starting_sap_missing, corpse-pile rule ids,
  empty-bands) fires first; only the EconomyTests:419 override JSON needs the
  feeding block added.
- **Temp-data-root hazard** — tools.json must be copied by all three
  MakeTempDataRoot helpers (M1-002 knowledge #1); tools loads LAST in Run so
  RunDataRootTests partial roots stay intact.
- **R-8 stale assemblies** — sim-only story, unit tests are primary QA; GUI runs
  optional with the SyncData → build → editor-reload checklist if done.
- **Determinism** — no RNG drawn in this story; band/cooldown/feed math is pure
  `+ − × ÷` table lookup. `Determinism_SameSeedSameCommands` pins it.