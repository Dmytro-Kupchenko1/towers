---
story-key: M1-003-projectiles-corpse-piles
step: 1
subject: PROGRESS/stories/M1-003-projectiles-corpse-piles/story.md
subject-revision: 20f558c + 0385b37a
produced-at: 2026-12-21 15:57
---

# Story Plan: M1-003-projectiles-corpse-piles

## Restated story

As a player, I plant a **Bulb** frame with a **Thorn** organ on a Root Node (M1-002), and the
organism **shoots marching Cinderlings**: projectiles fly, damage is applied through a
`DamagePipeline`, and enemies die. Every death is recorded, and deaths landing near each other
**form/join corpse piles** (position, member count, age timer), making the death→compost
economy loop visible. Piles are **inert** here — decay into Compost/Fertility and Sickle
harvest land in M2-001 (GDD §7.1, §10). This story delivers `Targeting`, pooled straight
`Projectile`s, `DamagePipeline` (with armor/DoT/crit hooks stubbed for later milestones), and
`CorpsePile` in `Bloomfall.Sim` (ARCHITECTURE §3.4/§3.5).

Reference scale (GDD §10, line 220): "one Bulb+Thorn (~12 DPS) kills a Cinderling in ~2s" —
12 DMG per hit at 1.0 RATE (data/organs.json, GDD Appendix A line 304) vs 20 HP Cinderling
(data/enemies.json, GDD §10).

## Acceptance criteria

Each is verifiable by `dotnet test` (xunit, `tests/Bloomfall.Sim.Tests`) unless marked manual.

