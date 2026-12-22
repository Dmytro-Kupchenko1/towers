---
story-key: M2-002-sickle-feeding-growth
step: 2
subject: story.md + story-plan.md
subject-revision: b0f5432 + 98810c17 + 465baf0c
evaluated-at: 2026-12-22T09:44:27Z
---

# Story Evaluation: M2-002-sickle-feeding-growth

Gate step 2 (sdlc-evaluate-story). Night-shift mode, no human. Subjects:
`story.md` (draft ACs) and `story-plan.md` (step-1 plan, 13 ACs, decisions R-1..R-8).

## Verification performed

- GDD cross-check: §6 line 126 (growth ladder Sprout→Ancient), §7.1 lines 146–164
  (sickle 12 Compost + (age/45s)×4% capped +4%; feeding 10 Compost/stage; band curve
  ×1.0/×1.25/×1.5/×2.0/×2.0), §8 lines 175/180 (Maren attuned to Sickle + Prune
  Shears, −30% cd / +50% effect; combined cap formula), §9 lines 193–203 (seven tools),
  C.1 line 483 (over-feed >40 Compost/tending), line 502 (Ferals cannot be fed).
- ARCHITECTURE cross-check: §2 line 52 (`Tools/ ToolBelt.cs, Tool.cs, Attunement.cs`),
  §3.1 phase action matrix (Feed ✓ Combat+Tending ✗ Scouting; Tools ✓ Combat+Tending
  with cooldowns ticking combat-only; tending = zero tick advancement), §3.4 (Organism
  fields), §3.6 (sickle 12, feeding 10/stage, over-feed 40), §3.7 (growth/boundary),
  §3.12 (ToolBelt, attunement, −50% combined cap; 90s ≈ 1–2 combat waves).
- Data cross-check: `data/tools.json` (7 tools in §9 order; attunement block 0.7/1.5,
  grove_trim_max 0.2, combined_cooldown_cap 0.5; **no** cooldown_seconds/radius/mvp_hero —
  plan R-1/R-4 adds them, consistent with "all game numbers live in data/");
  `data/fertility.json` (`feeding.compost_per_growth_stage: 10`,
  `overfeed_trigger_compost_per_tending_phase: 40`, `corpse_pile` sickle keys 12/0.04,
  bands exactly match GDD §7.1 table).
- Source cross-check (plan touchpoint/dependency claims):
  - `Sim.cs`: Sap trickle has a strict `RunPhase == Combat` gate (line 405) — AC-2's
    "mirrors the strict Combat gate" claim is true; Thorn fire loop exists (M1-003,
    `CombatStep`, charged-cooldown convention) — AC-10's implicit prerequisite holds;
    no phase machine, only a Defeat early return — "tests set RunPhase directly" is the
    true established pattern.
  - `Organism.cs`: `GrowthStage` and `FedCompost`-style fields exist (M1-002), JSON
    round-trippable — AC-8/AC-12 claims hold.
  - `FertilityMeter.GrowthMultiplier` (first-match-wins over bands) and
    `Sim.HarvestCorpsePile` + `CorpseDecaySystem` ship with M2-001 — AC-4's "reuses the
    M2-001 per-pile math, no second harvest rule" holds.
  - `GameCommand.cs`: readonly record struct + first-failure rejection enum pattern —
    plan's new commands mirror it correctly.
  - Thorn baseline math verified: `data/organs.json` thorn `dmg: 12, rate: 1.0` →
    AC-10's Fertility 0.25 (band ×1.25) → DMG 15, RATE 1.25, period 0.8 s is exact.
