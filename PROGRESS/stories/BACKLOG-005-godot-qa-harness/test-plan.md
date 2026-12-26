---
story-key: BACKLOG-005-godot-qa-harness
step: 6
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/story-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-report.md
subject-revision: ff62309 + 3891ebb6 + fe531fc7 + 4dc9c76c
produced-at: 2026-12-26 17:12
---

# Manual Test Plan: BACKLOG-005-godot-qa-harness

This story is self-referential: the harness tests the harness. Every case below
drives the QA harness itself (`--qa-script` / `--qa-screenshot` / `--qa-ticks`,
`dump-state` checkpoint JSON) and pins mechanical log-line / JSON / exit-code
criteria. Fixtures mirror the pinned `QaFixtureTests` scripts in
`tests/Bloomfall.Game.Tests/QaScriptTests.cs` — the same scripts run here
headless must reproduce the same dump pins the xunit suite asserts.

## Environment contract

- **Branch:** `sdlc/BACKLOG-005-godot-qa-harness` (code uncommitted — step 7 owns
  the commit; test against the working tree, do not stash/checkout).
- **Stale-assembly checklist (hard precondition, every case):**
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`)
  2. `dotnet build BLOOMFALL.sln` — expect **0 errors** (impl-report: 0 warnings, 0 errors at finish)
  3. Headless cases: fresh process per run (no editor involved). GUI cases (TC-12):
     restart the Godot editor or Build → Reload Current Project after the build.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
- **Run pattern (headless):** QA flags go after `--` (OS.GetCmdlineUserArgs):
  ```bash
  cd src/Bloomfall.Game
  /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- \
    --qa-script <fixture> --qa-screenshot <out.png> 2>&1 | tee <log>
  ```
- **Exit codes:** the engine keeps running after script/capture completion —
  kill with a watchdog after ~10 s; **exit 124 (watchdog kill) is the expected
  pass code** for script/ticks/boot runs (the `timeout` binary is absent on this
  shell — use a sleep-kill watchdog mirroring timeout semantics, per the cycle-6
  worklog). Script-parse-error runs call `GetTree().Quit(1)` → **exit 1** (non-zero).
- **Seeds:** 1234 everywhere (the pinned default, Boot.cs) except TC-02's
  override run (seed 777). The seed is part of the evidence for every case.
- **Editor-PID pre-flight (AC 7, per updated `sdlc-manual-test/SKILL.md`):**
  ```bash
  pids=$(pgrep -fl "Godot" | grep -v -- "--headless")
  # non-empty → print PIDs + "close the editor or use a clean shell" + exit 1
  ```
  Run it before each GUI case; headless cases are unaffected (they filter
  `--headless` out).
- **Evidence dir:** `PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/`,
  naming `TC-NN.<suffix>` (logs, scripts, dumps, PNGs).
- **JSON inspection:** `python3 -c 'import json; ...'` (jq availability not
  assumed). RunPhase int pins: `Scouting=0, Combat=1, Tending=2, Victory=3, Defeat=4`
  (RunPhase.cs). Dump envelope keys: `schema_version`, `seed`, `tick`, `map`,
  `run_state`, `sim`, `rng` (rng sub-keys: `main`, `drops`, `wild-graft`,
  `rot-feed`, `nightmare-target`, `contagion`).

## Fixture scripts (write these first; all live in the evidence dir)

**F1 — wave-combat** (`TC-08.script`, also reused by TC-03/TC-06):
```
# §9 state: wave-combat
seed 1234
advance 60
dump-state PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/TC-08.state.json
```
(Wave-1 armed at tick 60: last spawn due 150; cinderling dues 0/30/60… —
enemies on the field by tick 60. Capture-convention: tick 60 ≥ WaveActiveSinceTick 0 + 1.)

**F2 — tending-hud** (`TC-09.script`):
```
# §9 state: tending-hud (no plants: wave-1's 6 cinderlings all leak, Sap stays > 0)
seed 1234
advance 4000
dump-state PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/TC-09.state.json
```

**F3 — modal-open** (`TC-10.script`; do NOT choose-dream — the modal must be open):
```
# §9 state: modal-open (wave 2 is a dream wave — dreams fire after waves 2/6/10)
seed 1234
place bulb 11 8
advance 4000
ready
advance 4000
dump-state PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/TC-10.state.json
```

**F4 — high-fertility-rot** (`TC-11.script`; three bulbs = exactly the 120 starting
sap, spread to minimize corpse-pile merging):
```
# §9 state: high-fertility-rot (Risk-5 deviation hatch pinned: fertility 0.56 < 0.6)
seed 1234
place bulb 12 7
place bulb 13 8
place bulb 11 9
advance 4000
ready
advance 4000
ready
advance 12000
dump-state PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/TC-11.state.json
```
(Expected pins from cycles 5/6: tick 718, phase Tending, wave 2, pending dream
'ash_snow', fertility 0.56 = 0.2 + 9 latched piles × 0.04, 0 piles at dump,
second `ready` rejected DreamPending, `DEVIATION: rot state unreachable within
budget — fertility 0.56` log line.)

**Error scripts (TC-01):**
```
# TC-01a unknown verb (line 3)
seed 1234
advance 10
frobnicate 3

