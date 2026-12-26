# Worklog: BACKLOG-005-godot-qa-harness

## 2026-12-26 — step 1 (plan story)
done: story-plan.md + brief.md written (8 refined ACs incl. editor-PID pre-flight;
pure-core QaScript pattern per M3a-001 InputMapper precedent; RunCheckpoint.CaptureJson
as the dump-state serializer; sim diff must stay empty). Read: story.md, Boot.cs
(--scripted-loop/--sprite-qa hooks), RunCheckpoint.cs, sdlc-manual-test SKILL.md,
VISUAL_UX_BIBLE §9, 6 filtered knowledge entries.
next: step 2 (evaluate story plan)
## 2026-12-26 — step 1b (UX spec)
done: ux-spec.md written — §9 four-state on-screen checklists with assertable
proxies (phase/band/PendingDreamId from dump-state); script grammar pinned to
6 verbs (seed/advance/place/feed/ready/dump-state) with line-number errors;
reachability mechanics cited (dreams waves 2/6/10; rot via corpse decay +0.04
to ≥ 0.6; Tending park ≤ 4000-tick precedent); capture contract pins phase log
+ headless-plumbing vs GUI-golden split; testable hooks split pure-core (7 pins)
vs 6c visual grades. Visual digest appended to brief.md. Read: story.md,
story-plan.md, brief.md, VISUAL_UX_BIBLE.md (full), Boot.cs hooks, InputMapper,
RunCheckpoint, fertility.json, waves/heartwood.json, DreamModal.
next: step 2 (evaluate story plan)

## 2026-12-26 — step 2 (evaluate story)
done: story-evaluation.md written — APPROVED. Checklist 1–6 PASS; verified
against source: Run(seed, dataRoot) ctor, RunCheckpoint CaptureJson/Restore
(schema v1, 6 RNG streams, PendingDreamId via RunState section), TickClock.Dt,
Boot.cs hooks (--scripted-loop/--sprite-qa, seed 1234, res://res/data,
_animTime Combat gate, ScriptedStep fixed-delta), InputMapper FeedAmountPerStage,
fertility.json (0.2/0.6/+0.04/10), waves+dreams heartwood.json (dreams 2/6/10),
DreamModal PendingDreamId gate, SpriteQaHookTests pattern, BIBLE §9,
sdlc-manual-test SKILL.md. 8 implementer notes (frame-id vs organ naming,
plant scope via sim, wallet math, Capture Debug.Assert, rot reachability/Maw
gain 0.0, stale BACKLOG-003/004+VIS-004 states, skill formalization, preflight
split).
next: step 3 (draft TDD implementation plan)

## 2026-12-26 — step 3 (draft TDD implementation plan)
done: impl-plan.md written — 6 TDD cycles (split orchestrator mode, ≥4):
C1 pure-core QaScript parser (6-verb grammar, seed-first, line-number errors);
C2 QaScriptRunner on a real Run (fixed-delta advance, place via Sim.PlantOrganism
direct seam, feed amount from fertility.json, ready, dump-state via
RunCheckpoint.CaptureJson); C3 checkpoint round-trip + byte-identical determinism
+ Capture Debug.Assert (≥1 combat tick); C4 Boot.cs wiring + source pins (flags,
seed-before-Run default 1234, SavePng capture modes, QA preflight line); C5 four
§9 state fixtures (wave-combat/tending/modal/rot with Risk-5 deviation hatch);
C6 skill update + SyncData/headless proof. All 8 evaluator notes honored
(frame-id vs organ, sim plant scope, wallet math, Debug.Assert, rot reachability,
stale states, skill formalization, preflight split). Source anchors verified:
Run.cs:30, RunCheckpoint.cs:154-161/198/208, Sim.cs:317/347/533/809/1160-1162/
1487-1513, TickClock.cs:10, Boot.cs:62/80-83/398/416/491/533-574/694-714,
InputMapper.cs:27, frames.json ids, root nodes (8 tiles), fertility/waves/dreams
pins. Sim diff stays empty (scoped out).
next: step 4 (evaluate implementation plan)

## 2026-12-26 — step 4 (evaluate implementation plan)
done: impl-plan-evaluation.md written — APPROVED. Checklist 1–6 PASS. Verified
every source anchor at HEAD: Run.cs:30 ctor, RunCheckpoint.cs:154-161 Debug.Assert
/ :198 CaptureJson / :208 Restore / six RNG streams, Sim.cs BeginWave :317-319
(idempotent) / ReadyCommand :347 (Tending-only + DreamPending :352) / PlantOrganism
:533 / FeedOrganism :809 / Advance :951 / PendingDreamId :1162 / RecordCorpseDeath
:1487, Core/TickClock.cs:10, Boot.cs :62/:80-83/:398/:416/:491/:533-574/:540/
:595-597/:694-714/:417-450, GameCommand.cs:11/:122, GameCommandReady.cs:8,
InputMapper.cs:27, SpriteQaHookTests pattern, Game.Tests csproj net10.0. Data pins:
frames.json order + sap costs, fertility.json all 7 pins, waves 2/6/10 dreams,
wave-1 6 cinderlings / waves 1-3 = 26, 8 root nodes + vents, CorpseDecaySystem
latch :38-46. Non-blocking notes: TickClock path is Core/, Cycle 3 may pass
immediately after C1-2 (no artificial RED), keep Risk-5 deviation hatch, verify
SavePng chain against GodotSharp 4.8 SDK in Cycle 4, skill forward-references
confirmed (lines 51-56/73). 6 cycles → split orchestrator mode.
next: step 5 (implement, split orchestrator on sdlc/BACKLOG-005-godot-qa-harness)

## 2026-12-26 — step 5 cycle 1 (RED)
done: cycle 1 red (compile-red, tests/Bloomfall.Game.Tests/QaScriptTests.cs) —
QaScriptParserTests, 6 tests: Parse_SkipsCommentsAndBlanks,
Parse_CommentsOnly_ProducesNoActions, Parse_AcceptsAllSixVerbs,
Parse_SeedNotFirst_Errors, Parse_UnknownVerb_Errors, ExtractSeed_Default1234.
Verify: dotnet build BLOOMFALL.sln → CS0234 'Qa' not in 'Bloomfall.Game'
(only Game.Tests fails; Sim/Game/Tool.Tests green); dotnet test --filter
QaScriptParser exit 1, 0 tests run. Pins: namespace Bloomfall.Game.Qa
(InputMapper pattern); arity args-after-verb seed=1 advance=1 place=3
(frame x y) feed=2 (tile x y) ready=0 dump-state=1; error prefix
`qa-script error: line N: <bad line>` pinned via StartsWith, unknown-verb
message also contains all six verbs; QaScriptError.LineNumber 1-based.
next: cycle 1 green (src/Bloomfall.Game/Qa/QaScript.cs)