1. **Data: additive Thorn combat keys.** `data/organs.json` gains optional per-organ keys
   `rng` (range in tiles, GDD Appendix A stat convention) and `projectile_speed` (tiles/sec),
   set for **thorn** as flagged tuning defaults — the GDD pins neither for base Thorn (see
   Risks 1–2; frames.json/organs.json `$comment` tuning-default precedent, M1-002 knowledge #2).
   `OrganCatalog` validates them as numbers when present (M1-002 fail-fast pattern); thorn
   `dmg` = 12 / `rate` = 1.0 unchanged (GDD Appendix A pin). Top-level `organs` key unchanged
   (`ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` stays green).
2. **Targeting (ARCHITECTURE §3.5).** An organism with a Thorn organ fires only at **ground**
   enemies (`movement == "ground"` in data/enemies.json; all M1-003-spawnable enemies are
   ground). Target = **nearest in range**: Chebyshev tile distance from the organism's tile ≤
   `rng`; ties break to the **lowest enemy Id** (deterministic, no RNG). No eligible target →
   no fire, cooldown untouched.
3. **Pooled straight Projectile (ARCHITECTURE §3.4).** Firing takes a `Projectile` from a pool
   (allocated only when the pool is empty), locks the target enemy (single-target in M1-003;
   pierce/arc arrive with hybrids in M4), travels `projectile_speed` tiles/sec along the
   straight line from the organism's tile, and on arrival (traveled ≥ current distance to the
   target's tile, re-evaluated each tick): target alive → apply DMG; target dead/gone →
   **fizzle** (no damage). Resolved projectiles return to the pool; pool reuse is observable
   (a second fire reuses a pooled instance / live count returns to baseline).
4. **DamagePipeline (ARCHITECTURE §3.5).** Each hit applies the organ's `dmg` (Thorn = 12) to
   enemy HP; HP ≤ 0 → enemy dies (removed from `RunState.Enemies`, death recorded per AC 6).
   Hooks exist as stubbed no-ops with comments naming their landing milestones: armor
   reduction (Husk — no armor data yet), DoT coating (Spit/Acidgill, stacks ×3), crit vs Marked
   (Eye-family, additive capped +100% per A.9), Leech→Sap conversion (capped 8 Sap/wave per
   hybrid, A.9). No status effects are applied in M1-003.
5. **DPS timing — GDD §10 reference scale.** A Bulb+Thorn kills a 20 HP Cinderling in ~2s:
   pinned convention — cooldown starts at a **full period** (1/RATE = 1.0 s), so shots fire at
   t₀ (first eligible tick) and t₀ + 1.0 s; the Cinderling dies on the **second hit** (12 + 12
   ≥ 20). Test pins the exact tick arithmetic (deterministic sim) and asserts death within
   **150 ticks (2.5 s) of the first shot**, honoring "~2s" (continuous-DPS math: 20/12 ≈ 1.67 s).
6. **CorpsePile formation/joining (GDD §7.1, ARCHITECTURE §3.4).** Every enemy death records a
   corpse entry at its tile (solo: `Members = 1`, age 0 — inert). When a death lands within
   **Chebyshev distance ≤ 1** of **2+ existing deaths** (member counts of adjacent entries,
   including the new death → ≥ 3 total), all adjacent entries **merge into one pile** at the
   triggering death's tile: `Members` = sum, **age timer starts at formation**. Later deaths
   within 1 tile of a formed pile **join** it (`Members++`, age unchanged). Piles expose
   position, member count, and age; they are inert — no decay banking, no Fertility, no Rot
   (M2-001). Simultaneous same-tick deaths resolve in enemy-Id order (deterministic).
7. **RunState serializability (ARCHITECTURE §1/§5).** New state — `RunState.CorpsePiles`,
   `RunState.Projectiles` (active in-flight; the pool itself is Sim-side, not serialized), and
   `Organism` cooldown field — round-trips through System.Text.Json (mercy checkpoint/replay
   contract, M1-001/M1-002 pattern).
8. **Determinism (§3.14).** Same seed + same tick sequence → identical state (enemies, HP,
   projectiles, piles). The M1-003 combat path draws **no RNG** (target ties break by Id); if a
   future story adds stochastic targeting, it must use a new named stream (M1-002 knowledge #5;
   §3.14 named-stream rule). Rule code stays `+ − × ÷ sqrt` + table lookups only.
9. **Regression.** `dotnet build BLOOMFALL.sln` green; `dotnet test tests/Bloomfall.Sim.Tests`
   and `dotnet test tests/Bloomfall.Game.Tests` green; existing suites (PlantingTests,
   EconomyTests, EnemyMarchTests, SimTests, RunDataRootTests, ArchitectureTests) unchanged and
   green. The `EnemyStats` record gains a movement field — update its inline constructions.

## Scope

**In:**
- `data/organs.json`: additive optional `rng` + `projectile_speed` on thorn (tuning defaults,
  flagged in `$comment`; GDD unpinned for base Thorn).
- `src/Bloomfall.Sim/Combat/` (currently empty): `DamagePipeline.cs`, `Targeting.cs`
  (ARCHITECTURE §2 layout).
- `src/Bloomfall.Sim/Entities/`: new `Projectile.cs` (+ pool) and `CorpsePile.cs`
  (ARCHITECTURE §2/§3.4); `Enemy.cs` gains a movement field; `Organism.cs` gains a cooldown
  field; `OrganCatalog.cs` reads the new optional keys.
- `src/Bloomfall.Sim/Core/`: `RunState` gains `CorpsePiles` + `Projectiles` lists; `Sim.Step`
  gains the combat step (pinned order below).
- xunit tests in `tests/Bloomfall.Sim.Tests` (new combat/pile suite).

**Out:**
- Corpse pile **decay/harvest**: 45s timer → +8 Compost/+4% Fertility, Sickle 12 Compost,
  age-prorated Fertility, Rot tiles, Maw eating → **M2-001** (piles are inert here).
- Organ Sample drops on kill (GDD §6.1 first-kill/repeat-25%), sample rack → M4.
- Hybrids, pierce/arc projectiles, Brambspitter-style variants → M4.
- Armor/DoT/crit/taunt/status effects (Marked, Slowed, Rooted, …) → M3b/M4/M5 (stubs only).
- Flying/burrower targeting eligibility (Ash Moth etc.) → M3b (no non-ground enemy has HP in
  data/enemies.json yet, so nothing non-ground is spawnable in M1-003).
- Organism kill-history ledger / cravings → M2-002+ (ARCHITECTURE §3.4).
- Godot view wiring (`ProjectileView`, `CorpsePileView`), sprites → M1-004.
- Wave director, phase transitions, RunState snapshot/restore tooling → M3-001/M3-002/M3-003.

**Pinned Sim.Step combat order** (extends the M0-002 order spawn → move → leak → defeat →
trickle): spawn → move → **combat** (cooldown tick → fire → projectile travel/hit → deaths →
pile update) → leak → defeat → trickle. Deaths resolve **before** leak so a killed enemy never
leaks. Combat runs on every tick like movement/leak (no new phase gate; Tending doesn't tick at
all per §3.1; tests set `RunPhase` directly until M3-001 — M1-001 knowledge #2).

## Touchpoints

- `data/organs.json` — additive `rng`/`projectile_speed` on thorn; top-level shape unchanged.
- `src/Bloomfall.Sim/Combat/` — new `DamagePipeline.cs`, `Targeting.cs`.
- `src/Bloomfall.Sim/Entities/` — new `Projectile.cs` (+ pool), `CorpsePile.cs; edits to
  `Enemy.cs` (movement), `Organism.cs` (cooldown), `OrganCatalog.cs` (optional keys).
- `src/Bloomfall.Sim/Core/RunState.cs` — `CorpsePiles`, `Projectiles` lists (serializable).
- `src/Bloomfall.Sim/Core/Sim.cs` — combat step + pool ownership; `Sim.cs` TODO comment
  ("corpse decay timers, combat") partially consumed (decay timers stay for M2-001).
- `src/Bloomfall.Sim/Run.cs` — no wiring changes expected (catalogs already wired M1-002;
  `EnemyStats` construction updated for the movement field).
- `tests/Bloomfall.Sim.Tests/` — new combat/corpse-pile suite; existing suites untouched
  (temp-data-root helper pattern, M1-002 knowledge #1).
- `tools/SyncData` — no change (copies `data/` wholesale). `src/Bloomfall.Game` — no changes
  (view wiring is M1-004); `Bloomfall.Game.Tests` run as regression only.

## Dependencies & constraints

- **depends-on `M1-002-plant-organisms-root-nodes`: `state: done`** (PR #7, merge 5c91e5d) —
  satisfied. Reuse: `FrameCatalog`/`OrganCatalog` (thorn dmg 12/rate 1.0), `Sim.PlantOrganism`
  (combat tests plant via the real seam), tests-set-phase-directly pattern, temp-data-root
  helper shape (knowledge #1).
- **GDD §10** — Cinderling 20 HP / Fast / leak 2; "~2s Bulb+Thorn kill" reference scale;
  "corpses don't vanish … form corpse piles" (§10 decay note).
- **GDD §7.1** — corpse pile rule: death within 1 tile of 2+ others forms a pile; decay/harvest
  numbers (8 Compost/+4%, Sickle 12, age-prorated) are M2-001 scope.
- **GDD Appendix A stat conventions** — DMG/RATE/RNG definitions; Bulb+Thorn baseline 12 DMG /
  1.0 RATE (line 304); Thorn's base RNG is **not** pinned there.
- **ARCHITECTURE §3.4** — Projectile pooled straight/pierce/arc; CorpsePile = position, member
  count, age timer, formed when a death lands within 1 tile of 2+ existing deaths.
- **ARCHITECTURE §3.5** — DamagePipeline (armor/DoT/crit/Leech), Targeting per organ
  (ground/air eligibility, taunt/mark rules — stubbed here).
- **ARCHITECTURE §3.14** — determinism contract; named streams (none drawn in M1-003);
  `+ − × ÷ sqrt` + table lookups only.
- **ARCHITECTURE §1/§2** — no Godot API in `Bloomfall.Sim` (net8.0); numbers live in `data/`;
  `Combat/` + `Entities/` folder layout per §2.
- **ARCHITECTURE §8 M1** — "Bulb+Thorn, projectiles, corpse piles" is M1 scope; M1 exit (wave-1
  playable loop) is M1-004, which depends on this story.
- **Knowledge:** M1-002 entries #1 (temp data roots), #2 (tuning-default marking), #4 (golden
  map: root nodes [11,7]…[13,9], Heartwood [12,8], north vent [12,0], Cinderling 3.0 tiles/s),
  #5 (projectile RNG → named stream if drawn), #6 (state bumps dirty story.md — dispatch hashes
  already account for it). M1-001 entries: phase set directly; wallets untouched by combat.
  `PROGRESS/shared/` holds only M0-003 images (irrelevant). No other dated knowledge touches
  combat/projectiles/corpses.

## Risks & open questions

1. **Thorn `rng` is unpinned** (M1-002 plan Risk 3 handed off explicitly). GDD gives no base
   Thorn range (Brambspitter RNG 5 is a hybrid stat). Recommendation: tuning default **4** in
   `data/organs.json`, marked in `$comment`, flagged for the M4/balance pass — same pattern as
   non-Bulb frame costs. Step 2 should confirm or retune.
2. **Projectile speed is unpinned.** No GDD number exists. Recommendation: tuning default
   **10 tiles/sec** (Cinderling moves 3.0 tiles/s, so a shot from ≤4 tiles lands in ≤0.4 s —
   the "~2s" scale is dominated by the 1.0 RATE period, not travel). Data key, flagged.
3. **Distance metric.** GDD says "within 1 tile" without defining diagonal inclusion, and
   "RNG — range in tiles" without a metric. Recommendation: **Chebyshev ≤ 1 / ≤ rng** (8-
   neighbour) for both pile adjacency and target range — one metric, matches "within 1 tile"
   reading; Manhattan/orthogonal-only is the fallback if step 2 disagrees. M2-001 (Maw "within
   1 tile") and Lantern radius (2 tiles, audit C10) should reuse it.
4. **Fire-cooldown convention.** Pinned here: cooldown starts at a **full period** (charged),
   first shot one period after first eligible tick → shots at t₀, t₀+1.0 s, kill ≈ t₀+1.0 s +
   travel ≈ 1.3–1.5 s from first shot (≤2.5 s from spawn for a mid-lane target) — closest to
   GDD's "~2s". Immediate-first-shot (cooldown 0) would kill ~0.3 s earlier; acceptable
   alternative if step 2 prefers it, but the timing test must pin whichever is chosen.
5. **"2+ existing deaths" counting.** Piles are single-tile + member count, so adjacency counts
   members of piles within Chebyshev 1 (solo corpses count as 1-member piles). Merging all
   adjacent entries into one pile at the triggering tile is pinned; an alternative (merge into
   the oldest pile's position) is a step-2 choice. Age timer starts at first formation and is
   never reset by joins (M2-001's 45s/90s timers consume it).
6. **Fizzle rule.** GDD silent on a projectile whose target dies in flight. Pinned: fizzle, no
   damage, release to pool. (With 12 DMG vs 20 HP and single-target Thorn, overkill fizzles are
   the common case for the third shot on a dying wave — harmless.)
7. **`EnemyStats` record change** (movement field) touches `Run.cs` and any inline constructions
   in tests (EnemyMarchTests) — keep the change minimal and additive.
8. **No non-ground enemies are spawnable yet** (only cinderling has hp/leak/speed in
   data/enemies.json), so ground-only targeting is untestable against a real flyer in M1-003;
   the eligibility test uses an inline enemy with `movement: "flying"`. Air targeting proper
   lands with M3b.
9. **Pooling vs serialization.** The pool is Sim-side (not in `RunState`); `RunState.Projectiles`
   carries active in-flight projectiles so mercy checkpoints/replays capture combat state. Pool
   identity-reuse is the observable test seam (no GC-pressure assertions in xunit).
10. **Kill ledger deferred** (ARCHITECTURE §3.4 Organism field; M1-002 left it out for M2-002+).
    M1-003 needs only cooldown state on `Organism`.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, pure sim per AGENTS.md). Verification:
  `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`;
  `dotnet test tests/Bloomfall.Game.Tests` (regression — Game project unchanged).
- **New suite `CombatTests.cs`** (+ `CorpsePileTests.cs` or the same file), golden-map runs in
  Combat via the M1-002 `MakeCombatRun` pattern, planting through `Sim.PlantOrganism`:
  - *Data integrity (AC 1):* golden `organs.json` loads; thorn dmg 12 / rate 1.0 / rng +
    projectile_speed present and numeric; missing/invalid optional keys fail fast (M1-002
    pattern); top-level shape unchanged.
  - *Targeting (AC 2):* ground enemy in range → fires; enemy beyond `rng` → no fire; two
    enemies in range → nearest targeted; equidistant tie → lowest Id; flying-marked enemy →
    ignored (inline stats).
  - *Projectile pooling (AC 3):* fire → resolve → pool live count returns to baseline; next
    fire reuses a pooled instance; target killed in flight → fizzle (no HP change).
  - *DamagePipeline (AC 4):* 12 DMG per hit exactly; HP clamps at 0; stub hooks are no-ops
    (armor/DoT/crit paths change nothing in M1-003).
  - *DPS timing (AC 5):* Bulb+Thorn at a Root Node vs a 20 HP Cinderling: pin the exact tick
    arithmetic (charged cooldown, 60-tick period, travel ticks from `projectile_speed`);
    assert death on the second hit and ≤ 150 ticks from the first shot (GDD §10 ~2s scale).
  - *CorpsePile (AC 6):* solo death → 1-member entry, age 0; third death within Chebyshev 1 of
    two existing → merged pile (Members 3, age starts, position = triggering tile); diagonal
    adjacency joins; death 2 tiles away does not join; subsequent death joins a formed pile
    (Members++, age unchanged); same-tick deaths resolve in Id order.
  - *Serialization (AC 7):* `RunState` JSON round-trip preserves piles, in-flight projectiles,
    and organism cooldowns.
  - *Determinism (AC 8):* two sims, same seed, identical tick sequence → identical enemy HP /
    projectile / pile state; no RNG drawn (state unaffected by any stream position).
- **Regression:** existing suites stay green unchanged; `EnemyStats` construction updates are
  the only expected touch outside the new files.
- **Manual check (optional):** headless Godot boot (`SyncData` → build → run) still works —
  nothing in `Bloomfall.Game` changes this story, so a green build + test run suffices (view
  wiring is M1-004).