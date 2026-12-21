# Knowledge — M1-003 projectiles & corpse piles (2026-12-21)
verified-on: 2026-12-21

Story: M1-003-projectiles-corpse-piles (PR https://github.com/Dmytro-Kupchenko1/towers/pull/8,
merge commit 0ea8515).

Reusable learnings:

1. **Combat tick arithmetic is pinnable and pinned** — golden map vent [12,0], enemy
   march 20 ticks/tile, Thorn charged cooldown 60 ticks: range entry at tile [12,3]
   tick 60, first hit tick 84, second hit/death tick 126 → 20 HP Cinderling dies in
   66 ticks after first shot (≤ 150 = the GDD §10 "~2s" scale at 12 DMG / 1.0 RATE).
   Reuse these pins for any future DPS/balance test (M4-001 graft table, M2-002
   feeding growth).
2. **Six tuning defaults were pinned at planning time because the GDD doesn't fix
   them** — Thorn `rng` = 4 (range tiles), projectile speed = 10 tiles/s, Chebyshev
   distance metric, charged-cooldown convention, pile merge at the trigger tile,
   fizzle-on-dead-target deals no damage. They live in `data/organs.json` (additive
   keys, fail-fast validated) and in code constants — treat them as tuning, not GDD
   canon; revisiting them is a balance pass, not a bug fix.
3. **Pile age semantics** — age timer starts at formation; joins do NOT reset age;
   merged-age rule in code is `Max` (CorpsePileTests docstring says "min" — known
   NIT, fix when M2-001 pins decay/harvest). Piles are inert until M2-001.
4. **Sim.Step combat order is pinned**: spawn → move → combat → leak → defeat →
   trickle (extends the M0-002 march order). Any new per-tick system must slot into
   this order; tests pin it.
5. **Determinism in combat** — no RNG drawn in the combat path here (projectiles are
   straight, targeting is deterministic with Id tie-break); Thorn's `rng` value is a
   data constant. When M3b/M4 add real combat RNG, draw from a named Rng stream
   (`nightmare-target`, `contagion` style) — never unseeded `System.Random`.
6. **TDD deviation pattern that gates accepted** — cycles 6–7 (serializability,
   RNG-free) passed immediately because the shapes were built by construction in
   earlier cycles; the tests still pin the AC contracts. Step 4/6 both accepted this;
   it's fine to write contract-pinning tests that go green immediately when the
   implementation shape was already forced, but document the deviation in impl-report.
7. **Cancel-recovery worked** — a cancelled step-5 dispatch left partial uncommitted
   work on the branch; re-dispatch with "inspect, keep what matches the plan"
   completed cleanly. Keep story branches uncommitted until step 6 so cancellation
   never loses or duplicates commits.