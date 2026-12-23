# 2026-12 — M3-004-enemy-roster-behaviors: Enemy roster archetypes + sample drops

verified-on: 2026-12-23
systems: sim/entities, sim/combat, sim/core, sim/waves, data/enemies, data/organs

Story: M3-004-enemy-roster-behaviors (full lane, daytime, PR #16, merged 2026-12-23).

Learnings:

1. **Movement is archetype dispatch:** `Sim.cs` dispatches cached-static
   `GroundMovement` / `FlyingMovement` / `BurrowerMovement` per enemy `movement`
   key; new enemy types need a dispatch entry (Soloist stays `"ground"` until
   M6-001). Flying = straight-line axis rule on the integer tile grid, ignoring
   lane walls and targeting Heartwood directly — ARCHITECTURE §3.3's "bezier"
   curvature is view-level, not sim math.
2. **Husk armor is a tuning pin, not GDD canon:** `DamagePipeline` applies flat
   reduction `max(0, dmg − armor)` with an armor-0 identity; armor 3 lives in
   `data/enemies.json`. 12×1.25=15 → 15−3=12 per hit is the pinned arithmetic
   (impl-plan Decision 1).
3. **Burrower latch:** `PassedFirstLine` latches on first entry to an
   organism tile; the burrower tunnels beneath the line and surfaces at the
   latched tile. Bare (no-organ) plants still count as the line.
4. **Spore Thief steal/flee/carry:** steals a slotted organ on contact (empties
   the slot), sets `CarriedSample`, flees via reverse flow field from
   `FleeFromTile`; flee clears when distance > steal distance (deterministic
   end rule prevents wave-completion stalls). Leak loses the carry; kill drops
   the carried sample plus the type drop rules.
5. **Drops:** `ResolveDrops` — first kill of a type guarantees its primary
   sample; repeat kills draw exactly once from the `drops` stream (25%
   secondary). Sample rack caps at 6; overflow converts to compost (5 each).
   Run-start rack is ["thorn","lure"]. `Samples` + `FirstKilledTypes` are new
   RunState properties — the checkpoint envelope went 17→19 properties, schema
   still v1 (`Capture_ProducesVersionedEnvelope` property-list pin is the real
   churn point; no literal hash pins exist).
6. **Anti-air is data-driven:** organs carry an additive `hits_air` bool
   (hum only); `Targeting` air-eligibility reads it — no parsing of `kind`
   strings. Burrowers stay untargetable until M4.
7. **Gotchas:** `CombatPath_DrawsNoRng` had to be rewritten as a single-kill
   isolated run (wave-1 multi-kill now draws the drops stream); enemy Ids are
   cumulative across waves — QA wave-probe arithmetic must account for it;
   throwaway Boot patches for QA need `git checkout --` revert after each run.
