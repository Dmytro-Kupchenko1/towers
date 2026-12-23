---
story-key: M3-004-enemy-roster-behaviors
step: 2
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/story.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/story-plan.md
subject-revision: cc40fb9 + d301fafc + 9e1f4784
evaluated-at: 2026-12-23 19:46
---

# Story Evaluation: M3-004-enemy-roster-behaviors

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/AC/constraints;
   story-plan.md adds the restatement, 8 acceptance criteria, explicit in/out
   scope, touchpoints, dependencies, 8 risks/open questions, and a test
   strategy. Nothing missing.

2. **Testability — PASS.** Every AC maps to a named test or explicit check:
   AC 1 → `EnemyStatsDataTests`; AC 2 → `CombatTests` (husk-vs-Thorn
   arithmetic + armor-0 identity); AC 3 → golden-map flying test (strictly
   Manhattan-shorter than walled ground route); AC 4 → burrower
   tunnel/surface test; AC 5 → steal-from-Mature-only / flee direction /
   kill-drop / leak-loss / steal-target determinism; AC 6 → `DropTests`
   (first-kill guarantee, fixed-seed 25% with exact draw count, cap/overflow,
   `drops`-stream-only draws, same-seed stream position); AC 7 → Hum-family
   kills ash_moth vs ground-only ignores; AC 8 → both suites green +
   checkpoint hash pin + manual headless wave-8 and GUI flight/burrow watch.

3. **GDD alignment — PASS.** Verified against the corpus, not just the brief:
   - §10 roster (GDD lines 211–216): HP/leak 20/2, 90/6, 25/3, 40/4, 50/3,
     30/2 — matches AC 1 and `data/enemies.json` exactly.
   - §6 drop rules (GDD lines 108–111): first-kill guaranteed primary, 25%
     secondary, run start Thorn+Lure, rack cap 6, overflow → 5 Compost each —
     matches AC 6 and the `sample_drops` block.
   - §6.1 table (GDD lines 117–122) matches `data/enemies.json`
     `primary_sample`/`secondary_sample` rows for all 6 MVP enemies.
   - Appendix B wave 8 (GDD line 435): 4 Spore Thieves, 8 Cinderlings, 3
     Husks — matches AC 8's manual check and C9's slotted-organ steal.
   - Leak rule (GDD line 220, Heartwood 100 Sap Level) consistent.
   - CONSISTENCY_AUDIT applied correctly: C9 (thief steals a *slotted organ*
     from Mature, converts to bench sample, drops on kill) drives AC 5; M9
     (Siege Bellow knockback post-MVP) correctly scopes it out.
   - Husk armor value is not GDD canon (§10 says only "90 (armored)"); the
     plan pins it in data with a `$comment` tuning note (recommended 3), the
     same provenance pattern as the M2-003/M3-002 speed pins — acceptable.

4. **Architecture alignment — PASS.** All touchpoints verified in source:
   - `MovementArchetypes.cs`: `FlyingMovement`/`BurrowerMovement` are
     `NotSupportedException` stubs explicitly marked "M3-004"; `BossMovement`
     stub stays for M6-001 as the plan says.
   - `DamagePipeline.cs` line 25: `TODO M3b — Husk armor` marker; current
     `Apply` is flat `Hp -= dmg` clamp-0, so the plan's `max(0, dmg − armor)`
     is the documented change.
   - `Targeting.cs`: ground-only filter with `TODO M3b: flying eligibility`
     and the `stats` param already reserved for it — AC 7 fits the pinned
     signature.
   - `Sim.cs` line 797: `new GroundMovement()` hardcoded dispatch — the plan's
     per-enemy archetype dispatch is the real work; Id-order death sweep runs
     before leak (Sim.cs ~1053), where AC 6 slots in without reordering.
   - `RngStreams.cs`: all five §3.14 named streams exist (`drops`,
     `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`); `drops` is
     captured in the checkpoint envelope since M3-003 (RunCheckpoint.cs) but
     unused — this story is its first consumer, as the m3-003 knowledge says.
   - `EnemyStats` is a record with trailing optionals (`Movement`,
     `SoilPoison`) — the plan's trailing-optional `Armor` follows the
     established additive pattern. `Enemy` is plain serializable state.
   - Numbers live in `data/` (armor, `hits_air`, `sample_drops`); Sim stays
     net8.0/zero-Godot; view sync scoped thin and conditional.

5. **Scope — PASS.** The story is exactly the enemy half of ARCHITECTURE §8
   M3b ("all 6 MVP enemy behaviors"), with dreams (M3-005), Soloist boss
   behavior (M6-001), Siege Bellow (M9), Spit DoT/Eye crit/Leech conversion
   (M4/M2 leftovers), and burrower-specific targeting (M4) all explicitly out.
   Large but cohesive — comparable to M3-002 (12 waves, `state: done` in one
   story). No hidden mega-features; the only view-layer touchpoint is scoped
   conditional/thin. Dependency M3-002 verified `state: done`.

6. **Determinism — PASS.** Drop draws only from the named `drops` stream
   (AC 6; first consumer per knowledge); no unseeded `System.Random`;
   integer-only movement math with the documented axis rule (AC 3); thief
   steal choice is deterministic (first slotted organ in slot order, AC 5);
   death sweep stays Id-order; same-seed determinism tested including stream
   position (AC 6/8). The m1-003 knowledge note (combat path currently draws
   no RNG) is respected: drops add the first kill-path draws, confined to
   `drops`.

## Required revisions

None.

## Notes for implementer

- **AC 1 is mostly verification:** `data/enemies.json` already carries all 6
  MVP enemies with hp/leak/speed/movement/`sample_drops`/`soil_poison`/
  `steals_slotted_organ` flags (M2-003/M3-002 tuning pins). The only new data
  key is husk `armor`; keep the `$comment` provenance pattern.
- **Armor 3 is a recommendation, not canon** — pin with `$comment` exactly
  like the speed pins; Thorn's flat 12 → 9 vs Husk is the stated target.
- **`hits_air` shape (Risk 5):** hum's `kind` is the string
  `sonic_pulse_hits_air_stuns`; prefer the additive `hits_air` bool over
  parsing kind strings. Decide in step 3.
- **Checkpoint hash pin (Risk 4):** `DeterminismTests.cs` computes hashes
  dynamically via `RunCheckpoint.Hash` (no literal pin), so churn is
  contained to explicit literal pins — grep for them in step 3 and update in
  the same PR; schema stays v1.
- **Bezier divergence (Risk 6) is justified:** ARCHITECTURE §3.3 says "direct
  bezier", but the sim grid is integer; straight-line axis rule (larger
  |delta| first, X wins ties) with view-level curvature is the consistent
  reading — keep it documented.
- **EnemyStats is a record:** add `Armor` as a trailing optional parameter to
  keep inline constructions source-compatible (same pattern as `Movement`/
  `SoilPoison`).
- **Thief carry semantics (Risk 2):** the plan's adopted resolution (steal →
  carried; kill → guaranteed to rack subject to cap; leak → lost) matches C9;
  step 3 may pin differently only if it reads C9 otherwise.
- Test filters: use exact class names (`--filter EnemyBehaviorTests`, not a
  substring — `Rng` over-matches `CombatPath_DrawsNoRng` per m3-003).