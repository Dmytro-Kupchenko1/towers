---
story-key: M3-004-enemy-roster-behaviors
step: 1
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/story.md
subject-revision: cc40fb9 + d301fafc
produced-at: 2026-12-23 19:40
---

# Story Plan: M3-004-enemy-roster-behaviors

## Restated story

As a player, I want the full Heartwood MVP enemy roster — Cinderling, Husk, Ash
Moth, Burrower, Corruptor, Spore Thief — with distinct movement/behavior
archetypes (GDD §10, ARCHITECTURE §3.3) and the §6.1 organ-sample drop system
(first kill of a type guarantees its primary sample; repeat kills have a 25%
chance at the secondary, drawn from the `drops` RNG stream), so M3b's roster
requirement (ARCHITECTURE §8: "all 6 MVP enemy behaviors") is met. Waves 5–12
already spawn ash_moth / burrower / spore_thief (M3-002 pinned their stats);
this story makes their behaviors real and adds Husk armor + the sample rack.

## Acceptance criteria

Each AC is verifiable by `dotnet test tests/Bloomfall.Sim.Tests` (or an
explicit manual check noted).

1. **Roster data complete.** `data/enemies.json` carries all 6 MVP enemies
   (cinderling, husk, ash_moth, burrower, corruptor, spore_thief), each with
   `hp`, `leak_damage`, `speed_tiles_per_sec`, `movement`, `primary_sample`,
   `secondary_sample`, and behavior keys: husk `armor` (flat reduction),
   corruptor `soil_poison: true` (already live, M2-003), spore_thief
   `steals_slotted_organ: true`. HP/leak values match GDD §10 canon (20/2,
   90/6, 25/3, 40/4, 50/3, 30/2); speeds are the M2-003/M3-002 tuning pins
   (3.0/1.5/3.5/2.0/1.5/4.0 t/s) with `$comment` provenance kept.
   `EnemyStatsDataTests` validates the file against `EnemyStats` (additive
   optional keys, fail-fast loader in `Run.cs`).

