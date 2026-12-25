---
story-key: M3a-004-soloist-minimal-boss
step: 1
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/story.md
subject-revision: af365c7 + 5d9cc8e9
produced-at: 2026-12-24 21:34
---

# Story Plan: M3a-004-soloist-minimal-boss

## Restated story

The wave-12 Soloist must behave like the GDD Appendix B boss instead of a plain
stat-block: it spawns per the wave table with its two 8-Cinderling escort
squads, walks the lane ignoring branch walls entirely, is knockback-immune,
rewrites (copies) the player's single highest-DPS **organ** at 100/60/20% HP
(A.9 rule — one organ, never a full hybrid; Enraged variant: 4 rewrites every
10% from a 40% start), and pays 60 Compost on death into a giant corpse pile —
after which the existing wave-12 terminality path lands Victory. This pulls the
M6-001 core forward so a completed 12-wave run has a real climax.

## Acceptance criteria

1. **Spawn + boss movement.** `data/enemies.json` soloist entry switches
   `movement` from `"ground"` to `"boss"`; `Sim.MovementFor` dispatches
   `"boss"` to `BossMovement` (`src/Bloomfall.Sim/Pathing/MovementArchetypes.cs`,
   currently a `NotSupportedException` stub), implemented as the axis-rule beeline
   toward the Heartwood (larger |delta| first, X wins ties — same math as
   `FlyingMovement`) ignoring `Blocked` entirely. Test: soloist spawns at the
   wave-table due (due 0 → released on wave-active tick + 1); on a map with
   branch walls fully sealing its lane it still reaches the Heartwood tile
   (never frozen, never soft-locked).
2. **Knockback-immunity flag.** Soloist data entry carries `"boss": true`;
   loaded into `EnemyStats.IsBoss` (additive trailing optional in the record) and
   copied onto the spawned `Enemy.IsBoss` (serializable). Test: soloist
   `IsBoss == true`, every other MVP enemy `false`. Note: the `KnockedBack`
   status itself does not exist yet (ARCHITECTURE §3.5 lists it; no
   `Combat/Statuses.cs` in repo) — the flag is the contract a future knockback
   step must honor; no behavior test is possible until then.
3. **Copy thresholds (order-independent).** Standard Soloist
   (`EnragedSoloist == false`): thresholds at 100/60/20% of base max HP (300) →
   integer HP points {300, 180, 60}; each fires exactly once when
   `Hp <= thresholdHp` and not yet fired; the 100% threshold fires at spawn.
   Crossing is checked in `CombatStep` after projectile damage resolution,
   before the Id-order death sweep. Test: damage bursts that skip a threshold
   (e.g. 200→50 HP in one hit crosses 180 and 60) fire both crossed thresholds
   exactly once, in no particular order dependence.
4. **Highest-DPS organ copy (A.9).** On each threshold fire, the Soloist's
   `CopiedOrganId` (new serializable `Enemy` field) is set to the player's
   single highest-DPS organ — one organ, never a full hybrid. DPS = raw
   `dmg × rate` from `data/organs.json` for every organ slotted on every
   organism (`State.Organisms` scan); organs without `dmg`/`rate` stats score 0
   (today only Thorn is pinned: 12 × 1.0 = 12). Deterministic tie-break:
   first in scan order (organism list order, then slot order). No persistent
   `PlayerHighestDpsOrgan` tracking in this story (see Scope).
5. **Copy fires.** Each rewrite fires one projectile of the copied organ from
   the Soloist's tile through the existing projectile pool at the nearest
   organism (minimum Chebyshev distance, tie → first in list order); no
   organisms → the copy is recorded and the projectile fizzles on arrival
   (existing fizzle rule). Organ damage modeling (organisms have no HP, GDD C.1)
   is out of scope — the mechanical bite lands M6-001/M7. Test: a rewrite with
   a Mature Thorn organism present produces a projectile targeting that
   organism with Thorn's data dmg.
6. **Rewrite count from RunModifiers (no hardcoded dream branches).**
   `RunModifiers.SoloistRewriteCount` / `EnragedSoloist` /
   `SoloistStartHpFraction` drive the variant: standard → 3 rewrites at
   {1.0, 0.6, 0.2}; Enraged (Dream C: start fraction 0.4, count 4) → spawns at
   `floor(0.4 × 300) = 120` HP and rewrites every 10% of base max → thresholds
   {120, 90, 60, 30} HP points, 4 rewrites (100% threshold = start fraction).
   `SoloistStartHpFraction == 0` (default, no dream) → full 300 HP. Test both
   variants; threshold HP points are integer math (`fraction × maxHp`, truncated).
