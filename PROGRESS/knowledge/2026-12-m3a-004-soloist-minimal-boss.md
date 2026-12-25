# 2026-12 — M3a-004-soloist-minimal-boss: Wave-12 Soloist minimal boss

verified-on: 2026-12-25
systems: sim/boss, sim/entities, sim/combat, sim/core, sim/waves, sim/pathing, data/enemies

Story: M3a-004-soloist-minimal-boss (full lane, daytime, PR #21, merged 2026-12-25 as 7ddc864).

Learnings:

1. **Boss movement is archetype dispatch:** `MovementArchetypes.MovementFor` gained a
   `"boss"` case → `BossMovement` (axis beeline, the FlyingMovement axis math on the
   integer grid — ignores branch walls, never turns). New movement strings need BOTH
   the dispatch entry and a targeting eligibility addition (see 2).
2. **Targeting eligibility is a whitelist:** `Targeting.SelectTarget` only accepts
   `ground` or `flying && hitsAir`; a new movement string (`"boss"`) is untargetable
   until explicitly added — the kill path (and death payout) silently depends on it.
3. **Copy mechanic is draw-free:** thresholds are integer math on start HP —
   {300, 180, 60} standard, Enraged {120, 90, 60, 30} (every 10% ×4) — order-
   independent, fires once per threshold via `RewritesFired`. Highest-DPS organ scan
   is deterministic (statless ties break by scan order). No RNG stream touched →
   zero checkpoint-envelope churn (M3-003's 19-property pin holds).
4. **RunModifiers statics race:** SoloistTests and DreamTests both mutate the
   `RunModifiers` statics; parallel xunit classes raced (~1-in-4 flake on
   `DreamTests.RunModifiers_Defaults`). Fix: `[Collection("RunModifiersStatics")]`
   gating on both classes + try/finally resets (the plan's Risk-3 fallback). Any
   new test touching RunModifiers statics must join the collection.
5. **Corpse pile semantics:** `RecordCorpseDeath` records a `Members = 1` solo and
   merges only *adjacent* piles — a boss giant pile (`corpse_members: 3`) must be
   direct-seeded in the death sweep, not built from solos. Death payout
   (`DeathCompost > 0` → `Compost.Grant`) runs before `ResolveDrops`.
6. **EnemyStats is a positional record:** trailing optionals (`IsBoss`,
   `DeathCompost`, `CorpseMembers`) were added without breaking the 23 inline
   constructions, but any future field still churns every positional call — prefer
   trailing optionals and data pins (`EnemyStatsDataTests`).
7. **Committed QA probes shift suite counts:** `QaProbeM3a004` adds 6 tests to the
   raw Sim suite (308 vs the 302 step-5 record). QA "probes excluded" counts vs raw
   counts are a documented deviation pattern — record both in impl-report/test-report.
8. **Pipeline ops:** the step-7 `sdlc-reviewer` timed out twice at the harness level
   before doing any work; the third dispatch succeeded when instructed to checkpoint
   early (review → commit → push/PR → review.md). For steps that end in git/PR
   work, telling the worker to persist progress early makes timeouts recoverable.