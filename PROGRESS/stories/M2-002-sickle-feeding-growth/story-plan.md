---
story-key: M2-002-sickle-feeding-growth
step: 1
subject: story.md
subject-revision: b0f5432 + 98810c17
produced-at: 2026-12-22 10:31
---

# Story Plan: M2-002-sickle-feeding-growth

## Restated story

As a player, I want Maren's seven-tool belt with the Sickle harvesting corpses into
Compost and feeding organisms to grow them through stages, so the core tension loop
(harvest vs feed vs fertility) exists.

Today organisms are static Sprouts (M1-002) and `data/tools.json` exists but is
unwired — there is no Tools system in `Bloomfall.Sim`. This story lands:

- **ToolBelt**: all seven tools always carried (GDD §8/§9, ARCHITECTURE §3.12),
  per-tool cooldown timers that tick **combat-only** (tending is frozen — zero tick
  advancement, ARCHITECTURE §3.1), and Maren's attunement (Sickle/Prune Shears:
  −30% cooldown, +50% effect; GDD §8, `data/tools.json` attunement block).
- **Sickle harvest**: instant AoE harvest of corpse piles in radius → 12 Compost per
  pile + age-prorated Fertility ((age/45s) × 4%, capped +4% — GDD §7.1 v1.3,
  `data/fertility.json` `corpse_pile`; reuses the M2-001 per-pile harvest math).
- **Prune Shears stub**: command exists, behavior (Feral revert / 50%/100% refunds)
  lands M5-001 (GDD line 502, §9).
- **Feeding**: `GameCommandFeedOrganism` — 10 Compost per growth stage
  (`data/fertility.json` `feeding.compost_per_growth_stage`), Sprout → Juvenile →
  Mature → Ancient (GDD §6 line 126), stage cap per organism; the fertility-band
  growth multiplier (×1.0/×1.25/×1.5/×2.0, `data/fertility.json` `fertility_bands`)
  applies to organism effective RATE/DMG at fire time (story AC; GDD §6/§7.1 band
  curve lines 152–160).
- **Over-feed flag**: >40 Compost fed in one phase latches a trigger on RunState
  (`feeding.overfeed_trigger_compost_per_tending_phase: 40`, GDD C.1); M5-001
  consumes it (Feral mutation).

The belt shape is complete from day one: the other five tools (Graft Knife, Lantern,
Wheelbarrow, Rain Calling, Seed Cache) have live commands that spend cooldown and
return ok, with behaviors filling in M4/M5/M7 (story constraints).

## Acceptance criteria

Numbered, each individually testable via `dotnet test tests/Bloomfall.Sim.Tests`
(exact filters in the test strategy section) or the stated manual check.

1. **AC-1 — Belt loads seven slots.** A `ToolBelt` state exists on RunState with
   exactly seven slots in `data/tools.json` order: sickle, prune_shears,
   graft_knife, lantern, wheelbarrow, rain_calling, seed_cache. Loader fails fast
   (M0-001 contract) on a missing/unknown tool id. Cooldown timers serialize with
   RunState (mercy checkpoint contract, ARCHITECTURE §1).
2. **AC-2 — Cooldowns tick combat-only.** `Sim.Step` decrements each tool's
   remaining cooldown by `TickClock.Dt` only when `RunPhase == Combat`; in Tending
   and Scouting there is zero advancement (frozen, ARCHITECTURE §3.1 — mirrors the
   strict `RunPhase == Combat` gate on Sap trickle).
3. **AC-3 — Maren attunement.** The attuned set is {sickle, prune_shears} (GDD §8
   MVP hero table). Attuned tools run `attuned_cooldown_multiplier` (0.7) on
   cooldown and `attuned_effect_multiplier` (1.5) on effect — values read from
   `data/tools.json`, never hardcoded. Non-attuned tools are untouched. Grove trim
   and the −50% combined cap are out of scope (M7 meta; formula noted, not applied).
4. **AC-4 — Sickle harvest yields.** `GameCommandUseTool("sickle", tile)` harvests
   every corpse pile (Fresh/Decaying) within the sickle radius around the target
   tile: each pile clears and banks `sickle_banks_compost` (12) Compost plus
   age-prorated Fertility ((age / 45s) × `decay_fertility_gain` 0.04, capped at
   `sickle_fertility_cap` 0.04). With Maren attunement the Compost yield is
   12 × 1.5 = 18 (decision R-2). Piles outside the radius are untouched. Reuses
   the M2-001 `Sim.HarvestCorpsePile` per-pile math — no second harvest rule.