7. **Escort squads per wave table.** Wave 12 (`data/waves/heartwood.json`)
   spawns soloist (vent_north, due 0) + 2 × 8 Cinderlings (vent_east, dues 300
   and 540 relative to wave-active tick). Escorts behave as normal Cinderlings
   (ground, 3.0 t/s, 20 HP, leak 2) via the existing spawn/march machinery —
   no new code, test pins dues, counts, and stats. (GDD Appendix B says escorts
   "at 60%/20%" — the wave-table fixed dues are the M3-002 pinned shipped
   shape; the story AC follows the table.)
8. **Death payout → giant pile → 60 Compost.** Soloist death in the Id-order
   sweep grants 60 Compost (data-driven: `"death_compost": 60` on the soloist
   entry, loaded into `EnemyStats`) and records a giant corpse pile at the
   death tile (`"corpse_members": 3` — the existing pile-formation threshold,
   so the pile forms/merges immediately via `RecordCorpseDeath`). Normal
   soloist drop rules apply unchanged (no primary/secondary sample → no sample;
   `sample_rule` consumption is M6-001). Test: wallet +60, pile Members ≥ 3.
9. **Victory path.** Killing the Soloist and all escorts exhausts the wave-12
   queues → the existing table-driven terminality (Sim.cs step 5b, wave 12 absent
   from `WaveSapRewards`) lands `RunPhase.Victory`. Test: full wave-12 kill →
   Victory, no sap-reward side effect.
10. **Determinism — draw-free copy, serializable boss state.** Copy/rewrite is
    pure arithmetic + table lookup: **zero RNG draws**, and no new
    `soloist-copy` stream is added (a 7th stream would churn the checkpoint
    envelope for no benefit — see Risks). Tests: all RNG stream positions
    (main + the five named streams) unchanged across a full soloist fight;
    same seed → identical state hash. New boss state (`IsBoss`, `CopiedOrganId`,
    rewrite counter, fired-threshold set) lives on `Enemy` — serializable, rides
    in `RunState.Enemies` wholesale, **no new RunState property, no checkpoint
    property-list churn**; a mid-fight checkpoint capture/restore round-trips
    boss state bit-identically (M3-003 contract).

## Scope

**In:**
- `src/Bloomfall.Sim/Boss/Soloist.cs` (new — the empty dir exists): threshold
  evaluation, highest-DPS scan, rewrite bookkeeping, death payout helper.
- `BossMovement` implementation + `Sim.MovementFor` dispatch entry (`"boss"`).
- Spawn hook: Enraged start-HP-fraction application from `RunModifiers`.
- Threshold check slot in `CombatStep` (after projectile damage, before death
  sweep) + death-payout hook in the Id-order death sweep.
- `data/enemies.json` soloist entry: `movement: "boss"`, `boss: true`,
  `death_compost: 60`, `corpse_members: 3`; loader keys in `Run.cs`;
  `EnemyStats` additive trailing optionals (`IsBoss`, `DeathCompost`,
  `CorpseMembers`); `Enemy` serializable boss fields.
- Tests: new `SoloistTests.cs`; churned pins in `EnemyStatsDataTests.cs`
  (soloist `EnemyStats` equality pins, lines ~84/119).

**Out (M6-001 and beyond):**
- Wave-10 echoes (weak copies), Feral-archetype organ preference (C.6),
  persistent `PlayerHighestDpsOrgan` / `FeralArchetypeOrgan` RunState tracking.
- Death organ drops (`sample_rule: "any two table organs the player is missing"`).
- Seeds payout (`SoloistSeedPayout` 3/5 — no Seeds wallet exists in `RunState`;
  adding one is M6-001 scope).
- Enraged dream-B *wiring* beyond consuming the existing M3-005 hooks (hooks
  already land via `Sim.ChooseDream`).
- Boss sprite/visuals (M3a-005), gray-organ-on-body copy visual (M6/M7 juice),
  `KnockedBack` status implementation, first-loss mercy refight (M6).

## Touchpoints

- `src/Bloomfall.Sim/Boss/Soloist.cs` — new: copy/threshold/payout logic.
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `BossMovement` stub → real.
- `src/Bloomfall.Sim/Core/Sim.cs` — movement dispatch (~line 92), spawn block
  (~line 985, start-fraction hook), `CombatStep` threshold slot + death sweep
  payout (~lines 1317–1350).
- `src/Bloomfall.Sim/Entities/Enemy.cs` — `Enemy` boss fields; `EnemyStats`
  additive optionals.
- `src/Bloomfall.Sim/Run.cs` — enemies.json loader keys (~line 106).
- `data/enemies.json` — soloist entry keys (numbers stay in data per AGENTS.md).
- `tests/Bloomfall.Sim.Tests/SoloistTests.cs` — new; `EnemyStatsDataTests.cs`,
  `CheckpointTests.cs`, `DeterminismTests.cs` regression/churn.
- No `src/Bloomfall.Game/` code expected (view has no movement-string dispatch —
  verified); Godot smoke gate still runs (sim + data change).

## Dependencies & constraints

