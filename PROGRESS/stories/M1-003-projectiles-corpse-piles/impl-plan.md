---
story-key: M1-003-projectiles-corpse-piles
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: 20f558c + de56ee49 + b24e4755 + 0e215db2
produced-at: 2026-12-21 16:18
---

# Implementation Plan: M1-003-projectiles-corpse-piles

Tests-first (TDD) plan for story M1-003 (Bulb+Thorn fires pooled projectiles,
DamagePipeline kills Cinderlings, deaths form/join corpse piles). Step-2 verdict
APPROVED with 6 pinned defaults — all are treated as fixed requirements here:

1. Thorn `rng` = **4** (tuning default, `$comment`-flagged; GDD unpinned).
2. Projectile speed = **10 tiles/sec** (tuning default, flagged).
3. Distance metric = **Chebyshev** for both target range (`≤ rng`) and pile
   adjacency (`≤ 1`).
4. Cooldown convention = **charged**: `Organism` cooldown starts at a full period
   (1/RATE = 1.0 s = 60 ticks); first shot on the first eligible tick, then every
   60 ticks while a target is eligible.
5. Merge position = **the triggering death's tile** (sum of adjacent members).
6. Fizzle rule: projectile whose target is dead/gone on arrival → **no damage**,
   released to the pool.

## Criterion → test map

