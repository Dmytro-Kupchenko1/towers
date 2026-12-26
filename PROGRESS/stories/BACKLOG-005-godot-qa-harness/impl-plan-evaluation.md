---
story-key: BACKLOG-005-godot-qa-harness
step: 4
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-plan.md
subject-revision: ff62309 + fe531fc7
evaluated-at: 2026-12-26 17:30
---

# Implementation Plan Evaluation: BACKLOG-005-godot-qa-harness

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** Every AC in `story-plan.md` maps to ≥1 test or pinned
   evidence via the plan's criterion→test map: AC 1 → `QaScriptParserTests`
   (6-verb arity, line-number errors) + `QaBootHookTests.QaFlags_DetectedFromCmdlineUserArgs`;
   AC 2 → `Parse_SeedNotFirst_Errors` + `ExtractSeed_Default1234` +
   `QaSeed_ParsedBeforeRunConstruction` source pin; AC 3 → `QaScreenshot_SavePngAndCaptureModes`
   (three pinned capture modes, no fourth) + `QaFixtureTests` (4 §9 states), with
   headless PNG validity correctly split to step 6b manual evidence (Node2D/scene-tree
   crashes headless xunit — AGENTS.md); AC 4 → `Runner_DumpState_WritesCanonicalJson` +
   `Dump_RoundTripsThroughRestore`; AC 5 → `Determinism_TwoRuns_ByteIdentical`;
   AC 6 → all `QaScriptTests` + Boot.cs source pins (SpriteQaHookTests pattern
   confirmed in-repo); AC 7 → `QaPreflight_LogLine` source pin + documented `pgrep`
   command in the skill; AC 8 → manual diff review pinned to Cycle 6. No AC orphaned.

2. **TDD ordering — PASS.** Cycles 1–5 each state the failing test(s) before the
   minimal implementation, with `dotnet build` + filtered `dotnet test` verify
   commands and explicit RED→GREEN. Cycle 6 has no new xunit (docs + headless proof
   as its RED/GREEN) — explicitly justified since AC 8 is a manual diff review.
   Suite stays green between cycles (each cycle's verify re-runs the full
   `Bloomfall.Game.Tests` in Cycle 4 and both test projects in Cycle 6). Minor note:
   Cycle 3 may pass immediately after Cycle 2 (dump already uses the canonical
   serializer); the plan anticipates this ("no implementation expected beyond
   Cycles 1–2") and confines any gap-fix to the new `Qa/` files — acceptable.

3. **Realism — PASS.** All referenced existing files verified at HEAD:
   `Run.cs:30` (`Run(int seed, string? dataRoot = null)`), `RunCheckpoint.cs:154-161`
   (Debug.Assert `Tick >= WaveActiveSinceTick + 1`), `:198` (`CaptureJson`), `:208`
   (`Restore`), six RNG streams (Main + drops/wild-graft/rot-feed/nightmare-target/
   contagion); `Sim.cs` anchors — `BeginWave` :317-319 (idempotent while Combat,
   doc :314-315), `ReadyCommand` :347 (Tending-only + DreamPending gate :352),
   `PlantOrganism` :533, `FeedOrganism` :809, `Advance` :951, `PendingDreamId` :1162,
   `RecordCorpseDeath` :1487; `Core/TickClock.cs:10` (`Dt = 1f/TickRate`);
   `Boot.cs` — `ScriptTickBudget = 4000` :62, data-root resolution :80-83 with
   default seed 1234, flag detection :398/:416 (`OS.GetCmdlineUserArgs().Contains`),
   `_animTime` Combat gate :491, `ScriptedStep` :533-574 with
   `_run.Sim.Advance(TickClock.Dt)` :540, hint/Report pattern :595-597,
   `LoadFrameIds`/`LoadCompostPerGrowthStage` :694-714, `--sprite-qa` seeding
   :417-450; `GameCommand.cs:11/:122`, `GameCommandReady.cs:8`;
   `InputMapper.cs:27` (`FeedAmountPerStage`); `SpriteQaHookTests.cs` (RepoRoot()
   sln-walk + source-text pins, no Godot instantiation); `Bloomfall.Game.Tests.csproj`
   (net10.0, references `src/Bloomfall.Game`). New files (`Qa/QaScript.cs`,
   `Qa/QaScriptRunner.cs`, `QaScriptTests.cs`, `QaBootHookTests.cs`) are clearly new.
   Data pins verified: frames.json array order bulb/stalk/maw/bloom/spire with sap
   40/60/70/80/100; fertility.json decay_fertility_gain 0.04 (:14), decay_seconds 45
   (:11 = 2700 ticks), maw eat_fertility_gain 0.0 (:23), compost_per_growth_stage 10
   (:26), starting_sap 120 (:30), starting_fertility 0.2 (:31), rot_bloom_threshold
   0.6 (:32); waves/heartwood.json `"dream": true` on waves 2/6/10, wave 1 = 6
   cinderlings, waves 1–3 total 26 enemies; maps/heartwood.json 8 root nodes
   (11,7)…(13,9), vents (12,0)/(23,8); CorpseDecaySystem.cs:38-46 one-shot
   Fresh→Decaying latch. Test commands match AGENTS.md (`dotnet build BLOOMFALL.sln`,
   both test projects, Godot headless path).

4. **Boundaries — PASS.** `Bloomfall.Sim` diff stays empty and is explicitly
   out of scope (the `Run(seed, dataRoot)` ctor already exists — no sim hook
   missing). New core code lives in `src/Bloomfall.Game/Qa/` with zero Godot types
   (InputMapper/ViewMath pattern); Boot.cs is the only Godot wiring. Game numbers
   are data-driven, not hardcoded: frame ids via `LoadFrameIds(_run.DataDir)`
   (frames.json array order — never `FrameCatalog.All`, per M3a-001 knowledge),
   feed amount via `LoadCompostPerGrowthStage` (fertility.json); tests pin 10/120/0.6
   from the same data files. No new sim system, so the Run.cs-wiring rule is N/A;
   the harness hooks Boot's `_Ready`/`_Process` additively (`--scripted-loop`/
   `--sprite-qa` untouched).

