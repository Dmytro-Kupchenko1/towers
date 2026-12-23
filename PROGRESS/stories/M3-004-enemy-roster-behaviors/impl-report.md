---
story-key: M3-004-enemy-roster-behaviors
step: 5
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/impl-plan.md
subject-revision: cc40fb9 + 8a27ea32
produced-at: 2026-12-23 21:27
---

# Implementation Report: M3-004-enemy-roster-behaviors

## Branch

`sdlc/M3-004-enemy-roster-behaviors` (from main at `cc40fb9`). Step-5 commit:
`74a49c9` — `feat(sim): enemy roster behaviors — armor, flying/burrower
movement, thief steal/flee, sample drops, anti-air targeting
(M3-004-enemy-roster-behaviors)` (28 files, +2733/−64). Not pushed — step 7
opens the PR.

## Cycles executed

| # | Cycle | RED confirmed | GREEN confirmed |
|---|-------|---------------|-----------------|
| 1 | EnemyStats trailing optionals + husk armor data + loader fail-fast + SampleRack + RunState 17→19 props | yes (compile red on new members) | yes — suite 243/243 |
| 2 | Armor in DamagePipeline (`max(0, Hp − max(0, dmg − armor))`) | yes (`DamagePipeline_ArmorReducesFlat` fails pre-impl) | yes — suite 244/244 |
| 3 | FlyingMovement + per-enemy movement dispatch (cached statics) | yes (2 flying tests fail) | yes — suite 246/246 |
| 4 | BurrowerMovement + first-organism-entry latch (`PassedFirstLine`) | yes (2 burrower tests fail) | yes — EnemyBehaviorTests 4/4, suite 248/248 |
| 5 | Thief steal/flee/carry (`CarriedSample`/`Fleeing`/`FleeFromTile`, `FleeStep`, post-transition hooks) | yes (3 thief tests fail) | yes — EnemyBehaviorTests 7/7, suite 251/251 |
| 6 | `Sim.ResolveDrops`/`AddSample` + death-sweep wiring (slot (d), after `RecordCorpseDeath`) | yes (compile red on `ResolveDrops`) | yes — DropTests 7/7, suite 258/258 |
| 7 | Anti-air: `OrganDef.HitsAir` + loader `hits_air` + `SelectTarget(hitsAir)` + Sim fire site + hum data | yes (3 CombatTests failures) | yes — CombatTests 21/21, suite 260/260 |
| 8 | Checkpoint 17→19 pin + mutation coverage + carry-state restore test + drop-sequence determinism + `CombatPath_DrawsNoRng` rewrite | yes (stale 17-prop pin; no carry coverage; fragile wave-1 no-RNG form) | yes — Sim 262/262, Game 34/34, Tool 57/57 |