5. **AC-5 — Sickle cooldown gating.** After a successful use the tool is on
   cooldown for its `cooldown_seconds` (AC-9); a second use before the cooldown
   elapses is rejected (`ToolOnCooldown`). Because cooldowns tick combat-only, the
   gate survives a phase flip into Tending unchanged.
6. **AC-6 — Prune Shears stub.** `GameCommandPruneOrganism(tile)` validates phase
   (Combat/Tending legal, Scouting rejected) and target organism existence, spends
   the tool cooldown, and returns ok with detail naming M5-001 as the behavior
   landing point. No Compost refund yet (50%/100% refund math is M5-001).
7. **AC-7 — Remaining five tools are live stubs.** `GameCommandUseTool` for
   graft_knife, lantern, wheelbarrow, rain_calling, seed_cache: phase check,
   cooldown spend, ok result ("behavior lands M4/M5/M7"). Unknown tool id is
   rejected (`UnknownTool`). The belt shape is complete from day one.
8. **AC-8 — Feeding cost/stage math.** `GameCommandFeedOrganism(tile, amount)` is
   legal in Combat and Tending (ARCHITECTURE §3.1 matrix), illegal in Scouting.
   Each growth stage costs `feeding.compost_per_growth_stage` (10) Compost; the
   command advances `Organism.GrowthStage` by `min(floor(amount / 10), stages left
   to cap)`, spends exactly 10 × stages-advanced from `CompostWallet`, and records
   the spend on `Organism.FedCompost`. Rejections (first-failure, pinned order):
   `PhaseIllegal` → `NoOrganism` → `IsFeral` (GDD line 502: Ferals cannot be fed)
   → `StageCapReached` → `InsufficientCompost`.
9. **AC-9 — Stage cap.** Growth stages run 0=Sprout → 3=Ancient (GDD §6 line 126).
   The cap is uniform across frames in MVP (decision R-3: `data/frames.json`
   defines no per-frame stage ladder); feeding an Ancient organism is rejected
   `StageCapReached`. Per-tool base cooldowns come from `data/tools.json`
   `cooldown_seconds` (decision R-1); sickle radius from `data/tools.json`
   `radius`.
10. **AC-10 — Band multiplier on RATE/DMG.** An organism's effective DMG and RATE
    are multiplied by the current fertility-band `growth_multiplier`
    (`FertilityMeter.GrowthMultiplier`, first-match-wins over
    `data/fertility.json` `fertility_bands`), looked up live at fire time. Thorn
    baseline check: at Fertility 0.25 (band ×1.25), effective DMG = 12 × 1.25 = 15
    and effective RATE = 1.0 × 1.25 = 1.25 (period 0.8 s). Pure table lookup —
    no transcendentals, deterministic (ARCHITECTURE §1).
11. **AC-11 — Over-feed flag.** RunState carries `CompostFedThisPhase` (int) and
    `OverfeedTriggered` (bool), both serialized. Every successful feed adds its
    spent Compost to the counter; when the counter exceeds
    `overfeed_trigger_compost_per_tending_phase` (40), `OverfeedTriggered` latches
    true for the phase. A reset seam (`Sim.ResetOverfeedCounter()`, wired to phase
    transitions by M3-001) clears the counter; the latch is monotonic within a
    phase. M5-001 consumes the flag — this story only flags it.
12. **AC-12 — Serialization + determinism.** RunState with belt cooldowns,
    `CompostFedThisPhase`, and `OverfeedTriggered` survives a JSON round-trip
    (values identical). Same seed + same command sequence → byte-identical RunState
    (no RNG is drawn anywhere in this story).
13. **AC-13 — Tests.** New xunit tests in `tests/Bloomfall.Sim.Tests` cover:
    harvest yields (base + attuned + age proration + cap), cooldown gating by
    phase, attunement math, feeding cost/stage math + all rejections, band
    multiplier on Thorn fire, over-feed threshold + reset, stub commands,
    serialization, determinism. `dotnet test tests/Bloomfall.Sim.Tests` is green;
    pre-existing suites stay green.

## Scope

**In:**

- New `src/Bloomfall.Sim/Tools/` folder per ARCHITECTURE §2: `Tool.cs`,
  `ToolBelt.cs`, `Attunement.cs`.
- `data/tools.json`: add `cooldown_seconds` per tool, `radius` for sickle, and the
  MVP hero attunement mapping (decision R-1/R-4).
- `Sim`: `UseTool`, `FeedOrganism`, `PruneOrganism` seams; cooldown ticking inside
  `Step` (combat-gated); over-feed counter/latch/reset.
