---
story-key: M3-004-enemy-roster-behaviors
step: 3
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/story.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/story-plan.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/story-evaluation.md
subject-revision: cc40fb9 + d301fafc + 9e1f4784 + 9f0f80ba
produced-at: 2026-12-23 19:54
---

# Implementation Plan: M3-004-enemy-roster-behaviors

## Pinned decisions (open questions resolved)

1. **Husk armor = 3** — tuning pin, not GDD canon (§10 says only "90 (armored)").
   Pinned in `data/enemies.json` with a `$comment_m3_004_tuning` note, exactly
   like the M2-003/M3-002 speed pins. Target arithmetic: Thorn's 12 DMG (×1.25
   fertility band = 15) deals `max(0, 15 − 3) = 12`; the AC's "12 → 9" refers
   to the raw flat 12 vs armor 3. `Enemy.Armor` default 0 → armor-0 identity.
2. **Thief carry semantics (C9 adopted as-is):** steal → first slotted organ
   (slot order, Mature = `GrowthStage >= 2`) removed from the organism and
   carried by the thief (`Enemy.CarriedSample`); kill → carried sample
   guaranteed onto the rack (cap/overflow rules apply) **and** the normal
   type drop rules still apply (first kill → primary; repeat → 25% secondary);
   leak → carried sample lost, organ not returned.