Red→green evidence per cycle is recorded in `worklog.md` (one entry per
cycle, with gotchas). Cycle 8 needed two test-only fix iterations (missing
plant in the rewrite; cross-seed stream pins compared run A's pre-combat
drops state against run B's — fixed to per-run captures).

## Files changed

- `src/Bloomfall.Sim/Core/Sim.cs` — `SampleDropRules` record + property;
  `ResolveDrops(Enemy)` (public) / `AddSample(string)`; death-sweep wiring;
  thief steal/flee hooks + `FleeStep`; movement dispatch; fire site passes
  `organ.HitsAir`.
- `src/Bloomfall.Sim/Core/RunState.cs` — `Samples` (SampleRack) +
  `FirstKilledTypes` (19 serializable props).
- `src/Bloomfall.Sim/Run.cs` — enemy loader: `armor` fail-fast
  (`enemy_armor_invalid`), `steals_slotted_organ`, primary/secondary sample,
  required `sample_drops` block (`sample_drops_missing`) → `Sim.SampleDropRules`;
  run-start rack seeds `RunState.Samples`.
- `src/Bloomfall.Sim/Combat/DamagePipeline.cs` — flat armor reduction.
- `src/Bloomfall.Sim/Combat/Targeting.cs` — trailing `hitsAir` param;
  eligibility `ground || (flying && hitsAir)`; burrower stays M4.
- `src/Bloomfall.Sim/Entities/Enemy.cs` — `Armor`, `PassedFirstLine`,
  `CarriedSample`, `Fleeing`, `FleeFromTile` (all serializable).
- `src/Bloomfall.Sim/Entities/OrganCatalog.cs` — `OrganDef.HitsAir` trailing
  optional + `ReadOptionalBool` (`organ_hits_air_invalid` fail-fast).
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `FlyingMovement`
  (straight-line axis rule) + `BurrowerMovement` (unlatched beeline /
  latched gradient).
- `src/Bloomfall.Sim/Economy/SampleRack.cs` — NEW: rack state (items in
  acquisition order).
- `tests/Bloomfall.Sim.Tests/DropTests.cs` — NEW: 7 drop tests (first-kill
  no-draw, exact repeat-kill draw count via reference-Rng state, cap-6 →
  5-compost overflow, thief carry guaranteed/lost-on-leak, drops-stream-only
  draws, Thorn-kill integration through the Id-order death sweep).
- `tests/Bloomfall.Sim.Tests/EnemyBehaviorTests.cs` — NEW: 7 behavior tests
  (flying crossings/leak, burrower latch/tunnel, thief steal/flee/carry
  serialize).
- `tests/Bloomfall.Sim.Tests/CombatTests.cs` — anti-air tests +
  `CombatPath_DrawsNoRng` rewrite + `MakeIsolatedCombatRun(int seed)`.
- `tests/Bloomfall.Sim.Tests/CheckpointTests.cs` — 17→19 property pin,
  new-field mutations, `Samples_FirstKilledTypes_CarryState_SurviveSnapshotRestore`.
- `tests/Bloomfall.Sim.Tests/DeterminismTests.cs` —
  `Determinism_DropSequenceIdenticalSameSeed`.
- `tests/Bloomfall.Sim.Tests/EnemyStatsDataTests.cs` — full 9-arg form for
  new trailing optionals (soloist 4-arg pin stays green via defaults).
- `src/Bloomfall.Game/res/data/enemies.json`, `res/data/organs.json` —
  SyncData output committed in sync (SyncData run at the smoke gate).
- `PROGRESS/stories/M3-004-enemy-roster-behaviors/` — story artifacts
  (story-plan, evaluations, impl-plan, brief, pipeline.json, worklog) +
  `PROGRESS/INDEX.md` orchestrator board transition (todo → in progress).

## Data changes

- `data/enemies.json`: husk `"armor": 3` (tuning pin); `steals_slotted_organ`
  on spore_thief; `primary_sample`/`secondary_sample` per enemy (§6.1 pairs:
  cinderling thorn/lash, husk spit/rootlock, ash_moth hum/lure, burrower
  rootlock/eye, corruptor spit/leech, spore_thief lure/beacon); new
  `sample_drops` block (`repeat_kill_secondary_chance` 0.25, `rack_cap` 6,
  `overflow_converts_to_compost` 5, `run_start_rack` ["thorn","lure"]).
- `data/organs.json`: hum `"hits_air": true` (only carrier; golden hum stays
  stat-less until M4 firing mechanics).

## Full verification

- `dotnet build BLOOMFALL.sln` — 0 warnings, 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — 262/262 passed.
- `dotnet test tests/Bloomfall.Game.Tests` — 34/34 passed.
- `dotnet test tests/Bloomfall.Tool.Tests` — 57/57 passed.
- Godot smoke gate (data/ touched): SyncData → `dotnet build src/Bloomfall.Game`
  → headless 15 s run. Exit 124 (timeout kill of the still-running engine —
  expected); log has zero `SCRIPT ERROR` / `Invalid set index` / `null
  instance` / `Cannot instantiate C# script` occurrences; `Bloomfall sim tick`
  present (5 lines, sim advanced to tick 300). PASS. Log: `/tmp/godot-smoke-5.log`.

## Deviations from plan

1. **Commit at step 5** — the dispatch explicitly overrides the skill's
   "do not commit (step 7 does that)": one conventional commit on the story
   branch (sdlc-commit skill shape), no push.
2. **Cycle 3 burrower dispatch** — burrower stayed `ground` movement until
   Cycle 4 landed `BurrowerMovement`; dispatch flipped in Cycle 4 (pinned
   plan decision).
3. **Cycle 8 `CombatPath_DrawsNoRng`** — the planned rewrite needed two
   test-only iterations (missing plant; per-run vs cross-seed stream pins).
   No production churn, as the plan expected.
4. **Worklog timestamps** — cycle 6–8 entries corrected to the actual clock
   (21:21/21:23/21:26) after the report header was timed.

## Open issues

- None blocking. Carried-forward M4/M6 scope (unchanged, out of scope here):
  burrower-specific targeting (Eye/Rootlock), golden hum firing mechanics
  (dmg/rate/rng/projectile_speed), Spit DoT / Eye crit / Leech conversion,
  Soloist boss behavior (M6-001), Siege Bellow roar (post-MVP).
- GUI run (non-headless) not performed at step 5 — reserved for step 6b
  manual QA; the stale-assembly checklist (SyncData → build → editor reload →
  run) is echoed in the worklog for that step.