- `GameCommand.cs`: `GameCommandUseTool`, `GameCommandFeedOrganism`,
  `GameCommandPruneOrganism` + rejection enums + outcome records (mirroring the
  M1-002/M2-001 record-struct pattern).
- `RunState`: belt cooldown timers, `CompostFedThisPhase`, `OverfeedTriggered`.
- Config loading: tools.json loader; expose the existing `feeding` block of
  `data/fertility.json` through `EconomyConfig` (keys already present since
  M2-001 — loader exposure only, no data change).
- Effective DMG/RATE at organism fire time (M1-003 Thorn path).
- Tests in `tests/Bloomfall.Sim.Tests`.

**Out (deferred, named):**

- Feral organisms + Feral revert behavior, Shears refunds (M2-003/M5-001).
- Over-feed consumption → Feral mutation (M5-001); toxic soil/rot Feral triggers
  already exist (M2-001) — untouched.
- Passive growth progress × fertility multiplier and combat↔tending boundary
  resolution of stage advancement (M3-001 phase machine — not landed; see R-5).
- Spontaneous mutation / cravings / kill ledger (M5).
- Graft Knife field-graft combos (M4), Lantern zone slow/reveal/Feral-block
  (M5-002), Wheelbarrow corpse drag (M4/M7), Rain Calling hazard clear (M5/M7),
  Seed Cache seed banking (M4/M7).
- Meta-Grove cooldown trims and the −50% combined cap (M7; formula recorded in
  ARCHITECTURE §3.12, not applied here).
- Maw pile-eating at 1.5× (M2-003); HUD tool-belt view (game view layer, M1-004+).
- `src/Bloomfall.Game` changes: none required — Boot constructs `Run`; the belt is
  sim-side state the future HUD reads.

## Touchpoints

- `src/Bloomfall.Sim/Tools/` — **new** (Tool.cs, ToolBelt.cs, Attunement.cs;
  ARCHITECTURE §2 layout line 52).
- `src/Bloomfall.Sim/Core/Sim.cs` — `UseTool`/`FeedOrganism`/`PruneOrganism`;
  cooldown tick in `Step` (pinned position: after CombatStep, combat-gated like
  Sap trickle); over-feed counter/latch/reset seam.
- `src/Bloomfall.Sim/Core/GameCommand.cs` — three new command record structs +
  `ToolRejection`/`FeedRejection`/`PruneRejection` enums + outcome records.
- `src/Bloomfall.Sim/Core/RunState.cs` — belt cooldown timers, over-feed fields
  (must stay fully serializable).
- `src/Bloomfall.Sim/Economy/` — tools config loader (new); `EconomyConfig`
  feeding-block exposure; reuses `FertilityMeter.GrowthMultiplier` (M2-001) and
  `CorpseDecaySystem` harvest math (M2-001).
- `src/Bloomfall.Sim/Entities/Organism.cs` — `GrowthStage`/`FedCompost` already
  exist (M1-002); no field changes expected.
- `src/Bloomfall.Sim/Combat/` — effective DMG/RATE lookup at Thorn fire time
  (M1-003 projectile spawn path).
- `data/tools.json` — cooldown_seconds, sickle radius, MVP hero attunement keys.
- `data/fertility.json` — no change (feeding keys already shipped).
- `tests/Bloomfall.Sim.Tests/` — new `ToolBeltTests.cs`, `FeedingTests.cs`
  (follows CorpseDecayTests/PlantingTests precedent).
- `src/Bloomfall.Game` — untouched (no view work in this story).

## Dependencies & constraints

- **Dependencies (both satisfied):** `M2-001-corpse-decay-fertility` — state done,
  PR #10 merged (git log `eba5be3`); ships `Sim.HarvestCorpsePile`,
  `FertilityMeter.GrowthMultiplier`, `CorpseDecaySystem`, and the
  `corpse_pile`/`feeding` keys in `data/fertility.json`. `M1-002-plant-organisms-root-nodes`
  — state done, PR #7; ships `Organism` + `Sim.PlantOrganism`. M1-003 (Thorn fire,
  `DamagePipeline`, charged-cooldown convention) is an implicit prerequisite for
  AC-10. Note: M3-001 (phase state machine) is **not** landed — tests set
  `RunPhase` directly (established pattern); boundary-deferred growth resolution
  belongs to M3-001 (R-5).
