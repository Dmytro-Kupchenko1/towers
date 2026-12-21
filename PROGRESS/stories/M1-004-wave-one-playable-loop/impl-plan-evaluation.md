---
story-key: M1-004-wave-one-playable-loop
step: 4
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/story.md + PROGRESS/stories/M1-004-wave-one-playable-loop/story-plan.md + PROGRESS/stories/M1-004-wave-one-playable-loop/story-evaluation.md + PROGRESS/stories/M1-004-wave-one-playable-loop/impl-plan.md
subject-revision: 19c7989 + 0e80ca52 + 65786416 + 21343e96 + de3082a2
evaluated-at: 2026-12-21 21:10
---

# Implementation Plan Evaluation: M1-004-wave-one-playable-loop

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** The criterion→test map covers all 10 ACs from
   `story-plan.md`, each with ≥1 test cycle: AC 1 → `WaveOneLoopTests.
   DefendedWaveOne_Completes_WithPinnedReleaseKillLeakTicks` +
   `SameSeed_DoubleRun_IdenticalState` (Cycle 1); AC 2 →
   `MergedCorpsePile_Forms_AtTriggerTile` (Cycle 1, same pinned scenario);
   AC 3 → five `ViewSyncEntityTests` (organism/pile/projectile/enemy views +
   pool bookkeeping, Cycles 3–6); AC 4 → `SpriteRegistryTests.
   EveryRegistrySprite_ExistsOnDisk` + cut-script re-run sha256 determinism
   (Cycles 7–8); AC 5 → `ViewMathTests.TileFromWorld_MapsPixelToTile` + manual
   GUI check with the stale-assembly checklist (Cycles 2, 9, 10); AC 6 → manual
   GUI check (Cycle 10); AC 7 → `HudLabelTests.Wave1_Format_AfterKickoffShape`
   + manual (Cycle 9); AC 8 → build/both suites/headless smoke/CI grep
   (Cycles 9–10); AC 9 → `git diff --stat src/Bloomfall.Sim data` empty +
   determinism test (Cycles 1, 10); AC 10 → knowledge-entry document check
   (Cycle 10). All five story-evaluator notes are addressed: empirical wallet
   pin ("pin the real accumulated amount, do not assume 40", Cycle 1), the
   `SpawnQueue`-has-no-pending-query reward gate (Risk 7, pure-tested
   `WaveRewardGate`), and "pin the real run's values" for the tick estimates
   (Cycle 1 + Risk 1).

