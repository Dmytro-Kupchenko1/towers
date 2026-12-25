---
story-key: M3a-004-soloist-minimal-boss
step: 2
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/story.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/story-plan.md
subject-revision: af365c7 + bcabd9a6 + 5f0bb18b
evaluated-at: 2026-12-24 21:49
---

# Story Evaluation: M3a-004-soloist-minimal-boss

## Verdict: APPROVED

The plan is complete, testable, GDD/ARCHITECTURE-aligned, and implementable in
one task. All factual claims in the plan were re-verified against the repo
(see Findings below); the 8 open questions/risks are each resolved with a
pinned, defensible decision.

## Checklist results

1. **Completeness — PASS.** `story.md` carries story, context, draft ACs, and
   constraints; `story-plan.md` adds restatement, 10 refined ACs, explicit
   scope in/out, touchpoints with line references, dependency/constraint
   trace, 8 risks with pinned resolutions, and a test strategy. Nothing
   material is missing.
2. **Testability — PASS.** Every AC maps to a concrete mechanical test
   (threshold HP points, burst-crossing order-independence, start-fraction
   spawn, Thorn-12 DPS scan, nearest-organism projectile, escort dues
   0/300/540 + 8+8 counts, wallet +60 / pile Members ≥ 3, wave-12 all-clear →
   Victory, zero-RNG stream-position pin, same-seed hash, mid-fight
   checkpoint round-trip, sealed-map beeline). AC 2 (knockback immunity) is
   honestly scoped as a flag contract — verified: no `Combat/Statuses.cs` and
   no `KnockedBack` exist, so no behavior test is possible yet; the
   `IsBoss`-on-`Enemy` serializable pin is the right testable surrogate.
3. **GDD alignment — PASS.** Numbers trace cleanly: 300 HP / leak 25 /
   1.0 t/s (§10, data-pinned M3-002 — verified in `data/enemies.json`);
   60 Compost death payout (Appendix B boss block + CONSISTENCY_AUDIT line
   89); 3 standard / 4 Enraged rewrites (GDD dreams table line 457); A.9
   single-highest-DPS-organ-never-hybrid (§10, A.9); escort dues follow the
   M3-002-pinned wave table (verified: soloist vent_north due 0 + 2×8
   cinderlings vent_east dues 300/540 in `data/waves/heartwood.json`), with
   the Appendix-B "60%/20%" reading documented as design intent, not a
   contradiction. Seeds ×3 win payout deferred to M6-001 with stated reason
   (no Seeds wallet in `RunState` — verified absent); the story's own AC only
   requires the 60 Compost, so this is consistent, not a gap.
4. **Architecture alignment — PASS.** All touchpoints are in
   `Bloomfall.Sim` (net8.0, no Godot) plus `data/`; game numbers
   (`death_compost: 60`, `corpse_members: 3`, `boss: true`, `movement:
   "boss"`) live in `data/enemies.json` per AGENTS.md; `Boss/Soloist.cs`
   matches ARCHITECTURE §2 layout (verified: dir exists, empty except
   `.gitkeep`); `RunModifiers` consumed read-only per M3-005 knowledge
   (verified: hooks exist, `SoloistStartHpFraction` defaults 0,
   `SoloistRewriteCount` defaults 3, set only via `Sim.ChooseDream`).
   `MovementFor` verified to lack a `"boss"` entry (flying/burrower/default-
   ground only) and `BossMovement` verified to be a `NotSupportedException`
   stub — the plan's dispatch addition is real work, correctly scoped.
5. **Scope — PASS.** One coherent task: one movement archetype, one new
   `Soloist.cs`, two small `Sim.cs` hooks (threshold slot in `CombatStep`,
   payout in the Id-order death sweep), a spawn start-fraction hook, three
   loader keys, additive record fields, and one new test file. The M6-001
   remainder (echoes, C.6 Feral preference, persistent organ tracking, Seeds
   wallet, sample_rule consumption, KnockedBack status, mercy refight) is
   explicitly out. No hidden mega-feature.
6. **Determinism — PASS.** Copy/rewrite is pure arithmetic + table lookup
   with zero RNG draws and no new stream (avoids 7th-stream checkpoint
   envelope churn); Enraged math is integer (`floor(0.4 × 300) = 120`);
   boss state (`IsBoss`, `CopiedOrganId`, rewrite counter, fired set) lives
   on `Enemy`, riding `RunState.Enemies` wholesale — no new `RunState`
   property, no checkpoint property-list churn, mid-fight round-trip pinned.
   Matches §3.14 and the M3-003 knowledge constraint.

