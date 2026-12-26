---
story-key: BACKLOG-005-godot-qa-harness
step: 5
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-plan.md
subject-revision: ff62309 + fe531fc7
produced-at: 2026-12-26 17:04
---

# Implementation Report: BACKLOG-005-godot-qa-harness

## Branch

`sdlc/BACKLOG-005-godot-qa-harness` — uncommitted (step 7 owns commit/PR).

## Cycles executed

All 6 cycles run in split-orchestrator mode (RED test / GREEN code dispatches).
Every cycle observed red (or sanctioned pass-through) then green; suites green
after every cycle per worklog.

| Cycle | RED kind + evidence | GREEN evidence | Test counts |
|---|---|---|---|
| 1 — QaScript parser | compile-red: CS0234 `'Qa'` not in `Bloomfall.Game`; `--filter QaScriptParser` exit 1, 0 tests run (QaScriptParserTests, 6 tests) | New `src/Bloomfall.Game/Qa/QaScript.cs`: 6-verb grammar, `#` comments/blanks skipped, 1-based line numbers, arity seed=1/advance=1/place=3/feed=2/ready=0/dump-state=1, seed-first enforcement, `ExtractSeed` default 1234; zero Godot types | QaScriptParserTests 6/6; full Game.Tests 182/182 |
| 2 — QaScriptRunner | compile-red: CS0246 `'QaScriptRunner'` not found; `--filter QaRunner` exit 1, 0 tests run (QaRunnerTests, 8 tests) | New `src/Bloomfall.Game/Qa/QaScriptRunner.cs`: zero-Godot sealed runner on a real `Run(1234, data)`; ctor `Sim.BeginWave()` once; fixed-delta `Advance(TickClock.Dt)` × N; place validates frame ids (error names all allowed ids from frames.json order) then `Sim.PlantOrganism`; feed amount read from fertility.json (not literal); ready = `Sim.ReadyCommand`; dump-state = `File.WriteAllText(RunCheckpoint.CaptureJson(run))`; per-action log with sim rejection enum + detail, no silent pass | QaRunnerTests 8/8; full Game.Tests 190/190 |
| 3 — Checkpoint round-trip + determinism | pass-through (no artificial RED per step-4 evaluator note — dump already used the canonical serializer from cycles 1–2): QaCheckpointTests 3/3 passed immediately; full Game.Tests 193/193 | Pass-through confirmed — zero src changes needed: `Restore` round-trip byte-identical, two-run determinism (AC 5), capture-convention Debug.Assert (≥1 combat tick) all hold | QaCheckpointTests 3/3; Game.Tests 193/193; Sim.Tests 309/309 |
| 4 — Boot.cs wiring + source pins | assertion-red: QaBootHookTests 5/5 failed on absent QA tokens in current Boot.cs; full Game.Tests 193/198. SavePng chain SDK-verified for GREEN via reflection probe on GodotSharp 4.8.0: `Viewport.GetTexture()` → `ViewportTexture`, `.GetImage()` → `Godot.Image`, `Image.SavePng(String)` | `src/Bloomfall.Game/Scenes/Boot.cs` edits only (additive; sole removal: `new Run(seed: 1234…)` literal → `seed: qaSeed`): `OS.GetCmdlineUserArgs()` flag detection (`--qa-script`/`--qa-screenshot`/`--qa-ticks`), script parse + `ExtractSeed` BEFORE `new Run(` (Risk 2 intact), `qa-script error` → `GetTree().Quit(1)`, "Bloomfall QA preflight" line (AC 7), `QaScriptRunner` wired with data-driven frame ids + compost amount + `GD.Print`; `_Process` QaHookActive branch: three capture modes only (Risk 6, one SavePng call site), capture log carries path/tick=/phase=/_animTime; Risk-1 headless fix: dummy-driver null pixel store → `Image.Create` blank RGBA8 + `SavePngToBuffer` fallback (valid 64×64 PNG) | QaBootHookTests 5/5; full Game.Tests 198/198; Sim.Tests 309/309; Sim diff empty |
| 5 — §9 state fixtures | assertion-red: QaFixtureTests 1 failed / 3 passed — rot fixture stuck at fertility exactly 0.2 with 1 pile (decay latch needs 2700 ticks vs ~700-tick combat budget before wave-2 dream park); full Game.Tests 201/202 | Runner-side fix (option 1, `QaScriptRunner.Advance`): parked phases freeze the sim clock (Sim.cs:951-954), so the runner ticks corpse-decay runner-side through the park — pile aging + `CorpseDecaySystem.Step` via public seams, same pinned order as `Sim.Step`; Tick stays pinned while parked, pure arithmetic/no RNG. Fixture_HighFertilityRot achieved fertility **0.56** (9 latched piles: 0.2 + 9 × 0.04; < 0.6 → Risk-5 DEVIATION hatch branch pins `fertility 0.56`; 0 piles at dump — all rot-converted at 90 s; compost 87; tick 718, Tending, wave 2, pending 'ash_snow'). No 7th verb, no dream auto-resolve, no data tuning — GDD pins untouched | QaFixtureTests 4/4; full Game.Tests 202/202; Sim.Tests 309/309; Sim diff empty |
| 6 — Skill update + headless harness proof | headless proof pre-skill-update — combat leg GREEN (exit 124, preflight + 3 action lines, schema_version:1 dump tick 60 Combat, valid PNG); rot leg RED: required `DEVIATION: rot state unreachable within budget — fertility 0.56` log line absent (Risk-5 hatch existed only in the test harness, not runner-side) | (1) RED fix: `QaScriptRunner.LogRotDeviationIfShortOfBloom` on dump-state — data-driven mirror of the test hatch (fires only when starting_fertility from `EconomyConfig.Load(fertility.json)` < fertility < `Sim.RotBloomThreshold` seam; invariant `0.###` format pin). (2) `sdlc-manual-test/SKILL.md` formalization (+71/−16): editor-PID pgrep pre-flight recipe (sanity-tested both branches), harness cases promoted to default headless execution mode (6-verb grammar, per-§9-state fixture recipes, mechanical log criteria, exit 0/124), explicit Risk-1/ux-spec split (headless PNG = plumbing proof; golden 1152×648 pixels GUI-mode only). Both proof legs re-run green on final build: combat (exit 124, schema 1 dump tick 60 Combat wave 1, 3 enemies, valid PNG, no DEVIATION noise) + rot (exit 124, 10 action lines, `ready rejected: DreamPending` line 8, `DEVIATION: … fertility 0.56`, schema 1 dump tick 718 Tending wave 2 'ash_snow' piles 0, valid PNG); no SCRIPT ERROR | Game.Tests 202/202; Sim.Tests 309/309; Sim diff empty |

