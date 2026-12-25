# Brief: M3a-004-soloist-minimal-boss

## Story

The wave-12 Soloist must behave like the GDD Appendix B boss, not a stat-block:
spawns per the wave table with two 8-Cinderling escort squads, walks the lane
ignoring branch walls, knockback-immune, copies the player's single
highest-DPS **organ** (A.9 — one organ, never a full hybrid) at 100/60/20% HP
(Enraged: 4 rewrites every 10% from a 40% start), pays 60 Compost into a giant
corpse pile on death, then the existing wave-12 terminality lands Victory.
Pulls the M6-001 core forward. Full text: `story.md`; refined ACs: `story-plan.md`.

## Acceptance criteria

1. Spawn + boss movement: `movement: "boss"` in data → `BossMovement` dispatch
   (axis-rule beeline, ignores Blocked); soloist spawns at wave due 0 (tick
   wave-active+1); sealed branch maze never freezes/soft-locks it.
2. Knockback-immunity flag: data `boss: true` → `EnemyStats.IsBoss` /
   `Enemy.IsBoss` (serializable); soloist true, all others false. (`KnockedBack`
   status doesn't exist yet — flag is the future contract.)
3. Copy thresholds order-independent: standard {100,60,20}% of 300 → HP points
   {300,180,60}, each fires once when `Hp <= threshold` unfired; 100% fires at
   spawn; checked in CombatStep after projectile damage, before death sweep.
4. Highest-DPS copy (A.9): `Enemy.CopiedOrganId` = single highest raw
   `dmg × rate` organ from `data/organs.json` across all slotted organs
   (statless organs = DPS 0; tie → scan order: organism list, then slot).
5. Copy fires: one pooled projectile of the copied organ from the soloist tile
   at the nearest organism (Chebyshev min, tie → list order); no organisms →
   copy recorded, projectile fizzles. No organ damage model (organisms have no
   HP, GDD C.1) — bite lands M6-001/M7.
6. RunModifiers-driven variants: standard → 3 rewrites {1.0,0.6,0.2}; Enraged
   (start 0.4, count 4) → spawn `floor(0.4×300)=120` HP, thresholds
   {120,90,60,30}, 4 rewrites. `SoloistStartHpFraction == 0` (default) → full
   300 HP. Integer threshold math only.
7. Escorts per wave table: soloist vent_north due 0 + 2×8 Cinderlings
   vent_east dues 300/540 (elapsed-tick convention); escorts are normal
   Cinderlings (ground, 3.0 t/s, 20 HP, leak 2) — existing machinery, pin only.
8. Death payout: 60 Compost (data `death_compost: 60`) + giant pile
   (data `corpse_members: 3` = existing formation threshold) at death tile via
   the Id-order sweep; soloist sample drops unchanged (no samples; `sample_rule`
   consumption is M6-001).
9. Victory: soloist + escorts dead → wave-12 queues exhausted → existing
   table-driven terminality (Sim.cs step 5b) lands `RunPhase.Victory`, no sap
   reward (wave 12 absent from `WaveSapRewards`).
10. Determinism + serializability: copy/rewrite is draw-free (zero RNG draws,
    no new stream); all stream positions unchanged across a soloist fight;
    same seed → identical hash. Boss state on `Enemy` (serializable, rides
    `RunState.Enemies` wholesale) — no new RunState property, no checkpoint
    property-list churn; mid-fight checkpoint round-trips bit-identically.

## GDD excerpts

- **Appendix B wave-12 row (line 439):** "| 12 | **The Soloist: First Gardener** | Boss + 2 escort waves of 8 Cinderlings each | N+E | Boss fight (below) | win = Seeds ×3 |"
- **Appendix B boss block (lines 443–447):** "Body: a blighted Bulb-frame Soloist that walks the lane slowly, 300 HP, immune to knockback. Copy mechanic: at 100%, 60%, 20% HP it sings and *rewrites one organ* — it copies the player's single highest-DPS organ and fires it (per guardrail A.9, one organ, not a full hybrid). Visual: it sprouts a gray version of the player's organ on its body. Escort waves: two Cinderling squads spawn at 60% and 20% so the player can't just burst the boss. Arena: boss ignores branches (walks through ash-covered wood) — branch mazes don't soft-lock it; Root Nodes near the trunk are the kill zone. Win: Soloist collapses into a giant corpse pile → auto-composts into 60 Compost + 3 Seeds."
- **Dreams table, wave-10 row (line 457):** "**Enraged Soloist:** starts at 40% HP but rewrites an organ every 10% HP lost (4 rewrites vs. the standard 3), drops 5 Seeds" (Option B); Option A = Heartwood +15 Sap Level.
- **§10 soloist row (line 218):** "300 | Slow | 25 | Uses a graft of your own killed organisms; adapts mid-fight by copying your single highest-DPS **organ** (A.9 — never a full hybrid) | Spread damage; don't let one organism dominate". Leak rule: reaching Heartwood deals leak damage, enemy consumed; Heartwood starts 100 Sap Level.
- **A.9 guardrail (line 403):** "Soloist bosses copy the player's single highest-DPS organ, never a full hybrid — keeps boss fights readable."
- **§6.1 sample table (line 124):** Soloist (boss) → "Any two table organs the player is missing" (consumption is M6-001).
- **First-loss mercy (line 463):** losing to the Soloist first time re-fights from Wave 11 with +20 Sap — M6 scope, not this story.

## Architecture constraints

- **§3.11 Soloist boss:** "300 HP, walks lane, ignores branches, immune to knockback. Copy mechanic: at 100/60/20% HP (Enraged: every 10% → 4 rewrites) copies the player's single highest-DPS **organ** (A.9 rule — never a full hybrid); prefers a live Feral's archetype organ (C.6). Sim tracks `PlayerHighestDpsOrgan` + `FeralArchetypeOrgan` for the boss to read. Escort squads of 8 Cinderlings at 60%/20%. Death → giant corpse pile → auto-compost 60 Compost + 3 Seeds (dream B → 5) + drops any two table organs the player is missing." (Feral preference + persistent tracking + Seeds + organ drops = M6-001 here.)
- **§3.3 pathfinding:** one BFS flow field from Heartwood; walls redirect, never freeze. Archetypes: Ground (gradient), Flying (straight line, ignores grid), Burrower (tunnel), "**Boss** (Soloist): ignores branches entirely (Appendix B arena rule)".
- **§3.5:** `Statuses` includes `KnockedBack (one tile, Siege Bellow / Tripwire)` — not implemented in repo yet (no `Combat/Statuses.cs`). `DpsCalculator` (A.9 Effective DPS = raw + 50% DoT + extra targets) listed in §2 but **file does not exist** — story uses minimal raw `dmg × rate`.
- **§3.14 determinism:** named streams (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`); rule code `+ − × ÷ sqrt` + table lookups only; same seed + commands → identical state hash.
- **§2 layout:** `Boss/ Soloist.cs (copy mechanic, escorts, echo waves)`; `Combat/DpsCalculator.cs` (aspirational).

## Consistency notes

- **M7 (v1.3):** §10 "strongest organ" aligned to "copies your **single highest-DPS organ (A.9 — never a full hybrid)**" — the rule this story implements.
- **Boss payout (audit line 89):** "300 HP, collapse → 60 Compost + 3 Seeds; Dream-10 Option B → 5 Seeds" — Seeds part deferred (no Seeds wallet in RunState).
- **M1:** pressure waves are 4/8/10 (wave 10 carries the C.6 echo hook — M6-001 scope). N2 art silhouette — out of scope (visuals are M3a-005/M6).
- **Escort timing:** Appendix B "60%/20%" vs wave-table fixed dues 300/540 — table is the M3-002 pinned shipped shape; story AC follows the table (no doc contradiction to resolve).

## Knowledge

- `2026-12-m3-002-wave-director.md` (waves, economy): wave-12 Victory at tick 8522 scripted pin; wave 12 carries no sap_reward; soft-lock guard; leak-only harness patterns.
- `2026-12-m3-004-enemy-roster-behaviors.md` (sim/entities, sim/combat, data/enemies): movement is archetype dispatch in `Sim.cs` — "Soloist stays `ground` until M6-001" (this story changes that); drops via `ResolveDrops` in the Id-order death sweep; enemy Ids cumulative across waves; `CombatPath_DrawsNoRng` single-kill isolation pattern.
- `2026-12-m3-005-dream-framework.md` (sim/waves, data/dreams): `RunModifiers` = queryable-modifier pattern — systems READ modifiers, no hardcoded dream branches; Soloist hooks (`SoloistStartHpFraction` 0.4 / `EnragedSoloist` / `SoloistRewriteCount` 4) already land via `Sim.ChooseDream`; `RunState.Modifiers` rides checkpoints (19→22 property pin churn).
- `2026-12-m3-003-runstate-snapshot-restore.md` (sim/core, persistence): checkpoint = versioned v1 envelope, all RunState properties + six RNG positions (main + five streams); `Capture_ProducesVersionedEnvelope` property-list pin is the churn point; new state must stay serializable.
- `2026-12-m2-001-corpse-decay-fertility.md` (economy): pile → Decaying 45 s → Rot 90 s; organisms have **no HP** (GDD C.1); decay grant latched per pile.

## Touchpoints

- `src/Bloomfall.Sim/Boss/Soloist.cs` — new: threshold/copy/rewrite/payout logic (dir exists, empty).
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `BossMovement` stub (throws NotSupportedException) → axis-rule beeline.
- `src/Bloomfall.Sim/Core/Sim.cs` — `MovementFor` dispatch (~L92); spawn block + start-fraction hook (~L985); `CombatStep` threshold slot + death-sweep payout (~L1317–1350); step-5b Victory terminality (existing, pin only).
- `src/Bloomfall.Sim/Entities/Enemy.cs` — `Enemy` boss fields; `EnemyStats` record additive optionals.
- `src/Bloomfall.Sim/Run.cs` — enemies.json loader (~L106): `boss`, `death_compost`, `corpse_members` keys.
- `src/Bloomfall.Sim/Waves/RunModifiers.cs` — read-only consumer (hooks exist).
- `data/enemies.json` — soloist entry: `movement` → `"boss"`, `boss: true`, `death_compost: 60`, `corpse_members: 3`.
- `data/waves/heartwood.json` — wave 12 table (read-only reference; unchanged).
- `tests/Bloomfall.Sim.Tests/SoloistTests.cs` — new; churn: `EnemyStatsDataTests.cs` (soloist pins ~L84/119), `CheckpointTests.cs`, `DeterminismTests.cs`.

## Verification commands

- `dotnet build BLOOMFALL.sln`
- `dotnet test tests/Bloomfall.Sim.Tests` (exact filters for soloist work: `--filter FullyQualifiedName~SoloistTests`; beware substring over-match, e.g. `~Rng` hits `CombatPath_DrawsNoRng`)
- `dotnet test tests/Bloomfall.Game.Tests`
- Godot headless smoke (data + sim change): `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` after `dotnet run --project tools/SyncData`; GUI runs need editor restart after build (stale-assembly checklist).