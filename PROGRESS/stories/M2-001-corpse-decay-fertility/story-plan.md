---
story-key: M2-001-corpse-decay-fertility
step: 1
subject: story.md
subject-revision: f75cd7a + bebabe36
produced-at: 2026-12-22 07:19
---

# Story Plan: M2-001-corpse-decay-fertility

## Restated story

As a developer, I want corpse piles to decay on the GDD §7.1 timer into Compost and
Fertility, and over-age into Rot tiles, so the rot half of the fertility gamble exists.

Piles exist but are inert (M1-003 shipped formation/merge/aging only). This story makes
them live: a pile left alone banks resources at the 45 s decay mark, becomes a toxic Rot
tile at 90 s, and rot tiles start the C.1 toxic-soil clock on organisms standing on them.
A sim-side Sickle harvest seam (the tool belt itself is M2-002) converts piles to Compost
with age-prorated Fertility per CONSISTENCY_AUDIT C4. Fertility bands become queryable so
M2-002 growth and the later Maw can consume them.

Canon numbers (GDD §7.1 lines 146–150, `data/fertility.json`): decay 45 s → +8 Compost
+4% Fertility per pile; Sickle harvest → 12 Compost + (age/45 s) × 4% Fertility capped
+4% (C4); pile surviving 90 s (or a season turn) → Rot tile, Sickle clears it for 12
Compost; Maw eats piles/rot within 1 tile at 1.5× decay Compost rate, no Fertility.

## Acceptance criteria

1. **Decay grant (45 s, one-shot).** `CorpseDecaySystem`: when a pile's `AgeSeconds`
   crosses `decay_seconds` (45, from `data/fertility.json` `corpse_pile.decay_seconds`),
   grant `decay_banks_compost` (8) to `RunState.Compost` and `decay_fertility_gain`
   (0.04 = +4%) to `RunState.Fertility` exactly once; the pile transitions to a
   `Decaying` state and persists (it is NOT consumed — ARCHITECTURE §3.4 state machine
   Fresh → Decaying → RotTile). Test: drive ticks past 45 s, assert wallet/meter deltas
   and that the grant fires exactly one time; multiple piles decaying on the same tick
   resolve in `CorpsePiles` list order (deterministic).
2. **Rot conversion (90 s).** A pile reaching `rot_threshold_seconds` (90) without being
   harvested is removed from `RunState.CorpsePiles` and a `RotTile` (new serializable
   entity, `RunState.RotTiles` list — list-scan, no dictionary keys, matching the
   `Organisms` convention) is placed on the pile's tile. If a rot tile already exists on
   that tile, no duplicate is added. Test: age a pile past 90 s, assert pile removed,
   rot tile present at the same tile; idempotent on an occupied tile.