- Dependency board check: both `depends-on` stories are `state: done` (M2-001 PR #10
  merged at `eba5be3`; M1-002 PR #7) — ordering satisfied.

## Checklist results

1. **Completeness — PASS.** Story has role/goal, context, draft ACs, constraints. The
   plan delivers 13 numbered ACs, explicit in/out scope with named landing milestones
   for every deferral, touchpoints, verified dependencies, eight recorded night-shift
   decisions (R-1..R-8), and a test strategy mapping 15 tests to ACs with exact
   verification commands. Nothing material is left unspecified: command signatures,
   rejection orders (pinned first-failure), data keys, and the over-feed reset seam are
   all named.

2. **Testability — PASS.** Every AC is mechanically testable via
   `dotnet test tests/Bloomfall.Sim.Tests` with exact numeric assertions (12→18 Compost
   attuned; 10 Compost/stage; >40 latch; DMG 15 / RATE 1.25 / period 0.8 s at Fertility
   0.25). AC-12 adds serialization round-trip and same-seed determinism. The
   pre-M3-001 "set RunPhase directly" pattern is established in the repo, so the
   cooldown-gating tests are runnable today.

3. **GDD alignment — PASS.** All pinned numbers match: seven-tool belt (§8/§9),
   Maren attunement set and −30%/+50% (§8), sickle 12 Compost + age-prorated Fertility
   capped +4% (§7.1 v1.3, also CONSISTENCY_AUDIT C4), feeding 10/stage (§7.1),
   over-feed >40/tending (§7.1 + C.1), uniform Sprout→Ancient ladder (§6), band curve
   (data == GDD table exactly), Ferals cannot be fed (line 502 → AC-8 `IsFeral`).
   R-2's reading of "+50% effect" as Compost-yield scaling (12→18) is a reasonable
   recorded disambiguation; keeping the Fertility proration formula unscaled protects
   the C4 contract. Shears' 50% refund (§9) is deferred to M5-001 exactly as the story
   scopes it.

4. **Architecture alignment — PASS.** §3.1 matrix drives AC-8 (Feed: Combat ✓ Tending ✓
   Scouting ✗) and AC-2/AC-7 (tools legal Combat+Tending, cooldowns tick combat-only,
   mirroring the verified strict Combat gate on Sap trickle). §3.12 ToolBelt shape and
   the −30%/−20% = −50% combined cap match AC-1/AC-3, with the meta cap correctly
   deferred to M7 per §3.12's "bounded separately" while recording the formula. §2's
   `Tools/` folder layout matches the plan's new files exactly. RunState serializability
   (AC-12) and the command record pattern follow the repo contracts. The two genuine
   doc tensions are resolved by recorded decisions, not silently: R-5 (immediate fed-stage
   advancement vs §3.1's boundary resolution — M3-001 not landed, §3.1 itself says
   commands apply immediately) and R-7 (band multiplier on RATE/DMG per the story AC vs
   §3.7/§7's "growth speed" reading — both recorded; fire-time multiplier stays as a
   separate axis if M3-001 adds passive growth).

5. **Scope — PASS.** One milestone-sized, sim-only story: belt complete from day one,
   five live stub tools with named M4/M5/M7 landing points, Feral consumption of the
   over-feed flag deferred to M5-001, passive growth/boundary resolution deferred to
   M3-001, HUD view explicitly out. No `Bloomfall.Game` changes required. Size is
   appropriate for M2 and the dependency chain is satisfied.

6. **Determinism — PASS.** No RNG is drawn anywhere in this story; band multiplier,
   cooldown math, and age proration are pure `+ − × ÷` table lookups with no
   transcendentals (ARCHITECTURE §1/§3.14). AC-12 pins same-seed byte-identical
   RunState. RunState stays fully serializable for mercy checkpoints/replays.

## Notes (non-blocking)

1. **C.1's second over-feed trigger is uncovered.** GDD C.1 (line 483) defines
   over-feeding as ">40 Compost in a single tending phase **or** fed 3 waves in a row
   without harvesting". The story AC and plan AC-11 scope only the >40 trigger. That is
   acceptable here (the 3-waves trigger needs wave tracking, i.e. M3-001/wave-director
   territory), but M5-001 must implement **both** triggers when it consumes the flag.
2. **R-6 reset seam ownership.** `Sim.ResetOverfeedCounter()` is the reset hook M3-001
   must wire to phase transitions, and M5-001 must decide whether combat-fed Compost
   counts toward the tending trigger. Both are recorded in the plan; carry them forward.
3. **R-1 cooldown values are tuning defaults** (sickle 10 … lantern 90, C.9-anchored),
   flagged for the §15 economy-spreadsheet balance pass. Data-driven, so retuning needs
   no code change — correct handling.
4. **Revision-hash drift:** the plan's own frontmatter lists `subject-revision:
   b0f5432 + 98810c17` while the dispatch record lists `b0f5432 + 98810c17 +
   465baf0c`. Dispatch values copied verbatim into the header above per contract; the
   extra hash presumably covers a post-plan story.md touch and does not change any
   evaluated content.
5. **AC-10's Thorn math is exact** against shipped data (verified above); no rounding
   ambiguity — 12 × 1.25 = 15 and 1/(1.0 × 1.25) = 0.8 s are clean.

## Verdict: APPROVED

Checklist items 1–5 all PASS (item 6 also PASS). The plan is complete, testable,
GDD/ARCHITECTURE-aligned with all ambiguities resolved by recorded decisions, and
correctly scoped for M2. Proceed to step 3 (TDD implementation plan).