# TC-01b malformed arity (line 1: place needs frame x y)
place bulb 11

# TC-01c non-int ticks (line 2)
seed 1
advance 12.5

# TC-01d seed not first (line 2)
advance 10
seed 1234
```

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC1 | headless | seed 1234 scripts; stale-assembly checklist done | Run each of the 4 error scripts (TC-01a–d) headless with `--qa-script`, watchdog kill | Each run: log contains `qa-script error: line N: <bad line>` with the exact line number (a: line 3 + `unknown verb; allowed verbs: seed, advance, place, feed, ready, dump-state`; b: line 1 arity; c: line 2 `advance expects an integer tick count`; d: line 2 `seed must be the first action`); **exit code 1** (non-zero, `Quit(1)`); no `qa-script:` ok lines after the error line | TC-01a–d.script + TC-01a–d.log |
| TC-02 | AC2 | headless | two scripts: `seed 777 / advance 60 / dump-state <a>` and `advance 60 / dump-state <b>` (no seed line) | Run both headless; inspect dumps | Dump A: `seed == 777` (override precedes `new Run`); dump B: `seed == 1234` (default pin kept); both `schema_version == 1`; log shows `qa-script: line 1 seed ok` in run A only | TC-02.a.state.json + TC-02.b.state.json + TC-02.log |
| TC-03 | AC1/AC6 | headless | script: `seed 1234` + three `advance 40` lines + `dump-state` | Run headless; inspect dump + log | Dump `tick == 120` exactly (3 × 40 accumulated, fixed-delta); log contains `qa-script: line 2 advance ok`, `line 3 advance ok`, `line 4 advance ok`; no `SCRIPT ERROR` | TC-03.script + TC-03.state.json + TC-03.log |
| TC-04 | AC4 | headless | reuse TC-08 dump (or rerun F1) | python3 JSON check of the dump | Parses as JSON; `schema_version == 1`; keys `seed`, `tick`, `map`, `run_state`, `sim`, `rng` present; `rng` has all six sub-keys (`main`, `drops`, `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`); `run_state` contains `Phase`, `Wave`, `PendingDreamId`, `Fertility`, `Enemies`, `WaveActiveSinceTick`. (Round-trip through `RunCheckpoint.Restore` is suite-proven — TC-14 `QaCheckpointTests.Dump_RoundTripsThroughRestore`; manual case verifies the file contract.) | TC-04.dump-check.log |
| TC-05 | AC5 | headless | F1 run twice as two separate fresh processes, dumps to two files | Run F1 twice; `cmp` the two dumps | `cmp` exits 0 — **byte-identical** dump JSON across the two runs (same script + seed 1234); both runs exit 124; both logs carry identical `qa-script:` lines | TC-05.run1.state.json + TC-05.run2.state.json + TC-05.log |
| TC-06 | AC3 | headless | F1 + `--qa-screenshot <evidence>/TC-06.png` | Run headless; check PNG + capture log | PNG file exists and is a valid PNG (`file` output starts `PNG image data`; headless dummy-driver fallback = 64×64 blank per Risk-1 — dimensions via `sips -g pixelWidth -g pixelHeight`); log contains `Bloomfall QA capture — path=<abs> tick=60 phase=Combat _animTime=`; exit 124; `Bloomfall QA preflight` line present | TC-06.png + TC-06.log |
| TC-07 | AC3 | headless | two runs: (a) `--qa-screenshot <out> --qa-ticks 30` no script; (b) `--qa-screenshot <out>` alone, no script/ticks | Run both headless | (a) capture log line `tick=30` (fixed-delta budget then capture); (b) capture log line `tick=0` (capture after first processed frame); exactly the three pinned capture modes — no fourth mode fires (source pin suite-proven, TC-14 `QaBootHookTests.QaScreenshot_SavePngAndCaptureModes`); both exit 124, valid PNGs | TC-07a.png + TC-07b.png + TC-07.log |
| TC-08 | AC3 | headless | F1 + `--qa-screenshot <evidence>/TC-08.png` | Run headless; python3 dump check + log grep | Dump: `schema_version == 1`, `seed == 1234`, `tick == 60`, `run_state.Phase == 1` (Combat), `run_state.Wave == 1`, `len(run_state.Enemies) > 0` (wave-1 cinderlings spawned), `tick >= run_state.WaveActiveSinceTick + 1`; log: `qa-script: line 2 advance ok`, `line 3 dump-state ok`, capture line `phase=Combat`; **no `DEVIATION:` line** (fertility still at start); exit 124 | TC-08.script + TC-08.state.json + TC-08.png + TC-08.log |
| TC-09 | AC3 | headless | F2 | Run headless; python3 dump check | Dump: `run_state.Phase == 2` (Tending), `tick <= 4000` (4000-tick Boot.cs:62 budget precedent), `run_state.Wave == 1`, `run_state.PendingDreamId == ""` (wave 1 is not a dream wave); log: `qa-script: line 2 advance ok`, `line 3 dump-state ok`; exit 124 | TC-09.script + TC-09.state.json + TC-09.log |
| TC-10 | AC3 | headless | F3 | Run headless; python3 dump check + log grep | Dump: `run_state.Phase == 2` (Tending), `run_state.Wave == 2`, `run_state.PendingDreamId != ""` (wave-2 dream parks the modal); log: `qa-script: line 2 place ok`, `line 3 advance ok`, `line 4 ready ok`, `line 5 advance ok`, `line 6 dump-state ok`; no `place rejected`; exit 124 | TC-10.script + TC-10.state.json + TC-10.log |
| TC-11 | AC3 | headless | F4 | Run headless; python3 dump check + log grep | Dump: `run_state.Phase == 2` (Tending), `run_state.Wave == 2`, `run_state.PendingDreamId != ""`, `run_state.Fertility.Value == 0.56` (Risk-5 pinned outcome, < 0.6 threshold), `tick == 718`; log: 3× `place ok`, `qa-script: line 8 ready rejected:` carrying `DreamPending`, and **`DEVIATION: rot state unreachable within budget — fertility 0.56`** (invariant `0.###` format — never a silent pass, never `0,56` culture-print); exit 124 | TC-11.script + TC-11.state.json + TC-11.log |
| TC-12 | AC3 | gui | seed 1234; editor-PID pre-flight clean; stale-assembly checklist incl. editor reload; display available (best-effort: no display → record reason, headless equivalents TC-08–11 still stand) | Run F1–F4 in GUI mode (no `--headless`) with `--qa-screenshot <evidence>/TC-12-<state>.png` per state; `caffeinate` to keep the display awake; `screencapture -x` fallback if harness GUI capture misbehaves | Four PNGs exist at **1152×648** (`sips -g pixelWidth -g pixelHeight` == 1152/648 — golden fit, BIBLE §9/§6); each run's capture log line pins the matching state (`phase=Combat` wave-combat; `phase=Tending` + `PendingDreamId` non-empty modal-open; `phase=Tending` tending-hud; fertility-rot run logs the DEVIATION line); exit 124 per run | TC-12-wave-combat.png + TC-12-tending-hud.png + TC-12-modal-open.png + TC-12-high-fertility-rot.png + TC-12.log |
| TC-13 | AC7 | headless + shell | both branches of the pre-flight | (a) With no Godot editor running: run the skill's pgrep recipe → empty PID list, exit 0. (b) Spawn an editor (`/Applications/Godot_mono.app/Contents/MacOS/Godot -e --path src/Bloomfall.Game &`, wait ~5 s), run the recipe → **exit 1**, stdout lists the editor PID(s) + the one-line remedy ("close the editor or use a clean shell"); kill the editor, re-run → clean. Also grep TC-06/TC-08 logs | (a) recipe exit 0, no PIDs; (b) recipe exit 1 with PID + remedy; every QA-flag run log contains `Bloomfall QA preflight — script=… screenshot=… ticks=…` (Boot.cs:450, in-engine half of AC 7) | TC-13a.log + TC-13b.log + TC-13.preflight-grep.log |
| TC-14 | AC6 | headless (shell) | stale-assembly checklist done | `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Tool.Tests`; `git diff --stat -- src/Bloomfall.Sim` | Game.Tests **202/202 passed** (incl. QaScriptParserTests 6, QaRunnerTests 8, QaCheckpointTests 3, QaBootHookTests 5, QaFixtureTests 4); Sim.Tests **309/309**; Tool.Tests **58/58**; `git diff --stat -- src/Bloomfall.Sim` output **empty** (sim scoped out — blast-radius regression guard for the Boot.cs/runner edits) | TC-14.test-output.log + TC-14.sim-diff.log |
| TC-15 | AC2/Risk-2 | headless | plain boots, no QA flags | (a) Plain headless boot (`Godot --headless .`, no flags), watchdog kill; (b) `--sprite-qa` boot; grep logs | (a) log contains `Bloomfall boot — run seeded, phase=Combat` + ≥1 `Bloomfall sim tick` line; canaries ×0: `SCRIPT ERROR`, `Invalid set index`, `null instance`, `Cannot instantiate C# script`; exit 124; default seed 1234 path unchanged (`_Ready` reorder regression guard). (b) `--sprite-qa` hook still functions (additive-harness contract — hooks not retired): its sprite-QA log lines present, same canaries ×0 | TC-15a.log + TC-15b.log |
| TC-16 | AC8 | shell (doc review) | none | Grep `.opencode/skills/sdlc-manual-test/SKILL.md` for the AC-8 pins | File contains: the `pgrep -fl "Godot"` editor-PID pre-flight recipe with the remedy line; harness cases (`--qa-script`/`--qa-screenshot`, per-§9-state fixture recipes) as the **default** headless execution mode; `screencapture` + log-grep cases retained as documented fallbacks; the stale-assembly checklist (SyncData → build → editor reload); the explicit headless-plumbing vs GUI-golden-pixels split (Risk 1 / ux-spec) | TC-16.skill-grep.log |

