---
story-key: M1-004-wave-one-playable-loop
step: 2
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/story.md + PROGRESS/stories/M1-004-wave-one-playable-loop/story-plan.md
subject-revision: 19c7989 + 0e80ca52 + 65786416
evaluated-at: 2026-12-21 20:50
---

# Story Evaluation: M1-004-wave-one-playable-loop

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/draft-ACs/constraints;
   story-plan.md restates the story with verified repo state at `19c7989`, 10 ACs,
   scope in/out, a touchpoint table, dependencies/constraints, 6 risks, decisions
   D1–D5 with recommendations, and a test strategy. Every draft AC from story.md is
   covered: wave-1 spawner completion → AC 1; view sync + growth-stage-ready swaps →
   AC 3; sprite cut pass → AC 4 + AC 10 (decision record); planting/harvest loop
   visible → AC 5/6; build green + sim unchanged → AC 8/9.

2. **Testability — PASS.** Each AC maps to a check: AC 1/2/9 → new `WaveOneLoopTests`
   (Sim.Tests) with pinned release ticks, per-kill tick/tile, pile state, Sap wallet;
   AC 3/4/7 → Game.Tests pure-core sync + `SpriteRegistry` on-disk existence +
   `HudLabelTests` (file exists, class `HudLabels` confirmed); AC 5/6 → explicit
   manual GUI checks with the stale-assembly checklist (M0-003 post-merge lessons
   make these mandatory, and Risk 4 says so); AC 8 → build/both suites/headless
   smoke + CI `godot-boot` tick-line grep (verified in `.github/workflows/ci.yml`);
   AC 10 → knowledge-entry document check. AC 4's cut script is also determinism-
   testable (re-run → identical PNGs).

3. **GDD alignment — PASS.** Verified against source data, no invented numbers:
   wave 1 = 6 × cinderling / `vent_north` / interval 30 / +30 sap (`data/waves/
   heartwood.json` ≡ GDD Appendix B line 428); cinderling hp 20 / leak 2 / 3.0
   tiles/s (`data/enemies.json` ≡ GDD §10 line 211, M0-002 tuning pin); Bulb 40 Sap
   + Thorn 12 DMG / 1.0 RATE (`data/frames.json` / `data/organs.json`, Appendix A
   line 304 pins); starting sap 120 (`data/fertility.json`, Appendix B via
   CONSISTENCY_AUDIT); root-node ring [11,7]–[13,9], Heartwood [12,8], vent [12,0]
   (`data/maps/heartwood.json`). M1 exit wording matches ARCHITECTURE §8 (line 292)
   incl. the Bulb/Stalk/Maw + Cinderling/Husk cut pass (§9 art risk). No
   CONSISTENCY_AUDIT entry bears on wave 1. Husk-without-stats is handled honestly
   (sprite-only, Risk 6).

4. **Architecture alignment — PASS.** All new code lands in `Bloomfall.Game`
   (net10.0/Godot.NET.Sdk 4.8); `src/Bloomfall.Sim/` untouched (AC 9, with an
   explicit documented escape hatch for a one-line helper); `data/` untouched;
   Node2D stays in wrappers with pure sync cores (M0-003 knowledge #2 pattern);
   `res://res/data` path convention respected; sprites committed under
   `res/sprites/` (consistent with `.gitignore` committing `res/data` and the CI
   data-sync job — note M0-003 knowledge #3's "res/ is gitignored" line is stale
   against the current `.gitignore`; the plan correctly uses the current state).
   Boot-side `Phase`/`Wave` kickoff is a flagged, documented deviation from
   "views are read-only projections" (Risk 3), with M1-001 knowledge #2 precedent
   (tests set phase directly; `Sim.PlantOrganism` Scouting gate verified at
   `Sim.cs:96-99`).

5. **Scope — PASS.** One coherent M1-exit story: view cores + Boot kickoff +
   click-to-plant + scripted sprite cut + tests. No hidden mega-feature — wave
   director (M3-001/2), husk stats (M3b), organ-choice UI (M4), sickle/decay
   (M2-001), growth-stage content (M2-002), 2.5D camera (post-M1) are all
   explicitly out. The sprite cut is a deterministic re-runnable script with a
   committed region table, not hand-art labor.

6. **Determinism — PASS.** No new RNG streams; combat path stays RNG-free
   (M1-003 knowledge #5, verified in `Sim.CombatStep`/`Targeting`: no RNG, Id
   tie-breaks); seed 1234; sprite cut script pinned to byte-identical re-runs;
   `RunState` stays serializable (views hold no state that leaks in).

## Notes for implementer

- **Risk 1 tick estimates are approximate — pin empirically, as the plan says.**
  Re-derivation against the actual pinned mechanics (charged cooldown: fire on
  first eligible tick, accumulate only while a target is eligible, `Sim.cs:318-345`;
  nearest-target with lowest-Id tie-break, `Targeting.cs`; arrival damage at the
  target's *current* tile, `Sim.cs:348-376`) gives for [11,8]+[13,8]: enemy 1 dies
  ~tick 105 at [12,5] (both thorns fire at range entry ~tick 81 when y=4, flight
  24 ticks); enemy 2 dies ~tick 164 at [12,6] (cooldown refills only from ~tick
  110, fires ~146, flight 18 ticks); enemy 3 dies ~tick 188 at [12,6] → **merged
  pile of 3 at [12,6]** (trigger tile; [12,5] solo is Chebyshev 1 away). Enemies
  4–6 leak at ~249/279/309 → SapLevel 94. The plan's stated ticks (~60 entry,
  ~84/~145/~205 deaths) are off (they reuse the single-[12,7]-plant M1-003 pins),
  but the structural conclusion — ≥3 kills, merged pile of 3, 3 leaks, SapLevel
  94 — holds. Don't treat the derived tick numbers as the pin; let the test pin
  the real run.
- The plan's "tick 120 volley" for enemy 2 doesn't exist under the cooldown
  convention (fired ~81, refills only while eligible, enemy 2 not in range until
  ~110, fires ~146); same fix-up applies.
- AC 1's Sap wallet pin must account for Combat trickle (0.125 Sap/s, M1-001
  knowledge #1 — a rate, double accumulator; ~5.15 s of wave 1 ≈ 0–1 Sap). Pin
  whatever the real run yields rather than assuming 40 or 41.
- D3 one-shot `GrantWaveReward(1)`: `SpawnQueue` exposes no "exhausted" query —
  check its actual surface (or gate on enemies-list empty + no pending spawns) and
  keep the one-shot idempotent; it must not fire mid-wave.
- AC 4: `res/sprites/` is not SyncData-managed (correct per plan), but make sure
  the cut script's output paths and the `SpriteRegistry` paths agree exactly, and
  guard `ResourceLoader` misses headless (Risk 5 — CI greps for SCRIPT ERROR).
- Stale-assembly checklist is mandatory for AC 5/6/7 GUI verdicts (AGENTS.md AC 3,
  M0-003 post-merge bugs 1–4); M0-003 deferred its manual AC and found 4 real bugs —
  don't defer here.