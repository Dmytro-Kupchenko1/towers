---
story-key: BACKLOG-005-godot-qa-harness
step: 3
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/story.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/story-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/story-evaluation.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/ux-spec.md
subject-revision: ff62309 + b6bd3f5f + 3891ebb6 + b754636d + ed481d34
produced-at: 2026-12-26 15:16
---

# Implementation Plan: BACKLOG-005-godot-qa-harness

Scripted QA harness: pure-core script parser/dispatcher in `src/Bloomfall.Game`
(InputMapper/ViewMath pattern — zero Godot types), Boot.cs as the only Godot
wiring, `tests/Bloomfall.Game.Tests` xunit coverage, `sdlc-manual-test` skill
update. `Bloomfall.Sim` diff must stay empty (`Run(int seed, string? dataRoot)`
already exists, Run.cs:30).

**Source anchors verified against HEAD (pin these symbols exactly):**

- `Run(int seed, string? dataRoot = null)` — Run.cs:30; data root resolution
  Boot.cs:80-83 (`res://res/data` via `ProjectSettings.GlobalizePath`, else
  repo-root walk; default seed 1234).
- `RunCheckpoint.CaptureJson(Run)` — RunCheckpoint.cs:198 (canonical schema-v1
  JSON, fixed property order); `RunCheckpoint.Restore(string json, string? dataRoot)`
  — RunCheckpoint.cs:208. Capture Debug.Assert: mid-armed-wave Combat capture
  requires `Tick >= WaveActiveSinceTick + 1` (RunCheckpoint.cs:154-161 —
  evaluator note 4).
- `Sim.Advance(float)` — Sim.cs:951; `TickClock.Dt = 1f/60` — TickClock.cs:10;
  fixed-delta precedent `ScriptedStep` Boot.cs:533-574 (`_run.Sim.Advance(TickClock.Dt)`
  Boot.cs:540; `ScriptTickBudget = 4000` Boot.cs:62).
- `Sim.BeginWave()` — Sim.cs:317-319 (Scouting→Combat flip, **idempotent while
  Combat**; Boot.cs:387 calls it unconditionally in `_Ready`; the runner calls
  it once — safe either way).
- `Sim.PlantOrganism(GameCommandPlantOrganism(Vec2i Node, string FrameId, string[] OrganIds))`
  — Sim.cs:533, record GameCommand.cs:11. Rejections: PhaseIllegal / UnknownFrame /
  UnknownOrgan / NotRootNode / Occupied / TooManyOrgans / InsufficientSap (Sim.cs:537-585).
- `Sim.FeedOrganism(GameCommandFeedOrganism(Vec2i Tile, int Amount))` — Sim.cs:809,
  record GameCommand.cs:122; rejections incl. NoOrganism / InsufficientCompost.
- `Sim.ReadyCommand(GameCommandReady())` — Sim.cs:347, record GameCommandReady.cs:8;
  legal in Tending only, rejected while `PendingDreamId != ""` (DreamPending).
- `InputMapper.FeedAmountPerStage` — InputMapper.cs:27 (= `data/fertility.json`
  `feeding.compost_per_growth_stage` = 10; loaded by Boot.cs:708-714
  `LoadCompostPerGrowthStage(_run.DataDir)`).
- Flag-detection precedents: `--scripted-loop` Boot.cs:398, `--sprite-qa`
  Boot.cs:416 (`OS.GetCmdlineUserArgs().Contains(...)`); `_animTime` Combat gate
  Boot.cs:491; `--sprite-qa` seeding pattern Boot.cs:417-450.
- Frame ids (frames.json **array order**, never `FrameCatalog.All`):
  bulb(40 sap)/stalk(60)/maw(70)/bloom(80)/spire(100); starting sap 120
  (fertility.json:30). "thorn" is an **organ**, not a frame (evaluator note 1).
