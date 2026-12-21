---
story-key: M1-003-projectiles-corpse-piles
step: 2
subject: story.md + story-plan.md
subject-revision: 20f558c + 0385b37a + b24e4755 (HEAD 20f558c; story.md sha256 prefix 0385b37a; story-plan.md sha256 prefix b24e4755; computed at dispatch time)
evaluated-at: 2026-12-21 16:09
---

# Story Evaluation: M1-003-projectiles-corpse-piles

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story, context, draft ACs, and the
   M2-001 deferral constraint; story-plan.md adds a faithful restatement, 9 concrete ACs,
   explicit scope in/out, touchpoints, dependencies/constraints, 10 risks/open questions,
   and a test strategy. Nothing material is missing.

2. **Testability — PASS.** Every AC maps to a named test in the suggested strategy:
   data integrity (AC 1), nearest/tie-break/flying-eligibility targeting (AC 2), pool reuse
   + fizzle (AC 3), exact 12 DMG + stub no-ops (AC 4), pinned tick arithmetic with a
   ≤150-tick bound (AC 5), solo/merge/join/age/diagonal/same-tick-Id-order piles (AC 6),
   JSON round-trip (AC 7), dual-sim determinism (AC 8), named regression suites (AC 9).
   All are `dotnet test`-verifiable in `tests/Bloomfall.Sim.Tests`; the optional headless
   check is correctly marked optional (no `Bloomfall.Game` changes).