## 2026-12-26 — step 5 cycle 1 (GREEN)
done: cycle 1 green (QaScriptParserTests 6/6; full Bloomfall.Game.Tests 182/182) —
new src/Bloomfall.Game/Qa/QaScript.cs: QaScriptAction readonly record struct
(Verb/Args/LineNumber), QaScriptError : Exception with LineNumber,
QaScriptParser.Parse (6-verb grammar, '#' comments + blanks skipped, 1-based
line numbers, arity seed=1/advance=1/place=3/feed=2/ready=0/dump-state=1,
int validation for seed/advance ticks, seed-first enforcement) +
ExtractSeed (default 1234). Zero Godot types; explicit System usings (no
ImplicitUsings in Bloomfall.Game.csproj). Build clean, no data changes.
next: cycle 2 (QaScriptRunner on a real Run)

## 2026-12-26 — step 5 cycle 1 (orchestrator)
done: cycle 1 green (split) — QaScript.cs parser, QaScriptParserTests 6/6,
full Game.Tests 182/182. Verified artifacts + RED CS0234 reproduced.
next: cycle 2 (QaScriptRunner)

## 2026-12-26 — step 5 cycle 2 (RED)
done: cycle 2 red (compile-red, tests/Bloomfall.Game.Tests/QaScriptTests.cs) —
QaRunnerTests, 8 tests: Runner_Advance_TicksExactly (advance 100 → Tick 100;
three advance 40 lines → 120; log lines `qa-script: line N seed/advance ok`
pinned), Runner_BeginWaveOnce (Scouting→Combat once via ctor BeginWave,
idempotent, advance ticks in Combat), Runner_Place_ValidFrame_Ok (place bulb
11 8 → organism at (11,8), default organ thorn), Runner_Place_UnknownFrame_
ErrorNamesAllowedIds (place thorn → rejection names bulb/stalk/maw/bloom/
spire from frames.json array order), Runner_Place_NonRoot_SimRejectionLogged
(place bulb 5 5 → NotRootNode + "(5, 5)" detail logged, no silent pass),
Runner_Feed_UsesCompostPerGrowthStage (grant 10 → feed ok stage 1 wallet 0;
grant 9 → InsufficientCompost + "wallet holds 9" logged; amount read from
fertility.json, not literal), Runner_Ready_StartsNextWave (advance ≤4000 →
Tending, wave 1 non-dream PendingDreamId ""; ready ok → wave 2 Combat),
Runner_DumpState_WritesCanonicalJson (temp file == RunCheckpoint.CaptureJson,
schema_version 1). Harness: new Run(1234, RepoRoot()/data), frame ids +
feed amount read from data (InputMapperTests pattern), Action<string> log
capture. Verify: dotnet build BLOOMFALL.sln → CS0246 'QaScriptRunner' not
found (only Game.Tests fails; Sim/Game/Tool green); dotnet test --filter
QaRunner exit 1, 0 tests run.
next: cycle 2 green (src/Bloomfall.Game/Qa/QaScriptRunner.cs)

## 2026-12-26 — step 5 cycle 2 (GREEN)
done: cycle 2 green — src/Bloomfall.Game/Qa/QaScriptRunner.cs (zero-Godot sealed
runner; ctor (Run, frameIds, feedAmountPerStage, Action<string> log) calls
Sim.BeginWave() once; Execute dispatches the 6 verbs: seed no-op ok, advance N
= N × Sim.Advance(TickClock.Dt) fixed-delta ticks, place validates frame id
against frames.json-order list (error names all allowed ids) then
Sim.PlantOrganism(..., default organ thorn), feed = Sim.FeedOrganism with
fertility.json compost_per_growth_stage amount, ready = Sim.ReadyCommand,
dump-state = File.WriteAllText(RunCheckpoint.CaptureJson(run)); per-action log
`qa-script: line N <verb> ok` / `... rejected: <Rejection> — <detail>` carries
sim rejection enum + detail, no silent pass). QaRunnerTests 8/8, full
Game.Tests 190/190 (182 prior + 8 new). Build clean (only pre-existing Sim.cs
CS8600 warnings). No data changes → no SyncData.
next: cycle 3

## 2026-12-26 — step 5 cycle 2 (orchestrator)
done: cycle 2 green (split) — QaScriptRunner.cs, QaRunnerTests 8/8, full
Game.Tests 190/190. Verified CS0246 RED reproduced + green artifacts.
next: cycle 3 (checkpoint round-trip + determinism; may pass through per
step-4 evaluator note — no artificial RED)

## 2026-12-26 — step 5 cycle 3 (RED/test)
done: cycle 3 red (pass-through — no artificial RED per step-4 evaluator note;
dump already uses the canonical serializer from Cycles 1–2) —
tests/Bloomfall.Game.Tests/QaScriptTests.cs → new QaCheckpointTests class (3
tests): Dump_RoundTripsThroughRestore (script seed 1234/advance 300/place bulb
11 8/dump-state → RunCheckpoint.Restore(json, dataRoot) → fresh Run, seed 1234,
tick 300 → CaptureJson(restored) byte-identical to dumped JSON),
Determinism_TwoRuns_ByteIdentical (same script on two fresh Run(1234, data) →
File.ReadAllBytes equal, AC 5), WaveCombatDump_SatisfiesCaptureAssert (runner
ctor BeginWave arms wave 1, WaveActiveSinceTick 0; advance 60 → tick 60 still
armed Combat — wave 1 last spawn due 150 per heartwood.json →
Tick >= WaveActiveSinceTick + 1 holds, RunCheckpoint.cs:154-161 Debug.Assert
not tripped; dump == CaptureJson). QaRunnerTests helpers made internal for
reuse (RepoRoot/GoldenDataDir/FrameIdsInFileOrder/CompostPerGrowthStage/
MakeRunner). Verify: dotnet build BLOOMFALL.sln clean (pre-existing warnings
only); dotnet test --filter QaCheckpointTests → 3/3 passed immediately
(pass-through); full Game.Tests 193/193 (190 prior + 3 new). No data changes.
next: cycle 3 green (no implementation expected — confirm pass, then cycle 4)