- Root nodes (data/maps/heartwood.json): (11,7),(12,7),(13,7),(11,8),(13,8),
  (11,9),(12,9),(13,9); vents north (12,0), east (23,8).
- Dreams: waves 2/6/10 (`data/waves/heartwood.json` `"dream": true`);
  `PendingDreamId` set at dream-wave completion (Sim.cs:1160-1162); `DreamModal`
  shows while `PendingDreamId != ""` (DreamModal.cs:46).
- Economy pins (data/fertility.json): starting_fertility 0.2 (:31),
  rot_bloom_threshold 0.6 (:32, strictly-above bloom), decay_fertility_gain 0.04
  (:14), decay_seconds 45 = 2700 ticks, compost_per_growth_stage 10 (:26),
  maw `eat_fertility_gain` 0.0 (:23 — evaluator note 5: Maw is NOT a fertility
  source). Corpse piles form on enemy death (`RecordCorpseDeath` Sim.cs:1487-1513,
  adjacent ≤1 Chebyshev merges); the Fresh→Decaying latch is one-shot +0.04
  (CorpseDecaySystem.cs:39-45). Wave 1 = 6 cinderling (hp 20, leak 2); waves
  1–3 total 26 enemies.
- Test patterns: `SpriteQaHookTests.cs` (RepoRoot() sln-walk + source-text pins,
  no Godot instantiation); Sim.Tests `new Run(seed, dataRoot: Path.Combine(RepoRoot(), "data"))`;
  `Bloomfall.Game.Tests` references `src/Bloomfall.Game/Bloomfall.Game.csproj`
  (net10.0, GodotSharp types available but no Node2D instantiation in tests).

## Criterion → test map

| AC | Test(s) (`tests/Bloomfall.Game.Tests/`) |
|---|---|
| 1 — `--qa-script` flag + pure-core parser, 6 verbs, line-number errors | `QaScriptParserTests` (comments/blank skip, 6-verb arity, unknown-verb error w/ line+bad line+allowed list); `QaBootHookTests.QaFlags_DetectedFromCmdlineUserArgs` |
| 2 — seed precedes `Run`, default 1234, seed-first rule | `QaScriptParserTests.Parse_SeedNotFirst_Errors`; `QaScriptParserTests.ExtractSeed_Default1234`; `QaBootHookTests.QaSeed_ParsedBeforeRunConstruction` (source pin: parse+ExtractSeed before `new Run(seed:`, 1234 default kept) |
| 3 — `--qa-screenshot`, capture modes, 4 §9 states reachable | `QaBootHookTests.QaScreenshot_SavePngAndCaptureModes` (source pin: SavePng, script / `--qa-ticks` / first-frame — no fourth mode); `QaFixtureTests` (4 fixture scripts: combat/tending/modal/rot proxies); headless PNG validity = step 6b manual evidence |
| 4 — dump-state = canonical checkpoint JSON, round-trips | `QaRunnerTests.Runner_DumpState_WritesCanonicalJson`; `QaCheckpointTests.Dump_RoundTripsThroughRestore` |
| 5 — byte-identical determinism | `QaCheckpointTests.Determinism_TwoRuns_ByteIdentical` |
| 6 — headless pure-core tests + Boot.cs source pins | all `QaScriptTests` files above + `QaBootHookTests` (SpriteQaHookTests pattern) |
| 7 — editor-PID pre-flight | `QaBootHookTests.QaPreflight_LogLine` (`Bloomfall QA preflight` source pin); documented `pgrep` command = skill diff (manual review, AC 8) |
| 8 — skill update | manual diff review of `.opencode/skills/sdlc-manual-test/SKILL.md` (no xunit; pinned in Cycle 6) |

## TDD cycles

6 cycles → **split orchestrator mode** (step 5 `sdlc-implement`, two workers).

- [ ] Cycle 1: QaScript parser (pure core)
- [ ] Cycle 2: QaScriptRunner — advance/place/feed/ready/dump-state on a real Run
- [ ] Cycle 3: checkpoint round-trip + byte determinism
- [ ] Cycle 4: Boot.cs wiring + source pins
- [ ] Cycle 5: §9 state fixtures (4 states)
- [ ] Cycle 6: skill update + headless harness proof

