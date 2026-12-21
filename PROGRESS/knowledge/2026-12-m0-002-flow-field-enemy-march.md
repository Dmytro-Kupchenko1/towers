# Knowledge — M0-002 flow field + enemy march (2026-12-20)
verified-on: 2026-12-20

Story: M0-002-flow-field-enemy-march (PR https://github.com/Dmytro-Kupchenko1/towers/pull/2, branch sdlc/M0-002-flow-field-enemy-march).

Reusable learnings:

1. **Float-exact march timing** — Cinderling speed 3.0 tiles/sec at 60 Hz means
   `3.0f * (1f/60f) ≈ 0.050000004`; sequential accumulation crosses 1.0 exactly on
   tick 20 (0.9500001669 after 19, 1.0000001192 after 20) → 20 ticks per tile, no
   epsilon needed. Wave-1 pins: spawns release at ticks 1/30/…/150 (0-indexed due ticks,
   `DueTick <= tick`), 8-tile march from vent_north [12,0] → first leak tick 160,
   all 6 leaked by tick 309, SapLevel 100 → 88 (leak dmg 2 each).
2. **Sealed-lane testing gotcha** — sealing a single column x=12 (y 0–7) on the golden
   24×16 map does NOT isolate vent_north: columns 11/13 stay open, BFS distance is 10
   via tie→+X. For a true unreachable-tile test seal x ∈ {11,12,13}, y 0–7 (24 tiles)
   and pre-assert `Distance([12,0]) == int.MaxValue`. Beeline stepping: larger |delta|
   axis first, X before Y on ties; `Vec2i.Orthogonals` order is (+X, −X, +Y, −Y).
3. **RunState shape** — `SapLevel` is mutable sim state initialized from map data
   (default 100); the immutable `Heartwood` record keeps its starting value. Enemies
   serialize in RunState (mercy checkpoint/replay depend on it); `Vec2i` round-trips.
4. **Data conventions** — Cinderling stats additive in `data/enemies.json`
   (hp 20, leak_damage 2 from GDD §10; speed 3.0 and 30-tick spawn interval are NEW
   M0 tuning values, flagged as such); wave-1 composition (6 Cinderlings, vent_north)
   in `data/waves/heartwood.json` keeping the top-level `waves` key. ArchitectureTests
   guards enforce these shapes.
5. **Known nits (deferred)** — per-tick `GroundMovement` allocation; `NextStep`
   goal-tile edge case; `tools/SyncData` must run before any Godot export build to
   copy the updated data/. Cycle-7 test name drifted from plan wording (documented).
6. **Process note** — step 6 reviewer set story state `done` at PR-open time; correct
   state for an open PR is `in test` until the merge is confirmed (`gh pr view`).