## Files changed

| File | Status | Purpose |
|---|---|---|
| `src/Bloomfall.Game/Qa/QaScript.cs` | new | Pure-core script parser: 6-verb grammar (seed/advance/place/feed/ready/dump-state), seed-first, `#` comments/blanks skipped, 1-based `qa-script error: line N: <bad line>`, `ExtractSeed` default 1234 |
| `src/Bloomfall.Game/Qa/QaScriptRunner.cs` | new | Zero-Godot runner on a real `Run`: fixed-delta advance, place via `Sim.PlantOrganism`, feed amount from fertility.json, ready, dump-state via `RunCheckpoint.CaptureJson`; runner-side frozen-park corpse-decay tick (C5); data-driven Risk-5 DEVIATION hatch on dump (C6) |
| `src/Bloomfall.Game/Scenes/Boot.cs` | modified (+176, additive) | QA flag detection (`--qa-script`/`--qa-screenshot`/`--qa-ticks`), seed parsed before Run construction, QA preflight line, runner wiring, three capture modes with SavePng chain + null-pixel-store headless fallback |
| `tests/Bloomfall.Game.Tests/QaScriptTests.cs` | new | QaScriptParserTests (6), QaRunnerTests (8), QaCheckpointTests (3), QaFixtureTests (4) |
| `tests/Bloomfall.Game.Tests/QaBootHookTests.cs` | new | QaBootHookTests (5) — plain-text source pins of Boot.cs (SpriteQaHookTests pattern) |
| `.opencode/skills/sdlc-manual-test/SKILL.md` | modified (+71/−16) | pgrep editor-PID pre-flight; harness cases as default headless mode; Risk-1/ux-spec capture split |