### Cycle 1: QaScript parser (pure core)

- **Failing test:** `tests/Bloomfall.Game.Tests/QaScriptTests.cs` →
  `QaScriptParserTests`:
  - `Parse_SkipsCommentsAndBlanks` — `#` comment lines and blank lines produce
    no actions; line numbers of real actions count file lines (1-based).
  - `Parse_AcceptsAllSixVerbs` — `seed 1234`, `advance 120`, `place bulb 11 8`,
    `feed 11 8`, `ready`, `dump-state <path>` parse with exact arity.
  - `Parse_SeedNotFirst_Errors` — a `seed` line after any other action →
    `QaScriptError` carrying the file line number.
  - `Parse_UnknownVerb_Errors` — message format pinned:
    `qa-script error: line N: <bad line>` + allowed-verb list
    (seed/advance/place/feed/ready/dump-state); also malformed arity
    (`advance` with no ticks, `place` with 2 args, non-int seed/advance ticks).
- **Minimal implementation:** new `src/Bloomfall.Game/Qa/QaScript.cs` —
  `readonly record struct QaScriptAction(string Verb, string[] Args, int LineNumber)`;
  `sealed class QaScriptError : Exception` with `LineNumber`; static
  `QaScriptParser.Parse(string text) → IReadOnlyList<QaScriptAction>`; static
  `QaScriptParser.ExtractSeed(IReadOnlyList<QaScriptAction>) → int` (default
  1234; seed must be first action — the parser enforces ordering, ExtractSeed
  reads it). Zero Godot types (InputMapper pattern).
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` then
  `dotnet test tests/Bloomfall.Game.Tests --filter QaScriptParser` — RED (type
  missing) → GREEN after QaScript.cs.

### Cycle 2: QaScriptRunner — advance/place/feed/ready/dump-state on a real Run

- **Failing test:** `tests/Bloomfall.Game.Tests/QaScriptTests.cs` →
  `QaRunnerTests` (real `new Run(1234, dataRoot: Path.Combine(RepoRoot(), "data"))`,
  Sim.Tests pattern; log captured via an `Action<string>` callback):
  - `Runner_Advance_TicksExactly` — `advance 100` → `run.Sim.Tick == 100`;
    three `advance 40` lines → 120 (fixed-delta `Sim.Advance(TickClock.Dt)`,
    no frame/wall-clock dependence).
  - `Runner_BeginWaveOnce` — runner flips Scouting→Combat once (idempotent,
    Sim.cs:314-318); advance after construction ticks in Combat.
  - `Runner_Place_ValidFrame_Ok` — `place bulb 11 8` (root node) →
    `Sim.PlantOrganism(new GameCommandPlantOrganism(new Vec2i(11,8), "bulb",
    new[] { "thorn" }))` ok; organism exists at the tile.
  - `Runner_Place_UnknownFrame_ErrorNamesAllowedIds` — `place thorn 11 8` →
    error naming the allowed frame ids from frames.json array order
    (bulb/stalk/maw/bloom/spire) — evaluator note 1.
  - `Runner_Place_NonRoot_SimRejectionLogged` — `place bulb 5 5` → sim
    `NotRootNode` rejection; per-action log line carries the rejection detail
    (ux-spec failure legibility), no silent pass.
  - `Runner_Feed_UsesCompostPerGrowthStage` — feed amount comes from
    `fertility.json` `compost_per_growth_stage` (10), not a literal: grant 10
    compost → `feed 11 8` ok; grant 9 → `InsufficientCompost` rejection logged.
  - `Runner_Ready_StartsNextWave` — advance to Tending (≤4000 budget, Boot.cs:62
    precedent), `ready` → `ReadyCommand(new GameCommandReady())` ok, wave 2
    Combat.
  - `Runner_DumpState_WritesCanonicalJson` — `dump-state <path>` writes
    `RunCheckpoint.CaptureJson(run)`; file parses as JSON with
    `schema_version: 1`.
  - Per-action log lines pinned: `qa-script: line N <verb> ok` /
    `qa-script: line N <verb> rejected: <detail>` (mirrors Boot.cs:595 hint
    pattern).
- **Minimal implementation:** new `src/Bloomfall.Game/Qa/QaScriptRunner.cs` —
  zero-Godot `sealed class QaScriptRunner`; ctor `(Run run, IReadOnlyList<string>
  frameIds, int feedAmountPerStage, Action<string> log)`; calls
  `run.Sim.BeginWave()` once; `Execute(IReadOnlyList<QaScriptAction>)` dispatches
  the 6 verbs (seed = no-op log, already applied pre-Run by Boot/Cycle-4);
  `place` validates frame id against the passed `frameIds` (frames.json array
  order) then calls the sim seam directly (evaluator note 2 — sim is sole
  validator for scope/sap/occupancy); `dump-state` →
  `File.WriteAllText(path, RunCheckpoint.CaptureJson(run))`.
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` +
  `dotnet test tests/Bloomfall.Game.Tests --filter QaRunner` — RED → GREEN.