3. **Rot tile poison (C.1 toxic soil, 10 s consecutive).** An organism whose tile holds a
   rot tile accumulates consecutive seconds on it; at 10 consecutive seconds the C.1
   toxic-soil trigger fires and is exposed sim-side (e.g. `ToxicSoilTriggered` flag +
   remaining-seconds countdown, mirroring the §3.7 `CravingKind`/`MutationCountdown`
   exposure pattern). Stepping off resets the counter. The Feral mutation itself is
   M5-001 — this story ships the timer and trigger state only, no mutation, no HP damage
   (organisms have no HP in M1-002; see Risks #3). Test: place an organism on a rot tile,
   tick 10 s → trigger fired; remove/replace the rot (or move the organism) → counter
   resets to 0.
4. **Sickle harvest seam (prorated Fertility, C4).** A sim-side harvest command
   (`Sim.HarvestCorpsePile(tile)` with a `HarvestRejection` enum mirroring the
   `PlantRejection` first-failure pattern): on a Fresh or Decaying pile at the tile,
   grant `sickle_banks_compost` (12) Compost and
   `min((AgeSeconds / decay_seconds) × decay_fertility_gain, sickle_fertility_cap)`
   Fertility (cap 0.04 = full 4%); the pile is cleared. On a rot tile: 12 Compost, no
   Fertility (§7.1 line 149 — Sickle clears rot for 12 Compost; no Fertility contribution
   is specified). Empty tile → deterministic rejection. Legal in Combat and Tending
   (commands apply immediately in Tending, ARCHITECTURE §3.1), rejected in Scouting.
   Test: proration at age 0 s → +0%, 15 s → +1.333% (tutorial beat C3: ~+1%, 20%→21%),
   44 s → +3.911%, 45 s and 90 s (Decaying) → +4% (cap); rot-tile harvest → 12 Compost
   only; empty tile → rejection reason.
5. **Fertility band multipliers.** `FertilityMeter` (or config beside it) computes a
   `GrowthMultiplier` from `data/fertility.json` `fertility_bands`, first-match-wins on
   `[min, max)` with the last band inclusive of 1.0: 0.0–0.2 → ×1.0, 0.2–0.4 → ×1.25,
   0.4–0.6 → ×1.5, 0.6–0.8 → ×2.0, 0.8–1.0 → ×2.0. Exposed for M2-002 growth and the
   Maw (later stories); nothing consumes it yet. Test boundaries: 0.19 → ×1.0,
   0.2 → ×1.25, 0.39 → ×1.25, 0.4 → ×1.5, 0.59 → ×1.5, 0.6 → ×2.0, 0.61 → ×2.0,
   0.8 → ×2.0, 1.0 → ×2.0.
6. **Config load, fail-fast.** `EconomyConfig` (or a sibling record) loads the
   `corpse_pile` keys (`decay_seconds`, `rot_threshold_seconds`, `decay_banks_compost`,
   `decay_fertility_gain`, `sickle_banks_compost`, `sickle_fertility_prorated_by_age`,
   `sickle_fertility_cap`, `survives_season_turn_becomes_rot`), the `maw` keys
   (`eat_radius_tiles`, `eat_decay_rate_multiplier`, `eat_fertility_gain`), and
   `fertility_bands` from `data/fertility.json`, reusing the existing
   `MapLoadException` missing/invalid-key contract. Missing keys fail loudly (same
   pattern as M1-001's `sap_trickle_seconds`). Test via the `MakeTempDataRoot` temp-copy
   pattern in `EconomyTests`: golden data loads with exact values; a stripped key throws.
7. **Maw eating hook (stub).** A sim-side stub: piles/rot tiles within
   `eat_radius_tiles` (1, Chebyshev) of a Maw position are eaten at
   `decay_banks_compost × eat_decay_rate_multiplier` = 8 × 1.5 = 12 Compost each, with
   `eat_fertility_gain` (0.0) Fertility. No Maw enemy/frame exists yet (frames land M6);
   the stub is a callable seam with pinned data-driven numbers. Test: stub-eat a pile and
   a rot tile → 12 Compost each, +0 Fertility, tiles cleared; out-of-radius pile untouched.
8. **Merge-age doc fix + pin.** Fix the known NIT (knowledge entry M1-003): the code rule
   is formed-pile joins take `Max` of formed ages (formation clock survives joins), young
   merges (no formed pile) start the timer at 0; `CorpsePileTests` docstring ("min") and
   the `CorpsePile` class doc ("merge takes the min") are wrong. Correct both docs to
   match code and pin the behavior with tests (formed join → Max age; young merge → 0).
9. **Determinism.** Decay/harvest/rot/poison are pure arithmetic (+ − × ÷, table
   lookups), no RNG drawn (AGENTS.md §sim contracts; the single-stream `Rng` is untouched
   — named rot-feed stream lands with M5-002, see Risks #6). Two runs, same seed, same
   scripted kills/harvests → identical `RunState` (compost, fertility, piles, rot tiles).
   `RunState` stays fully serializable (`RotTiles` is a plain list). Test: twin-run
   equality assertion.
10. **Build + existing suite green.** `dotnet build BLOOMFALL.sln` succeeds;
    `dotnet test tests/Bloomfall.Sim.Tests` passes including all pre-existing
    `CorpsePileTests` / `EconomyTests` (no regressions to M1-003 formation/merge pins or
    M1-001 wallet/meter pins).

## Scope

**In:**
- `CorpsePile.State` (Fresh → Decaying → RotTile, ARCHITECTURE §3.4) + one-shot decay
  grant at 45 s; rot conversion at 90 s.
- New `RotTile` entity + `RunState.RotTiles`; rot-tile poison: 10 s consecutive counter on
  organisms, C.1 toxic-soil trigger fired/exposed (mutation is M5-001).
- Sickle harvest sim seam: 12 Compost + C4 age-prorated Fertility (cap 4%), pile cleared;
  rot tiles cleared for 12 Compost; `HarvestRejection` enum.
- `FertilityMeter.GrowthMultiplier` from `fertility_bands` (exposed, unconsumed).
- `EconomyConfig` extension: `corpse_pile` / `maw` / `fertility_bands` keys, fail-fast.
- Maw eating stub (1.5× decay compost rate = 12, no Fertility).
- Merge-age docstring fix (min → Max/0) + pin tests.
- Determinism twin-run test; `RunState` serialization kept intact.

**Out:**
- ToolBelt, Sickle cooldown/range/UI, Maren attunement (M2-002).
- Feeding (10 Compost/stage), growth stages, over-feed trigger (M2-002 / C.1).
- Corruptor enemy + soil-poison trail (M2-003; Corruptor poison = pure Rot, no
  Compost/Fertility per v1.3 changelog).
- Feral mutation resolution of the toxic-soil trigger, Gnasher/Leacher (M5-001);
  contagion/lantern (M5-002); nightmare guard >80% full wave (M5-003).
- Full Maw frame/behavior/pathing reroute (M6); boss collapse 60 / Feral kill dumps 15
  Compost (later economy stories).
- Season-turn rot hook: `survives_season_turn_becomes_rot` is loaded and exposed, but no
  season turns exist (Heartwood is Eternal Summer; WaveDirector lands M3-002).
- Phase state machine / Tending freeze (M3-001): decay ticks on the existing Step cadence
  (every tick, Defeat-only gate) exactly like pile aging does today; the "corpses only age
  and rot within combat waves" freeze (ARCHITECTURE §3.1) arrives with M3-001.
- Auto rot-bloom under corpses when Fertility >60% (§7 line 142 fantasy text) — M2-001
  ships over-age rot only (see Risks #4).

## Touchpoints

- `src/Bloomfall.Sim/Entities/CorpsePile.cs` — add `State` (Fresh/Decaying/RotTile); fix
  class doc (min → Max/0).
- `src/Bloomfall.Sim/Entities/RotTile.cs` — new entity (`Tile`; serializable).
- `src/Bloomfall.Sim/Entities/Organism.cs` — rot-standing counter + toxic-soil trigger
  exposure fields.
- `src/Bloomfall.Sim/Economy/EconomyConfig.cs` — load `corpse_pile` / `maw` /
  `fertility_bands`; fail-fast contract.
- `src/Bloomfall.Sim/Economy/FertilityMeter.cs` — band lookup / `GrowthMultiplier`.
- `src/Bloomfall.Sim/Economy/CorpseDecaySystem.cs` — new system (decay grant, rot
  conversion, poison tick, Maw-eat stub live here or as a small `MawEatStub`).
- `src/Bloomfall.Sim/Core/Sim.cs` — step order: decay step slots after CombatStep
  (piles aged + new deaths recorded) and before leak; `HarvestCorpsePile` seam;
  `HarvestRejection`.
- `src/Bloomfall.Sim/Core/RunState.cs` — `RotTiles` list.
- `src/Bloomfall.Sim/Core/GameCommand.cs` — harvest command/rejection types (same seam
  file as `PlantRejection`; M1-004's InputMapper will emit it).
- `src/Bloomfall.Sim/Run.cs` — wire new config into Sim.
- `data/fertility.json` — keys already present; no data edits expected (verify only).
- `tests/Bloomfall.Sim.Tests/` — new `CorpseDecayTests.cs`; extend `EconomyTests.cs`
  (config load), `CorpsePileTests.cs` (doc fix + merge-age pin).
- Post-merge: `PROGRESS/knowledge/` entry; `PROGRESS/INDEX.md` state flip (orchestrator).

## Dependencies & constraints

- **Dependency:** `depends-on: [M1-003-projectiles-corpse-piles]` — `state: done` (PR #8,
  merged 0ea8515 per knowledge). Satisfied; no ordering risk.
- **GDD §7.1 (lines 146–150):** decay 45 s → 8 Compost + 4% Fertility; Sickle 12 Compost +
  prorated Fertility; 90 s/season turn → Rot tile (Sickle clears for 12); Maw 1.5× decay
  rate, no Fertility. Growth band table (lines 154–160) → `fertility_bands`.
- **GDD C.1 (line 482):** toxic soil = 10 consecutive seconds on a Rot tile (Fertility
  >60% zones) begins mutating; stepping off resets.
- **ARCHITECTURE §3.1:** Tending freeze semantics (zero tick advancement; "corpses only age
  and rot within combat waves") — freeze lands M3-001; M2-001 inherits current cadence.
- **ARCHITECTURE §3.4:** CorpsePile states Fresh → Decaying → RotTile; RotTile = 10
  consecutive seconds → C.1 trigger, counter resets; Corruptor creates rot directly (M2-003).
- **ARCHITECTURE §3.6:** CompostWallet (decay 8/pile +4%, Sickle 12, Maw 1.5× no Fertility);
  FertilityMeter 0–100 with bands ×1.0/×1.25/×1.5/×2.0.
- **CONSISTENCY_AUDIT C4:** proration = (age/45 s) × 4%, capped +4%; fresh harvest ≈ +0%.
  **C3:** tutorial beat 3 harvests a fresh pile (~15 s → +1% Fertility, 20%→21%) — the
  proration formula must reproduce this. **C7:** toxic soil is a live tutorial trigger.
- **Determinism:** seeded `Rng` per-system streams; M2-001 draws no RNG (pure arithmetic).
  `RunState` fully serializable (mercy checkpoint / replay).
- **Boundaries:** zero Godot API in `Bloomfall.Sim`; all numbers from `data/fertility.json`
  (no C# literals); Fertility is the run-wide meter on `RunState` (0–1 fraction), not
  per-tile; Compost is an integer wallet.

## Risks & open questions

1. **Decay consumption vs persistence (pin).** §7.1 "left to decay: banks 8 Compost and
   adds +4% Fertility" plus "90 s+ alive → Rot tile" plus the ARCHITECTURE §3.4 three-state
   machine imply: the 45 s decay grant is one-shot and the pile persists through Decaying,
   then converts to rot at 90 s. Consequence (double-dip): harvesting a Decaying pile
   pays the capped full 4% on top of the 4% already granted at 45 s. Pinned as intended —
   "harvesting always trades the pile's future Fertility for banked Compost now" (C4)
   governs the early-harvest proration, not the late-harvest cap. Flag if the evaluator
   wants decay to consume the pile instead (then rot at 90 s becomes unreachable for
   unharvested piles, contradicting §7.1 line 149).
2. **Rot-tile harvest Fertility (pin).** §7.1 line 149 says Sickle clears rot for 12
   Compost with no Fertility mention → pinned 0 (the rot tile's Fertility was already
   paid at the 45 s decay mark, or never, for Corruptor-spawned rot).
3. **"Rot kills organisms" (§7 line 142) vs C.1 (line 482).** §7's fantasy text says rot
   patches kill organisms standing on them; C.1 and ARCHITECTURE §3.4 pin the concrete
   rule: 10 consecutive seconds → Feral trigger (C.1). Organisms have no HP in M1-002
   (static Sprouts), so direct HP damage is unimplementable and unpinned. Pinned: ship the
   10 s counter + trigger state; mutation lands M5-001; if organisms gain HP later, revisit.
4. **>60% auto rot-bloom (§7 line 142).** "Above 60%, Rot blooms — toxic patches appear
   under corpses" is not in this story's AC; M2-001 ships over-age rot only. The Fertility
   >60% auto-spawn rule is deferred (Corruptor-spawned rot lands M2-003; band-driven bloom
   needs a decision on spawn rate/tile choice — no data key exists for it). Open question
   for the evaluator: accept deferral or add a pinned bloom rule.
5. **Season-turn rot.** `survives_season_turn_becomes_rot: true` is loaded/exposed but no
   season turns exist (Heartwood Eternal Summer; WaveDirector M3-002). Hook deferred; the
   key must not be dropped by the loader.
6. **rot-feed stream doc drift.** story.md says "rot-feed stream exists now" — `Rng.cs` is
   a single unnamed stream; named per-system streams (AGENTS.md contract) are not in code.
   M2-001 draws no RNG, so this is inert here; named streams land when first needed
   (M5-002 wild-graft roll). Noted for the knowledge entry.
7. **Merge-age doc contradiction (fix here).** Code: formed joins → `Max` age, young
   merges → 0. `CorpsePileTests` docstring and `CorpsePile` class doc say "min". AC 8 fixes
   both docs and pins the code behavior; do not change the code rule without an evaluator
   note (knowledge entry M1-003 calls it a doc NIT).
8. **Phase gating.** Decay currently ticks every tick (Defeat-only early return), matching
   pile aging; the Combat-only freeze is M3-001. Pinned: no new phase gate in M2-001 beyond
   the harvest command's Scouting rejection.
9. **Static organisms and the poison counter.** Organisms cannot move in M1-002, so the
   counter only accumulates while planted on rot; the step-off reset is pinned in logic and
   exercised by test via direct tile change. Fine for M2-001.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, pure sim, no Godot; `dotnet test
  tests/Bloomfall.Sim.Tests`). Node2D/scene-tree code crashes headless xunit — keep all
  assertions on `RunState`/systems.
- **New `CorpseDecayTests.cs`:**
  - Decay grant: tick past 45 s → Compost +8, Fertility +0.04, pile in Decaying state,
    grant exactly once; two piles decaying same tick resolve in list order.
  - Rot conversion: past 90 s → pile removed, `RotTile` at tile; occupied-tile idempotence.
  - Poison: organism on rot tile → 10 s trigger fired; counter resets when off-tile.
  - Harvest proration: age 0 → +0%; 15 s → +0.01333 (C3 beat); 44 s → +0.03911; 45 s/90 s
    → +0.04 cap; rot tile → 12 Compost +0 Fertility; empty tile → rejection; Scouting →
    phase rejection.
  - Bands: 0.19/0.2/0.39/0.4/0.59/0.6/0.61/0.8/1.0 → ×1.0/×1.25/×1.25/×1.5/×1.5/×2.0/×2.0/
    ×2.0/×2.0.
  - Maw stub: eat pile + rot within radius → 12 Compost each, +0 Fertility, cleared;
    out-of-radius untouched.
  - Determinism: twin runs, same seed, scripted kills + harvests → identical RunState.
- **`EconomyTests.cs`:** golden `fertility.json` loads corpse_pile/maw/bands with exact
  values; stripped key → `MapLoadException` (reuse `MakeTempDataRoot` pattern).
- **`CorpsePileTests.cs`:** docstring fix; pin merge-age Max (formed join) / 0 (young merge).
- **Verification:** `dotnet build BLOOMFALL.sln` + full `tests/Bloomfall.Sim.Tests` green
  (AC 10); optional Godot headless smoke (`src/Bloomfall.Game`, kill after a few seconds)
  as a boot sanity check only — the sim-level tests are the gate.