3. **GDD alignment — PASS.** Verified against the sources:
   - Cinderling 20 HP / leak 2 / Fast: GDD §10 line 211 and `data/enemies.json`
     (`hp: 20`, `leak_damage: 2`, `speed_tiles_per_sec: 3.0`, `movement: "ground"`).
   - "~2s kill" reference scale: GDD §10 line 220 ("one Bulb+Thorn (~12 DPS) kills a
     Cinderling in ~2s") and Appendix A line 304 (12 DMG at 1.0 RATE baseline) — matches
     `data/organs.json` thorn `dmg: 12 / rate: 1.0` (the only GDD-pinned organ stats).
     The 12+12 ≥ 20 second-hit arithmetic and the ≤150-tick bound honor "~2s" (continuous
     math 20/12 ≈ 1.67 s).
   - Corpse pile rule: GDD §7.1 line 146 ("die within 1 tile of 2+ others form a corpse
     pile", 45s decay timer) and Appendix B tutorial line 419 ("first 3 Cinderlings die →
     corpse pile forms") — the plan's "Chebyshev ≤ 1 of 2+ existing deaths, members
     summed, ≥3 total" reading is a faithful formalization; solo corpses as 1-member
     entries is the consistent member-count interpretation.
   - Decay/harvest numbers (8 Compost/+4%, Sickle 12, age-prorated Fertility, 90s Rot,
     Maw 1.5×) correctly deferred to M2-001 per §7.1; piles inert here matches the story
     constraint.
   - Thorn `rng`/`projectile_speed` are genuinely unpinned in the GDD (Appendix A gives
     RNG only for hybrids, e.g. Brambspitter RNG 5); treating them as `$comment`-marked
     tuning defaults follows the M1-002 knowledge #2 precedent (non-Bulb frame costs)
     and the `data/organs.json` `$comment` convention. `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape`
     only checks top-level shape (`organs` key present), so additive per-organ keys stay
     green — verified in the test source.
   - No CONSISTENCY_AUDIT contradictions apply (C10 Lantern 2-tile radius is M5 scope;
     the plan correctly notes M2-001/Lantern should reuse the pinned distance metric).

4. **Architecture alignment — PASS.** `src/Bloomfall.Sim/Combat/` exists and is empty
   (`.gitkeep` only), matching the §2 layout (`DamagePipeline.cs`, `Targeting.cs` land
   there). `Projectile.cs`/`CorpsePile.cs` in `Entities/` and the `RunState` additions
   match §3.4 (Projectile pooled straight; CorpsePile = position/member count/age timer)
   and §3.5 (DamagePipeline armor/DoT/crit/Leech hooks; Targeting ground/air eligibility).
   Sim stays net8.0 with zero Godot refs (enforced by `ArchitectureTests`); numbers live
   in `data/`; `RunState` stays fully serializable (§1/§5 mercy checkpoint contract), with
   the pool correctly kept Sim-side and only in-flight projectiles serialized.

5. **Scope — PASS.** One coherent story exactly matching ARCHITECTURE §8's M1 row
   ("Root Node placement, Bulb+Thorn, projectiles, corpse piles"); M1-002 dependency is
   `state: done` (PR #7, merge 5c91e5d — verified in the M1-002 story frontmatter and
   knowledge entry). Out-of-scope list is explicit (decay/harvest M2-001, samples M4,
   hybrids M4, statuses M3b/M4/M5, air targeting M3b, kill ledger M2-002+, views M1-004,
   wave director M3-x). No hidden mega-feature.

6. **Determinism — PASS.** The M1-003 combat path draws no RNG: target ties break to
   lowest enemy Id, same-tick deaths resolve in Id order, cooldown/travel are pure
   arithmetic (`+ − × ÷`, no transcendentals — ArchitectureTests-enforced). §3.14 named
   streams are untouched; the plan correctly requires a new named stream if a future
   story adds stochastic targeting (M1-002 knowledge #5).

## Open questions — step-2 confirmations

1. **Thorn `rng` default 4** — CONFIRMED. GDD pins no base-Thorn range; hybrid Thorn
   family clusters at RNG 4–6, so 4 is a sane mid-point, marked in `$comment` and flagged
   for the M4/balance pass. Same data convention as M1-002's non-Bulb frame costs.
2. **Projectile speed 10 tiles/sec** — CONFIRMED. Unpinned in GDD; at rng 4 travel is
   ≤0.4 s vs Cinderling's 3.0 tiles/s, so the "~2s" scale stays dominated by the 1.0 RATE
   period as the plan claims. Data key, flagged.
3. **Chebyshev distance** — CONFIRMED. GDD defines neither "within 1 tile" nor "RNG —
   range in tiles" with a metric; one metric (Chebyshev ≤ 1 / ≤ rng) for both pile
   adjacency and target range is defensible and consistent with the 8-neighbour reading
   of "within 1 tile". Manhattan fallback is acceptable if the implementer prefers it,
   but Chebyshev is the better default for a grid game; pin it in tests either way.
4. **Cooldown convention (charged, full period)** — CONFIRMED. Shots at t₀ and t₀+1.0 s
   give kill ≈ t₀+1.0 s + travel (~1.3–1.5 s from first shot), closest to GDD "~2s".
   The immediate-first-shot alternative is acceptable; the timing test must pin whichever
   is chosen (the plan already requires this).
5. **Merge position = triggering death's tile** — CONFIRMED. GDD silent; deterministic,
   simple, and consistent with "deaths within 1 tile merge into one pile". Age timer
   starts at first formation and is never reset by joins — correct for M2-001's 45s/90s
   timers.
6. **Fizzle rule** — CONFIRMED. GDD silent; no-damage fizzle with pool release is the
   simple deterministic default, and the overkill-fizzle observation (12 DMG vs 20 HP,
   third shot on a dying target) is accurate and harmless.

## Notes for implementer

- **Step order:** the pinned order (spawn → move → combat → leak → defeat → trickle)
  inserts combat between move and leak so deaths resolve before leak — verified against
  the current `Sim.cs` order (spawn → move → leak → defeat → trickle, with the leading
  Defeat early-return and heartwood-null guard preserved). Combat running on every
  non-Defeat tick (including Scouting if spawns were queued) matches existing move/leak
  behavior; tests set `RunPhase` directly until M3-001 (M1-001 knowledge #2).
- **`EnemyStats` movement field:** only `cinderling` currently has hp/leak/speed in
  `data/enemies.json`, so it is the only spawnable type in M1-003 (`Run.cs` skips types
  without those keys); default its movement to `"ground"`. `ash_moth`/`burrower` have
  movement keys but no HP → untestable as real flyers; the inline `movement: "flying"`
  enemy in the targeting test (plan Risk 8) is the right seam.
- **Golden-map arithmetic sanity (M1-002 knowledge #4):** root nodes [11,7]–[13,9],
  Heartwood [12,8], north vent [12,0]. From the north vent at 3.0 tiles/s, a Cinderling
  enters Chebyshev-4 range of the nearest root node ~1 s after spawn; first shot ≈ t+1 s,
  death ≈ t+2.3–2.4 s from spawn — consistent with the "~2s" scale and the 150-tick
  bound from first shot.
- **Serialization edge:** after a mercy-checkpoint round-trip the Sim-side pool is empty
  while `RunState.Projectiles` may hold in-flight projectiles; the first fire must
  allocate from the (empty) pool rather than assume pool state survived.
- **Knowledge carry-over:** M1-002 #1 (temp-data-root helpers must copy the new
  `organs.json` keys' expectations), #2 (tuning-default `$comment` marking), #5
  (named-stream rule for any future RNG), #6 (state bumps dirty story.md — hashes already
  account for it). M1-001 #2 (phase set directly in tests) applies to combat tests.
- Regression suites named in AC 9 all exist (`PlantingTests`, `EconomyTests`,
  `EnemyMarchTests`, `SimTests`, `RunDataRootTests`, `ArchitectureTests`); `EnemyStats`
  inline constructions in `Run.cs` and `EnemyMarchTests` are the only expected edits
  outside new files.