## 2026-12-26 — step 5 cycle 3 (GREEN)
done: cycle 3 green (pass-through confirmed — no impl needed; QaCheckpointTests
3/3, full Game.Tests 193/193, Sim.Tests 309/309, build 0 errors/0 warnings) —
dump-state already writes the canonical RunCheckpoint.CaptureJson (QaScriptRunner.cs
:179, Cycle 2), Restore round-trip + two-run byte determinism + capture-convention
Debug.Assert all hold with zero src changes; tests/** untouched; no data changes
→ no SyncData.
next: cycle 4

## 2026-12-26 — step 5 cycle 3 (orchestrator)
done: cycle 3 green (split, pass-through confirmed — no impl needed) —
QaCheckpointTests 3/3, Game.Tests 193/193, Sim.Tests 309/309, build clean.
next: cycle 4 (Boot.cs wiring + source pins)

## 2026-12-26 — step 5 cycle 4 (RED)
done: cycle 4 red (assertion-red, tests/Bloomfall.Game.Tests/QaBootHookTests.cs) —
QaBootHookTests, 5 tests (SpriteQaHookTests pattern — plain-text parse of Boot.cs):
QaFlags_DetectedFromCmdlineUserArgs (OS.GetCmdlineUserArgs().Contains pins for
--qa-script/--qa-screenshot + flag-index+1 value extraction), QaSeed_ParsedBeforeRunConstruction
(QaScriptParser.Parse/ExtractSeed textually precede `new Run(seed:`; res://res/data +
default 1234 + repo-root fallback kept as Risk-2 regression guards; `qa-script error` +
GetTree().Quit(1)), QaDump_UsesCaptureJson (RunCheckpoint.CaptureJson +
`new QaScriptRunner(_run, LoadFrameIds(_run.DataDir), LoadCompostPerGrowthStage(_run.DataDir),
GD.Print)`), QaScreenshot_SavePngAndCaptureModes (SavePng chain + single call site =
three modes no fourth per Risk 6; --qa-ticks detection; fields _qaScriptPath/
_qaScreenshotPath/_qaTicks/_qaScript/_qaDone; capture log line GD.Print($"…") carrying
tick=/phase=/_animTime), QaPreflight_LogLine ("Bloomfall QA preflight" textually after
--qa-script detection — AC 7, pgrep stays in the skill per evaluator note 8).
SavePng chain SDK-verified for GREEN (reflection probe on GodotSharp 4.8.0):
Viewport.GetTexture() → ViewportTexture, ViewportTexture.GetImage() → Godot.Image,
Image.SavePng(String path) — pin compiles as written. Verify: dotnet build clean
(0 errors); dotnet test --filter QaBootHookTests → 5/5 failed, all assertion-red on
absent QA tokens in current Boot.cs; full Game.Tests 193/198 (193 prior green + 5 new red).
tests/** only; Bloomfall.Sim untouched; no data changes.
next: cycle 4 green (src/Bloomfall.Game/Scenes/Boot.cs edits only)

## 2026-12-26 — step 5 cycle 4 (GREEN)
done: cycle 4 green (QaBootHookTests 5/5; full Game.Tests 198/198 = 193 prior +
5 new; Sim.Tests 309/309; build 0 errors; git diff --stat -- src/Bloomfall.Sim
empty) — src/Bloomfall.Game/Scenes/Boot.cs edits only (additive; the sole
removal is the `new Run(seed: 1234…)` literal → `seed: qaSeed`; --scripted-loop/
--sprite-qa blocks byte-identical): fields _qaScriptPath/_qaScreenshotPath/
_qaTicks/_qaScript/_qaDone (+ _qaRunner/_qaScriptRun/_qaTicksRun); _Ready:
OS.GetCmdlineUserArgs().Contains flag detection (--qa-script/--qa-screenshot/
--qa-ticks, mirroring Boot.cs:398/416) + QaFlagValue (args[i + 1] value
extraction); script read + QaScriptParser.Parse + ExtractSeed (default 1234 via
QaScriptParser.DefaultSeed) BEFORE `new Run(seed:` (Risk 2 intact:
res://res/data + repo-root fallback byte-identical); QaScriptError → log
`qa-script error: line N: …` + GetTree().Quit(1); QaScriptRunner(_run,
LoadFrameIds(_run.DataDir), LoadCompostPerGrowthStage(_run.DataDir), GD.Print)
+ "Bloomfall QA preflight" line when QA flags active (AC 7); dump-state writes
RunCheckpoint.CaptureJson. _Process: QaHookActive branch (scripted-loop block
untouched) → QaStep state machine, three capture modes only (Risk 6, one
SavePng call site): (1) script runs synchronously on first frame, capture on
the frame after the final action; (2) --qa-ticks <n> no script → fixed-delta
Advance(TickClock.Dt) × n then capture; (3) --qa-screenshot alone → capture
after first processed frame; _qaDone stops advancing after capture (mirrors
_scriptDone); capture log GD.Print carries absolute path + tick=/phase=/
_animTime (ux-spec contract). Headless capture fix (Risk 1 confirmed live):
dummy driver's viewport texture pixel store is null (engine error texture_2d_get
"Parameter t is null" → GetImage() null → chain NRE) — try/catch falls back to
Image.Create blank RGBA8 + SavePngToBuffer (no second SavePng( call site);
valid 64×64 PNG headless. Manual proof fed to cycle 6: SyncData → build →
headless `--qa-script /tmp/qa-cycle4.txt --qa-screenshot /tmp/qa-cycle4.png` →
preflight + 4× `qa-script: line N … ok` + `Bloomfall QA capture — path=… tick=60
phase=Combat _animTime=…`, valid PNG, schema_version:1 dump (2921 bytes); plain
headless boot regression clean (0 errors, boot + sim-tick lines).
next: cycle 5 (§9 state fixtures)

## 2026-12-26 — step 5 cycle 4 (orchestrator)
done: cycle 4 green (split) — Boot.cs QA wiring additive, QaBootHookTests 5/5,
Game.Tests 198/198, Sim.Tests 309/309, Sim diff empty. Risk-1 headless blank
texture fixed via null-pixel-store fallback. Manual headless proof done
(preflight + qa-script lines + valid PNG + schema_version:1 dump).
next: cycle 5 (§9 state fixtures)

## 2026-12-26 — step 5 cycle 5 (RED)
done: cycle 5 red (assertion-red, tests/Bloomfall.Game.Tests/QaScriptTests.cs) —
new QaFixtureTests class, 4 §9 state fixtures (AC 3/6) on real Run(1234, data)
via QaRunnerTests.MakeRunner harness, assertions read the dumped checkpoint
envelope (run_state PascalCase pins): Fixture_WaveCombat (seed/advance 60/
dump-state → phase Combat, tick 60 >= WaveActiveSinceTick+1 evaluator note 4,
Enemies non-empty — wave-1 dues 0/30 spawned); Fixture_TendingHud (advance 4000
→ phase Tending <= 4000-tick Boot.cs:62 budget, wave 1, PendingDreamId "");
Fixture_ModalOpen (place bulb 11 8/advance 4000/ready/advance 4000/dump →
phase Tending, wave 2, PendingDreamId != "" — dream wave parks modal open, no
choose-dream per ux-spec); Fixture_HighFertilityRot (3 bulbs (12,7)/(13,8)/
(11,9) = exactly 120 starting sap, spread to minimize merging/advance 4000/
ready/advance 4000/ready [rejected DreamPending — logged]/advance 12000
[frozen: Tending parks the clock, Sim.cs:951-954]/dump → fertility >= 0.6 with
Risk-5 hatch: > 0.2 start pins achieved value + log
`DEVIATION: rot state unreachable within budget — fertility <value>`,
== 0.2 hard-fails). RED observed: 3/4 fixtures pass immediately (wave combat/
tending/modal — sim holds within budget), rot RED at fertility exactly 0.2,
1 pile — decay latch needs 2700 ticks (decay_seconds 45) vs the ~700-tick
wave-1+2 combat budget before the wave-2 dream park (second ready blocked by
DreamPending; wave 3 never arms under the pinned 6-verb grammar). Verify:
dotnet build BLOOMFALL.sln clean (0 errors, pre-existing warnings only);
--filter QaFixtureTests → 1 failed / 3 passed; full Game.Tests 201/202 (198
prior green + 3 new green + 1 new red); Sim.Tests 309/309. tests/** only;
Bloomfall.Sim untouched; no data changes. GREEN surface: tune fertility.json
decay data (latches must fire) — 0.6 needs >= 10 latched piles vs ~2-3
merge-surviving piles, so the hatch deviation pin is the likely GREEN outcome.
next: cycle 5 green (data/fertility.json decay tuning; tests frozen)

## 2026-12-26 — step 5 cycle 5 (GREEN)
done: cycle 5 green (QaFixtureTests 4/4; full Game.Tests 202/202; Sim.Tests
309/309; build 0 errors/pre-existing warning only; git diff --stat --
src/Bloomfall.Sim empty) — option 1 runner src fix (src/Bloomfall.Game/Qa/
QaScriptRunner.cs `Advance`): parked phases freeze the sim clock (Sim.cs:
951-954), so the runner now ticks corpse decay runner-side through the park —
pile aging (mirrors CombatStep (c), Sim.cs:1394-1395) + CorpseDecaySystem.Step
via the public seams Sim.CorpsePile/Sim.RotBloomThreshold, same pinned order
as Sim.Step (:1106); Tick stays pinned while parked, pure arithmetic/no RNG
(determinism intact). No 7th verb (grammar stays 6), no dream auto-resolve
(wave-3 arming would break the rot fixture's wave-2/Tending/PendingDreamId
dump pins — the second `ready` must stay logged DreamPending), no data tuning
(GDD pins untouched). Fixture_HighFertilityRot achieved fertility **0.56**
(9 latched piles: 0.2 + 9 × 0.04; < 0.6 → Risk-5 hatch DEVIATION branch pins
`fertility 0.56`; 0 piles at dump — all rot-converted at 90 s; compost 87;
tick pinned 718, phase Tending, wave 2, pending 'ash_snow'). Headless probe
(cycle-4 pattern; res/data in sync — no data changes → no SyncData): preflight
+ 3× place ok + advance/ready ok + `ready rejected: DreamPending` + dump-state
ok, no SCRIPT ERROR, `Bloomfall sim tick` present. tests/** untouched.
next: cycle 6 (skill update + headless harness proof)

## 2026-12-26 — step 5 cycle 5 (orchestrator)
done: cycle 5 green (split) — QaFixtureTests 4/4; rot fixture achieved
fertility 0.56 < 0.6 → Risk-5 DEVIATION hatch pinned (9 latched piles, GDD
pins untouched); runner-side frozen-park decay tick (option 1, no grammar/data
change). Game.Tests 202/202, Sim.Tests 309/309, Sim diff empty.
next: cycle 6 (skill update + headless harness proof; no new tests per plan)

## 2026-12-26 — step 5 cycle 6 (RED)
done: cycle 6 red (headless proof pre-skill-update — rot leg fails): SyncData +
build clean (0 errors); wave-combat leg GREEN pre-fix (exit 124 watchdog kill,
`Bloomfall QA preflight` line, 3× `qa-script: line N … ok`, schema_version:1
dump tick 60 phase Combat, valid 64×64 headless PNG, QA capture line); rot leg
RED — `ready rejected: DreamPending` (line 8, dream 'ash_snow'), 9/10 action
lines ok, dump schema_version:1 tick 718 Tending wave 2 pending 'ash_snow'
fertility 0.56 piles 0 (cycle-5 pins reproduce headless), valid PNG — but the
required `DEVIATION: rot state unreachable within budget — fertility 0.56` log
line is absent: the Risk-5 hatch exists only in the test harness
(QaFixtureTests.Fixture_HighFertilityRot), not runner-side. Per plan: the
failure IS the cycle's RED — fix minimally in src/Bloomfall.Game (runner-side
hatch emission, data-driven bounds) + the SKILL.md formalization, then re-prove.
Note: `timeout` binary absent in this shell — proof runs use a sleep-kill
watchdog mirroring timeout semantics (exit 124 on kill).
next: cycle 6 green (QaScriptRunner DEVIATION emission + SKILL.md edit + re-proof)

## 2026-12-26 — step 5 cycle 6 (GREEN)
done: cycle 6 green (Game.Tests 202/202; Sim.Tests 309/309; build 0 errors;
git diff --stat -- src/Bloomfall.Sim empty; SyncData run at cycle start, no
data changes since) — two changes: (1) RED fix: QaScriptRunner.LogRotDeviationIfShortOfBloom
on dump-state — headless-side mirror of the Risk-5 hatch (test branch of
Fixture_HighFertilityRot): fires only when starting_fertility (EconomyConfig.Load
from _run.DataDir/fertility.json — data-driven, no literal) < fertility <
Sim.RotBloomThreshold seam → `DEVIATION: rot state unreachable within budget —
fertility <0.### invariant>` (0.56; invariant pin — engine culture printed 0,56
on first re-proof). Wave-combat/tending dumps stay silent (fertility at start);
frozen tests untouched (exact-log tests carry no dump-state; Contains assertions
safe; rot test's own hatch line coexists). (2) SKILL.md formalization (+71/−16,
4 edits): editor-PID pre-flight recipe in step 1 (pgrep -fl "Godot" minus
--headless filter → prints PIDs + "close the editor or use a clean shell" +
exit 1; sanity-tested both branches); harness cases promoted to default headless
execution mode (6-verb grammar, per-§9-state fixture recipes, mechanical log
criteria: QA preflight/per-action/QA capture lines + schema_version:1, exit
0/124); explicit Risk-1/ux-spec split (headless PNG = plumbing proof — valid
file + exit code, 64×64 dummy-driver fallback; golden 1152×648 pixels GUI-mode
only); log-grep + screencapture -x/caffeinate fallbacks and stale-assembly
checklist kept intact. Both proof legs re-run green on the final build: combat
(exit 124, preflight + 3 action lines, schema 1 dump tick 60 Combat wave 1
3 enemies, valid PNG, no DEVIATION noise) + rot (exit 124, 10 action lines,
`ready rejected: DreamPending` line 8, `DEVIATION: … fertility 0.56`, schema 1
dump tick 718 Tending wave 2 'ash_snow' piles 0, valid PNG); no SCRIPT ERROR.
Scratch fixtures/logs/PNGs cleaned.
next: finish

## 2026-12-26 — step 5 cycle 6 (orchestrator)
done: cycle 6 green (split) — SKILL.md formalized (+71/−16, pre-flight recipe
sanity-tested), runner-side DEVIATION hatch (data-driven bounds), both headless
proof legs green (combat + rot 0.56). Game.Tests 202/202, Sim.Tests 309/309,
Sim diff empty.
next: finish (full verification + Godot smoke gate + impl-report.md)

## 2026-12-26 — step 5 finish (full verification + smoke gate)
done: step 5 finish — build 0/0; Sim.Tests 309/309, Game.Tests 202/202,
Tool.Tests 58/58; git diff --stat -- src/Bloomfall.Sim empty; smoke gate PASS
(SyncData → build clean → headless 10 s watchdog: exit 124, 0× SCRIPT ERROR/
Invalid set index/null instance/Cannot instantiate, `Bloomfall sim tick` ×5 +
boot line); impl-report.md written (provenance ff62309 + fe531fc7, per-cycle
RED/GREEN table from worklog, key outcomes incl. rot 0.56 Risk-5 hatch, SavePng
SDK-verified + null-pixel-store fallback, both headless legs green, skill
formalized); no commits (step 7 owns).
next: step 6 (manual QA)

## 2026-12-26 — step 6a (draft manual test plan)
done: test-plan.md written — 16 mechanical cases over the 8 ACs (self-referential:
harness tests harness). Coverage: AC1 → TC-01 (4 error classes, line-numbered,
exit 1) + TC-03/TC-08; AC2 → TC-02 (seed 777 override vs default 1234 in dumps) +
TC-01d + TC-15 (Risk-2 no-flag regression); AC3 → TC-06 (headless PNG plumbing,
64×64 fallback) + TC-07 (three capture modes, --qa-ticks 30 / first-frame tick=0)
+ TC-08–TC-11 (§9 state fixtures headless, dump proxies: combat Phase 1/tick 60/
enemies>0; tending Phase 2/tick≤4000/PendingDreamId ""; modal Phase 2/wave 2/
pending!= ""; rot fertility 0.56 + DEVIATION line + ready rejected DreamPending +
tick 718) + TC-12 (GUI golden 1152×648 ×4 states, best-effort, screencapture
fallback); AC4 → TC-04 (envelope keys + six rng sub-keys; Restore round-trip
suite-proven); AC5 → TC-05 (two-run cmp byte-identical); AC6 → TC-14 (suites
202/309/58 + Sim diff empty); AC7 → TC-13 (pgrep both branches + QA preflight log
line); AC8 → TC-16 (six mechanical greps of SKILL.md). Fixture scripts F1–F4 +
4 error scripts pinned verbatim from QaFixtureTests/QaScriptTests.cs; RunPhase int
pins (Combat=1/Tending=2) and dump envelope keys verified against source.
Environment contract: branch sdlc/BACKLOG-005-godot-qa-harness (uncommitted),
stale-assembly checklist, seeds 1234 (+777 override), exit 0/124/1 semantics,
evidence PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/TC-NN.*.
Out of scope: aesthetic grading → 6c; GUI juice-pixel determinism; audio/perf.
Read: worklog.md, brief.md, story-plan.md, impl-plan.md, impl-report.md,
ux-spec.md, story-evaluation.md, Qa/QaScript.cs + QaScriptRunner.cs + Boot.cs QA
wiring (log-line pins), RunCheckpoint.cs (envelope/rng keys), RunPhase.cs,
QaScriptTests.cs fixtures, sdlc-manual-test SKILL.md, knowledge grep.
next: step 6b (execute manual QA on sdlc/BACKLOG-005-godot-qa-harness)

## 2026-12-26 — step 6b TC-01 (execute manual QA)
done: env checklist — SyncData run, build 0 warn/0 err (sln + Game), no Godot
procs at start. Fixtures F1–F4 + error scripts written comment-free (parser
counts comment lines toward line numbers; plan's pinned line numbers match the
suite's comment-free scripts). TC-01 PASS: a=unknown verb line 3 + allowed
verbs list, b=arity line 1, c=non-int line 2, d=seed-not-first line 2; all
exit 1 (Quit(1)), 0 ok-lines after error. BUG-01 (MINOR) found en route:
--qa-script file-not-found → File.ReadAllText IO exception escapes the
QaScriptError-only catch → _run null → _Process NRE flood forever, no quit
(evidence TC-01-ioflood.log / BUG-01-nre-flood.log). Watchdog: touch-marker
before kill (race fix), exit 124 on kill per timeout semantics.
next: TC-02

## 2026-12-26 — step 6b TC-02 + TC-03
done: TC-02 PASS — dump A seed=777 (override pre-Run), dump B seed=1234
(default), both schema_version 1; `line 1 seed ok` only in run A; exit 124
both. TC-03 PASS — tick==120 exact (3×40 fixed-delta), lines 2/3/4 advance ok,
SCRIPT ERROR ×0, exit 124. Watchdog race fixed (marker before kill).
next: TC-05 (determinism), TC-06 (PNG), TC-08 (wave-combat)

## 2026-12-26 — step 6b TC-04..TC-11
done: TC-04 PASS (envelope: schema 1; seed/tick/map/run_state/sim/rng + six
rng sub-keys + six run_state keys). TC-05 PASS (two fresh processes, cmp
byte-identical, action lines identical, exit 124 ×2). TC-06 PASS (valid PNG
64×64 headless fallback per Risk-1; capture line tick=60 phase=Combat;
preflight line; exit 124). TC-07 PASS ((a) --qa-ticks 30 → tick=30; (b)
screenshot alone → tick=0; valid PNGs; exit 124). TC-08 PASS (dump: schema 1,
seed 1234, tick 60, Phase=1 Combat, Wave=1, 3 enemies, tick≥WaveActiveSinceTick+1;
lines 2/3 ok; no DEVIATION; exit 124). TC-09 PASS (Phase=2, tick=309≤4000,
Wave=1, PendingDreamId ""; exit 124). TC-10 PASS (Phase=2, Wave=2, pending
'ash_snow'; place ok line 2; no place rejected; exit 124). TC-11 PASS (tick 718,
Phase=2, Wave=2, pending 'ash_snow', fertility 0.56 float-repr
0.5599…9 <0.6; line 8 ready rejected DreamPending; DEVIATION invariant
`fertility 0.56`; exit 124). Observation: _animTime F3 prints culture comma
(`0,145`) — plan pins presence only, not format.
next: TC-13 (preflight both branches), TC-14 (suites), TC-15 (plain boots),
TC-16 (skill greps), TC-12 (GUI golden, best-effort)

## 2026-12-26 — step 6b TC-13 + TC-14
done: TC-13 PASS — (a) clean: empty PID list; (b) editor spawned (PID 19157):
recipe prints PID + remedy, non-zero; post-kill clean; in-engine
`Bloomfall QA preflight` lines present in TC-06/07a/07b/08 logs.
TC-14 PASS — Game.Tests 202/202, Sim.Tests 309/309, Tool.Tests 58/58,
git diff --stat -- src/Bloomfall.Sim empty. Deviation: TC-13b editor launch
rewrote project.godot on exit (dropped desktop forward_plus key) → existing
ProjectConfigTests.Renderer_IsForwardPlus failed 201/202; restored file to
session-start state (clean at session start per git status), re-ran → 202/202.
next: TC-15 (plain boots), TC-16 (skill greps), TC-12 (GUI golden)

## 2026-12-26 — step 6b TC-15 + TC-16 + TC-12 + report
done: TC-15 PASS (plain boot: boot line + 5× sim tick, canaries ×0, exit 124;
--sprite-qa hook alive, canaries ×0). TC-16 PASS (all AC-8 pins in SKILL.md:
pgrep recipe + remedy, harness default mode line 65, §9 fixture recipes,
screencapture/log-grep fallbacks, stale-assembly checklist, plumbing/golden
split, exit 0/124). TC-12 PASS — display available (Aqua session), all four
§9 states captured GUI-mode at real 1152×648 RGB (no fallback needed):
wave-combat tick=60 Combat, tending tick=309, modal tick=738 + dump pending
'ash_snow', rot tick=718 + DEVIATION 0.56; GUI-run dumps reproduce headless
pins. golden-<state>.png copies stored. test-report.md written — VERDICT
PASS (16/16 cases); BUG-01 (MINOR, file-not-found NRE flood) filed; 6
deviations recorded (comment-free fixtures, project.godot editor side-effect,
_animTime culture comma, GUI jitter out-of-scope, watchdog exit mapping,
F3's DEVIATION 0.28).
next: step 7 (review/commit/PR — orchestrator)

## 2026-12-26 — step 6c (visual gate)
done: visual-evaluation.md written — VERDICT REVISE. Graded the four GUI
goldens (1152×648, multimodal read) + TC-06/TC-07a plumbing proofs against
ux-spec §9-state checklists and bible §3/§5/§6/§9. Axis 1 PASS (warm-amber
Heartwood env honored, no cool-gray fog regression; saturation/band-tint
maturity noted as VIS-owned exposure). Axis 2 PASS with MINORs (tick-60
cinderlings overlap into a clump; no combat juice — F1 places no organism;
vent_north event-line strikethrough artifact in modal/rot goldens; rot state
graded deviation-sanctioned per Risk-5, fertility 0.56 band 2 consistent with
dump). Axis 3 FAIL — MAJOR: DreamModal renders at default (0,0) as a text-only
dark banner colliding with the "Sap: 16" HUD line, OptionA/OptionB invisible
(DreamModal.cs:_Ready sets no Size/Position — bible §6 zero-size nested
Controls); ux-spec modal-open checklist requires legible option buttons.
3 defects for step 5 (modal layout fix in DreamModal.cs; F1 juice extension;
event-log overlap artifact). BUG-01 noted, no capture legibility impact.
No taste escalations. Read: worklog.md, brief.md (visual digest), ux-spec.md,
test-report.md, impl-report.md (Risk-5), VISUAL_UX_BIBLE §3/§9, DreamModal.cs,
all four golden PNGs + TC-06.png.
next: step 5 re-dispatch with the 3-defect payload (modal layout first)

## 2026-12-26 — step 5 re-dispatch, revision cycle R1-1 (6c defect 2: F1 juice)
done: extended QaFixtureTests.Fixture_WaveCombat (tests/Bloomfall.Game.Tests/
QaScriptTests.cs) — script now `seed 1234 / place bulb 12 7 / advance 100 /
feed 12 7 / advance 158 / dump-state` → tick 258, probe-pinned against the
real runner: phase Combat, wave 1, 2 cinderlings mid-lane (12,6 / 12,5 — not
the tick-60 spawn clump), 1 thorn bulb placed, 1 projectile in flight
(travelled ≈ 0.5 tiles — combat juice for the ux-spec wave-combat checklist).
Feed honestly rejected (compost 0 in wave-1 Combat; the corpse-pile decay
latch needs 2700 aged ticks) — pinned via StartsWith predicate (the runner log
line carries the rejection detail). RED first (exact-element Contains failed
on the prefixed feed line), then GREEN. Sim diff untouched.
next: revision cycle R1-2 (6c defect 1: DreamModal _Ready layout)

## 2026-12-26 — step 5 re-dispatch, revision cycle R1-2 (6c defect 1: DreamModal)
done: DreamModal.cs::_Ready — root Control now SetAnchorsPreset(Center) +
explicit Size 420×180 + Position centered on GetViewport().GetVisibleRect();
added a BarkBacking ColorRect plate (ux-spec modal-open bark-panel kit);
_dreamText (16,16 388×72, WordSmart autowrap) + _optionA (16,108 188×48) +
_optionB (216,108 188×48) explicitly sized/stacked (bible §6). Visible gating
unchanged. Source pins in the new RevisionLayoutPinTests.DreamModal_Ready_
ExplicitCenteredLayout (Control code is not headless-xunit-testable).
next: revision cycle R1-3 (6c defect 3: HUD label offsets)

## 2026-12-26 — step 5 re-dispatch, revision cycle R1-3 (6c defect 3: HUD offsets)
done: pixel forensics on the three goldens first: the "strikethrough" is the
dark soil-band seam (screen y≈248) + diagonal stripe (x≈9–101 through
y 272–372) cutting through the preview's vent line where it sat at (16,200)
with zero Size; the band exists in tending too but the modal/rot seam hugged
the text. Fix in Hud.cs: explicit Size on all six wallet labels (320×22) +
hint (560×22); preview panel moved to (120,272) with explicit Size 560×100 —
all three preview lines now sit below the seam and right of the stripe.
Source pins in RevisionLayoutPinTests.Hud_LeftColumn_ExplicitSizesAndOffsets.
next: revision cycle R1-4 (BUG-01: missing --qa-script path)

## 2026-12-26 — step 5 re-dispatch, revision cycle R1-4 (BUG-01)
done: Boot.cs _Ready script-read catch broadened from QaScriptError-only to
`catch (Exception e)` — parse errors keep the pinned `qa-script error: line N:`
format, read errors log `qa-script error: cannot read <path>: <msg>`; both
Quit(1). Kills the missing-script path's null-_run NRE flood in _Process.
Source pin QaBootHookTests.QaScriptMissingFile_CaughtAndQuits (broad catch
within 400 chars of the read, no narrow catch left, cannot-read log + Quit(1)).
Game.Tests 205/205 green (baseline 202 + 3 new pins).
next: full verification (build + three suites) + smoke gate + headless BUG-01 proof

## 2026-12-26 — step 5 re-dispatch, revision cycle R1-4 addendum (NRE guard)
done: headless proof (evidence/rev-bug01-missing-script.log) first showed one
NRE stack from _Process:532 — Quit(1) in _Ready does not stop the pending
frame. Added `if (_run is null) return;` guard at the top of Boot._Process
(before the `_run.Sim.Grid` read) + pin extension in
QaBootHookTests.QaScriptMissingFile_CaughtAndQuits. Re-proved headless:
single clean line `qa-script error: cannot read /nonexistent/script.txt: …`
+ exit 1, zero NRE. Game.Tests 205/205.
next: full verification (build + three suites) + smoke gate

## 2026-12-26 — step 5 re-dispatch, revision loop 1 finish
done: full verification green — dotnet build BLOOMFALL.sln 0 errors; Sim.Tests
309/309, Game.Tests 205/205 (baseline 202 + 3 revision pins), Tool.Tests 58/58;
src/Bloomfall.Sim diff empty. Smoke gate: SyncData → build src/Bloomfall.Game →
headless watchdog run (evidence/rev-smoke.log) — exit 124 (kill-after-10s),
zero SCRIPT ERROR / Invalid set index / null instance / Cannot instantiate,
"Bloomfall sim tick" present (5 hits). BUG-01 headless proof: evidence/
rev-bug01-missing-script.log — clean `qa-script error: cannot read …` + exit 1.
GUI goldens not re-captured (step 6b re-runs). Revision section appended to
impl-report.md.
next: step 7 (review/commit/PR)

## 2026-12-26 — step 6b re-run (loop 1, revised build) env + TC-01..TC-03
done: re-dispatch after step-5 revision loop 1 (Boot.cs broad catch + _Process
null guard, DreamModal centered layout, Hud offsets, F1 extended to tick 258).
Prior evidence archived to evidence/prior/ (65 files). Env: SyncData run,
build sln 0 warn/0 err, build Game 0 err; no Godot procs at start. Fixtures
refreshed comment-free; F1 re-derived from Fixture_WaveCombat (seed 1234 /
place bulb 12 7 / advance 100 / feed 12 7 / advance 158 / dump → tick 258).
TC-01 PASS: a=unknown verb line 3 + allowed list, b=arity line 1, c=non-int
line 2, d=seed-not-first line 2; all exit 1, 0 ok-lines after error. TC-02
PASS: dump A seed=777 (override), dump B seed=1234 (default), schema 1 both;
`line 1 seed ok` in run A only; exit 124 ×2. TC-03 PASS: tick=120 exact,
lines 2/3/4 advance ok, SCRIPT ERROR ×0, exit 124.
next: TC-05, TC-06, TC-08 (revised F1), TC-04 dump check

## 2026-12-26 — step 6b re-run TC-04..TC-11
done: TC-04 PASS (TC-08 revised dump: schema 1, all envelope/rng/run_state
keys present). TC-05 PASS (revised F1 twice, two fresh processes, cmp
byte-identical, action lines identical, exit 124 ×2). TC-06 PASS (valid
64×64 PNG Risk-1 fallback; preflight + capture `tick=258 phase=Combat
_animTime=0,146` — plan's tick=60 pin stale per F1 extension, recorded).
TC-07 PASS ((a) --qa-ticks 30 → tick=30; (b) screenshot alone → tick=0;
valid PNGs; exit 124). TC-08 PASS (revised F1 dump: schema 1, seed 1234,
tick=258, Phase=1 Combat, Wave=1, 2 enemies mid-lane, 1 organism, 1
projectile in flight, tick ≥ armed+1; log lines 1-6 with line 4 `feed
rejected: InsufficientCompost` honest rejection; no DEVIATION; exit 124).
TC-09 PASS (Phase=2, tick=309 ≤ 4000, Wave=1, PendingDreamId ""; exit 124).
TC-10 PASS (Phase=2, Wave=2, pending 'ash_snow', fertility 0.28 → DEVIATION
0.28 fires as prior run; lines 2-6 ok, no place rejected; exit 124). TC-11
PASS (tick 718, Phase=2, Wave=2, pending 'ash_snow', fertility 0.56 float
repr < 0.6, 0 piles; 3× place ok, line 8 ready rejected DreamPending,
DEVIATION invariant `fertility 0.56`; exit 124). All prior-run pins
reproduce on the revised build.
next: BUG-01 re-verify, TC-13 (preflight both branches), TC-14 (suites),
TC-15 (plain boots), TC-16 (skill greps), TC-12 (GUI goldens)

## 2026-12-26 — step 6b re-run BUG-01 verify + TC-13..TC-16
done: BUG-01 FIXED-VERIFIED — missing-script path (`--qa-script
/nonexistent/script.txt`) now logs a single clean `qa-script error: cannot
read …` line + exit 1, zero NREs (4-line log; evidence BUG-01-reverify.log;
prior flood: prior/BUG-01-nre-flood.log + prior/TC-01-ioflood.log). TC-13
PASS: (a) clean → empty PID list exit 0; (b) editor PID 22820 listed +
remedy + non-zero; post-kill clean. project.godot editor side-effect recurred
(drop of forward_plus key) → restored via git checkout (clean at session
start, no story changes) — same as prior deviation #2. In-engine preflight
grep: 4 lines (TC-06/07a/07b/08). TC-14 PASS: Game.Tests 205/205 (baseline
202 + 3 revision pins: RevisionLayoutPinTests ×2 + QaScriptMissingFile ×1,
filter-verified), Sim.Tests 309/309, Tool.Tests 58/58, Sim diff empty.
TC-15 PASS: plain boot (boot line + 5× sim tick, canaries ×0, exit 124) +
--sprite-qa (sprite-QA lines present, canaries ×0, exit 124). TC-16 PASS:
all six AC-8 pins grepped in SKILL.md.
next: TC-12 (GUI goldens, all four §9 states, revised F1 for wave-combat)

## 2026-12-26 — step 6b re-run TC-12 + report
done: BUG-01 fixed-verified (clean `qa-script error: cannot read` + exit 1,
zero NREs — evidence/BUG-01-reverify.log). TC-12 PASS — display available
(Aqua session), all four §9 states re-captured GUI-mode at real 1152×648 on
the revised build: wave-combat tick=258 Combat (revised F1 — bulb + mid-lane
cinderlings + projectile in dump), tending tick=309, modal tick=738 + pending
'ash_snow', rot tick=718 + DEVIATION 0.56; exit 124 ×4. GUI dumps reproduce
headless pins byte-for-byte (TC-08 cmp-identical to headless F1). Revision
fixes visibly rendered: DreamModal centered bark panel (no HUD collision, both
buttons present — button-label overflow noted for 6c), preview panel clear of
the soil-band seam (strikethrough artifact gone). golden-<state>.png copies
stored for step 6c. test-report.md refreshed — VERDICT PASS (16/16);
BUG-01 fixed-verified; 8 deviations recorded (F1 pin drift, GUI-dump
overwrite, project.godot side-effect recurred + restored, etc.). Prior-run
evidence archived to evidence/prior/ (65 files).
next: step 7 (review/commit/PR — orchestrator)

## 2026-12-26 — step 6c re-grade (loop 1 of 2, revised build)
done: visual-evaluation.md refreshed (supersedes the 18:45 REVISE) — VERDICT
REVISE with one payload defect. Multimodal read of the four revised goldens +
prior-defect table: defect 1 (DreamModal) RESOLVED — centered ~420×180 bark
panel, backing plate, legible dream text, both buttons present, no HUD
collision; defect 3 (strikethrough) RESOLVED — preview panel clear of the
soil-band seam in all frames; defect 2 PARTIALLY resolved — revised F1 (tick
258) dump-pins the juice (2 mid-lane cinderlings + 1 projectile, TC-08) but the
adjacent-tile enemies still fuse into one clump at squint (MINOR carry);
BUG-01 fixed-verified by 6b. Axis 1 PASS (warm amber honored; band-tint/saturation
MINORs VIS-owned, carried). Axis 2 PASS with MINORs. Axis 3 FAIL — MAJOR:
option-button labels clip mid-word and fuse ("Plant something that hatsFeed the
roots what falls." — Option A "…hates silence." amputated at its 188 px edge,
zero gutter, buttons barely separable from bark backing) in both modal goldens;
fails ux-spec modal-open checklist "option buttons legible at 1152×648".
Grounded in data/dreams/heartwood.json option strings + DreamModal.cs:60-76.
Payload defect 1: stack buttons vertically full-width (388×36 at y≈96/138) or
shrink font/widen panel with ≥8 px gutter; extend RevisionLayoutPinTests pin;
re-capture both modal goldens. No taste escalations. Read: worklog.md, brief.md,
ux-spec.md, test-report.md (re-run), impl-report.md (revision section),
VISUAL_UX_BIBLE §5/§6/§9, DreamModal.cs, data/dreams/heartwood.json, all four
revised golden PNGs.
next: step 5 revision loop 2 with the 1-defect payload (DreamModal button label
fit), then step 6b re-capture of the two modal goldens + step 6c final grade

## 2026-12-26 — step 5 revision loop 2 (6c modal buttons, solo)
done: cycle 1 red (assertion-red, RevisionLayoutPinTests pin extended to
stacked 388×36 vertical button layout at y=96/138 + DoesNotContain on the old
188×48 side-by-side row), cycle 1 green (DreamModal._Ready stacks OptionA
(16,96,388×36) / OptionB (16,138,388×36); dream text unchanged 16,16 388×72;
panel 420×180 fits all children with 6 px row gutter; RevisionLayoutPinTests
2/2 green). Optional F1 carry skipped (not required, loop scoped to the MAJOR
payload defect). Sim diff: empty.
next: full verification + smoke gate + impl-report loop-2 section
done: full verification (build 0 err; Sim 309 / Game 205 / Tool 58 all green;
sim diff empty) + smoke gate PASS (SyncData→build→headless kill@15s, exit 0,
5× sim tick, zero script errors) + impl-report.md "Revision loop 2" section.
next: step 6b re-capture of the two modal goldens, then step 6c final grade

## 2026-12-26 — step 6b re-run (loop 2 of 2, revision: modal buttons)
done: targeted re-run after step-5 revision loop 2 (DreamModal._Ready stacked
388×36 vertical buttons y≈96/138 + RevisionLayoutPinTests extension; ONLY code
change). Env: SyncData → build sln 0/0 → build Game 0 err; editor-PID
pre-flight clean; suites Sim 309 / Game 205 / Tool 58, RevisionLayoutPinTests
filter 2/2, Sim diff empty. TC-10 dump pins PASS (tick 738, Phase 2, Wave 2,
pending 'ash_snow', fertility 0.28 + DEVIATION; all lines ok; exit 124).
TC-11 dump pins PASS (tick 718, Phase 2, pending 'ash_snow', fertility
0.5599… < 0.6, 0 piles, line 8 ready rejected DreamPending, DEVIATION 0.56;
exit 124). BUG-01 spot-check PASS (clean `qa-script error: cannot read …` +
exit 1, zero NREs — BUG-01-loop2-recheck.log). GUI modal goldens RE-CAPTURED
at real 1152×648 (Aqua session, no fallback): modal-open tick=738, rot
tick=718 + DEVIATION 0.56, exit 124 ×2; PIL forensics — dream text one legible
line (247 px < 388), Option A band y342-357 text x442-709 fully inside its own
388 px button (no mid-word clip), Option B band y384-395 text x480-671, dark
bark gutter between rows (y=369 brightness 83-95) — no fusion (loop-1 fused
band spanned 388-774), no HUD collision (panel x366-786 vs HUD x<300). GUI
dumps cmp byte-identical to headless loop-2 dumps. wave-combat/tending
goldens carried (DreamModal hidden, PendingDreamId "") — TC-08/TC-09
headless re-run anyway: dumps byte-identical to loop-1 (tick 258 Combat 2
enemies/1 organism/Projectiles 1; tick 309 Tending). Loop-1 modal evidence
archived to evidence/prior-loop1/ (12 files); golden-modal-open.png +
golden-high-fertility-rot.png refreshed. test-report.md — Loop 2 section
appended, verdict PASS (targeted checks hold; no new bugs). Button-box fill
still ≈ bark backing — 6c polish note carries, payload defect resolved.
next: step 6c final grade (loop 2 of 2) on the refreshed modal goldens

## 2026-12-26 — step 6c final re-grade (loop 2 of 2)
done: visual-evaluation.md refreshed (supersedes the 18:45 + 20:40 REVISE
grades) — VERDICT APPROVED. Multimodal read of both loop-2 re-captured modal
goldens (modal-open tick 738, rot tick 718): loop-1 payload defect RESOLVED —
two distinct fully legible option rows (Option A "Plant something that hates
silence." complete + centered inside its own 388 px button; Option B "Feed the
roots what falls." on its own row; dark bark gutter between; no mid-word clip,
no fusion — vs prior-loop1's single fused baseline "…that hatsFeed the roots
what falls."); dream text legible; no HUD collision. Carried goldens re-checked
by eye: wave-combat (tick 258 Combat — bulb + fused cinderling clump MINOR
carry, dump-pinned juice) and tending-hud (tick 309 Tending — clean freeze),
unchanged per loop-2 dump byte-identity. Axes: 1 PASS (warm amber honored;
band-tint/saturation VIS-owned MINORs carried); 2 PASS with MINORs (cinderling
clump, in-frame tracer not discernible); 3 PASS (modal rows legible; Option B
button-box fill ≈ bark backing polish note carried, VIS-owned). Defect-
resolution table kept in the artifact (defects 1–3 + BUG-01 all resolved). No
taste escalations. Read: worklog.md, brief.md (visual digest), ux-spec.md,
test-report.md (Loop 2 section), impl-report.md (Revision loop 2),
VISUAL_UX_BIBLE §3/§5/§6/§9, data/dreams/heartwood.json, all four goldens +
prior-loop1/golden-modal-open.png.
next: step 7 (review/commit/PR — orchestrator)

## 2026-12-26 — step 7 (review/commit/PR)
done: review.md written — VERDICT APPROVED. Fresh re-verification: build 0/0;
Sim 309 / Game 205 / Tool 58 all green; Sim diff empty; smoke gate PASS
(SyncData → build → headless watchdog: exit 124, canaries ×0, sim tick ×5,
editor pre-flight clean). Evidence spot-check: all TC-01..TC-16 artifacts +
four 1152×648 goldens verified; TC-05 dumps cmp byte-identical; BUG-01
fixed-verified; 6c APPROVED (loop 2). No BLOCKER/MAJOR; MINOR carries logged
(cinderling clump, band-tint/saturation, Option B fill ≈ bark backing —
VIS-owned; Risk-5 rot 0.56 loud DEVIATION; F1 pin drift). Commit 22e9e5e
(184 files, story scope only); PR #28 opened
(https://github.com/Dmytro-Kupchenko1/towers/pull/28) with the Visual evidence
section; CI pending at review (best effort, once, not blocking).
next: none (step 7 complete)