3. **Burrower "first organism line":** latch `Enemy.PassedFirstLine = true` on
   the first tile entry into a tile occupied by an organism (`RunState.Organisms`
   list-scan — organisms don't touch `MapGrid.Blocked` today); before latching,
   the burrower tunnels ignoring Blocked entirely (beeline axis rule); after
   latching, normal ground flow-field movement.
4. **Checkpoint churn is a property-list pin, not a hash pin:** grep-verified —
   no literal 64-hex hash anywhere in `tests/`; hashes are computed dynamically
   via `RunCheckpoint.Hash` and only the format is pinned (`^[0-9a-f]{64}$`).
   The real pin is `CheckpointTests.Capture_ProducesVersionedEnvelope`'s
   "all 17 properties" list → becomes 19 (`Samples`, `FirstKilledTypes`).
   Schema stays v1 (envelope serializes RunState wholesale; drops stream
   already captured since M3-003).
5. **`hits_air` = additive bool** on hum in `data/organs.json` (Risk 5 resolved
   per evaluator note: prefer over parsing the kind string). `OrganDef` gains a
   trailing optional `bool HitsAir = false`; `Targeting.SelectTarget` gains a
   trailing optional `bool hitsAir = false` (source-compatible, same pattern as
   `EnemyStats` optionals). Burrower targeting stays M4 (excluded).
6. **Flying = straight-line axis rule on the integer grid** (Risk 6): larger
   |delta| first, X wins ties, ignores Blocked entirely; bezier curvature is
   view-level. Documented divergence from ARCHITECTURE §3.3's "bezier".
7. **Thief flee rule (pins the ambiguity):** while `Fleeing`, each tile step is
   the reverse flow-field step (neighbor with the highest finite
   `FlowField.Distance`; tie → `Vec2i.Orthogonals` order; no finite neighbor →
   beeline away from goal, axis rule with sign flipped). Fleeing ends when
   `Field.Distance(enemy.Tile) > Field.Distance(enemy.FleeFromTile)` (it gained
   ground), then normal march resumes — guarantees wave completion can never
   stall on an unkillable fleeing thief (it loops back to leak or die).
8. **Draw discipline:** exactly one `Rng.Chance(0.25)` draw (one `NextUInt64`)
   per repeat kill of a type; first-kill guarantee and carried-sample drops draw
   nothing. All drop draws from `Streams.Get("drops")` only — never the main
   Rng (wave director) nor the other four streams.

## Criterion → test map

| AC | Test(s) (file — test name) |
|----|----------------------------|
| 1. Roster data complete | `EnemyStatsDataTests` — `Run_LoadsAllSixMvpEnemies` (extends `Run_LoadsHuskCorruptorStats`/`Run_LoadsWave5To12EnemyStats`): hp/leak/speed/movement per GDD §10 (20/2, 90/6, 25/3, 40/4, 50/3, 30/2; 3.0/1.5/3.5/2.0/1.5/4.0 t/s), husk `armor` = 3, corruptor `soil_poison`, spore_thief `steals_slotted_organ`, primary/secondary samples per §6.1; `sample_drops` block (0.25 / cap 6 / overflow 5 / run_start_rack thorn+lure); fail-fast pin for malformed `armor`. |
| 2. Husk armor | `CombatTests` — `DamagePipeline_ArmorReducesFlat`: armor 3 vs dmg 12 → `max(0, 12−3)` = 9; armor-0 identity (20 → 8 after two 12s); overkill clamp (`Hp >= 0`). |
| 3. Ash Moth flying | `EnemyBehaviorTests` — `Flying_BeelinesStraightAcrossBlockedTiles`: golden map, sealed corridor (EnemyMarchTests seal pattern, columns 11–13 rows 0–7); flying enemy [12,0] reaches Heartwood [12,8] in exactly 8 tile transitions (Manhattan-exact), crosses blocked tiles; axis-rule tie pin (X wins ties). |
| 4. Burrower tunnel+surface | `EnemyBehaviorTests` — `Burrower_TunnelsPastWall_LatchesFirstOrganismLine_Surfaces`: organism on a Root Node in the walled lane; burrower tunnels through the wall ignoring Blocked, latches `PassedFirstLine` on the organism tile, then takes a flow-field gradient step (not beeline). |
| 5. Spore thief steal/flee | `EnemyBehaviorTests` — `Thief_StealsFirstSlottedOrganFromMatureOnly` (Juvenile/Sprout untouched; slot-order pick; slot removed), `Thief_FleesAwayFromHeartwood` (first flee step strictly increases flow-field distance; flee ends after gaining ground, march resumes), `Thief_CarryState_Serializes` (RunState JSON round-trip). Kill/leak drop outcomes: `DropTests` (AC 6 row). |
| 6. Drop system + rack | `DropTests` — `FirstKill_GuaranteesPrimary_NoDraw`, `RepeatKill_DrawsFromDropsStream_ExactDrawCount` (fixed seed; N repeat kills → exactly N draws; stream state advances; outcomes match seed-computed expectation), `RackCap_Six_OverflowToFiveCompost`, `ThiefCarry_KillDropsSample_Guaranteed`, `ThiefLeak_LosesSample`, `DropsStream_Only_Draws` (main Rng + other four streams' states unchanged across a kill sequence), plus one integration test via a real Thorn kill (death sweep, Id order). |
| 7. Anti-air targeting | `CombatTests` — `Targeting_AirEligibility_DataDriven` (unit: `SelectTarget(..., hitsAir: true)` selects the flying enemy, `hitsAir: false` ignores it, burrower ignored — M4), `HumKillsAshMoth_Integration` (inline OrganDef with combat keys + `hits_air: true` planted on a Bulb kills a flying ash_moth); `Targeting_IgnoresFlyingEnemy` stays green (Thorn is ground-only). |
| 8. Suite green + pins | `CheckpointTests` — `Capture_ProducesVersionedEnvelope` (19 properties incl. `Samples`, `FirstKilledTypes`), `Restore_MutatesEveryField_RestoresEveryField` extended, new `Samples_FirstKilledTypes_CarryState_SurviveSnapshotRestore`; `DeterminismTests` — new `Determinism_DropSequenceIdenticalSameSeed` (dual runs, wave with kills → identical rack + identical drops stream position); `CombatTests.CombatPath_DrawsNoRng` rewritten (see Cycle 8). Both suites green: `dotnet test tests/Bloomfall.Sim.Tests` + `dotnet test tests/Bloomfall.Game.Tests`. |

## TDD cycles

Ordered; the suite is green after every cycle. Verification commands:
`dotnet build BLOOMFALL.sln`, `dotnet test tests/Bloomfall.Sim.Tests`
(single test: add `--filter <ExactClassName>` — never a substring).

### Cycle 1: Roster data + stats plumbing (AC 1, AC 6 config)

- [ ] **Failing test:** `tests/Bloomfall.Sim.Tests/EnemyStatsDataTests.cs` —
  extend/add `Run_LoadsAllSixMvpEnemies`: all 6 MVP enemies load with the §10
  pins and behavior keys; husk `Armor == 3`; corruptor `SoilPoison`, spore_thief
  `StealsSlottedOrgan`; every enemy's `PrimarySample`/`SecondarySample` per §6.1
  (cinderling thorn/lash, husk spit/rootlock, ash_moth hum/lure, burrower
  rootlock/eye, corruptor spit/leech, spore_thief lure/beacon); `sample_drops`
  block wired (chance 0.25, cap 6, overflow 5, start rack thorn+lure on
  `RunState.Samples`); soloist still loads as a plain stat-block. Plus a
  fail-fast pin: malformed `armor` (string) → `MapLoadException`
  `enemy_armor_invalid` (same contract as existing loader rules).
- **Minimal implementation:**
  - `data/enemies.json`: husk gains `"armor": 3` + a `$comment_m3_004_tuning`
    provenance line (same pattern as the M2-003/M3-002 speed pins).
  - `src/Bloomfall.Sim/Entities/Enemy.cs`: `EnemyStats` record gains trailing
    optionals `int Armor = 0, bool StealsSlottedOrgan = false,
    string PrimarySample = "", string SecondarySample = ""` (established
    additive pattern — inline constructions like `new EnemyStats(Hp: 20, ...)`
    stay source-compatible).
  - `src/Bloomfall.Sim/Run.cs`: loader reads the four new keys (optional,
    fail-fast on present-but-malformed, armor via a new `ReadOptionalInt`-style
    rule); `sample_drops` block required (fail-fast like the rest of the
    loader) → wires a new `Sim.SampleDropRules` record
    (`RepeatKillSecondaryChance`, `RackCap`, `OverflowCompost`) and seeds
    `sim.State.Samples.Items` from `run_start_rack`.
  - `src/Bloomfall.Sim/Core/RunState.cs`: add serializable
    `public SampleRack Samples { get; set; } = new();` and
    `public List<string> FirstKilledTypes { get; set; } = new();`.
  - New `src/Bloomfall.Sim/Economy/SampleRack.cs`:
    `public sealed class SampleRack { public List<string> Items { get; set; } = new(); }`
    (plain serializable state, mirrors `CompostWallet` shape).
  - `src/Bloomfall.Sim/Core/Sim.cs`: `public SampleDropRules SampleDropRules`
    property (default: chance 0 → repeat kills never draw; mirrors the
    `CorpsePile.Empty` empty-default convention).
- **Data changes:** `data/enemies.json` (husk armor + tuning comment).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyStatsDataTests`
  red → green; then full `dotnet test tests/Bloomfall.Sim.Tests` green
  (additive record params + new RunState props with defaults churn nothing else).

### Cycle 2: Husk armor math (AC 2)

- [ ] **Failing test:** `tests/Bloomfall.Sim.Tests/CombatTests.cs` —
  `DamagePipeline_ArmorReducesFlat`: `DamagePipeline.Apply(12, enemy)` with
  `Armor = 3` → Hp drops by 9 (`max(0, dmg − armor)`); armor-0 identity
  (existing `DamagePipeline_AppliesExactlyTwelveDamage`/`_HpClampsAtZero` stay
  green untouched — `MakeEnemy` defaults armor 0); clamp at 0 when armor ≥ dmg.
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Entities/Enemy.cs`: `public int Armor { get; set; }`
    (default 0, serializable).
  - `src/Bloomfall.Sim/Core/Sim.cs` spawn block: `Armor = stats.Armor` on the
    spawned `Enemy` (alongside `Movement = stats.Movement`).
  - `src/Bloomfall.Sim/Combat/DamagePipeline.cs`: `Apply` becomes
    `enemy.Hp = Math.Max(0, enemy.Hp - Math.Max(0, dmg - enemy.Armor));` and the
    `TODO M3b — Husk armor` marker is removed.
  - `CombatTests.DamagePipeline_StubHooksAreNoOps`: assertion set stays green
    (its enemy has armor 0); update the comment so it no longer lists armor as
    a live stub (DoT/crit/Leech remain).
- **Data changes:** none (Cycle 1 pinned armor 3).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter CombatTests`
  red → green; full suite green.

### Cycle 3: Flying archetype + dispatch (AC 3)

- [ ] **Failing test:** new `tests/Bloomfall.Sim.Tests/EnemyBehaviorTests.cs` —
  `Flying_BeelinesStraightAcrossBlockedTiles`: golden map (13×9, Heartwood
  [12,8], vent_north [12,0]); seal the corridor like `EnemyMarchTests`'s sealed-
  lane fixture (columns 11–13, rows 0–7); a flying enemy marched tick-by-tick
  crosses every sealed row and lands on Heartwood in exactly 8 tile transitions
  (Manhattan-exact for [12,0]→[12,8]); unit pin: axis rule — from a tile with
  |dx| == |dy| the X step wins ties; delta-zero guard returns the current tile.
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs`: `FlyingMovement.NextTile`
    — delta = goal − enemy.Tile; `delta == Vec2i.Zero` → return enemy.Tile;
    `|dx| >= |dy|` → X step (sign of dx), else Y step. Ignores `Blocked`
    entirely; integer math only. `BossMovement` stub stays (M6-001).
  - `src/Bloomfall.Sim/Core/Sim.cs` movement step: replace the hardcoded
    `var movement = new GroundMovement();` (line ~797) with per-enemy archetype
    selection from `stats.Movement` ("ground" → GroundMovement, "flying" →
    FlyingMovement, "burrower" → BurrowerMovement, else GroundMovement; cached
    static instances, no per-tick allocation). Soloist data is `movement:
    "ground"` → unchanged behavior until M6.
- **Data changes:** none (ash_moth `movement: "flying"` already pinned by M3-002).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyBehaviorTests`
  red → green; full suite green (dispatch change is behavior-identical for
  ground-only wave 1–4 runs).

### Cycle 4: Burrower tunnel + surface (AC 4)

- [ ] **Failing test:** `EnemyBehaviorTests` —
  `Burrower_TunnelsPastWall_LatchesFirstOrganismLine_Surfaces`: plant an
  organism on a Root Node inside the sealed lane; a burrower (movement
  "burrower") tunnels through the wall ignoring Blocked while
  `PassedFirstLine == false`; on entering the organism tile the latch flips;
  the next step is a flow-field gradient step (distance decreases toward
  Heartwood), not a blind beeline. Second pin: a burrower that never touches an
  organism tile keeps tunneling (beelines) until it leaks.
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Entities/Enemy.cs`: `public bool PassedFirstLine { get; set; }`
    (serializable).
  - `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs`: `BurrowerMovement.NextTile`
    — `!enemy.PassedFirstLine` → beeline axis rule toward goal ignoring Blocked
    (same math as FlyingMovement); else `field.NextStep(enemy.Tile, goal)`.
  - `src/Bloomfall.Sim/Core/Sim.cs` movement step, after the tile transition
    (same hook shape as the corruptor poison check): if
    `stats.Movement == "burrower" && !enemy.PassedFirstLine` and an organism
    occupies `enemy.Tile` (list-scan `State.Organisms`) → `PassedFirstLine = true`.
- **Data changes:** none (burrower `movement: "burrower"` already pinned).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyBehaviorTests`
  red → green; full suite green.

### Cycle 5: Spore Thief steal / carry / flee (AC 5)

- [ ] **Failing test:** `EnemyBehaviorTests` —
  `Thief_StealsFirstSlottedOrganFromMatureOnly`: thief entering a tile with a
  Mature organism (`GrowthStage >= 2`) with slotted organs removes the FIRST
  slot-order organ, sets `CarriedSample` to it, `Fleeing = true`; Juvenile/Sprout
  organisms untouched; empty-slot organisms untouched.
  `Thief_FleesAwayFromHeartwood`: the first flee step strictly increases
  `Field.Distance`; after distance exceeds the steal tile's distance, `Fleeing`
  clears and normal march resumes; reverse-step tie → Orthogonals order; no
  finite neighbor → beeline away (axis rule, sign flipped).
  `Thief_CarryState_Serializes`: `CarriedSample`/`Fleeing`/`FleeFromTile`
  survive `JsonSerializer` round-trip of `RunState`.
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Entities/Enemy.cs`: serializable
    `public string? CarriedSample { get; set; }`, `public bool Fleeing { get; set; }`,
    `public Vec2i FleeFromTile { get; set; }`.
  - `src/Bloomfall.Sim/Core/Sim.cs` movement step (post-transition hooks, after
    the burrower latch): if `stats.StealsSlottedOrgan && !enemy.Fleeing &&
    enemy.CarriedSample is null` → find organism at `enemy.Tile` with
    `GrowthStage >= 2 && OrganSlots.Length > 0` → steal slot 0 (rebuild
    `OrganSlots` without it), `CarriedSample = slot0`, `Fleeing = true`,
    `FleeFromTile = enemy.Tile`. If `enemy.Fleeing` → the tile step uses the
    reverse-flow-field rule (pinned decision 7, implemented as a private
    `FleeStep` on Sim) instead of the archetype; clear `Fleeing` when
    `Field.Distance(enemy.Tile) > Field.Distance(enemy.FleeFromTile)`.
- **Data changes:** none (`steals_slotted_organ` already pinned).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyBehaviorTests`
  red → green; full suite green.

### Cycle 6: Drop system + sample rack (AC 6, AC 5 kill/leak outcomes)

- [ ] **Failing test:** new `tests/Bloomfall.Sim.Tests/DropTests.cs`:
  - `FirstKill_GuaranteesPrimary_NoDraw`: first kill of a type → primary sample
    added, `FirstKilledTypes` updated, drops stream state UNCHANGED (zero draws).
  - `RepeatKill_DrawsFromDropsStream_ExactDrawCount`: fixed seed, N repeat kills
    → exactly N `NextUInt64` draws (stream state advances by exactly N draws'
    worth; pin via `GetState` before/after against a reference Rng advanced N
    times); rack outcomes match the seed-computed expectation.
  - `RackCap_Six_OverflowToFiveCompost`: 7th sample → rack stays at 6,
    `Compost.Amount += 5`.
  - `ThiefCarry_KillDropsSample_Guaranteed`: carried sample lands on the rack on
    kill (subject to cap), in addition to the type rules (C9 + §6 both apply).
  - `ThiefLeak_LosesSample`: leak path (enemy removed at Heartwood) → carried
    sample never reaches the rack.
  - `DropsStream_Only_Draws`: across a multi-kill sequence, the main Rng and the
    other four streams' states are unchanged; only `drops` advances.
  - Integration: a real Thorn kill (isolated combat run) resolves drops through
    the Id-order death sweep.
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Core/Sim.cs`:
    - `public void ResolveDrops(Enemy enemy)` (public so DropTests drives it
      directly): (1) `CarriedSample is not null` → `AddSample(CarriedSample)`;
      (2) `!State.FirstKilledTypes.Contains(enemy.TypeId)` → add TypeId +
      `AddSample(stats.PrimarySample)` (skip when stats missing or primary
      empty — unknown type, mirrors the spawn-block skip); (3) else
      `SampleDropRules.RepeatKillSecondaryChance > 0 &&
      Streams.Get("drops").Chance(chance)` → `AddSample(stats.SecondarySample)`.
    - `private void AddSample(string organId)`: `Samples.Items.Count <
      SampleDropRules.RackCap` → add; else `State.Compost.Grant(SampleDropRules.OverflowCompost)`.
    - Death sweep (CombatStep slot (d), Id order preserved): call
      `ResolveDrops(enemy)` per dead enemy right after `RecordCorpseDeath` —
      no tick-order change (spawn → move → combat → leak → defeat → trickle).
- **Data changes:** none (`sample_drops` block already carries 0.25 / 6 / 5 /
  thorn+lure; Cycle 1 wired it).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter DropTests` red →
  green; full suite green.

### Cycle 7: Anti-air targeting (AC 7)

- [ ] **Failing test:** `tests/Bloomfall.Sim.Tests/CombatTests.cs` —
  `Targeting_AirEligibility_DataDriven`: `SelectTarget(..., hitsAir: true)`
  returns the flying enemy within range; `hitsAir: false` returns null for a
  flying-only field; burrower stays ineligible (M4); `Targeting_IgnoresFlyingEnemy`
  (Thorn, ground-only) stays green unchanged.
  `HumKillsAshMoth_Integration`: inline organ catalog (real thorn + a hum def
  carrying `dmg 12, rate 1.0, rng 4, projectile_speed 10, hits_air true` —
  golden hum stays stat-less until M4 firing mechanics) planted on a Bulb kills
  a marching ash_moth; a ground-only organ never fires at it.
- **Minimal implementation:**
  - `data/organs.json`: hum gains `"hits_air": true` (additive bool; kind string
    untouched).
  - `src/Bloomfall.Sim/Entities/OrganCatalog.cs`: `OrganDef` gains trailing
    optional `bool HitsAir = false`; loader reads optional `hits_air` (new
    `ReadOptionalBool` helper, fail-fast on present-but-non-bool, rule id
    `organ_hits_air_invalid`).
  - `src/Bloomfall.Sim/Combat/Targeting.cs`: trailing optional
    `bool hitsAir = false` param; eligibility becomes
    `enemy.Movement == "ground" || (enemy.Movement == "flying" && hitsAir)`
    (burrower excluded — M4 TODO marker updated).
  - `src/Bloomfall.Sim/Core/Sim.cs` CombatStep fire site: pass `organ.HitsAir`
    to `SelectTarget`.
- **Data changes:** `data/organs.json` (hum `hits_air`).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter CombatTests` red →
  green; full suite green.

### Cycle 8: Checkpoint + determinism pins (AC 8)

- [ ] **Failing test:** `tests/Bloomfall.Sim.Tests/CheckpointTests.cs` —
  `Capture_ProducesVersionedEnvelope`: property list 17 → 19 (add `Samples`,
  `FirstKilledTypes`); `Restore_MutatesEveryField_RestoresEveryField`: mutate +
  restore the two new RunState fields; new
  `Samples_FirstKilledTypes_CarryState_SurviveSnapshotRestore`: mid-combat run
  with rack items, first-kills recorded, and a carrying thief → capture →
  restore → identical rack/first-kill set/carry state AND identical drops-stream
  position. `tests/Bloomfall.Sim.Tests/DeterminismTests.cs` — new
  `Determinism_DropSequenceIdenticalSameSeed`: dual runs (same seed, kills
  happen) → byte-identical RunState incl. rack + identical drops stream state.
  `CombatTests.CombatPath_DrawsNoRng` rewrite: the current wave-1 form breaks
  (6 cinderlings → repeat-kill drops draws are seed-dependent → racks diverge
  across seeds 1234/9999). New form: isolated run (no script, no trickle —
  `MakeIsolatedCombatRun` shape, parameterized seed) with a SINGLE cinderling
  killed exactly once → first-kill guarantee draws nothing → RunState
  byte-identical across seeds; plus pin `sim.Rng.GetState()` identical across
  seeds (combat still draws no main RNG) and the drops stream state unchanged
  (zero draws on a first kill).
- **Minimal implementation:** no production code expected — RunState serializes
  wholesale into the v1 envelope and the drops stream position is already
  captured/restored (M3-003); schema stays v1. Fix any pin the new fields churn
  (the 17→19 list above is the known one). If `Restore_MutatesEveryField`
  mutates by reflection over properties, verify the two new fields are covered.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests` green AND
  `dotnet test tests/Bloomfall.Game.Tests` green (AC 8; Game.Tests expected
  unaffected — no view-layer change is required: the grid view draws enemies
  from `Enemy.Tile`, which flying/burrower populate like any enemy; confirm via
  the Game suite, and re-check the headless smoke in step 6b).

## Branch

`sdlc/M3-004-enemy-roster-behaviors` (one commit per cycle or per AC group;
conventional commits; the whole story lands in one PR).

## Out of scope for this task

- Siege Bellow knockback roar — post-MVP (CONSISTENCY_AUDIT M9); data row stays.
- Soloist boss behavior — M6-001; `BossMovement` stub stays; soloist data stays
  a plain stat-block (`movement: "ground"` → GroundMovement dispatch, no crash
  when wave 12 spawns it).
- Spit DoT ×3, Eye crit, Leech Sap conversion (DamagePipeline stubs — M4/M2).
- Burrower-specific targeting (Eye/Rootlock) — M4.
- Hum firing mechanics beyond air eligibility (golden hum gets no dmg/rate/rng/
  projectile_speed; the integration test uses an inline def).
- Dream framework (M3-005), bench/codex UI (M4-002/003), view-layer bezier
  curvature (view-level concern).

## Risks / fallbacks

1. **`CombatPath_DrawsNoRng` churn (Cycle 8):** wave-1 runs kill multiple
   cinderlings → repeat-kill drops draws diverge racks across seeds. Mitigation
   pinned above (single-kill isolated run + main-Rng + zero-draw pins). If the
   rewrite still churns, fall back to comparing RunState with `Samples.Items`
   normalized — but the single-kill form should make that unnecessary.
2. **Checkpoint property-list pin (Risk 4 resolved):** no literal hash pins
   exist (grep-verified); the 17→19 property list in
   `Capture_ProducesVersionedEnvelope` is the only structural pin. Update in
   Cycle 8, same PR; schema stays v1.
3. **Wave-completion stall from a fleeing thief:** pinned flee-end rule (flee
   ends once distance strictly exceeds the steal tile's distance; march
   resumes) guarantees the thief eventually leaks or dies — wave 8 can always
   complete. Fallback if QA shows stalls: extend the flee window
   (`> + K` tiles) — data-free, one-constant change.
4. **Thorn-vs-Husk timing pins:** `BulbThorn_KillsCinderlingWithin150Ticks`
   tracks enemy 1 only (armor 0 cinderling) — unaffected by husk armor. Any new
   husk timing test must use the armor-adjusted arithmetic (15 − 3 = 12/hit →
   90 HP needs 8 hits, not 6).
5. **`DamagePipeline_StubHooksAreNoOps`:** armor is no longer a no-op; the test's
   armor-0 enemy keeps its assertions green — only the comment needs updating.
   If it churns unexpectedly, check `MakeEnemy` defaults first.
6. **Test filters:** exact class names only (`--filter EnemyBehaviorTests`,
   `--filter DropTests`) — substring over-matches (`Rng` hits
   `CombatPath_DrawsNoRng`, per m3-003 knowledge).
7. **Stale-assembly checklist for step 6b GUI QA:** SyncData → `dotnet build` →
   restart/reload the Godot editor → run (standing item; `data/organs.json` and
   `data/enemies.json` changes require SyncData before any Godot run).