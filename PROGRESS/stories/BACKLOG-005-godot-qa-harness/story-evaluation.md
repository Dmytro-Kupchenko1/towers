---
story-key: BACKLOG-005-godot-qa-harness
step: 2
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/story.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/story-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/ux-spec.md
subject-revision: ff62309 + b6bd3f5f + 3891ebb6 + ed481d34
evaluated-at: 2026-12-26 16:30
---

# Story Evaluation: BACKLOG-005-godot-qa-harness

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries restatement, scope in/out, six
   risks, dependencies, touchpoints, and a test strategy; step 1 refined the
   draft ACs into 8 testable ones; ux-spec pins the script grammar, per-state
   on-screen checklists, freeze envelope, and the headless-plumbing vs
   GUI-golden split. Nothing material is missing.

2. **Testability — PASS.** Every AC maps to a check: AC 1 → pure-core parser
   tests + line-number error pin; AC 2 → seed-ordering test + Boot.cs source
   pin (default 1234 regression); AC 3 → headless PNG-validity is 6b manual
   evidence (correctly split out — Node2D/scene-tree code crashes headless
   xunit per AGENTS.md) with one fixture script per §9 state; AC 4 →
   `RunCheckpoint.Restore` round-trip test; AC 5 → byte-identical dump test;
   AC 6 → `QaScriptTests` (SpriteQaHookTests pattern confirmed in-repo);
   AC 7 → documented `pgrep` command + `Bloomfall QA preflight` source pin;
   AC 8 → skill-file diff reviewed manually.

3. **GDD alignment — PASS.** No GDD numbers change (tooling story). Data
   citations verified against source: `data/fertility.json` starting_fertility
   0.2, rot_bloom_threshold 0.6, decay_fertility_gain 0.04,
   compost_per_growth_stage 10, 45 s decay / 90 s rot (= 2700/5400 ticks) ✓;
   `data/waves/heartwood.json` `"dream": true` on waves 2/6/10 ✓ and
   `data/dreams/heartwood.json` `after_wave` 2/6/10 ✓ (PendingDreamId set at
   dream-wave completion, Sim.cs:1160-1162; DreamModal shows while
   PendingDreamId != ""); default seed 1234 (Boot.cs:81-83) ✓; feed amount
   data-driven via InputMapper.FeedAmountPerStage, not hardcoded ✓. Minor
   citation drift noted below (Maw fertility).

4. **Architecture alignment — PASS.** `Run(int seed, string? dataRoot = null)`
   exists (Run.cs:30) — no sim-side hook missing, Sim diff can stay empty as
   scoped. `RunCheckpoint.CaptureJson`/`Restore` is the existing canonical
   serializer (schema v1: seed, tick, map bitmap, RunState, sim transients,
   main + 5 named RNG streams = six streams ✓; PendingDreamId rides the
   RunState section per M3-005 D3 ✓). Harness core stays zero-Godot-types in
   `src/Bloomfall.Game` per the InputMapper/ViewMath precedent; Boot.cs is the
   only Godot wiring; `res://res/data` + repo-root fallback resolution kept
   (Boot.cs:80-83). Fixed-delta `Sim.Advance(TickClock.Dt)` mirrors
   `ScriptedStep` (Boot.cs:540), TickClock.Dt = 1/TickRate ✓.

5. **Scope — PASS.** One task: one new pure-core file + Boot.cs wiring +
   QaScriptTests + skill edit. Additive (—scripted-loop / --sprite-qa stay;
   golden-PNG generation explicitly out to 6b). No hidden mega-feature.

6. **Determinism — PASS.** Seeded `Run`, fixed-delta Advance, no
   frame-count/wall-clock dependence on the scripted path; AC 5's
   byte-identical-dump test is the contract. GUI `_animTime` jitter is
   explicitly scoped out (ux-spec pins determinism on dump bytes, not juice
   frames) — coherent. No unseeded `System.Random` introduced.

## Notes for implementer

1. **`place` first arg is a frame id, not "thorn".** frames.json ids are
   bulb/stalk/maw/bloom/spire; "thorn" is an organ. AC 1's literal wording
   (`place <organ>`, default organ `thorn`) is resolved by Risk 4 + ux-spec
   to `place <frame-id> <x> <y>` with organ list defaulting to `["thorn"]`.
   Pin the ux-spec grammar; keep the error message naming the allowed frame ids.
2. **Plant scope goes through the sim, not just the mapper.**
   `InputMapper.ResolveClick` only yields Plant on root-node tiles (M1-002
   scope; non-root → None). For arbitrary script coordinates, call
   `Sim.PlantOrganism(new GameCommandPlantOrganism(tile, frameId, ["thorn"]))`
   directly — the sim is the sole validator (scope, sap cost, occupancy);
   print its rejection detail on the per-action log line (ux-spec failure
   legibility).
3. **Wallet math for fixtures.** Planting costs sap (bulb 40; starting sap
   120 — fine). `feed` costs 10 compost/stage but starting compost is 0;
   compost arrives via corpse decay (+8) / sickle (+12), not wave rewards
   (those are sap). Budget the rot fixture accordingly.
4. **Capture Debug.Assert.** `RunCheckpoint.Capture` asserts
   `Tick >= WaveActiveSinceTick + 1` when capturing mid-armed-wave Combat
   (Debug builds — xunit runs Debug). The wave-combat fixture must dump after
   ≥ 1 combat tick since wave arm, or the assert fires in tests.
5. **Rot reachability is tight.** fertility.json `maw.eat_fertility_gain` is
   0.0 — the ux-spec's "Maw eating" as a fertility source is inaccurate (Maw
   accelerates decay ×1.5 and pays compost only). Reaching 0.6 from 0.2 needs
   ~10 full corpse-pile decays (+0.04 each); waves 1–3 spawn 26 enemies but
   piles come from eaten/dying organisms, so organism mortality is the real
   driver. The plan's Risk-5 deviation-logged escape hatch is the right
   handling — use it, don't force a silent pass.
6. **Stale context in story.md (cosmetic).** BACKLOG-003 and BACKLOG-004 are
   both `state: done` (story.md says "merged/in-flight"); VIS-004 is done too,
   so the "run before M4-003 and VIS-004" ordering is moot (M4-003 is `todo`
   and remains the only forward ordering constraint). `depends-on: []` holds;
   no action needed beyond awareness. Also story.md lines 36–55 duplicate the
   priority paragraph verbatim — trim at implementation time if touched.
7. **Skill update is a formalization, not a cold start.** sdlc-manual-test
   SKILL.md already forward-references `--qa-script`/`--qa-screenshot`
   ("until then, drive via the headless smoke log"). AC 8 should promote the
   harness to default mode, add the `pgrep` editor-PID pre-flight command with
   the one-line remedy, keep the log-grep/`screencapture` fallbacks, and keep
   the stale-assembly checklist (SyncData → build → editor reload) intact.
8. **Pre-flight split is sound.** Boot.cs cannot pgrep portably; the plan's
   split (skill documents the shell command; Boot.cs logs a
   `Bloomfall QA preflight` line when QA flags are active) is testable via
   source-text pins and honest about the heuristic (Risk 3).