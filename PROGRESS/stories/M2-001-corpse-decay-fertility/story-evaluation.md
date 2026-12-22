---
story-key: M2-001-corpse-decay-fertility
step: 2
subject: story.md + story-plan.md
subject-revision: f75cd7a + bebabe36 + 197e6e45
evaluated-at: 2026-12-22T23:50:00Z
---

# Story Evaluation: M2-001-corpse-decay-fertility

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/AC-draft/constraints;
   story-plan.md adds restatement, 10 acceptance criteria, scope in/out, touchpoints,
   dependencies & constraints, 9 pinned risks/open questions, and a test strategy.
   Dependency `M1-003-projectiles-corpse-piles` verified `state: done` (PR #8,
   merge 0ea8515 per its story frontmatter + knowledge entry). Nothing missing.

2. **Testability — PASS.** Every AC maps to a mechanical test: exact wallet/meter
   deltas (8/+0.04 one-shot; 12 + proration at 0/15/44/45/90 s with the C3 ~+1%
   beat), rot conversion + occupied-tile idempotence, poison counter/reset, band
   boundaries 0.19–1.0, Maw stub 12/+0 in/out of radius, config fail-fast via the
   existing `MakeTempDataRoot` temp-copy pattern (verified present in
   `EconomyTests.cs`), merge-age pins, twin-run determinism, build + full suite.

3. **GDD alignment — PASS.** All numbers trace: §7.1 lines 146–150 (decay 45 s →
   8 Compost +4%; Sickle 12 + (age/45 s)×4% cap 4%; 90 s/season turn → Rot tile,
   Sickle clears for 12; Maw 1.5× decay rate, no Fertility), band table lines
   154–160 (matches `data/fertility.json` `fertility_bands` exactly, verified
   key-for-key), C.1 line 482 (10 consecutive seconds → trigger; step-off resets).
   CONSISTENCY_AUDIT C3/C4/C7 honored; M2 (Corruptor = pure Rot) correctly left to
   M2-003. Risk #1 double-dip pin (decay grant persists, late harvest pays capped
   full 4% on top) is the only reading consistent with both §7.1 line 149 (rot at
   90 s) and ARCHITECTURE §3.4's three-state machine — accepted. Risk #2 rot-harvest
   Fertility = 0 is a fair pin of §7.1 line 149's silence. Risk #3 (no HP damage —
   `Organism` has no HP field, verified) is a correct refinement of the story draft.

4. **Architecture alignment — PASS.** All touchpoints verified in `Bloomfall.Sim`
   (net8.0, zero Godot): `Entities/CorpsePile.cs`, `Economy/EconomyConfig.cs`,
   `Economy/FertilityMeter.cs`, `Core/Sim.cs`, `Core/RunState.cs`,
   `Core/GameCommand.cs` (`PlantRejection` first-failure pattern exists), `Run.cs`;
   `RotTile.cs`/`CorpseDecaySystem.cs`/`CorpseDecayTests.cs` confirmed new. Numbers
   all from `data/fertility.json` (no C# literals); `RunState` gains a plain
   serializable list (matches `Organisms`/`CorpsePiles` convention); decay step slot
   after CombatStep/before leak matches the pinned M1-003 order
   (spawn → move → combat → leak → defeat → trickle, verified in `Sim.Step`).

5. **Scope — PASS.** One coherent economy system (pile lifecycle + harvest seam +
   band query + config + Maw stub + a doc fix), comparable in size to M1-003. The
   out-list is thorough and milestone-grounded (M2-002 tool belt/feeding, M2-003
   Corruptor, M3-001 phase freeze, M3-002 waves/season turns, M5-001 mutation,
   M6 Maw frames). Risk #4 (>60% auto rot-bloom) deferral accepted: no data key or
   spawn-rate/tile-choice rule exists to pin; record it in the knowledge entry.

6. **Determinism — PASS.** No RNG drawn (pure arithmetic + table lookups, §3.14);
   twin-run equality test pinned. Risk #6 correctly flags story.md's "rot-feed
   stream exists now" as doc drift — verified: `Rng.cs` is a single unnamed stream;
   inert for this story. `RunState` stays fully serializable.

## Notes for implementer

1. **Double-dip totals (pin in tests):** a pile decayed at 45 s then harvested at
   ≥45 s pays decay's +4% *and* the capped harvest +4% → e.g. kill → decay →
   harvest at 60 s = +20 Compost, +8% Fertility total. AC 1's "exactly once" and
   AC 4's cap test should together pin this.
2. **Harvest phase gate:** mirror `Sim.PlantOrganism`'s gate exactly — reject
   Scouting **and** Victory/Defeat (AC 4 mentions Scouting only; the existing plant
   gate rejects all non-Combat/Tending phases).
3. **C.1 ">60% zones" parenthetical:** AC 3 pins the 10 s counter unconditionally
   (per ARCHITECTURE §3.4, which states no fertility condition). Keep the gate off
   in M2-001; note the discrepancy in the knowledge entry so M5-001 can revisit.
4. **Merge-age doc fix (AC 8):** code rule verified — formed join takes `Max`
   (`Sim.cs` `RecordCorpseDeath`, `formed.Max(p => p.AgeSeconds)`), young merge → 0.
   Wrong docs to fix: `CorpsePile.cs` class doc ("merge takes the min of merged
   ages") and `CorpsePileTests.cs` docstring/comments ("age = min of merged ages").
   Pin both cases (formed join → Max age; young merge → 0). Do not change the code rule.
5. **Bands wiring:** `FertilityMeter` currently holds only a clamped value with no
   band access; bands come from config (not `RunState`) so serializability is
   unaffected. First-match-wins `[min, max)` with the last band inclusive of 1.0,
   matching `data/fertility.json` and the §7.1 table.
6. **Knowledge carry-forward:** record the rot-feed stream drift (single unnamed
   `Rng` stream today) and the >60% rot-bloom deferral in the post-merge knowledge
   entry, per M1-001 knowledge item 6 (check Appendix B starting state when a story
   touches RunState fields — `starting_fertility: 0.2` stays untouched here).
7. **Season-turn hook:** `survives_season_turn_becomes_rot` must be loaded and
   exposed even though no season turns exist (AC 6 includes the key — keep it).