- **GDD refs:** §6 (growth stages, line 126; Ferals cannot be fed, line 502),
  §7.1 (lines 146–160: sickle 12 Compost + age-prorated Fertility capped +4%;
  feeding 10 Compost/stage; band curve ×1.0/×1.25/×1.5/×2.0), §8 (seven-tool belt,
  Maren attunement −30%/+50%, combined cap formula), §9 (tool effects), C.1
  (over-feed >40/tending phase), C.9 (90s cooldown ≈ 1–2 combat waves — the only
  pinned cooldown anchor).
- **ARCHITECTURE refs:** §3.1 (phase action matrix: feeding ✓ Combat+Tending,
  tools ✓ Combat+Tending with cooldowns ticking combat-only; tending = zero tick
  advancement; growth-stage advancement at boundary), §3.4 (Organism fields),
  §3.6 (economy: sickle 12, feeding 10/stage, over-feed 40), §3.7 (growth),
  §3.12 (ToolBelt/attunement/cap formula).
- **Determinism (ARCHITECTURE §1):** no RNG drawn anywhere in this story; band
  multiplier and cooldown math are pure `+ − × ÷` table lookups; no transcendentals;
  no unseeded `System.Random`. Same seed + inputs → identical state.
- **Boundaries:** `Bloomfall.Sim` is net8.0, zero Godot deps — no Godot API in any
  new file. All game numbers live in `data/` JSON (tools.json extensions are data,
  not C# constants; the only pinned-code-constant precedent is M2-001's
  ToxicSoilSeconds, which this story does not extend).
- **RunState contract:** everything new must be JSON-serializable (mercy
  checkpoint/replay), `{ get; set; }` properties per the SapWallet/Organism pattern.
- **Command pattern:** new commands mirror `GameCommandPlantOrganism`/
  `GameCommandHarvestCorpsePile` — readonly record structs, sim-side, first-failure
  rejection enums with pinned validation order; M1-004's InputMapper will emit the
  same types.
- **Consistency audit:** C3 (tutorial beats reordered — harvest bankable before
  feeding) confirms the harvest→feed loop is the intended sequencing; C4 governs
  the age-proration rule already shipped in M2-001.

## Risks & open questions

Decisions made in night-shift mode (ambiguous → decided, recorded); balance pass
may retune flagged items without code changes.

- **R-1 — Base cooldown seconds are defined nowhere.** GDD pins only the cap
  formula (−30% attunement, −50% combined) and C.9's "90s cooldown ≈ 1–2 combat
  waves" (Lantern anchor); `data/tools.json` has no per-tool cooldowns.
  **Decision:** add `cooldown_seconds` to each tool in `data/tools.json` as
  tuning defaults — sickle 10, prune_shears 15, wheelbarrow 20, graft_knife 30,
  seed_cache 30, rain_calling 45, lantern 90 (C.9-anchored). Required at load
  (fail-fast). Flagged for the §15 economy-spreadsheet balance pass.
- **R-2 — "+50% effect" for Sickle is ambiguous.** Effect could mean Compost yield,
  Fertility yield, or both. **Decision:** it scales the Compost yield (12 → 18
  attuned); the age-prorated Fertility formula stays fixed (it is a meter-percentage
  rule, and scaling it would corrupt the C4 proration contract). Non-sickle effects
  are stubs, so the question is moot elsewhere until M4/M5.
- **R-3 — "Stage cap per frame" has no per-frame data.** `data/frames.json` defines
  sockets/costs, not stage ladders; GDD §6 gives one uniform ladder.
  **Decision:** uniform Ancient (stage 3) cap for all frames in MVP; per-frame caps
  are a balance-pass ask, recorded here so the M4/balance review sees it.
- **R-4 — Hero attunement mapping has no data home.** GDD §8's table is prose;
  `data/tools.json` has multipliers but no hero→tools mapping. **Decision:** add an
  `mvp_hero` object to `data/tools.json` (`{"id": "maren", "attuned": ["sickle",
  "prune_shears"]}`) encoding GDD §8's MVP row (§15: Maren only ships in the
  vertical slice); the loader fails fast if the hero id is unknown.
- **R-5 — Immediate stage advancement vs boundary resolution.** ARCHITECTURE §3.1
  puts growth-stage advancement at the combat↔tending boundary, but the phase state
  machine (M3-001) is not landed and tending is frozen. **Decision:**
  `FeedOrganism` advances stages immediately (commands apply immediately to run
  state, §3.1); M3-001 later wires the boundary hook for passive growth. Risk: if
  M3-001 re-defers fed-stage advancement, this seam moves — acceptable, the
  command contract stays.
