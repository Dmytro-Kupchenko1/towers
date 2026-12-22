---
story-key: M2-002-sickle-feeding-growth
step: 4
subject: impl-plan.md + story.md + story-plan.md + story-evaluation.md
subject-revision: b0f5432 + 1e058ac0 + 98810c17 + 465baf0c + d65aacfd
evaluated-at: 2026-12-22T10:51:41Z
---

# Implementation Plan Evaluation: M2-002-sickle-feeding-growth

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 13 acceptance criteria from `story-plan.md` map to ≥1 named
   test via the criterion→test table and cycles C1–C12 + final verification: AC-1 → C1
   `Belt_LoadsSevenTools_InOrder`; AC-2 → C2 `Cooldowns_TickOnlyInCombat`; AC-3 → C3
   `Attunement_AppliesToSickleAndShears Only` (space in the name is verbatim from the
   story plan); AC-4 → C4 `Sickle_HarvestsPilesInRadius_Yields12` +
   `Sickle_AttunedYieldIs18`; AC-5 → C5 `Sickle_CooldownBlocksImmediateReuse`; AC-6 → C6
   `PruneShears_StubOk_SpendsCooldown`; AC-7 → C7 `StubTools_LiveCommands`; AC-8 → C8
   `Feed_AdvancesStage_Costs10PerStage` + `Feed_Rejections`; AC-9 → C9
   `Feed_AncientIsCap`; AC-10 → C10 `BandMultiplier_ScalesThornDmgRate`; AC-11 → C11
   `Overfeed_LatchesAbove40_ResetsOnSeam`; AC-12 → C12 `RunState_RoundTrips_BeltAndOverfeed`
   + `Determinism_SameSeedSameCommands`; AC-13 → final verification (Sim + Game suites).
   The D-1 file split (ToolBeltTests.cs / FeedingTests.cs) is recorded and both files
   follow the CorpseDecayTests/PlantingTests shape.

2. **TDD ordering — PASS.** Every cycle (C1–C12) states its failing test(s) with exact
   `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~…"` commands
   before the minimal implementation, and ends with filtered-green → full-suite-green
   verify steps. C10's pin updates are explicitly in-cycle ("all shifted pins updated
   in-cycle"), and the WaveOneLoopTests procedure ("run the test, capture actuals,
   rewrite pins") is the established M1-004 pattern. C9 may go green immediately (cap
   math lands in C8) — accepted contract-pin deviation per M1-003 knowledge item 6;
   document in impl-report.

