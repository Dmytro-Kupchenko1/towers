# Brief: M3-004-enemy-roster-behaviors

## Story

Implement the full MVP enemy roster behaviors (ARCHITECTURE §8 M3b): Husk armor,
Ash Moth flying, Burrower tunnel+surface, Spore Thief steal/flee, and the §6.1
organ-sample drop system (first-kill guaranteed primary, 25% secondary via the
`drops` RNG stream) with a serializable sample rack. Cinderling (M0) and
Corruptor poison (M2-003) are already live; waves 5–12 already spawn
ash_moth/burrower/spore_thief (M3-002, done). Source:
[story.md](story.md).

## Acceptance criteria

(verbatim from story-plan.md)

1. **Roster data complete.** `data/enemies.json` carries all 6 MVP enemies with
   hp/leak/speed/movement/primary+secondary samples and behavior keys (husk
   `armor`, corruptor `soil_poison`, spore_thief `steals_slotted_organ`); HP/leak
   match GDD §10 (20/2, 90/6, 25/3, 40/4, 50/3, 30/2); speeds are the M2-003/
   M3-002 tuning pins (3.0/1.5/3.5/2.0/1.5/4.0 t/s). `EnemyStatsDataTests` validates.
2. **Husk armor.** `EnemyStats.Armor` (data `armor`, default 0);
   `DamagePipeline.Apply`: `Hp -= max(0, dmg − armor)`. Armor value is tuning —
   pin in data (recommended 3 vs Thorn's 12).
3. **Ash Moth — Flying.** `FlyingMovement.NextTile` implemented: straight-line
   steps to Heartwood ignoring walls/blocked tiles, integer math, axis rule
   (larger |delta| first, X wins ties). Test on golden map.
4. **Burrower — tunnel + surface.** Ignores organism/branch blocking; first
   entry into an organism-occupied tile latches `PassedFirstLine`, then normal
   ground flow-field movement (surfaces at second line or deeper).
5. **Spore Thief — steal/carry/flee/drop.** Entering a Mature organism's tile
   steals its first slotted organ (C9), removes it, flees (reverse flow-field);
   kill → carried sample guaranteed to rack; leak → sample lost. Serial carry
   state on `Enemy`.
6. **Drop system + rack.** Serial `SampleRack` on `RunState`; run start seeds
   Thorn + Lure; cap 6, overflow → 5 Compost each; first kill of type →
   guaranteed primary; repeat kill → 25% secondary drawn only from the `drops`
   stream; same seed → identical drops + stream position.
7. **Anti-air targeting.** `Targeting` gains data-driven air eligibility:
   `hits_air` organs (Hum) target flying; ground-only organs don't. Burrower
   targeting stays M4.
8. **Suite green + pins updated.** Both test projects pass; `CheckpointTests`
   state-hash pin updated for new RunState fields (schema stays v1); manual:
   headless wave-8 + GUI flight/burrow watch.

## GDD excerpts

**§10 Enemies (The Ashen)** — roster table rows (HP | Speed | Leak | Behavior):
- Cinderling: 20 | Fast | 2 | Fast swarm, leaves small corpse piles
- Husk: 90 (armored) | Slow | 6 | Slow armored tank — counter: Acid (Spit), crit (Eye)
- Ash Moth: 25 | Fast | 3 | Flying, ignores branches — counter: Hum/Stalk (anti-air only)
- Burrower: 40 | Medium | 4 | Tunnels past first organism line — counter: Eye + Rootlock
- Corruptor: 50 | Slow | 3 | Poisons soil tiles as it walks (pure Rot: no Compost, no Fertility)
- Spore Thief: 30 | Very fast | 2 | Steals a slotted organ from a Mature organism (converts to a bench sample; dropped on kill) and flees
- Leak rule: enemy reaching Heartwood deals leak damage to Sap Level, is consumed. Heartwood starts at 100 Sap Level.
- (Soloist 300/Slow/25 boss = M6-001; Siege Bellow 120/Slow/5 knockback = post-MVP, audit M9.)

**§6 Organ Samples (drop rules):**
- First kill of each enemy type per run → guaranteed sample of that type's primary organ.
- Repeat kills: 25% chance to drop the enemy's secondary organ.
- Run start: bench rack holds two free samples (Thorn, Lure).
- Sample rack cap: 6. Overflow converts to 5 Compost each. Samples lost on run end.

**§6.1 drop table (enemy → primary/secondary):** Cinderling Thorn/Lash · Husk
Spit/Rootlock · Ash Moth Hum/Lure · Burrower Rootlock/Eye · Corruptor
Spit/Leech · Spore Thief Lure/Beacon · (Siege Bellow Hum/Leech; Soloist: any two
table organs the player is missing). These match `data/enemies.json`
`sample_drops` — data is the source for code.

**Appendix B wave 8:** "4 Spore Thieves, 8 Cinderlings, 3 Husks" — pressure
wave, thieves steal a slotted organ from a Mature organism and flee (first
forced graft decision under fire).

## Architecture constraints

- **§3.3 Movement archetypes:** `Ground` follows flow field, reroutes around
  Maws; `Flying` (Ash Moth): ignores grid, direct bezier to Heartwood;
  `Burrower`: tunnels — ignores organism/branch blocking, resurfaces after
  passing the first organism line; `Boss` (Soloist): ignores branches (M6).
  Unreachable-tile policy: sealed lanes → beeline to Heartwood (walls redirect,
  never freeze).
- **§3.4 Entities:** Enemy carries §10 stats + behaviors (Corruptor poison
  trail, Thief steal+flee). **Thief resolution (C9):** steals a *slotted organ*
  from a Mature organism — converts to a bench sample on the rack, dropped by
  the Thief on kill.
- **§3.5 Combat:** `DamagePipeline`: armor reduction (Husk), DoT (M2 leftover),
  crit (M4), Leech conversion (M2 leftover). `Targeting`: ground/air
  eligibility (Stalk/Hum-family anti-air).
- **§3.14 RNG:** named streams `drops`, `wild-graft`, `rot-feed`,
  `nightmare-target`, `contagion`; seeded Rng, no unseeded `System.Random`;
  rule code uses only + − × ÷ sqrt + table lookups.
- **§8 M3b:** "Enemies & dreams: all 6 MVP enemy behaviors (fast swarm, armored,
  air, burrow, steal, poison — Siege Bellow's knockback roar is post-MVP)".
- **§5 checkpoint (M3-003):** RunState fully serializable; versioned JSON
  envelope v1 captures all RunState properties + six RNG positions.
- Boundaries: `Bloomfall.Sim` is net8.0, zero Godot deps; numbers live in
  `data/`; tick order pinned: spawn → move → combat → leak → defeat → trickle.

## Consistency notes

- **C9 (v1.2):** Spore Thief steal target — §10/Appendix B "Organ Sample" vs
  §6/C.8 slotted-organ mechanic resolved: Thief steals a **slotted organ** from
  a Mature organism; converts to a bench sample on the rack; drops on Thief
  kill. (Drives AC 5.)
- **M9 (v1.3):** M3b behavior list — Siege Bellow's knockback roar is
  **post-MVP**; M3b behaviors = fast swarm, armored, air, burrow, steal,
  poison. (Siege Bellow out of scope.)
- Nothing else in CONSISTENCY_AUDIT.md touches enemies/drops/armor.

## Knowledge

Tag-matched (`systems:` grep) + content-relevant entries:

- `PROGRESS/knowledge/2026-12-m3-003-runstate-snapshot-restore.md`
  (sim/core, sim/waves, sim/combat, persistence): checkpoint envelope v1 captures
  all RunState props + six RNG positions; **the five §3.14 named streams start
  unused — "stochastic systems draw from them in M3-004+" — this story is the
  first consumer of `drops`**; Rng has state export/import; adding RunState
  fields changes the state hash → update CheckpointTests pins; `--filter`
  substring over-matches (`Rng` hits `CombatPath_DrawsNoRng`) — use exact names.
- `PROGRESS/knowledge/2026-12-m3-002-wave-director.md` (waves, economy):
  waves 5–12 roster pinned in data (ash_moth/burrower/spore_thief/soloist stats
  are invented tuning, `$comment` provenance); wave-5 scripted completion tick
  2677; leak-only arithmetic pins; no live GUI playthrough possible yet
  (BACKLOG-005 QA harness pending) — scripted pins carry M3 QA.
- `PROGRESS/knowledge/2026-12-m1-003-projectiles-corpse-piles.md` (combat,
  content-matched): combat tick order pinned spawn→move→combat→leak→defeat→
  trickle; **combat path currently draws no RNG** — drops add the first kill-path
  draws, keep them in the `drops` stream only; Thorn pins: 12 DMG, rng 4,
  projectile 10 t/s, 20-HP Cinderling dies in 66 ticks; tuning defaults live in
  data with fail-fast validation.

## Touchpoints

- `data/enemies.json` — roster stats, behavior flags (husk `armor` new), `sample_drops` block (drop numbers source).
- `data/organs.json` — additive `hits_air` flag on Hum (anti-air).
- `src/Bloomfall.Sim/Entities/Enemy.cs` — `EnemyStats.Armor` (trailing optional); `Enemy` carry state + `PassedFirstLine`.
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `FlyingMovement`/`BurrowerMovement` impls (currently NotSupportedException stubs).
- `src/Bloomfall.Sim/Combat/DamagePipeline.cs` — flat armor subtraction (TODO M3b marker is here).
- `src/Bloomfall.Sim/Combat/Targeting.cs` — air eligibility (TODO M3b marker; `stats` param already reserved for it).
- `src/Bloomfall.Sim/Core/Sim.cs` — archetype dispatch (hardcoded `GroundMovement` at the movement step), thief steal/flee, drop resolution in the Id-order death sweep.
- `src/Bloomfall.Sim/Core/RunState.cs` — `SampleRack` + first-kill set (serializable).
- `src/Bloomfall.Sim/Run.cs` — enemies.json loader (armor/steal flags), rack init Thorn+Lure.
- `src/Bloomfall.Sim/RunCheckpoint.cs` — new RunState fields flow into v1 envelope; hash pin update.
- New `src/Bloomfall.Sim/Economy/SampleRack.cs` (rack cap 6, overflow→5 compost, first-kill/25% rules drawing `drops`).
- `tests/Bloomfall.Sim.Tests/` — new `EnemyBehaviorTests.cs`, `DropTests.cs`; update `EnemyStatsDataTests.cs`, `CombatTests.cs`, `CheckpointTests.cs`, `DeterminismTests.cs`.

## Verification commands

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
dotnet run --project tools/SyncData          # before any Godot run/export
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .   # smoke, kill after a few seconds
```

GUI QA (step 6b): SyncData → `dotnet build` → restart/reload Godot editor → run
(stale-assembly checklist). Single test: `dotnet test tests/Bloomfall.Sim.Tests --filter <ExactClassName>`.