## Coverage map

| AC | Case(s) | Notes |
|----|---------|-------|
| AC1 — `--qa-script` + pure-core parser, 6 verbs, line-number errors, non-zero exit | TC-01, TC-03, TC-08, TC-15 | TC-01 covers all four error classes (unknown verb, arity, non-int, seed-order) with line numbers + exit 1; TC-03/TC-08 cover the happy path + tick exactness |
| AC2 — seed override precedes `Run`, default 1234, seed-first | TC-02, TC-01d, TC-15 | TC-02 proves the override lands in the dump (777) and the default survives (1234); TC-01d proves the ordering rule; TC-15 is the Risk-2 no-flag regression |
| AC3 — `--qa-screenshot`, three capture modes, four §9 states | TC-06, TC-07, TC-08–TC-12 | Headless: PNG plumbing proof (valid file, 64×64 fallback) + state reachability via dump proxies; GUI (TC-12): golden 1152×648 pixels at all four §9 states — best-effort |
| AC4 — dump = canonical checkpoint JSON, round-trips | TC-04, TC-14 | Manual case pins the file envelope; `RunCheckpoint.Restore` round-trip is suite-proven (`QaCheckpointTests.Dump_RoundTripsThroughRestore`, in TC-14) |
| AC5 — byte-identical determinism | TC-05, TC-14 | TC-05 is the manual two-run `cmp`; the suite test runs the same contract in-process |
| AC6 — headless pure-core tests + Boot.cs source pins | TC-14 (all 26 QA tests), TC-01–TC-15 (harness runs) | Suite counts pinned exactly (202/309/58); every headless case above is itself a harness run |
| AC7 — editor-PID pre-flight | TC-13 | Both branches of the shell recipe (AC 7's documented half) + the in-engine `Bloomfall QA preflight` log line (Boot.cs half) |
| AC8 — skill update | TC-16 | Mechanical greps of the six required pins in SKILL.md |

No AC is uncovered. Harness-availability note: BACKLOG-005 **is** the harness, so
every headless case uses it directly — no "until BACKLOG-005 lands" fallbacks
needed except TC-12's `screencapture` fallback for GUI display failures.

## Out of scope

- **Aesthetic grading of the four golden PNGs** (enemy legibility on the 39×25 px
  diamond, fertility-tint hue distinction, DreamModal bark-panel legibility,
  frozen-world check, warm-amber Heartwood environment) → step 6c
  (`sdlc-visual-critic`, visual-evaluation.md). This plan pins reachability +
  dimensions + state proxies only.
- Pixel-exact GUI determinism: `_animTime` combat-juice jitter between runs is
  explicitly scoped out (ux-spec: determinism is on dump-state bytes, AC 5).
- Audio, performance/framerate, input-mouse play-through, balance.
- Golden PNG committing to the repo (step 6b evidence only).
- `--scripted-loop` / `--sprite-qa` retirement (additive contract; TC-15b guards
  their survival instead).
- CI pipeline changes (CI keeps to build + test; headless harness proofs are
  step-6b evidence).