| AC | Summary | New tests (`tests/Bloomfall.Sim.Tests`) |
|----|---------|------------------------------------------|
| 1 | Additive thorn `rng`/`projectile_speed` data keys, fail-fast validation | `CombatTests.ThornJson_LoadsGoldenCombatKeys`, `CombatTests.OrganCombatKeys_Invalid_FailFast` (temp data root, M1-002 knowledge #1) |
| 2 | Targeting: ground-only, Chebyshev ≤ rng, nearest, tie → lowest Id, no target → no fire | `CombatTests.Targeting_FiresAtGroundEnemyInRange`, `CombatTests.Targeting_OutOfRange_NoFire`, `CombatTests.Targeting_NearestEnemyChosen`, `CombatTests.Targeting_TieBreaksLowestId`, `CombatTests.Targeting_IgnoresFlyingEnemy` (inline `Movement = "flying"` enemy) |
| 3 | Pooled straight projectile; travel at `projectile_speed`; hit → DMG; dead target → fizzle; pool reuse observable | `CombatTests.Projectile_PoolReuseObservable`, `CombatTests.Projectile_FizzlesOnDeadTarget`, `CombatTests.Projectile_HitsAndDamages` |
| 4 | DamagePipeline: 12 DMG/hit, HP clamps at 0, death removal, stub hooks are no-ops | `CombatTests.DamagePipeline_AppliesExactlyTwelveDamage`, `CombatTests.DamagePipeline_HpClampsAtZero`, `CombatTests.DamagePipeline_StubHooksAreNoOps` |
| 5 | DPS timing: Bulb+Thorn kills 20 HP Cinderling on second hit, ≤ 150 ticks from first shot | `CombatTests.BulbThorn_KillsCinderlingWithin150Ticks` (golden map, planted via `Sim.PlantOrganism`, M1-002 `MakeCombatRun` pattern) |
| 6 | CorpsePile: solo entry, merge (2+ adjacent deaths incl. new → one pile at trigger tile, age starts), later join (Members++, age unchanged), diagonal adjacency, 2-tile death doesn't join, same-tick deaths in Id order | `CorpsePileTests.SoloDeath_RecordsSingleMemberEntry`, `CorpsePileTests.ThirdDeath_MergesAdjacentEntries`, `CorpsePileTests.DiagonalDeath_Joins`, `CorpsePileTests.DeathTwoTilesAway_DoesNotJoin`, `CorpsePileTests.LaterDeath_JoinsFormedPile_AgeUnchanged`, `CorpsePileTests.SameTickDeaths_ResolveInIdOrder` |
| 7 | RunState serializability: `CorpsePiles`, `Projectiles`, organism cooldown round-trip | `CombatTests.RunState_RoundTripsCombatState`, `CombatTests.RestoredState_PoolEmpty_FreshAllocation` |
| 8 | Determinism: same seed + ticks → identical state; combat draws no RNG | `CombatTests.Determinism_IdenticalStateSameSeed`, `CombatTests.CombatPath_DrawsNoRng` |
| 9 | Regression: build + both suites green; `EnemyStats` inline constructions updated | existing suites re-run unchanged (PlantingTests, EconomyTests, EnemyMarchTests, SimTests, RunDataRootTests, ArchitectureTests) |

## Pinned implementation shapes (from story-plan Scope + step-2)

- **Sim.Step order** (extends M0-002): spawn → move → **combat** → leak → defeat → trickle.
  Combat = cooldown tick → fire → projectile travel/hit → deaths → pile update. Deaths
  resolve **before** leak (a killed enemy never leaks). No new phase gate; combat runs
  every tick on the golden map like movement/leak.
- **`OrganDef`** record gains `int? Rng, double? ProjectileSpeed` (additive positional
  params after `Rate`; existing M1-002 tests use `Dmg`/`Rate` and stay green).
- **`EnemyStats`** record gains a `string Movement` field; `Run.cs` reads
  `movement` from `data/enemies.json` (default `"ground"` when absent); spawn copies it
  onto `Enemy` (new `Movement` property). Inline constructions updated:
  `EnemyMarchTests.cs` lines 112 and 242 (`Movement: "ground"`), `Run.cs` line 57.
- **`Organism`** gains `public double Cooldown { get; set; }` (seconds; starts at full
  period when planted via `Sim.PlantOrganism` — set to 1.0/RATE per slotted organ at
  plant time, serialized).
- **`Projectile`** (serializable): `Id`, `TargetEnemyId`, `Dmg`, `Travelled` (tiles),
  plus origin tile for rendering-free position math; live in `RunState.Projectiles`.
  The **pool is Sim-side** (`Sim._projectilePool`), never serialized.
- **`CorpsePile`** (serializable): `Tile`, `Members`, `AgeSeconds`; list in
  `RunState.CorpsePiles`. Inert in M1-003 (decay/harvest = M2-001).
- **Chebyshev metric**: single additive helper `Vec2i.ChebyshevDistance(Vec2i a, Vec2i b)`
  in `src/Bloomfall.Sim/Core/Vec2i.cs` (static, `+ − × ÷ sqrt`-clean; reused by
  `Targeting` and corpse-pile adjacency so the metric is one place).
- **`Combat/Targeting.cs`**: static `SelectTarget(Vec2i fromTile, int range, IEnumerable<Enemy> enemies, Func<Enemy, EnemyStats> stats)` → nearest ground enemy within Chebyshev ≤ range; tie → lowest `Id`; no eligible → null. Ground check via `Enemy.Movement == "ground"` (stub comment: air/taunt/mark rules land M3b/M4, ARCHITECTURE §3.5).
- **`Combat/DamagePipeline.cs`**: static `Apply(int dmg, Enemy enemy)` → HP −= dmg, clamp at 0; stub no-op hooks with comments naming landing milestones: armor reduction (Husk), DoT coating (Spit/Acidgill ×3), crit vs Marked (Eye-family, additive capped +100% A.9), Leech→Sap (capped 8 Sap/wave per hybrid, A.9). No statuses in M1-003.
- **Golden-map timing arithmetic** (for the AC 5 test): Cinderling spawns at north vent
  [12,0], moves 3.0 tiles/s = exactly 20 ticks/tile (M0-002 pin). Organism planted at a
  Root Node (e.g. [12,7]): enemy enters Chebyshev-4 range at tile [12,3] ≈ tick 60 →
  first shot ≈ t0 (charged cooldown), period 60 ticks; projectile speed 10 tiles/s =
  1/6 tile/tick → travel ≤ 24 ticks. Kill on second hit (12 + 12 ≥ 20) ≈ t0 + 60 +
  travel(≤24) → ≤ 84 ticks after first shot; test asserts ≤ 150 (GDD "~2s" scale) and
  second-hit death.
- **Tests set `RunPhase.Combat` directly** (no phase transitions until M3-001; M1-001
  knowledge #2). New suites copy the `MakeCombatRun` / temp-data-root helper shapes from
  `PlantingTests.cs` (M1-002 knowledge #1).
- **No RNG anywhere in the combat path** (§3.14): tie-break by Id; if a future story adds
  stochastic targeting it must add a new named stream (M1-002 knowledge #5).

## TDD cycles (ordered; each ends green)

### Cycle 1 — Data: additive thorn combat keys (AC 1)

- **Failing tests** (`tests/Bloomfall.Sim.Tests/CombatTests.cs`, new file):
  - `ThornJson_LoadsGoldenCombatKeys` — golden `data/organs.json` loads; thorn has
    `Dmg = 12`, `Rate = 1.0`, `Rng = 4`, `ProjectileSpeed = 10.0`; all 9 organ ids still
    load; other organs' new fields are null (optional keys).
  - `OrganCombatKeys_Invalid_FailFast` — temp data root (copy golden files, mutate
    organs.json): `"rng": "four"` → `MapLoadException` (`organ_rng_invalid`);
    `"projectile_speed": "fast"` → `organ_projectile_speed_invalid` (M0-001 message
    contract, M1-002 pattern).
- **Minimal implementation**:
  - `data/organs.json`: add `"rng": 4, "projectile_speed": 10` to thorn; extend the
    `$comment` noting both are flagged M1-003 tuning defaults (GDD unpinned; M1-002
    knowledge #2 precedent). Top-level `organs` shape unchanged (ArchitectureTests green).
  - `src/Bloomfall.Sim/Entities/OrganCatalog.cs`: `OrganDef` gains `int? Rng,
    double? ProjectileSpeed`; load via existing `ReadOptionalInt`/`ReadOptionalDouble`
    with rules `organ_rng_invalid` / `organ_projectile_speed_invalid`.
- **Verify (red → green)**:
  - red: `dotnet test tests/Bloomfall.Sim.Tests --filter CombatTests`
  - green: `dotnet test tests/Bloomfall.Sim.Tests`

### Cycle 2 — Enemy movement field + Targeting (AC 2)

- **Failing tests** (`CombatTests.cs`):
  - `Targeting_FiresAtGroundEnemyInRange` — plant Bulb+Thorn on Root Node [12,7] via
    `Sim.PlantOrganism`; single ground cinderling within Chebyshev 4 → projectile fires
    (`RunState.Projectiles` non-empty) on the first eligible tick.
  - `Targeting_OutOfRange_NoFire` — enemy at Chebyshev 5+ → no fire, organism cooldown
    untouched (still full period).
  - `Targeting_NearestEnemyChosen` — two ground enemies in range (different tiles) →
    the nearer is targeted (projectile's `TargetEnemyId` matches).
  - `Targeting_TieBreaksLowestId` — two equidistant enemies → lower `Id` targeted.
  - `Targeting_IgnoresFlyingEnemy` — only enemy has `Movement = "flying"` (inline
    stats/direct Enemy construction) → no fire.
- **Minimal implementation**:
  - `src/Bloomfall.Sim/Entities/Enemy.cs`: `EnemyStats` record gains `string Movement`;
    `Enemy` gains `public string Movement { get; set; } = "ground";`.
  - `src/Bloomfall.Sim/Run.cs`: parse `movement` from `data/enemies.json` (default
    `"ground"`), pass to `EnemyStats`.
  - `src/Bloomfall.Sim/Core/Sim.cs`: spawn copies `stats.Movement` onto the `Enemy`.
  - `src/Bloomfall.Sim/Combat/Targeting.cs`: new — `SelectTarget` (ground-only,
    Chebyshev ≤ rng via `Vec2i.ChebyshevDistance`, nearest, tie → lowest Id).
  - Combat wiring in `Sim.Step` (between move and leak): per organism with a thorn
    slot — decrement cooldown by `TickClock.Dt`; when cooldown ≤ 0 and
    `Targeting.SelectTarget` finds a target → spawn projectile (Cycle 3 shape), reset
    cooldown to full period (1/RATE).
- **Existing-test touch**: `EnemyMarchTests.cs` lines 112/242 inline `new EnemyStats(...)`
  gain `Movement: "ground"` (expected AC-9 update, not a regression).
- **Verify**: red `dotnet test tests/Bloomfall.Sim.Tests --filter CombatTests`;
  green `dotnet test tests/Bloomfall.Sim.Tests` (incl. updated EnemyMarchTests).

### Cycle 3 — Pooled projectile travel + fizzle (AC 3)

- **Failing tests** (`CombatTests.cs`):
  - `Projectile_HitsAndDamages` — fired projectile travels at 10 tiles/s (1/6 tile/tick);
    on arrival (travelled ≥ current Chebyshev distance to target tile, re-evaluated each
    tick) target HP drops by exactly 12 and projectile leaves `RunState.Projectiles`.
  - `Projectile_PoolReuseObservable` — fire → resolve → active list returns to baseline
    (empty); fire again → the reused instance is pool-identical (same `Id`; no new
    allocation observable via id sequence).
  - `Projectile_FizzlesOnDeadTarget` — target killed in flight (direct HP set to 0 +
    removed, or second projectile kills first) → arriving projectile deals **no damage**
    and returns to pool (HP of any other enemy unchanged).
- **Minimal implementation**:
  - `src/Bloomfall.Sim/Entities/Projectile.cs`: new serializable record/class
    (`Id`, `TargetEnemyId`, `Dmg`, `Travelled`).
  - `src/Bloomfall.Sim/Core/Sim.cs`: Sim-side pool (`List<Projectile>` free list);
    fire takes from pool (allocate only when empty), adds to `RunState.Projectiles`;
    each combat tick advances `Travelled += speed × Dt`; on arrival resolve (hit via
    Cycle 4 pipeline, or fizzle) and release back to pool.
- **Verify**: red `--filter CombatTests`; green full `tests/Bloomfall.Sim.Tests`.

### Cycle 4 — DamagePipeline + DPS timing (AC 4, AC 5)

- **Failing tests** (`CombatTests.cs`):
  - `DamagePipeline_AppliesExactlyTwelveDamage` — thorn hit removes exactly 12 HP.
  - `DamagePipeline_HpClampsAtZero` — 20 HP enemy takes 12 → 8; next hit → 0, never −4.
  - `DamagePipeline_StubHooksAreNoOps` — armor/DoT/crit/Leech paths change nothing in
    M1-003 (no status fields, no Sap movement from combat).
  - `BulbThorn_KillsCinderlingWithin150Ticks` — golden-map run: plant Bulb+Thorn at
    [12,7]; wave-1 cinderling from vent [12,0]; record tick of first projectile launch;
    assert enemy dies on the **second hit** and death tick − first-shot tick ≤ **150**;
    assert HP never negative and wallet/fertility untouched.
- **Minimal implementation**:
  - `src/Bloomfall.Sim/Combat/DamagePipeline.cs`: new — `Apply(int dmg, Enemy)` (HP −=
    dmg, clamp 0) + commented stub hooks (Husk armor / Spit DoT ×3 / Eye crit +100% cap
    A.9 / Leech 8-Sap-per-wave cap A.9 — landing milestones named).
  - `Sim.cs` combat step: on projectile arrival with live target → `DamagePipeline.Apply`;
    HP ≤ 0 → remove from `RunState.Enemies`, record death (Cycle 5 hook), release
    projectile to pool.
- **Verify**: red `--filter CombatTests`; green full suite.

### Cycle 5 — CorpsePile formation/joining (AC 6)

- **Failing tests** (`tests/Bloomfall.Sim.Tests/CorpsePileTests.cs`, new file):
  - `SoloDeath_RecordsSingleMemberEntry` — one death → one entry, `Members = 1`,
    `AgeSeconds = 0`, tile = death tile; inert (no Compost/Fertility change).
  - `ThirdDeath_MergesAdjacentEntries` — two solo entries within Chebyshev 1, third death
    adjacent to both → **one** merged pile at the **triggering death's tile**,
    `Members = 3`, age timer starts (formation tick recorded).
  - `DiagonalDeath_Joins` — Chebyshev-1 diagonal counts as adjacency (pinned metric).
  - `DeathTwoTilesAway_DoesNotJoin` — Chebyshev 2 → separate entries.
  - `LaterDeath_JoinsFormedPile_AgeUnchanged` — death adjacent to a formed pile →
    `Members++`, age unchanged (never reset by joins).
  - `SameTickDeaths_ResolveInIdOrder` — two deaths on one tick → deterministic Id-order
    resolution (pinned merge/record order).
- **Minimal implementation**:
  - `src/Bloomfall.Sim/Entities/CorpsePile.cs`: new — `Tile`, `Members`, `AgeSeconds`.
  - `src/Bloomfall.Sim/Core/RunState.cs`: `public List<CorpsePile> CorpsePiles { get; set; } = new();`
  - `Sim.cs`: death hook — record/merge per pinned rule using
    `Vec2i.ChebyshevDistance ≤ 1` over adjacent entries (members-inclusive count ≥ 3
    triggers merge of all adjacent entries into one pile at the trigger tile); age tick
    for existing piles increments in combat step (`+ AgeSeconds += Dt` per tick — inert
    otherwise).
- **Verify**: red `--filter CorpsePileTests`; green full suite.

### Cycle 6 — RunState serialization (AC 7)

- **Failing tests** (`CombatTests.cs`):
  - `RunState_RoundTripsCombatState` — mid-combat snapshot (in-flight projectiles with
    travel state, corpse piles with members/age, organism with non-full cooldown):
    `System.Text.Json` serialize → deserialize → all fields preserved
    (mercy checkpoint/replay contract, M1-001/M1-002 pattern).
  - `RestoredState_PoolEmpty_FreshAllocation` — after restore the Sim-side pool is empty;
    the next fire allocates a fresh instance (pooled identity-reuse resumes normally).
- **Minimal implementation**:
  - `RunState.Projectiles` (`List<Projectile>`) + `Organism.Cooldown` serializability
    (plain get/set properties; verify no `[JsonIgnore]` leaks). Pool stays out of
    `RunState` by design (plan Risk 9).
- **Verify**: red `--filter CombatTests`; green full suite.

### Cycle 7 — Determinism (AC 8)

- **Failing tests** (`CombatTests.cs`):
  - `Determinism_IdenticalStateSameSeed` — two `Run`s (same seed, golden data), identical
    tick sequences through fire/hit/death/pile-merge → identical enemy list (Id/Hp/Tile/
    Progress), projectile list, and corpse piles (deep compare).
  - `CombatPath_DrawsNoRng` — combat state is byte-identical across runs even when the
    shared `Rng` seed differs (combat never consumes RNG; ties are Id-based). If this
    fails, the combat path drew from `_rng` — fix by construction, not by reseeding.
- **Minimal implementation**: none expected beyond Cycles 1–6 discipline; if a leak is
  found (e.g. unordered dictionary iteration in targeting), fix with ordinal
  ordering/Id sort. Rule code stays `+ − × ÷ sqrt` + table lookups (ArchitectureTests
  transcendentals scan must stay green — no `Math.Sin/Cos/Exp/...` in new files).
- **Verify**: red `--filter CombatTests`; green full suite.

### Cycle 8 — Regression pass (AC 9)

- **No new tests.** Re-run the full verification trio; existing suites must be green
  **unchanged** (only expected edit: `EnemyMarchTests.cs` inline `EnemyStats`
  constructions from Cycle 2).
- **Verify (all green)**:
  - `dotnet build BLOOMFALL.sln`
  - `dotnet test tests/Bloomfall.Sim.Tests`
  - `dotnet test tests/Bloomfall.Game.Tests`
- Optional manual spot-check (not gating): `dotnet run --project tools/SyncData` then
  headless Godot boot — `Bloomfall.Game` is untouched this story (views are M1-004).

## Branch

`sdlc/M1-003-projectiles-corpse-piles` (from `main` @ 20f558c). All cycles land on this
branch; commits via the `sdlc-commit` helper skill (conventional commits, e.g.
`feat(sim): thorn combat keys + targeting + pooled projectiles + corpse piles`).

## Out of scope

- Corpse pile decay/harvest: 45s timer → +8 Compost/+4% Fertility, Sickle 12 Compost,
  age-prorated Fertility, Rot tiles, Maw eating → **M2-001** (piles are inert here).
- Organ Sample drops on kill (GDD §6.1), sample rack → M4.
- Hybrids, pierce/arc projectiles, Brambspitter variants → M4.
- Armor/DoT/crit/taunt/status effects (Marked, Slowed, Rooted, …) → M3b/M4/M5 (stubs only).
- Flying/burrower targeting eligibility → M3b (nothing non-ground is spawnable yet).
- Organism kill ledger / cravings → M2-002+.
- Godot view wiring (`ProjectileView`, `CorpsePileView`), sprites → M1-004.
- Wave director, phase transitions, snapshot/restore tooling → M3-001/M3-002/M3-003.

## Risks & fallbacks

1. **Charged-cooldown arithmetic** — if the exact tick math (vent [12,0] → range entry at
   tile [12,3] ≈ tick 60; 20 ticks/tile; ≤24 travel ticks) drifts because spawn-due or
   Progress-boundary semantics differ, pin the *observed* first-shot tick in the test and
   keep the ≤150-tick bound; do not loosen the "~2s" GDD scale.
2. **Merge semantics ambiguity** — pinned: merge *all* adjacent entries into one pile at
   the trigger tile, members summed, age from formation. Fallback if a test reveals a
   conflicting reading of GDD §7.1: merge into the oldest pile's position (step-2 choice
   already picked trigger tile — escalate via `sdlc-escalate` only if implementation
   proves infeasible).
3. **`EnemyStats` record shape change** — adding `Movement` touches `Run.cs` + two inline
   test constructions; keep additive with a default (`"ground"`) so no other call sites
   break. Fallback: `Movement` as a trailing optional positional param.
4. **Serialization edge** — `RunState.Projectiles` must round-trip mid-flight travel
   state; if `Projectile` gains non-serializable helpers, keep them computed, not stored.
   Pool emptiness after restore is the pinned observable (Cycle 6 test).
5. **Fizzle vs overkill** — third shot on a dying 20 HP enemy fizzles (pinned); harmless
   for M1-003 numbers, but the test must not assume fizzle damage.
6. **Stale assemblies in GUI runs** — not gating here (no Game changes), but if a manual
   Godot check is run: SyncData → `dotnet build` → restart/reload editor → run
   (AGENTS.md stale-assembly checklist).
7. **Uncommitted story artifacts** — the working tree carries uncommitted PROGRESS files
   (INDEX.md, story.md, story-plan.md, story-evaluation.md, M1-002 knowledge). Do not
   touch them; commit only story-related implementation + this plan per `sdlc-commit`.