2. **TDD ordering — PASS.** Every cycle states its failing test/check before the
   minimal implementation, and every cycle's Verify ends with the full suite
   green (`dotnet test tests/Bloomfall.Sim.Tests` / `…Game.Tests`), so the suite
   stays green between cycles. Cycle 1's run-unpinned-then-pin-actuals flow is
   the documented contract-pinning deviation (M1-003 knowledge #6, accepted at
   steps 4/6 per that entry) and the plan says to document it in the
   impl-report. Cycle 7's determinism check is command-level (run twice →
   identical sha256) rather than an xunit test — this matches the story-plan's
   own test strategy item 3, and AC 4's automated coverage is the Cycle 8
   on-disk existence test, which is correctly ordered after the cut script.
   Cycles 3–6 are pure-core only (no Node2D instantiation, M0-003 knowledge
   #2); Cycle 9's Node2D wiring is build-verified + manual, consistent with the
   same constraint.

3. **Realism — PASS.** Verified against the repo at `19c7989`:
   `View/ViewSync.cs` (pooled, keyed by `Enemy.Id`), `ViewSyncNode.cs` +
   `EnemyViewNode` (ember-dot `_Draw` — the render Cycle 9 replaces),
   `EnemyView.cs` (pure data, `Node2D? Node` null headless), `ViewPool.cs`
   (`TotalCreated`/`FreeCount`), `ViewMath.cs` (`TileSizePx = 64`, `TileCenter`,
   `EnemyRenderPosition`), `Ui/Hud.cs` (`HudLabels.Format(sapLevel, wave,
   tick)`, `Hud.Refresh(run)` with changed-value caching), `Scenes/Boot.cs`
   (seed-1234 Run, no input handling — grep confirms no `_UnhandledInput`/mouse
   code exists), `tests/Bloomfall.Sim.Tests/CombatTests.cs` (`RepoRoot`,
   `GoldenDataDir`, `MakeCombatRun`, `MakeTempDataRoot` copying
   maps/enemies/waves/fertility/frames/organs, float-exact `AdvanceTicks`),
   `EnemyMarchTests` (undefended pins: first leak 160 → SapLevel 98, all
   leaked by 309 → 88), `ViewMathTests.cs`/`HudLabelTests.cs` (exist, to be
   extended), `Sim.cs:78` `GrantWaveReward`, `Sim.cs:94-174` `PlantOrganism`
   (phase → frame → organs → root node → occupancy → sockets → cost; Combat/
   Tending gate), `SpawnQueue` surface (`VentTile` + `ReleaseDue` only — no
   pending/exhausted query, confirmed), corpse merge `RecordCorpseDeath`
   (Chebyshev ≤1 of trigger tile, members-inclusive ≥3, age = `Max` on merge —
   the "min" docstring NIT is real, M1-003 knowledge #3), `RunState` fields
   (Phase/Wave/Sap/SapLevel/Enemies/Organisms/Projectiles/CorpsePiles, all
   serializable), `data/waves/heartwood.json` (wave 1: 6 × cinderling,
   vent_north, interval 30, +30 reward ≡ GDD Appendix B line 428),
   `data/enemies.json` (cinderling hp 20 / leak 2 / 3.0 tiles/s; husk carries
   only sample fields — sprite-only is correct), `data/frames.json` (Bulb 40
   Sap, 2 sockets), `data/organs.json` (Thorn 12/1.0/rng 4/speed 10),
   `data/fertility.json` (`sap_trickle_seconds: 0.125` = 0.125 Sap/s per M1-001
   knowledge #1; `starting_sap: 120`), `data/maps/heartwood.json` (Heartwood
   [12,8] sap 100, root ring [11,7]–[13,9], vent_north [12,0]), both concept
   sheets in `assets/`, `.gitignore` (res/ not ignored — res/data committed, so
   `res/sprites/` PNGs are committable; M0-003 knowledge #3's "res/ gitignored"
   line is indeed stale), and `.github/workflows/ci.yml` (build-test +
   data-sync + sha256-pinned godot-boot with SCRIPT ERROR and tick-line greps).
   All new files (`WaveOneLoopTests.cs`, `ViewSyncEntityTests.cs`,
   `SpriteRegistryTests.cs`, `OrganismView.cs`, `CorpsePileView.cs`,
   `ProjectileView.cs`, `SpriteRegistry.cs`, `tools/sprite_cut/cut.py`,
   knowledge entry) are clearly marked new. Commands are exactly the AGENTS.md
   forms (`dotnet build BLOOMFALL.sln`, both `dotnet test` suites, `--filter`
   for single tests). Two non-blocking line-reference nits: the plan's
   "Sim.cs:398-409" for the merge rule is actually `Core/Sim.cs:407-432`
   (docstring 397-406), and the grounding note's "CI: build-test (both suites)"
   is slightly off — CI runs three test projects (Sim, Game, Tool); the AC 8
   regression gate itself correctly requires only build + the two suites.

4. **Boundaries — PASS.** Zero changes to `src/Bloomfall.Sim/**` and `data/**`
   (AC 9, verified by the Cycle 10 `git diff --stat` gate); the one-line sim
   helper escape hatch stays unused (reward gate is Boot-side, Risk 7). All new
   code lands in `Bloomfall.Game` (net10.0/Godot.NET.Sdk 4.8): pure view cores
   + `SpriteRegistry` (path strings only, no Godot calls), Node2D only in
   wrappers. Game numbers come from data: Boot derives `lastDueTick`/count from
   `data/waves/heartwood.json` (the same file `Run` wires — no invented
   numbers), cinderling stats from `data/enemies.json`, Bulb cost from
   `data/frames.json`; the only new constants are presentation (TileSizePx 64
   pre-exists; 96×96 sprite cell is D4, documented in the knowledge entry).
   `ViewMath.TileFromWorld` is pure static math, no transcendentals. Boot-side
   `Phase = Combat` / `Wave = 1` kickoff is the flagged, documented deviation
   (Risk 3, M1-001 knowledge #2 precedent; `RunState` fields stay serializable).
   SpriteRegistry paths (`res://res/sprites/…`) agree with the cut-script
   output paths (`src/Bloomfall.Game/res/sprites/…`), per the step-2 note.

5. **Determinism — PASS.** No new RNG streams; the combat path stays RNG-free
   (verified: `Sim.CombatStep`/`RecordCorpseDeath` draw no RNG, Id tie-breaks —
   M1-003 knowledge #5); seed 1234 pinned in `WaveOneLoopTests`;
   `SameSeed_DoubleRun_IdenticalState` pins state equality; the sprite cut
   script is pinned to byte-identical re-runs (sha256 compare); `WaveRewardGate`
   is a pure static function; views hold no state that leaks into `RunState`
   (pure data classes in `Bloomfall.Game`). The reward-gate approximation
   (`enemies empty && tick > lastDueTick && everSpawned`) is sound for wave 1
   (last release 150, march ≥160 ticks, kills end ~188 < 309) and is explicitly
   wave-1-specific with M3-002 superseding — documented in Risk 7.

6. **Size — PASS.** One coherent M1-exit change on a single branch
   (`sdlc/M1-004-wave-one-playable-loop`): four view-core classes + ViewSync
   extension + Boot kickoff/input/one-shot reward + Hud hint + deterministic
   cut script with 5 committed PNGs + three new/extended test files + one
   knowledge entry. Larger than a typical story, but it is exactly the ARCHITECTURE
   §8 M1 exit ("Wave 1 playable end-to-end with production sprites", line 292)
   with the §9 cut pass budgeted here; everything deferred (wave director, husk
   stats, organ-choice UI, sickle/decay, stage content, 2.5D camera) is
   explicitly out of scope. Committable as one PR.

## Notes for implementer

- Cycle 1 is the load-bearing cycle: run the scenario unpinned first, print
  actuals, then pin. The step-2 evaluator's re-derivation (deaths ~105/164/188,
  merged pile of 3 at [12,6], leaks at ~249/279/309, SapLevel 94) is a
  prediction, not a pin — let the real run decide, and adjust plant tiles within
  the root ring only if the ≥3 merge fails (Risk 1).
- Keep `EnemyMarchTests` (160/309/88) untouched and green — Cycle 1 says so
  explicitly; don't let the defended-scenario pins bleed into the undefended ones.
- The trickle pin: `sap_trickle_seconds: 0.125` is 0.125 Sap/s (M1-001 knowledge
  #1), strictly gated on `RunPhase == Combat`; ~5.15 s of wave 1 yields 0–1 Sap.
  Pin the real accumulated wallet value, never assume 40/41.
- Cycle 3's "advance 1 tick (first spawn)" works because `Sim.Step` spawns
  regardless of phase (only Defeat stops stepping — verified `Sim.cs:211-239`);
  the golden Run starts in Scouting, so a spawn exists at tick 1 without a phase
  write. Cycles 4–6 set `Phase = Combat` directly where planting/syncing needs it.
- Cycle 5/6's "hand-build RunState" means mutating `Run.Sim.State` on a golden
  `Run(1234, GoldenDataDir)` (ViewSync.Sync takes a `Run`, not a bare RunState) —
  same effect, just note it when writing the tests.
- Headless boot fragility (Risk 5): guard every `ResourceLoader.Load` (null →
  placeholder fallback) and keep `_Draw` null-safe — CI greps for SCRIPT ERROR
  and the `Bloomfall sim tick` line; M0-003's post-merge bugs 1–4 are the
  precedent for doing the manual pass (Cycle 10) rather than deferring it.
- Stale-assembly checklist (SyncData → build → editor reload → run) is mandatory
  before any AC 5/6/7 GUI verdict (AGENTS.md AC 3; plan Cycle 10 has it first).
- Knowledge entry (AC 10): append-only format per `PROGRESS/knowledge/README.md`
  with mandatory `verified-on:`; record D1 (billboard sprites, ARCHITECTURE §10
  Q2 line 325), the 96×96/bottom-center convention, the region table, the Boot
  kickoff deviation (Risk 3), husk-sprite-only (Risk 6), and the reward-gate
  approximation.
- Minor cleanup for the impl-report (non-blocking): the CI build-test job runs
  three test projects (Sim, Game, Tool), not "both suites" — the AC 8 gate as
  written (build + the two suites) is still correct and sufficient.