3. **Realism — PASS.** All referenced files verified against the repo. Existing:
   `src/Bloomfall.Sim/Tools/` (present, empty — new files clearly land there),
   `GameCommand.cs` (readonly record struct + rejection-enum pattern), `Sim.cs` (combat
   gate :405, TODO :415, `CombatStep` :442–469, `FireProjectile` `Dmg = organ.Dmg ?? 0`
   :575–594, `PlantOrganism` sufficiency-before-spend :163–168 + charged cooldown
   :170–190), `Run.cs` (load order map → enemies → waves → fertility → frames → organs,
   organs at :129 — the plan's "~line 129" tools-last claim is exact; `EconomyConfig.Load`
   :113; CorpsePile/Maw wiring :120–121), `EconomyConfig.cs` (validation order rate →
   starting → corpse_pile → maw → bands; feeding appends last), `FertilityMeter.cs`
   (first-match-wins `Value < band.Max`), `CompostWallet.cs` (`Spend` clamps at balance
   :16–21 — the plan's sufficiency-before-spend check is the correct response).
   Test helpers verified: `MakeTempDataRoot` CombatTests.cs:49 (copies map/enemies/waves/
   fertility/frames/organs — no tools.json yet; C1 adds it), EconomyTests.cs:36,
   PlantingTests.cs:39; EconomyTests pins :131 (`EconomyConfig_LoadsGoldenData`), :199
   (`…_CorpsePileMawBands`, bands :221–232), :377/:382 (`starting_sap_missing`), :419
   (full override JSON — has corpse_pile/maw/bands/starting_sap, no feeding block; C8
   adds it); PlantingTests.cs:353–380 inline partial root; RunDataRootTests inline
   partial roots stay intact with tools loaded last. CombatTests pins verified exactly:
   Dmg 12 :207, comment :221 + `Cooldown == 1.0` :223, comment :389, cinderling test
   :397–451 (`e1.Hp == 8` :430, "8 HP" message :441), Dmg 12 :491. Data verified:
   `data/tools.json` (7 tools in §9 order; attunement 0.7/1.5/grove_trim_max 0.2/
   combined_cooldown_cap 0.5; no cooldown_seconds/radius/mvp_hero — C1 adds them per
   R-1/R-4), `data/fertility.json` (feeding 10/40 already shipped — loader exposure
   only; corpse_pile sickle 12/0.04; bands ×1.0/1.25/1.5/2.0/2.0; starting Fertility
   0.2), `data/enemies.json` (cinderling hp 20 / leak 2 / speed 3.0 / ground),
   `data/organs.json` (thorn dmg 12 / rate 1.0 / rng 4 / projectile_speed 10). Verify
   commands are exactly `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests`
   (+ `tests/Bloomfall.Game.Tests` regression, per AGENTS.md). Three inaccuracies found,
   none blocking — see Notes for implementer 1–2 (C10 omits the `Projectile_HitsAndDamages`
   assertion pin; C8's "~line 230" points at the wrong test).

4. **Boundaries — PASS.** Zero Godot references in any new/changed `Bloomfall.Sim` file
   (Tool.cs, Attunement.cs, ToolCatalog.cs, ToolBeltTests.cs, FeedingTests.cs all sim-side;
   ArchitectureTests guards unchanged). Every gameplay number comes from `data/`:
   cooldown_seconds (R-1: sickle 10 … lantern 90), sickle radius 2 (D-3, data value not a
   code constant, flagged for the §15 balance pass), `mvp_hero` attunement mapping (R-4),
   attunement multipliers 0.7/1.5 (existing block), feeding 10/40 (already in
   `data/fertility.json`), band multipliers from the existing bands table — no hardcoded
   literals in C#. New systems wired from `Run.cs`: ToolCatalog loads LAST (after organs
   :129, mirroring the fertility-last additive pattern), FeedingConfig wired, FertilityBands
   wired config-side mirroring CorpsePile/Maw (:120–121).

5. **Determinism — PASS.** No RNG is drawn anywhere in this story (plan states it; belt
   cooldown ticking, feed math, band lookup, and age proration are pure `+ − × ÷` table
   lookups, no transcendentals — ARCHITECTURE §1/§3.14). `Determinism_SameSeedSameCommands`
   pins byte-identical `Serialize` across two same-seed runs with an identical scripted
   command sequence (WaveOneLoopTests precedent); the existing `CombatPath_DrawsNoRng`
   and `Determinism_IdenticalStateSameSeed` pins are unaffected. `RunState` stays fully
   serializable: `ToolCooldowns` (`Dictionary<string, double>`, `{ get; set; }`, System.Text.Json
   native), `CompostFedThisPhase` (int), `OverfeedTriggered` (bool); C12's
   `RunState_RoundTrips_BeltAndOverfeed` extends the `RunState_RoundTripsCombatState`
   pattern. Bands live config-side, never on RunState (evaluator note 5 / M2-001 knowledge).

6. **Size — PASS.** One coherent M2 story: seven-tool belt + Sickle harvest + feeding
   growth + band fire multiplier + over-feed latch, 12 cycles + final gate, single branch
   `sdlc/M2-002-sickle-feeding-growth`, one PR. Scope is comparable to M2-001 (13 ACs vs
   10). The out-of-scope list is milestone-grounded (M2-003 Corruptor/Maw eating, M3-001
   phase freeze + reset wiring, M4 Graft Knife/Wheelbarrow/Seed Cache, M5-001 refund +
   mutation consumption, M5-002 Lantern, M7 meta trims) and matches the step-2 approved
   scope. No `src/Bloomfall.Game` changes; the optional headless smoke carries the R-8
   stale-assembly checklist if run.

## Notes for implementer

1. **C10 pin list is incomplete — update `Projectile_HitsAndDamages`
   (CombatTests.cs:270–286).** The plan's "Existing pin updates" list omits :285
   `Assert.Equal(8, enemy.Hp)` → **5** (20 − 15 at ×1.25) and the comment :274–275
   "exactly 12 HP removed" → 15. The cycle's own full-suite gate catches it ("all shifted
   pins updated in-cycle"), but the enumeration is not exhaustive — update both in-cycle.
   Comment-only drift elsewhere (tests stay green, update while there):
   `Projectile_PoolReuseObservable` :297–298 ("24 − 12 = 12" → 24 − 15 = 9; hp 24 still
   survives the first hit, `episodes >= 2` holds at the 48-tick period),
   `RestoredState_PoolEmpty_FreshAllocation` :520 ("survives 3 hits" → 2; hp 40:
   40−15=25, 25−15=10, dies on the third hit — the test's assertions are launch-tick ≥ 1
   bounds and Id-reuse pins, which hold: post-restore fire 2 ≈ tick 49, fire 3 ≈ tick 97,
   both within `AdvanceUntilProjectile(maxTicks: 120)`), and
   `Determinism_IdenticalStateSameSeed` :571 ("dies ~tick 127; enemy 2 leaks ~tick 190"
   → ~115 / ~178; assertions are a==b byte-comparisons + `NotEmpty(CorpsePiles)`, green).
2. **C8 line drift:** "the golden `EconomyConfig_Load` pin test (~line 230)" — the actual
   test is `EconomyConfig_LoadsGoldenData` at **EconomyTests.cs:131** (asserts rate 0.125 /
   120 / 0.2); :230 is inside the `EconomyConfig_LoadsGoldenData_CorpsePileMawBands`
   band-pin loop (:199–238). Add the feeding 10/40 assertion to `EconomyConfig_LoadsGoldenData`
   (:131–139) or follow the CorpsePileMawBands pattern; the name is identifiable despite
   the wrong line.
3. **Feed rejection order is pinned first-failure:** Scouting → PhaseIllegal; empty tile →
   NoOrganism; feral → IsFeral; Ancient → StageCapReached; wallet short →
   InsufficientCompost with NO spend (sufficiency `Amount >= 10 × stages` checked before
   `CompostWallet.Spend`, which clamps — PlantOrganism step-7 precedent, Sim.cs:163–168).
   Order proof in C8: feral + insufficient compost simultaneously → IsFeral wins. Cap
   truncation (C9): from stage 2, feed 50 → `min(floor(50/10), 3−2) = 1` stage, spend
   exactly 10.
4. **Temp-root hazard (M1-002 knowledge #1):** all three `MakeTempDataRoot` helpers
   (CombatTests.cs:49, EconomyTests.cs:36, PlantingTests.cs:39) must copy tools.json in
   C1; tools loads LAST in Run so the RunDataRootTests/EconomyTests partial-root pins
   (which never reach tools.json) stay intact. EconomyConfig validates `feeding` LAST
   (after fertility_bands) so `starting_sap_missing` (:382), the corpse-pile rule ids,
   and the empty-bands pins fire first; only the :419 override JSON needs the feeding block.
5. **Carry-forwards from step 2:** GDD C.1's second over-feed trigger (>3 waves in a row
   without harvesting) is out of scope here — M5-001 must implement both triggers when it
   consumes the flag; R-6 reset seam ownership (M3-001 wires `ResetOverfeedCounter()` to
   phase transitions; M5-001 decides whether combat-fed Compost counts toward the tending
   trigger); R-1 cooldown values and D-3 sickle radius 2 are tuning defaults for the §15
   balance pass (data-driven, retune JSON only).
6. **C9 may go green immediately** (cap math lands in C8's `FeedOrganism`) — accepted
   contract-pin deviation per M1-003 knowledge item 6; document in impl-report.