2. **Husk armor.** `EnemyStats` gains a trailing optional `Armor` (data key
   `armor`, default 0); `DamagePipeline.Apply` subtracts flat armor before the
   HP clamp: `Hp -= max(0, dmg − armor)`. The armor value is not GDD canon —
   pin it in `data/enemies.json` with a `$comment` tuning note (recommended:
   3, so Thorn's flat 12 deals 9 to a Husk). Unarmored enemies (armor 0) take
   full damage. Test: husk vs Thorn arithmetic; armor-0 identity.

3. **Ash Moth — Flying archetype.** `FlyingMovement.NextTile` (currently a
   `NotSupportedException` stub) is implemented: straight-line steps toward the
   Heartwood ignoring lanes/walls/blocked tiles, integer math only, axis rule
   (larger |delta| first, X wins ties — the same beeline rule as ground
   unreachable-tile policy). Test on the golden map: a flying enemy spawned at
   a vent reaches the Heartwood tile via a strictly Manhattan-shorter path
   than a walled ground route, crossing blocked tiles freely. (Bezier curvature
   is a view-layer concern; the sim grid is integer.)

4. **Burrower — tunnel + surface.** `BurrowerMovement` is implemented: the
   burrower ignores organism/branch blocking while tunneling; deterministic
   surface rule — once it has entered ≥ 1 organism-occupied tile (the first
   organism line), it marks `PassedFirstLine` on the `Enemy` and switches to
   normal ground flow-field movement (surfaces at the second line or deeper).
   Test: a burrower routed through a walled lane with an organism on it
   tunnels past the wall, surfaces after the organism tile, then follows the
   flow field to the Heartwood.

5. **Spore Thief — steal, carry, flee, drop.** A spore_thief entering a tile
   occupied by a **Mature** organism with a slotted organ steals one organ
   (deterministic choice: first slotted organ in slot order; CONSISTENCY_AUDIT
   C9 resolution), removes it from the organism, and flees (reverse flow-field,
   away from the Heartwood). The stolen organ converts to a bench sample
   carried by the thief; on kill the carried sample is guaranteed to drop onto
   the rack (subject to AC 6 cap/overflow rules); if the thief leaks instead,
   the carried sample is lost and the organ is not returned. `Enemy` gains the
   carry state (serializable). Tests: steal from Mature only (Juvenile/Sprout
   untouched), flee direction, kill-drops-sample, leak-loses-sample,
   determinism (same seed/inputs → identical steal target).

6. **Drop system + sample rack.** New serializable `SampleRack` state on
   `RunState` (list of sample organ ids + per-run first-kill set of enemy
   type ids): run start seeds the rack with the two free samples **Thorn,
   Lure** (GDD §6); rack cap **6** (`sample_drops.rack_cap`), overflow converts
   to **5 Compost each** (`sample_drops.overflow_converts_to_compost`).
   Kill resolution (in the Id-order death sweep, before leak): first kill of a
   type → guaranteed primary sample; repeat kill of a type → 25%
   (`sample_drops.repeat_kill_secondary_chance`) secondary, drawn **only** from
   the named `drops` RNG stream (`RngStreams`, already wired and captured in
   checkpoints since M3-003 — this story is its first consumer). Determinism:
   same seed → identical drop sequence and identical `drops` stream position.
   Tests: first-kill guarantee, 25% rate under a fixed seed (exact draw count),
   cap/overflow-to-compost, no draws outside the `drops` stream.

7. **Anti-air targeting eligibility.** `Targeting.SelectTarget` is ground-only
   today (M1-003 TODO: "flying eligibility lands M3b"). Add data-driven air
   eligibility: organs flagged `hits_air` in `data/organs.json` (Hum is the
   MVP case — GDD §10 Ash Moth counter-play "Hum/Stalk (anti-air only)") may
   target flying enemies; ground-only organs cannot. Burrower targeting
   (Eye/Rootlock) stays M4 per the existing TODO. Test: Hum-family organ kills
   an ash_moth; a ground-only organ ignores it.

8. **Suite green + determinism pins.** `dotnet test tests/Bloomfall.Sim.Tests`
   and `dotnet test tests/Bloomfall.Game.Tests` both pass; new behavior tests
   live in `tests/Bloomfall.Sim.Tests` (pure cores, no Node2D). The M3-003
   checkpoint state-hash pin in `CheckpointTests` is updated for the new
   `RunState` fields (rack + first-kill set + thief carry state serialize into
   the v1 envelope; schema stays v1 — envelope is documented extensible).
   Manual check (step 6b): headless scripted wave-8 (Thief wave, GDD Appendix B)
   and a GUI run showing Ash Moths flying over walls.

## Scope

**In:**
- `data/enemies.json`: husk `armor` key; verify/complete behavior keys for all
  6 MVP enemies; `sample_drops` block stays the single source for drop numbers.
- `data/organs.json`: `hits_air` flag on anti-air organs (Hum).
- `Bloomfall.Sim`: `EnemyStats.Armor` + loader; `FlyingMovement`/
  `BurrowerMovement` implementations + archetype dispatch in `Sim.Step`
  (today one `GroundMovement` is hardcoded); `DamagePipeline` armor;
  `Targeting` air eligibility; thief steal/flee/carry; `SampleRack` + first-kill
  tracking + drop resolution in the death sweep; `RunState` additions;
  `Run.cs` rack init (Thorn, Lure) and enemy-key loading.
- Tests: new behavior/drop test files; updates to `EnemyStatsDataTests`,
  `CombatTests` (armor), `CheckpointTests` (hash pin).

**Out:**
- Siege Bellow knockback roar — post-MVP (CONSISTENCY_AUDIT M9); data row stays.
- Soloist boss behavior — M6-001; `BossMovement` stub stays as-is (interface
  left here per the story note); its `sample_rule` stays data-only.
- Spit DoT ×3, Eye crit, Leech Sap conversion (DamagePipeline stubs — M4/M2
  leftovers, not this story's ACs).
- Burrower-specific targeting (Eye/Rootlock) — M4.
- Dream framework (M3-005), bench/codex UI (M4-002/003).

## Touchpoints

- `data/enemies.json` — roster stats + behavior flags + `sample_drops` numbers.
- `data/organs.json` — `hits_air` flag (Hum).
- `src/Bloomfall.Sim/Entities/Enemy.cs` — `EnemyStats.Armor`; `Enemy` carry /
  `PassedFirstLine` state (serializable).
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — Flying + Burrower impls.
- `src/Bloomfall.Sim/Combat/DamagePipeline.cs` — flat armor reduction.
- `src/Bloomfall.Sim/Combat/Targeting.cs` — air eligibility (data-driven).
- `src/Bloomfall.Sim/Core/Sim.cs` — archetype dispatch per enemy; thief
  steal/flee in the movement step; drop resolution in the death sweep (d).
- `src/Bloomfall.Sim/Core/RunState.cs` — `SampleRack` + first-kill set.
- `src/Bloomfall.Sim/Run.cs` — enemies.json loader (armor/flags), rack init.
- `src/Bloomfall.Sim/RunCheckpoint.cs` — new RunState fields flow into the v1
  envelope automatically; hash pin update.
- New `src/Bloomfall.Sim/Economy/SampleRack.cs` (or `Drops/`) — rack cap,
  overflow→compost, first-kill/drop rules drawing from `drops`.
- `tests/Bloomfall.Sim.Tests/` — new `EnemyBehaviorTests.cs`, `DropTests.cs`;
  updates to `EnemyStatsDataTests.cs`, `CombatTests.cs`, `CheckpointTests.cs`.
- `src/Bloomfall.Game/Scenes/` — view sync for flying/burrower positions only
  if the current grid view breaks on non-ground tiles (check in step 3; keep
  thin).

## Dependencies & constraints

- **depends-on:** M3-002-wave-director-twelve-waves — `state: done` ✓ (waves
  5–12 already spawn ash_moth/burrower/spore_thief with pinned stats).
- GDD §10 (roster stats + leak rule), §6/§6.1 (drop rules + table), Appendix B
  (wave 8 = Thief pressure wave). ARCHITECTURE §3.3 (movement archetypes),
  §3.4 (entities: thief steal resolution), §3.5 (DamagePipeline armor,
  targeting), §8 M3b, §3.14 (named RNG streams — `drops`).
- CONSISTENCY_AUDIT: C9 (thief steals a *slotted organ*, converts to bench
  sample, drops on kill), M9 (Siege Bellow knockback is post-MVP).
- Determinism: drop draws only from the named `drops` stream; no unseeded
  `System.Random`; death sweep stays Id-order; integer-only movement math.
- Boundaries: zero Godot APIs in `Bloomfall.Sim`; all numbers in `data/`.
- `RunState` stays fully serializable (M3-003 checkpoint contract).
- Tick order is pinned (M1-003 knowledge): spawn → move → combat → leak →
  defeat → trickle; drops slot into the combat death sweep, nothing reorders.

## Risks & open questions

1. **Husk armor value is not GDD canon** (§10 says only "90 (armored)"). Pin
   in data with a `$comment` tuning note, exactly like the M2-003/M3-002 speed
   pins. Recommended: armor 3.
2. **Thief carry semantics are ambiguous** ("converts to a bench sample;
   dropped on kill"). Recommended resolution (plan adopts): steal → organ
   removed from organism, sample carried by thief; kill → sample guaranteed to
   rack; leak → sample lost. Step 3 may pin differently if C9 reads otherwise.
3. **"First organism line" needs a deterministic definition** for burrower
   surfacing. Recommended: first entry into any organism-occupied tile latches
   `PassedFirstLine`; thereafter normal ground movement.
4. **Checkpoint hash pin churn:** adding RunState fields changes the canonical
   state hash → `CheckpointTests` pins must be updated in the same PR; schema
   stays v1 (envelope documented extensible). Verify no test pins the literal
   hash value elsewhere.
5. **Anti-air flag shape:** `data/organs.json` hum `kind` is a string
   (`sonic_pulse_hits_air_stuns`); prefer an explicit additive `hits_air` bool
   over parsing kind strings. Decide in step 3.
6. **Flying "bezier"** (ARCHITECTURE §3.3) is not expressible on the integer
   tile grid; sim uses the straight-line axis rule, curvature is view-level.
7. **Corruptor poison is already done** (M2-003) — AC 1 only verifies the flag,
   no new behavior work.
8. Soloist sits in `data/enemies.json` with `boss: true` but no wave spawns it
   until M6 — confirm the loader tolerates it (it already does: hp/leak/speed
   present, so it loads as a plain stat-block; keep it that way).

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, pure sim cores; no Node2D).
- **New files:** `EnemyBehaviorTests.cs` (flying straight-line on golden map,
  burrower tunnel/surface, thief steal/flee/kill-drop/leak-loss),
  `DropTests.cs` (first-kill guarantee, fixed-seed 25% rate with exact draw
  count, rack cap/overflow→compost, `drops`-stream-only draws, same-seed
  determinism incl. stream position).
- **Extended files:** `CombatTests.cs` (husk armor arithmetic, armor-0
  identity), `EnemyStatsDataTests.cs` (all 6 MVP enemies + armor/behavior keys
  + `sample_drops` numbers), `CheckpointTests.cs` (updated state hash;
  rack/first-kill/carry survive snapshot→restore), `DeterminismTests.cs`
  (drop sequence identical across dual runs).
- **Manual QA (step 6b):** headless scripted run through wave 8 (Thief wave)
  and a GUI run (stale-assembly checklist: SyncData → build → reload editor →
  run) watching Ash Moths cross walls and Burrowers surface.