`git diff --stat -- src/Bloomfall.Sim` → **empty** (sim scoped out, verified at finish).

## Data changes

None — `data/` JSON untouched; GDD pins (fertility.json, waves/dreams heartwood.json,
frames.json) all intact. SyncData run at cycle 6 start and at finish; `res/data` in sync.

## Key outcomes

- Test classes: QaScriptParserTests **6**, QaRunnerTests **8**, QaCheckpointTests **3**
  (pass-through per step-4 evaluator note — no artificial RED), QaBootHookTests **5**,
  QaFixtureTests **4**.
- Rot fixture achieved fertility **0.56 < 0.6** → Risk-5 DEVIATION hatch pinned
  (`DEVIATION: rot state unreachable within budget — fertility 0.56`); 9 latched piles
  (0.2 + 9 × 0.04); GDD pins untouched.
- SavePng chain SDK-verified on GodotSharp 4.8.0 (`Viewport.GetTexture` →
  `ViewportTexture.GetImage` → `Image.SavePng`) with null-pixel-store headless
  fallback (`Image.Create` + `SavePngToBuffer`, valid 64×64 PNG) — Risk 1 confirmed live.
- Both headless proof legs green: wave-combat + rot (cycle 6, final build).
- `sdlc-manual-test` skill formalized with pgrep editor-PID pre-flight (sanity-tested).

## Full verification (finish dispatch, 2026-12-26)

| Step | Result |
|---|---|
| `dotnet build BLOOMFALL.sln` | **Build succeeded — 0 warnings, 0 errors** |
| `dotnet test tests/Bloomfall.Sim.Tests` | **Passed — 309/309** (0 failed, 0 skipped) |
| `dotnet test tests/Bloomfall.Game.Tests` | **Passed — 202/202** (0 failed, 0 skipped) |
| `dotnet test tests/Bloomfall.Tool.Tests` | **Passed — 58/58** (0 failed, 0 skipped) |
| `git diff --stat -- src/Bloomfall.Sim` | **Empty** |

### Godot smoke gate (AC 1 — active: diff touches src/Bloomfall.Game/**)

Pattern: SyncData → `dotnet build BLOOMFALL.sln` (clean, 0/0) → headless run,
10 s watchdog kill (`timeout` binary absent on this shell — sleep-kill watchdog
mirroring timeout semantics, per cycle-6 worklog note). No editor involved, so
no reload step needed.

1. Exit code: **124** (watchdog kill of the still-running engine — expected).
2. Error canaries: `SCRIPT ERROR` ×0, `Invalid set index` ×0, `null instance` ×0,
   `Cannot instantiate C# script` ×0.
3. `Bloomfall sim tick` present — **5 lines** (tick=60 … tick=300); boot line
   `Bloomfall boot — run seeded, phase=Combat` also present.

**Smoke gate: PASS.**

## Deviations from plan

- **Cycle 3 pass-through**: no artificial RED — step-4 evaluator explicitly noted
  cycle 3 may pass immediately after cycles 1–2 since the dump already used the
  canonical serializer. Tests written, confirmed green with zero src changes.