- **R-6 — Over-feed counter reset without a phase machine.** The GDD trigger is
  "one tending phase", but phase transitions have no mechanical home until M3-001.
  **Decision:** counter tracks Compost fed per phase instance (any phase), latch is
  monotonic within a phase, `Sim.ResetOverfeedCounter()` is the reset seam M3-001
  calls on transition; tests drive it directly. M5-001 decides whether combat-fed
  Compost counts toward the tending trigger.
- **R-7 — Band multiplier application point.** Story AC says RATE/DMG; §3.7 says
  the multiplier scales *passive growth progress*. **Decision:** MVP applies it to
  effective DMG/RATE at fire time (live band lookup — the testable payoff of
  banking Fertility); passive growth progress is not in this story (feeding is the
  only growth path until M3-001). Both readings are recorded; if M3-001 adds
  passive growth, the fire-time multiplier stays (it is a separate axis).
- **R-8 — Stale-assembly hazard for any GUI verification.** Standing AC-3
  checklist: SyncData → `dotnet build` → restart/reload Godot editor → run. This
  story is sim-only (unit tests are primary QA), so GUI runs are optional; if a
  smoke run is done, the checklist applies.
- **Dependency note (orchestrator's domain):** both `depends-on` stories are
  `state: done` on the board (M2-001 PR #10 merged at `eba5be3`; M1-002 PR #7) —
  ordering satisfied, no escalation needed.

## Suggested test strategy

**Project:** `tests/Bloomfall.Sim.Tests` (xunit). Sim-only stories use pure unit
tests as primary QA (M2-001 precedent); no Node2D/scene-tree code in tests. Godot
headless smoke is optional (stale-assembly checklist R-8 if run).

**New files:** `ToolBeltTests.cs`, `FeedingTests.cs` (follow the
`CorpseDecayTests.cs`/`PlantingTests.cs` shape: construct `Run`/`Sim` with the
golden map, set `RunPhase` directly per the established pre-M3-001 pattern, drive
commands, assert exact wallet/meter/stage values).

**Test cases → AC mapping:**

| Test | AC | Key assertions |
|---|---|---|
| `Belt_LoadsSevenTools_InOrder` | AC-1 | 7 slots, tools.json order; unknown id fails fast |
| `Cooldowns_TickOnlyInCombat` | AC-2 | Combat steps reduce timers; Tending/Scouting steps leave them frozen |
| `Attunement_AppliesToSickleAndShears Only` | AC-3 | sickle/shears cd ×0.7; others ×1.0; multipliers read from data |
| `Sickle_HarvestsPilesInRadius_Yields12` | AC-4 | pile in radius → +12 Compost, cleared, Fertility prorated (fresh ≈ +0%, 45s → +4% cap); outside radius untouched |
| `Sickle_AttunedYieldIs18` | AC-4/R-2 | Maren attunement → 12 × 1.5 = 18 Compost |
| `Sickle_CooldownBlocksImmediateReuse` | AC-5 | second use rejected `ToolOnCooldown`; usable after cooldown elapses in combat |
| `PruneShears_StubOk_SpendsCooldown` | AC-6 | ok + M5-001 detail; cooldown spent; Scouting rejected |
| `StubTools_LiveCommands` | AC-7 | all five stubs ok + cooldown spent; unknown tool rejected |
| `Feed_AdvancesStage_Costs10PerStage` | AC-8 | 10 Compost → stage+1, wallet debited, FedCompost recorded; multi-stage feed spends exactly 10×stages |
| `Feed_Rejections` | AC-8 | PhaseIllegal (Scouting), NoOrganism, IsFeral, StageCapReached, InsufficientCompost — pinned first-failure order |
| `Feed_AncientIsCap` | AC-9 | feeding Ancient rejected `StageCapReached` |
| `BandMultiplier_ScalesThornDmgRate` | AC-10 | Fertility 0.25 → effective DMG 15, RATE 1.25 (period 0.8s); band boundary first-match-wins |
| `Overfeed_LatchesAbove40_ResetsOnSeam` | AC-11 | feed past 40 → `OverfeedTriggered` true; reset seam clears counter |
| `RunState_RoundTrips_BeltAndOverfeed` | AC-12 | JSON round-trip preserves cooldowns, counter, latch |
| `Determinism_SameSeedSameCommands` | AC-12 | identical RunState across two runs |

**Verification commands:**

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests"
dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests"   # regression: M2-001 harvest math untouched
dotnet test tests/Bloomfall.Game.Tests                                                          # regression: game suite green
```

**Data validation:** the tools.json loader test doubles as shipped-data validation
(ARCHITECTURE §2 rule — tests validate the files the game loads): seven ids,
required `cooldown_seconds`, attunement block present, `mvp_hero` known.