### Cycle 3: checkpoint round-trip + byte determinism (AC 4/5)

- **Failing test:** `tests/Bloomfall.Game.Tests/QaScriptTests.cs` →
  `QaCheckpointTests`:
  - `Dump_RoundTripsThroughRestore` — dump-state JSON →
    `RunCheckpoint.Restore(json, dataRoot)` → fresh Run with same seed/tick;
    re-capture the restored run → byte-identical JSON.
  - `Determinism_TwoRuns_ByteIdentical` — same script (`seed 1234`,
    `advance 300`, `place bulb 11 8`, `dump-state` to two files) executed on two
    fresh `Run(1234, dataRoot)` instances → `File.ReadAllBytes` equal (AC 5).
  - `WaveCombatDump_SatisfiesCaptureAssert` — script dumps during armed wave-1
    Combat after ≥ 1 tick since arm (`advance 60` then dump): exercises the
    `Tick >= WaveActiveSinceTick + 1` Debug.Assert (RunCheckpoint.cs:154-161,
    evaluator note 4 — xunit runs Debug, the assert fires otherwise).
- **Minimal implementation:** none expected beyond Cycles 1–2 (dump already uses
  the canonical serializer — reuse, don't fork); if a test exposes a gap, the fix
  stays inside `Qa/QaScriptRunner.cs` + `Qa/QaScript.cs`.
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` +
  `dotnet test tests/Bloomfall.Game.Tests --filter QaCheckpoint` — RED → GREEN.

### Cycle 4: Boot.cs wiring + source pins (AC 1/2/3/7)

- **Failing test:** `tests/Bloomfall.Game.Tests/QaBootHookTests.cs`
  (SpriteQaHookTests pattern — plain text parse of Boot.cs, no Godot
  instantiation):
  - `QaFlags_DetectedFromCmdlineUserArgs` — regex pins for `--qa-script` and
    `--qa-screenshot` detection via `OS.GetCmdlineUserArgs()` (mirroring the
    Boot.cs:398/416 lines; value extraction = flag index + 1 for the path).
  - `QaSeed_ParsedBeforeRunConstruction` — in `_Ready`, script parse +
    `ExtractSeed` textually precede `new Run(seed:`; default seed 1234 and the
    `res://res/data` + repo-root fallback resolution (Boot.cs:80-83) kept intact
    (plan Risk 2 regression).
  - `QaDump_UsesCaptureJson` — Boot.cs references `RunCheckpoint.CaptureJson`.
  - `QaScreenshot_SavePngAndCaptureModes` — `SavePng` capture present; the three
    pinned capture modes only (after script's final action; `--qa-ticks <n>` with
    no script; first processed frame with no flags — plan Risk 6, no fourth mode);
    capture log line records `tick`, `phase`, `_animTime` (ux-spec capture
    contract; `_animTime` Combat gate Boot.cs:491).
  - `QaPreflight_LogLine` — `Bloomfall QA preflight` log line present, emitted
    when QA flags are active (AC 7; Boot.cs cannot pgrep portably — the shell
    command lives in the skill, evaluator note 8).
- **Minimal implementation:** `src/Bloomfall.Game/Scenes/Boot.cs` edits only:
  - fields `_qaScriptPath`, `_qaScreenshotPath`, `_qaTicks`, `_qaScript`
    (`IReadOnlyList<QaScriptAction>`), `_qaDone`;
  - `_Ready`: detect flags from `OS.GetCmdlineUserArgs()`; if `--qa-script`, read
    + parse the file (error → `qa-script error: line N: ...` + non-zero exit via
    `GetTree().Quit(1)`); `ExtractSeed` (default 1234) **before** `new Run`;
    construct Run with that seed, same data-root resolution; construct
    `QaScriptRunner(_run, LoadFrameIds(_run.DataDir), LoadCompostPerGrowthStage(_run.DataDir), GD.Print)`
    (reuse the existing Boot.cs:694-714 loaders); log `Bloomfall QA preflight`
    line; `--scripted-loop`/`--sprite-qa` blocks untouched (additive).
  - `_Process`: when `_qaScript` active and `!_qaDone` — first frame executes the
    whole script synchronously (fixed-delta Advance inside the runner; frame-rate
    independent), sets `_qaDone`; if `--qa-screenshot` set, capture on the frame
    after the final action (`GetViewport().GetTexture().GetImage().SavePng(path)`
    — verify the GodotSharp 4.8 API surface before pinning, M0-003 knowledge);
    log absolute path + tick/phase/_animTime. `--qa-ticks <n>` no-script mode:
    advance n ticks via the same fixed-delta path, then capture. No flags: capture
    after the first processed frame. After capture, advancing stops (mirror
    `_scriptDone`).
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` +
  `dotnet test tests/Bloomfall.Game.Tests` (QaBootHookTests RED → GREEN; existing
  SpriteQaHookTests / TestProjectSmokeTests / InputMapperTests stay green) +
  `dotnet test tests/Bloomfall.Sim.Tests` + `git diff --stat -- src/Bloomfall.Sim`
  (must be empty).
- **Manual proof (feeds Cycle 6):** SyncData → build → headless
  `Godot --headless . -- --qa-script <fixture> --qa-screenshot /tmp/qa.png`
  exits 0/124 with the pinned log lines (CI keeps to build+test).

### Cycle 5: §9 state fixtures (AC 3/6)

- **Failing test:** `tests/Bloomfall.Game.Tests/QaScriptTests.cs` →
  `QaFixtureTests` (embedded fixture scripts, real `Run(1234, dataRoot)`,
  runner log captured):
  - `Fixture_WaveCombat` — `seed 1234` / `advance 60` / `dump-state`: dump parses,
    `phase == Combat`, `tick >= WaveActiveSinceTick + 1` (evaluator note 4);
    wave-1 cinderling spawned (Enemies non-empty by tick 60 — wave 1 dues 0/30/…/150).
  - `Fixture_TendingHud` — `seed 1234` / `advance 4000` / `dump-state`:
    `phase == Tending` (wave-1 clear parks Tending; 4000-tick budget precedent
    Boot.cs:62).
  - `Fixture_ModalOpen` — `seed 1234` / `place bulb 11 8` / `advance 4000` /
    `ready` / `advance 4000` / `dump-state`: `PendingDreamId != ""` (wave 2 is a
    dream wave — Sim.cs:1160-1162) and `phase == Tending`; do NOT choose-dream
    (ux-spec: modal must be open at capture). If the planted bulbs don't hold
    wave 2 (leak/defeat), add root-node plants (8 root nodes available; sap 120
    + trickle funds bulb 40 each) — tune against the sim, keep the grammar at
    6 verbs.
  - `Fixture_HighFertilityRot` — `seed 1234` / `place bulb` on multiple root
    nodes / `advance 4000` / `ready` / `advance 4000` / `ready` / `advance 12000`
    / `dump-state`: assert `Fertility.Value >= 0.6` (0.2 start + corpse-pile
    decay latches +0.04; decay latch = 2700 ticks per pile, piles form on enemy
    death Sim.cs:1487-1513; ≥ 8000-tick budget per ux-spec, 12000 chosen because
    late-wave-3 piles need a full 2700-tick latch). **Deviation hatch (plan Risk 5
    / evaluator note 5):** pile merging (adjacent deaths collapse into one
    latch-bearing pile) and `maw.eat_fertility_gain = 0.0` make 0.6 tight; if the
    sim proves it unreachable within budget, the fixture asserts the achieved
    value and the runner log carries
    `DEVIATION: rot state unreachable within budget — fertility <value>` — never
    a silent pass. Tune placements first (spread root nodes to minimize merging).
- **Minimal implementation:** fixture tuning lives in the test file; only add
  runner/test support if a fixture exposes a gap (no 7th verb — grammar pinned
  at 6, ux-spec 3C; `choose-dream` not needed since modal-open must NOT choose).
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` +
  `dotnet test tests/Bloomfall.Game.Tests --filter QaFixture` — RED → GREEN
  (rot fixture passes or pins the logged deviation).

### Cycle 6: skill update + headless harness proof (AC 8 + end-to-end)

- **Failing test:** none new (docs + manual evidence; AC 8 is a manual diff
  review). The cycle's RED/GREEN is the headless proof itself.
- **Minimal implementation:** `.opencode/skills/sdlc-manual-test/SKILL.md`
  edit (evaluator note 7 — formalization, not cold start; the skill already
  forward-references `--qa-script`/`--qa-screenshot`):
  - promote harness cases to the **default execution mode**: `--qa-script`
    fixture per §9 state, `--qa-screenshot` PNG, golden 1152×648 in GUI mode;
  - add the editor-PID pre-flight: documented `pgrep -fl "Godot"` (or
    editor-specific args) command that prints offending PID(s) + one-line remedy
    ("close the editor or use a clean shell") and exits non-zero when an editor
    is running (AC 7; VIS-001 pain point);
  - keep the log-grep / `screencapture -x` + `caffeinate` cases as documented
    fallbacks; keep the stale-assembly checklist (SyncData → build → editor
    reload) intact;
  - state the split explicitly (plan Risk 1 / ux-spec): headless PNG = plumbing
    proof (valid file, exit code); golden pixels are GUI-mode only.
- **Data changes:** none.
- **Verify:**
  - `dotnet build BLOOMFALL.sln`
  - `dotnet test tests/Bloomfall.Game.Tests` + `dotnet test tests/Bloomfall.Sim.Tests`
  - `git diff --stat -- src/Bloomfall.Sim` — must be empty
  - `dotnet run --project tools/SyncData`, then headless proof:
    `cd src/Bloomfall.Game && timeout 30 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --qa-script <wave-combat fixture> --qa-screenshot <out>.png`
    → exit 0/124, `schema_version: 1` dump, valid PNG file, `qa-script:` per-action
    log lines, `Bloomfall QA preflight` line (step 6b evidence).

## Branch

`sdlc/BACKLOG-005-godot-qa-harness` (step 5 orchestrator owns branch setup).

## Out of scope for this task

- `Bloomfall.Sim` changes — diff must stay empty (`Run(int seed, string? dataRoot)`
  Run.cs:30 already accepts any seed).
- Retiring `--scripted-loop` / `--sprite-qa` (CI + step 6b greps depend on them;
  the harness is additive).
- Golden PNG generation/committing (step 6b's job; GUI-mode 1152×648 pixels).
- `data/` JSON content changes (script format is tooling).
- GDScript scenes (VIS-001's `tc06_dump.tscn` improvisation is replaced, C#-side only).
- `choose-dream <dream-id> <option-id>` verb — not needed by any pinned fixture
  (modal-open must NOT choose); add only if step 5 finds a fixture needs it
  (ux-spec optional-verb clause).
- story.md cosmetic trim (evaluator note 6: duplicated priority paragraph,
  stale BACKLOG-003/004/VIS-004 states) — only if the file is touched anyway.

## Risks / fallbacks

1. **Headless screenshot may be blank** (plan Risk 1): headless uses a dummy
   rendering driver — AC 3 requires a *valid PNG file* headless; real pixels are
   GUI-mode only. Fallback stays `screencapture -x` (skill documents both).
2. **`_Ready` reorder regression** (plan Risk 2): script parse + seed extraction
   move before `new Run`; keep default seed 1234 and the `res://res/data` +
   repo-root fallback resolution byte-identical. Regression guard: existing
   headless smoke + `SpriteQaHookTests`/`TestProjectSmokeTests` pins + the
   `QaSeed_ParsedBeforeRunConstruction` source pin.
3. **Editor-PID detection is heuristic** (plan Risk 3): Boot.cs cannot pgrep
   portably — the shell command is documented in the skill (excludes the QA run's
   own PID via editor-specific args); Boot.cs logs the `Bloomfall QA preflight`
   line. Source pin + manual skill review cover both halves.
4. **`place` frame-vs-organ naming** (evaluator note 1): first arg is a frames.json
   id (bulb/stalk/maw/bloom/spire), organ list defaults to `["thorn"]`; the
   unknown-frame error names the allowed ids from frames.json array order
   (never `FrameCatalog.All` — M3a-001 knowledge).
5. **Plant scope via the sim, not the mapper** (evaluator note 2):
   `InputMapper.ResolveClick` only yields Plant on root-node tiles; the runner
   calls `Sim.PlantOrganism` directly for arbitrary script coordinates and prints
   the sim's rejection detail (NotRootNode/Occupied/InsufficientSap) on the
   per-action log line.
6. **Wallet math for fixtures** (evaluator note 3): planting costs sap (bulb 40,
   start 120 — fine); `feed` costs 10 compost/stage but starting compost is 0 —
   compost arrives via corpse decay / enemy death_compost / sickle, not wave
   rewards (sap). The rot fixture budgets decay-first, feed-after; wave-combat/
   tending/modal fixtures don't feed at all.
7. **Capture Debug.Assert** (evaluator note 4): mid-armed-wave Combat capture
   requires `Tick >= WaveActiveSinceTick + 1` (RunCheckpoint.cs:154-161; Debug
   build asserts). Every combat-phase fixture dumps after ≥ 1 combat tick
   (wave-combat fixture: advance 60).
8. **Rot reachability is tight** (evaluator note 5 / plan Risk 5): 0.2 → 0.6 needs
   ~10 one-shot decay latches (+0.04 each, 2700 ticks per pile); adjacent pile
   merging collapses latches and `maw.eat_fertility_gain = 0.0`. Use the
   deviation hatch: spread root-node plants to minimize merging, 12000-tick
   budget, assert the achieved value + `DEVIATION:` log line if 0.6 is unreachable —
   never a silent pass.
9. **GodotSharp 4.8 API gaps** (M0-003 knowledge): verify
   `GetViewport().GetTexture().GetImage().SavePng(path)` against the SDK before
   pinning in Cycle 4; fallback = `Image.CreateFromTexture`-style alternatives
   documented in the cycle if the chain differs.
10. **Stale-assembly trap** (AGENTS.md): any GUI-mode proof needs SyncData →
    build → editor reload first — echoed in the Cycle 6 verify and kept in the
    skill update.