- **Cycle 5 rot fixture target**: achieved fertility 0.56 < 0.6, so the Risk-5
  DEVIATION hatch branch is the pinned outcome (plan anticipated this: "the hatch
  deviation pin is the likely GREEN outcome"). Fix was runner-side frozen-park
  decay ticking (option 1) — no grammar change, no data tuning, GDD pins untouched.
- **Cycle 6 runner-side hatch**: the plan's cycle-6 RED was the missing
  `DEVIATION` log line headless-side (hatch existed only in the test harness);
  minimal fix added the data-driven runner-side mirror.
- **Risk 1 live**: headless dummy-driver viewport texture has a null pixel store;
  blank-PNG fallback added (valid 64×64 PNG headless). Golden 1152×648 pixel
  capture is GUI-mode only per ux-spec split — step 6b territory.

## Open issues

- None blocking. GUI-mode golden screenshot capture (1152×648 pixels, real
  renderer) is deferred to step 6b manual QA per the Risk-1/ux-spec split.

## Note for step 7

No commits made — step 7 owns commit/PR. Working tree on
`sdlc/BACKLOG-005-godot-qa-harness` carries all story changes uncommitted
(see Files changed; unrelated untracked PROGRESS/story dirs from other backlog
items are pre-existing and not part of this story).
---

# Revision Loop 1 (6c defects + BUG-01)

---
story-key: BACKLOG-005-godot-qa-harness
step: 5 (re-dispatch, solo mode)
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/visual-evaluation.md
subject-revision: ff62309 + fe531fc7 + 104fcb63
produced-at: 2026-12-26 (revision loop 1 of 2)
---

## Branch

`sdlc/BACKLOG-005-godot-qa-harness` — still uncommitted (step 7 owns commit/PR).
Original 6 cycles untouched; only the 4 revision items below were worked.

## Fixes applied

### R1-1 — 6c defect 2 (MINOR): wave-combat golden juice + enemy clump

`tests/Bloomfall.Game.Tests/QaScriptTests.cs` — `Fixture_WaveCombat` (F1)
script extended from `seed 1234 / advance 60 / dump-state` to:

```
seed 1234
place bulb 12 7
advance 100
feed 12 7
advance 158
dump-state <path>
```

Probe-pinned against the real runner (temporary probe test, deleted before
final verification): dump at tick 258 → phase Combat, wave 1, **2 cinderlings
mid-lane** (tiles 12,6 / 12,5 — not the tick-60 spawn clump the 6c eval
flagged), 1 thorn bulb placed, **1 projectile in flight** (travelled ≈ 0.5
tiles — combat juice per ux-spec wave-combat checklist / bible §5).
`feed` is honestly rejected `InsufficientCompost — need 10 Compost, wallet
holds 0` (compost starts at 0; the only in-run compost source is the
corpse-pile Fresh→Decaying latch, 2700 aged ticks — unreachable inside the
wave-1 combat window); the rejection is logged, not fatal, and pinned via a
StartsWith predicate. Pins updated: tick 258, phase Combat, wave 1, enemies
== 2, organisms == 1, Projectiles ≥ 1, capture convention (tick ≥
WaveActiveSinceTick + 1) intact, runner log lines 2/4/5/6.

### R1-2 — 6c defect 1 (MAJOR): DreamModal unpositioned / button-less

`src/Bloomfall.Game/Scenes/DreamModal.cs::_Ready` — root Control got the
default zero size and sat at (0,0): the dream banner rendered as a dark strip
colliding with the "Sap" HUD line, OptionA/OptionB invisible off-frame
(bible §6: no zero-size nested Controls). Fix:

- `SetAnchorsPreset(Control.LayoutPreset.Center)` + explicit `Size = 420×180`
  + `Position = (GetViewport().GetVisibleRect().Size - Size) / 2f` — anchored
  centered panel.
- New `BarkBacking` ColorRect (0.13, 0.10, 0.07, α 0.92) as the bark panel
  plate behind text + buttons (ux-spec modal-open checklist).
- Explicit stacked children: `_dreamText` (16,16 · 388×72, WordSmart
  autowrap), `_optionA` (16,108 · 188×48), `_optionB` (216,108 · 188×48).
- `Visible = false` gating kept as-is.

### R1-3 — 6c defect 3 (MINOR): event-log strikethrough artifact

Pixel forensics on the three goldens (modal-open, high-fertility-rot,
tending-hud): the "strikethrough" on `vent_north: 6 cinderling, 4 husk` is the
dark soil-band seam (screen y≈248) plus the diagonal soil stripe (x≈9–101
through y 272–372) cutting through the preview line — `_previewLabel` sat at
(16,200) with zero Size, a free-floating glyph stack. No duplicate/overlapping
label exists in pixels; the band geometry is identical in all three frames
(tending-hud graded clean only because its seam hugged the line less). Fix in
`src/Bloomfall.Game/Ui/Hud.cs` (same zero-position/size class as defect 1):

- Explicit `Size = 320×22` on all six left-column wallet labels
  (sap/compost/sapLevel/wave/tick/phase) — zero-size class swept.
- `_hintLabel` keeps (16,160) but gains explicit `Size = 560×22`.
- Preview panel moved to `Position = (120,272)` with explicit `Size = 560×100`
  — all three preview lines now sit below the band seam and right of the
  diagonal stripe, in every state.

### R1-4 — BUG-01: `--qa-script <missing-file>` NRE flood

`src/Bloomfall.Game/Scenes/Boot.cs::_Ready` — the script-read catch was
`catch (QaScriptError e)` only; `File.ReadAllText` on a missing path throws
IOException, escaping `_Ready`, leaving `_run` null, and `_Process` flooded
NREs at the `_run.Sim.Grid` read with no quit. Fix:

- Catch broadened to `catch (Exception e)`: parse errors keep the pinned
  `qa-script error: line N: <bad line>` format; read errors log
  `qa-script error: cannot read <path>: <msg>`. Both `GetTree().Quit(1)`.
- `if (_run is null) return;` guard added at the top of `_Process` — the
  first headless proof showed one NRE stack because Quit(1) in `_Ready` does
  not stop the frame in flight; the guard makes the quit path a single clean
  line.

Headless proof (`--qa-script /nonexistent/script.txt`,
evidence/rev-bug01-missing-script.log): single line
`qa-script error: cannot read /nonexistent/script.txt: Could not find a part
of the path '/nonexistent/script.txt'.` + exit 1, zero NRE.

## Tests

- New source pins (Control/scene-tree code is not headless-xunit-testable —
  QaBootHookTests pattern):
  - `tests/Bloomfall.Game.Tests/RevisionLayoutPinTests.cs` —
    `DreamModal_Ready_ExplicitCenteredLayout` (defect 1) +
    `Hud_LeftColumn_ExplicitSizesAndOffsets` (defect 3).
  - `QaBootHookTests.QaScriptMissingFile_CaughtAndQuits` — BUG-01: broad catch
    within 400 chars of the read, no narrow catch left, cannot-read log +
    Quit(1), null-`_run` guard in `_Process` before the Grid read.
- Fixture_WaveCombat extended (RED first: exact-element `Assert.Contains`
  failed on the prefixed feed line → predicate pin → GREEN).
- Temporary F1 probe test (`F1ProbeTests.cs`) deleted before final
  verification.

## Verification (full, post-revision)

- `dotnet build BLOOMFALL.sln` — 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — **309/309** (baseline intact).
- `dotnet test tests/Bloomfall.Game.Tests` — **205/205** (baseline 202 +
  3 new revision pins).
- `dotnet test tests/Bloomfall.Tool.Tests` — **58/58** (baseline intact).
- `git diff --stat -- src/Bloomfall.Sim` — **empty** (Sim untouched).
- Smoke gate: SyncData → `dotnet build src/Bloomfall.Game` → headless
  watchdog run from `src/Bloomfall.Game` (evidence/rev-smoke.log) — exit 124
  (kill-after-10s watchdog, sanctioned), **zero** `SCRIPT ERROR` /
  `Invalid set index` / `null instance` / `Cannot instantiate C# script`,
  `Bloomfall sim tick` present (5 hits, boot line clean).

## Files changed (this revision)

- `src/Bloomfall.Game/Scenes/DreamModal.cs` — defect 1 layout.
- `src/Bloomfall.Game/Ui/Hud.cs` — defect 3 label sizes + preview offset.
- `src/Bloomfall.Game/Scenes/Boot.cs` — BUG-01 broad catch + _Process guard.
- `tests/Bloomfall.Game.Tests/QaScriptTests.cs` — Fixture_WaveCombat F1
  extension (defect 2).
- `tests/Bloomfall.Game.Tests/QaBootHookTests.cs` — BUG-01 source pin.
- `tests/Bloomfall.Game.Tests/RevisionLayoutPinTests.cs` — new, defect 1+3 pins.
- `PROGRESS/stories/BACKLOG-005-godot-qa-harness/worklog.md` — R1-1…R1-4
  entries + finish entry.
- `PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/rev-smoke.log`,
  `rev-bug01-missing-script.log` — headless proofs.

## Notes for step 6b

- GUI goldens were NOT re-captured in this dispatch (GUI-mode capture is
  step 6b territory): re-run `qa-run.sh --gui` for the four §9 states.
- The wave-combat golden must be recaptured from the extended F1 script
  (tick 258, juice in frame); the modal-open and high-fertility-rot goldens
  must be recaptured to verify the DreamModal centered panel + the moved
  preview panel actually render clear of the soil-band seam.

## Open issues

- None blocking.

---

# Revision loop 2 (6c modal buttons) — BACKLOG-005-godot-qa-harness

subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/visual-evaluation.md
subject-revision: ff62309 + fe531fc7 + 63f88fa2

## Scope

6c re-grade (loop 1 of 2) returned REVISE with one MAJOR payload defect:
DreamModal option labels clip mid-word and fuse ("Plant something that hatsFeed
the roots what falls." — Option A amputated at its 188 px button edge, zero
gutter, buttons barely separable from the bark backing) in
golden-modal-open.png and golden-high-fertility-rot.png. Loop-1 work (defects 1
+ 3, BUG-01, 6b re-run PASS 16/16) untouched.

## Branch

`sdlc/BACKLOG-005-godot-qa-harness` (continued, uncommitted — step 7 commits).

## Cycle executed (solo, 1 cycle — TDD)

- **Cycle 1 RED** — assertion-red: `RevisionLayoutPinTests.DreamModal_Ready_ExplicitCenteredLayout`
  extended to pin the stacked layout (OptionA (16,96,388×36), OptionB
  (16,138,388×36), `DoesNotContain` the old 188×48 side-by-side row). Failed on
  the expectation ("Position = new Vector2(16f, 96f)" not found) — expected red.
- **Cycle 1 GREEN** — `DreamModal._Ready`: the two option buttons now stack
  vertically at full panel width (388×36 each) instead of the side-by-side
  188×48 row; OptionA (16,96), OptionB (16,138) with a 6 px row gutter. Dream
  text unchanged (16,16 388×72, word-smart wrap); bark backing and centered
  420×180 panel unchanged; children fit the panel (text ends y=88, buttons end
  y=174 < 180). Each option label ("Plant something that hates silence." /
  "Feed the roots what falls.") fits one legible row at 388 px. Pin suite
  2/2 green; full Game.Tests 205 green. No refactor needed.

## Files changed

- `src/Bloomfall.Game/Scenes/DreamModal.cs` — stacked full-width option buttons
  (loop-2 fix for 6c re-grade defect 1, axis 3 MAJOR).
- `tests/Bloomfall.Game.Tests/RevisionLayoutPinTests.cs` — pin extended to the
  stacked layout + regression pins against the old side-by-side row.

## Data changes

None (`data/` untouched; SyncData run for the smoke gate only).

## Full verification

- `dotnet build BLOOMFALL.sln` — 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — 309 passed, 0 failed.
- `dotnet test tests/Bloomfall.Game.Tests` — 205 passed, 0 failed (≥ 205 ✓).
- `dotnet test tests/Bloomfall.Tool.Tests` — 58 passed, 0 failed.
- Sim boundary: `git diff --stat -- src/Bloomfall.Sim` — empty ✓.
- **Godot smoke gate (AC 1, active — diff touches src/Bloomfall.Game/**):**
  SyncData → `dotnet build src/Bloomfall.Game` → headless run killed at 15 s:
  pipeline exit 0; log has 5× `Bloomfall sim tick` (tick=60…300); zero
  `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate
  C# script`. PASS.

## Deviations from plan

- Optional F1 carry (wave-combat enemy clump squint) skipped: dispatch marks it
  optional-only-if-F1-touched, and it is dump-pinned juice (does not block
  approval). Loop 2 scoped to the single MAJOR payload defect.

## Open issues

- Both modal goldens (golden-modal-open.png, golden-high-fertility-rot.png)
  must be re-captured by step 6b to confirm two distinct, fully legible option
  rows at 1152×648 — the layout is pinned at source level here; pixel
  confirmation belongs to 6b/6c.
- None blocking.