## Findings (repo verification)

- `data/enemies.json` soloist already carries `"boss": true` (unconsumed by
  the loader — verified `Run.cs` ~L106 builds `EnemyStats` without it); the
  plan's loader work consumes it. `movement` is currently `"ground"` → flips
  to `"boss"`; `death_compost`/`corpse_members` are new keys. Consistent.
- Wave-12 table verified verbatim: soloist vent_north due 0; cinderling
  squads vent_east start_due 300 and 540, count 8 each. AC 7 pins match.
- `MovementFor` (Sim.cs L92–97) has no `"boss"` case; `BossMovement`
  (MovementArchetypes.cs L72–75) throws `NotSupportedException`. AC 1 is
  accurate.
- No `DpsCalculator.cs`, no `Combat/Statuses.cs` (glob verified). The raw
  `dmg × rate` minimal DPS and the flag-contract knockback reading are the
  correct repo-grounded choices. `data/organs.json`: only Thorn has
  `dmg`/`rate` (12 × 1.0 = 12) — the all-zero-DPS tie-break-to-first-slotted-
  organ decision (Risk 3) is deterministic and never empty; accepted.
- `EnemyStats` is a positional record with trailing optionals from position
  4 (`Enemy.cs` L87–89) — additive `IsBoss`/`DeathCompost`/`CorpseMembers`
  trailing optionals keep inline test constructions source-compatible;
  `EnemyStatsDataTests` soloist pins (L84/L119, `new EnemyStats(300, 25,
  1.0f, "ground")`) churn as the plan predicts.
- Id-order death sweep + `RecordCorpseDeath` verified at Sim.cs L1336–1350 /
  L1409; pile-formation threshold is ≥ 3 members. Wave-12 Victory terminality
  verified (Sim.cs ~L1152: no wave+1 in table → Victory; wave 12 absent from
  `WaveSapRewards`).
- No Seeds in `RunState` (grep verified) — deferral pinned correctly.
- Provenance note: the step-1 worklog flagged that the dispatch-time
  `subject-revision` (`af365c7 + 5d9cc8e9` then) differs from a local
  recompute of `story.md` (`70c938fc`). This dispatch supersedes with
  `af365c7 + bcabd9a6 + 5f0bb18b`, copied verbatim per the supply rule;
  reconciliation is an orchestrator verification matter, not a plan blocker.

## Notes for implementer

1. **AC 8 pile mechanics — read carefully.** `RecordCorpseDeath` records a
   *solo* entry (`Members = 1`) and only merges piles within Chebyshev ≤ 1
   of the death tile. A soloist dying alone on an empty tile would yield
   `Members = 1`, failing the AC 8 test (`pile Members ≥ 3`). To satisfy the
   pinned criterion, seed the soloist's pile directly at `corpse_members`
   (3) from the data key — treat the soloist death as a 3-member giant pile
   (which is also immediately "formed" per the existing ≥ 3 rule, so no
   young-merge age ambiguity). The plan's parenthetical "forms/merges
   immediately via `RecordCorpseDeath`" is loose on this point; the AC test
   criterion is what governs.
2. The M2-001 45 s decay grant (+8 Compost / +4% Fertility, one-shot per
   pile) will also apply to the giant pile — existing machinery, no conflict
   with the immediate 60 Compost death payout; don't double-count or latch
   over it.
3. `EnemyStats` new fields must be **trailing** optionals (positional record);
   keep `EnemyStatsDataTests` churn edits in the same commit as the data flip.
4. Enraged threshold reading: {120, 90, 60, 30} with the 100% threshold =
   start fraction firing at spawn (symmetric with standard {300, 180, 60});
   GDD line 457 ("every 10% HP lost") is qualitative — the plan's reading is
   the defensible one and matches `SoloistRewriteCount = 4`. Document the
   reading in code (as Risk 7 requires for the fraction-0 default).
5. Test filters: use `FullyQualifiedName~SoloistTests` (substring over-match
   hazard, e.g. `~Rng` hits `CombatPath_DrawsNoRng`). Run the stale-assembly
   checklist (SyncData → build → editor reload) before any GUI verdict;
   headless smoke is required since data + sim change.
6. `SoloistStartHpFraction == 0` default reading (> 0 → fraction spawn,
   == 0 → full HP) must be documented in code so M6-001 doesn't re-litigate.

VERDICT: APPROVED — PROGRESS/stories/M3a-004-soloist-minimal-boss/story-evaluation.md