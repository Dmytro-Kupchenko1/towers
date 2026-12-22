---
story-key: M2-003-corruptor-rot-wave-four
step: 2
subject: story.md + story-plan.md
subject-revision: 08a22ea + 1c5d96b3 + 0faeb0b9
evaluated-at: 2026-12-22 14:10
---

# Story Evaluation: M2-003-corruptor-rot-wave-four

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/AC draft/constraints;
   story-plan.md adds restatement, 10 acceptance criteria, scope in/out, touchpoints,
   dependency verification (M2-001 PR #10, M0-002 done; M2-002 PR #11 done), 7 risks
   with resolutions, and a test strategy. Nothing missing.

2. **Testability — PASS.** Every AC maps to a concrete test or explicit check: AC 1
   data-integrity exact-stat loads; AC 2 headless spawn/advance with wallet assertion;
   AC 3 harvest wallet deltas per source; AC 4 threshold-crossing unit tests (0.65 vs
   ≤0.6, timer bypass, latch); AC 5 pinned spawn ticks/types/vents; AC 6 two-wave-script
   headless drive with one-shot rewards; AC 7 scripted-combat e2e with leak math; AC 8
   unit test + explicit QA-observation split for the emergent crossing wave; AC 9
   two-run state comparison; AC 10 build/both suites/Godot headless smoke/GUI with the
   stale-assembly checklist.

3. **GDD alignment — PASS.** Verified against source docs:
   - Husk `{hp: 90, leak_damage: 6}` and Corruptor `{hp: 50, leak_damage: 3}` match
     GDD §10 (lines 212, 215). "Slow" → 1.5 tiles/sec is invented tuning, explicitly
     flagged and to be documented in `$comment` per the M0-002 precedent (cinderling
     3.0 is the same kind of invention). Correct handling.
   - Corruptor poison = pure Rot, no Compost/no Fertility: GDD §10 + CONSISTENCY_AUDIT
     M2 resolution. AC 2/3 implement exactly that; sickle pays 12 only for
     corpse/bloom-source rot (§7.1 line 149), 0 for corruptor rot — the plan's Risk 7
     closes this cleanly.
   - Rot bloom: GDD §7 line 142 ("Above 60%, Rot blooms — toxic patches appear under
     corpses") + band table 60–80% "Rot tiles bloom". The plan correctly overrides the
     story draft's ">60% of map tiles rot" reading with the Fertility-meter reading
     (ARCHITECTURE §3.6/§8 agree) and resolves M2-001's deferred ">60% auto-bloom"
     open question. `rot_bloom_threshold: 0.6` in `data/fertility.json` is the right
     home for the constant.
   - Waves per Appendix B: wave 2 "Two Throats" N+E +35, wave 3 "Shells" (4 Husks +
     6 Cinderlings) N +40, wave 4 "The Tinkerer" (pressure, 3 Corruptors + 8
     Cinderlings) E +45 — all match lines 429–431. Wave-2 split-pair reading (6 singles
     + 2 pairs = 10 cinderlings, one N one E per pair) matches CONSISTENCY_AUDIT M3
     exactly. Pressure flag on wave 4 matches audit M1 (pressure waves = 4, 8, 10).
   - The plan correctly flags and resolves two story-draft drifts: ">60% of map tiles
     rot" → meter-based threshold; "Corruptors appear wave 3+" → wave 4 debut per
     Appendix B. GDD-wins-on-drift handling is exemplary.
   - Wave rewards: current `data/waves/heartwood.json` carries linear placeholders
     (36/42/48 for waves 2–4); the plan pins 35/40/45 per Appendix B and keeps wave 1
     (+30) as a regression guard. Correct.
   - Starting state (120 Sap, Fertility 20%) untouched; leak damage cinderling 2 /
     corruptor 3 per §10 + M0-002 pin. Both vents (`vent_north`, `vent_east`) exist in
     `data/maps/heartwood.json`.

4. **Architecture alignment — PASS.** `WaveScript` lives in `Bloomfall.Sim/Waves/`
   (matches ARCHITECTURE §2 layout); `SpawnQueue` stays single-vent unchanged; Sim is
   net8.0 zero-Godot; all new numbers go in `data/` JSON with fail-fast loading
   (`EconomyConfig` required-key contract); `RotTile.Source` and `FirstRotBloomFired`
   are serializable on `RunState` (mercy/replay contract, §3.14/ARCHITECTURE §3). The
   `Sim.Spawns` supersession and `WaveRewardGate` fate are called out with the
   Game.Tests-stay-green constraint. Touchpoints verified against actual source
   (`RotTile.cs` has no Source yet; `Sim.cs:26` has the `Spawns` queue;
   `CorpseDecaySystem.ToxicSoilSeconds = 10` constant acknowledged as untouched).

5. **Scope — PASS.** One coherent task at M2 scale: three data files, one new Sim class,
   poison/bloom/sickle-source seams, and wave wiring. M3-002 boundary is explicit
   (no director, no pacing, no waves 5–11, waves run Combat-only). Husk armor deferred
   to M3-004, Spit unlock to M4-002, dreams to M3-005 — all correctly out. The only
   borderline item (Boot kickoff generalization + WaveRewardGate decision) is small and
   bounded by Risk 4.

6. **Determinism — PASS.** No RNG in poison/bloom/script (pure arithmetic over list
   order, §3.14); no unseeded `System.Random`; AC 9 pins two-run identical-state
   comparison including spawn ticks, rot sources, wallets, and SapLevel. `RunState`
   additions are serializable.

## Notes for implementer

- **Empirical bloom crossing may land in wave 2–3, not wave 4** (plan Risk 2 is right:
  6 wave-1 kills alone bank 20%+24% = 44%). Don't fight it in tests — the threshold
  mechanics are unit-pinned (AC 4/8); the crossing wave is a QA observation only.
- **Wave-1 regression pins are the trap** (Risk 5): M1-004 knowledge #8 pins spawns
  [1,30,…,150], kills (100,(12,5)) / (160,(12,6)) / (215,(12,7)) / (276,(12,7)), leaks
  (249,2) / (309,2), SapLevel 96, wallet 40 — feeding wave 1 through the script must
  reproduce these exactly; pin empirical values, not predictions.
- **EconomyConfig ordering** (Risk 6): `feeding` validates LAST today; inserting a
  required `rot_bloom_threshold` check must not disturb the per-file fail-fast exception
  order pinned in `RunDataRootTests` — check those pins before making the key required.
- **M2-002 knowledge applies:** spaced test names break `--filter` (use compact
  contiguous names); `MakeTempDataRoot` helpers must copy any new/changed data files;
  pin measured interval values after red→green, not nominal guesses.
- **Corruptor trail weight** (Risk 3): ~33 corruptor-source rot tiles across wave 4 is
  intended pressure; the poison-interval data knob is the only sanctioned tuning lever
  if QA finds it swamps the map.
- **SyncData before any Godot run** (stale-assembly checklist, AGENTS.md AC 3) — the
  plan already carries it in AC 10.