- `depends-on`: M3-002-wave-director-twelve-waves (done ✓),
  M3-004-enemy-roster-behaviors (done ✓) — both satisfied.
- GDD Appendix B (boss block, lines 441–447) + §10 soloist row (line 218) +
  A.9 (line 403) are the spec; numbers: 300 HP / leak 25 / 1.0 t/s (data-pinned
  M3-002), 60 Compost death payout (Appendix B line 447 + CONSISTENCY_AUDIT
  line 89), 3 rewrites standard / 4 Enraged (GDD line 457).
- ARCHITECTURE §3.11 (Soloist contract), §3.3 (movement archetypes; Boss ignores
  branches), §3.14 (determinism: `+ − × ÷ sqrt` + table lookups only, named
  streams, no unseeded RNG), §2 layout (`Boss/Soloist.cs`).
- M3-005 knowledge #1: systems READ `RunModifiers`, no hardcoded dream branches.
- M3-003 knowledge: new state must stay serializable; checkpoint property-list
  pin (`Capture_ProducesVersionedEnvelope`) is the churn point — avoid adding
  RunState properties/RNG streams here.
- Hard boundaries: no Godot API in `Bloomfall.Sim`; game numbers live in `data/`.

## Risks & open questions

1. **Boss movement semantics** — recommended: pure axis-rule beeline (same math
   as `FlyingMovement`, ignores the grid entirely), matching ARCHITECTURE §3.3's
   "ignores branches entirely" and making soft-lock impossible. Alternative:
   flow-gradient stepping that walks through Blocked tiles ("walks the lane"
   reading). Flag for step 2; both satisfy the AC, beeline is simpler.
2. **Copy "fires it" semantics** — recommended minimal: one pooled projectile at
   the nearest organism per rewrite, no mechanical bite (organisms have no HP,
   GDD C.1). Alternative: copy is pure state, firing deferred to M6-001. Flag
   for step 2.
3. **All-zero DPS case** — today only Thorn has `dmg`/`rate`; a player with only
   statless organs has every organ at DPS 0. Pinned decision: tie-break is scan
   order, so the copy falls to the first slotted organ (deterministic, never
   empty). If step 2 prefers "no copy when no projectile organ exists", revisit.
4. **`EnemyStats` record churn** — additive trailing optionals keep inline test
   constructions source-compatible (M3-004 pattern), but `EnemyStatsDataTests`
   soloist equality pins (movement `"ground"` → `"boss"`, new fields) churn —
   expected, same class of churn as M3-004 Cycle 1.
5. **Checkpoint** — new `Enemy` fields ride wholesale inside `RunState.Enemies`;
   no property-list or RNG-stream-count change expected. Verify
   `Capture_ProducesVersionedEnvelope` stays green; if it pins enemy field
   lists, that's the churn point.
6. **Seeds payout deferral** — GDD win = Seeds ×3, but no Seeds wallet exists in
   `RunState`; paying Seeds here means inventing a wallet. Pinned: 60 Compost
   only this story; Seeds (3/5 via `SoloistSeedPayout`) deferred to M6-001.
7. **SoloistStartHpFraction == 0 default** — the RunModifiers default is 0, not
   1.0; pinned reading: `> 0` → spawn at fraction × max HP (Enraged path),
   `== 0` → full HP (no dream). Documented in code so M6-001 doesn't re-litigate.
8. **Wave-table escort dues vs GDD "60%/20%"** — wave-table fixed dues (300/540)
   are the M3-002 pinned shipped shape; story AC follows the table. No doc
   change needed (Appendix B's percentage reading is the design intent, the
   table is the implementation).

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, pure sim, no Godot).
- **New `SoloistTests.cs`:** threshold firing at exact HP points {300,180,60} /
  Enraged {120,90,60,30}; order-independent burst crossing; spawn start-fraction
  (0 → 300 HP, 0.4 → 120 HP); highest-DPS scan (Thorn 12 wins; statless tie →
  scan order); copy projectile at nearest organism; rewrite counts 3 vs 4 from
  RunModifiers; escort dues (soloist tick 1, escorts 300/540, 8+8 Cinderlings
  with cinderling stats); 60 Compost payout + giant pile Members ≥ 3;
  wave-12 all-clear → Victory; zero-RNG pin (all stream positions unchanged
  across a soloist fight); same-seed identical hash; mid-fight checkpoint
  round-trip of boss state; BossMovement ignores Blocked on a sealed map.
- **Regression/churn:** `EnemyStatsDataTests.cs` (soloist pins updated),
  `CheckpointTests.cs`, `DeterminismTests.cs`, `WaveDataTests.cs`,
  `CombatTests.cs` (death-sweep slot untouched for non-boss enemies).
- **Commands:** `dotnet build BLOOMFALL.sln`; `dotnet test
  tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`;
  Godot headless smoke (data + sim change; no Game code expected).