5. **Determinism — PASS.** Seeded `Run(1234, dataRoot)`; `advance` uses fixed-delta
   `Sim.Advance(TickClock.Dt)` exactly like `ScriptedStep` — no frame-count/wall-clock
   dependence; AC 5's byte-identical double-run dump test is the contract; the
   canonical `RunCheckpoint.CaptureJson` (fixed property order, six named RNG streams)
   is reused, not forked, keeping `RunState` fully serializable. No unseeded
   `System.Random` introduced; knowledge m3-003 confirms the armed+1-tick capture
   convention the plan's `WaveCombatDump_SatisfiesCaptureAssert` test exercises.

6. **Size — PASS.** One coherent PR: 2 new pure-core files + Boot.cs additive wiring
   + 2 new test files + 1 skill edit. 6 cycles → split orchestrator mode (step 5
   `sdlc-implement`, two workers), consistent with the ≥4-cycles rule and the
   dispatch (lane: full).

## Notes (non-blocking, for the step-5 orchestrator)

- `TickClock.cs` lives at `src/Bloomfall.Sim/Core/TickClock.cs` (plan cites
  "TickClock.cs:10" — correct line, path omitted); `CorpseDecaySystem.cs` latch is
  :38-46 (plan cites :39-45 — same code). Cosmetic only.
- Cycle 3's tests may pass immediately after Cycle 2; that's fine (the cycle still
  pins the round-trip/determinism/assert contracts), but the orchestrator should not
  force an artificial RED.
- Cycle 5's rot fixture carries the Risk-5 deviation hatch (assert achieved value +
  `DEVIATION:` log line, never a silent pass) — keep it exactly as pinned; evaluator
  note 5 confirmed `maw.eat_fertility_gain = 0.0`, so 0.6 via corpse decay is tight.
- Cycle 4 must verify the `GetViewport().GetTexture().GetImage().SavePng(path)` chain
  against the GodotSharp 4.8 SDK before pinning (plan Risk 9, M0-003 knowledge).
- The skill file exists and forward-references `--qa-script`/`--qa-screenshot`
  (lines 51-56, 73) — Cycle 6's "formalization, not cold start" framing (evaluator
  note 7) is accurate.