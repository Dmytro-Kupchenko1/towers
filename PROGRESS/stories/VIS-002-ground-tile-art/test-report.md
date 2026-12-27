---
story-key: VIS-002-ground-tile-art
step: 6
subject: PROGRESS/stories/VIS-002-ground-tile-art/test-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/impl-report.md
subject-revision: 1972911 + 3310eddf + b70110af
produced-at: 2026-12-27 04:12 (header provenance reconciled to dispatch contract at 04:15)
---

# Manual QA Report: VIS-002-ground-tile-art

## Verdict: PASS

12/12 test cases pass. No product bugs found (no `bugs/` files). Four plan-pin
deviations documented below — all are errors in the test plan's pins, verified
against shipped sim/harness code, not product defects.

## Environment

- **HEAD:** `1972911` on branch `sdlc/VIS-002-ground-tile-art`; working tree
  dirty (step-5 changes uncommitted — step 7 owns commits), `git status --porcelain`
  recorded at run time.
- **Godot:** 4.8.stable.mono (`6b1d9928d`), `/Applications/Godot_mono.app/Contents/MacOS/Godot`.
- **Seeds:** 1234 everywhere (fixture-pinned); c2 determinism byte-verified at
  step 6a and re-confirmed by the identical dumps here.
- **Stale-assembly checklist:** `dotnet run --project tools/SyncData` clean →
  `dotnet build BLOOMFALL.sln` 0 errors/0 warnings → `dotnet build src/Bloomfall.Game`
  0 errors. Editor-PID pre-flight: no Godot editor process running (the naive
  `pgrep -fl Godot` matched two transient probe shells whose command lines mention
  the Godot path; `ps`/binary-name check confirmed no actual Godot process).
- **GUI:** Aqua session available; both TC-07 goldens captured in GUI mode.
  `project.godot` diffed clean after the GUI legs (BACKLOG-005 restore-check;
  ProjectConfigTests 2/2 green after).
- **Import-cache reconciliation (twice):** `tools/ground_gen/gen.py` rewrites the
  six `.import` sidecars to its md5 placeholder hashes; after each gen.py run
  (TC-11) and after the 6a probe passes, one `Godot --headless --import .` run
  restored Godot's content-hash sidecars + `.godot/imported` caches (base.png →
  `6384b62a…`). Known cycle-5 gotcha, re-confirmed. AssetImportGuardTests re-verified
  green after each reconciliation (6/6).

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC1 | headless | PASS | `evidence/TC-01.ls.txt`, `TC-01.tests.txt`, `TC-01.log` |
| TC-02 | AC1 | headless | PASS | `evidence/TC-02.log`, `TC-02.shasum-before/after.txt` |
| TC-03 | AC2 | headless | PASS | `evidence/TC-03.tests.txt` |
| TC-04 | AC3 | headless | PASS | `evidence/TC-04.tests.txt` |
| TC-05 | AC4 | headless | PASS | `evidence/TC-05.tests.txt`, `TC-05.c2.state.json`, `TC-05.log` |
| TC-06 | AC5 | headless | PASS | `evidence/TC-06.tests.txt` |
| TC-07 | AC6 | GUI | PASS | `evidence/TC-07.band1-safe.png`, `TC-07.band3-rot.png`, `TC-07.f1.state.json`, `TC-07.c2.log`, `TC-07.f1.log` |
| TC-08 | AC7 | headless | PASS | `evidence/TC-08.build.txt`, `TC-08.sim.txt`, `TC-08.game.txt`, `TC-08.tool.txt` |
| TC-09 | AC1/2/4 | headless | PASS (deviations D2/D3) | `evidence/TC-09a.log`, `TC-09b.log`, `TC-09.state.json` |
| TC-10 | AC4 | headless | PASS (deviation D4) | `evidence/TC-10.log`, `TC-10.state.json` |
| TC-11 | regression | headless | PASS (deviation D5) | `evidence/TC-11.tests.txt`, `TC-11.sha256-run1/run2.txt` |
| TC-12 | regression | headless | PASS (deviation D6) | `evidence/TC-12.log` |

Key mechanical observations:

- **TC-01:** six PNGs + sibling `.import` pins (`base,lane,vent,rootnode,heartwood,rot_patch`);
  GroundTextureTests 4/4; AssetImportGuardTests 6/6; smoke: 13 `Bloomfall sim tick`
  lines, 0 `SCRIPT ERROR`, 0 texture-load failures, exit 143 (SIGTERM watchdog = expected PASS).
- **TC-02:** guarded null-on-miss cache survives missing `rot_patch.png` — boot
  completes (13 ticks), 0 SCRIPT ERROR, 0 exceptions; file restored byte-identical.
- **TC-05:** c2 dump exactly as planned — tick 1757, phase 2 (Tending), wave 2,
  Fertility 0.64 (≥ 0.6 bloom), `FirstRotBloomFired=true`, RotTiles 3 entries /
  2 unique {(12,4),(12,6)}, `PendingDreamId='ash_snow'`.
- **TC-07 (AC 6 goldens):** both frames 1152×648 real GUI pixels.
  F1 band-1 safe: tick 258, Combat, fert 0.2; SW ground σLum **48.4** ≥ 40 (textured,
  not the 35–36 flat baseline). c2 band-3 rot: tick 1757, Tending, fert 0.64;
  SW σLum **51.1**; rot(12,4) top strip mean lum **35.8** ≥ 30, R−B **28.7** ≥ 20
  (olive-brown `RotColor (0.38,0.32,0.14)` decal), Δ **16.7** ≥ 10 over the adjacent
  lane strip. rot(12,6) sits behind the semi-transparent dream modal (faintly
  readable); the dump-state RotTiles count is the authoritative second-tile proof.
- **TC-08:** build 0 errors/0 warnings; Sim **316/0**, Game **223/0**, Tool **58/0**
  — exact step-5 finish baseline.

## Bugs found

None. All 12 cases pass; the deviations below are test-plan pin errors verified
against shipped code, not product defects.

## Evidence locations

The Results table's `evidence/` references resolve to
`PROGRESS/shared/VIS-002/evidence/` (AC-6 literal path; all referenced files
verified present). A complete parallel set from the dispatch-owned run also
lives in `PROGRESS/shared/VIS-002-ground-tile-art/evidence/` (TC-01…TC-12
logs, fixtures `f1/c2/tc09/tc10.qa.txt`, state dumps, `TC-07.pixels.txt`);
cross-executor determinism was byte-verified (c2 state dumps identical; c2
goldens identical).

## Golden evidence

GUI-mode 1152×648 goldens in `PROGRESS/shared/VIS-002/evidence/`:

- `golden-wave-combat.png` — F1 band-1 safe (tick 258, Combat, fert 0.2, band 1 tint).
- `golden-high-fertility-rot.png` — c2 band-3 rot-armed (tick 1757, Tending, fert 0.64,
  rot decals {(12,4),(12,6)}, band-3 tint).
- `golden-modal-open.png` — same c2 frame (dream modal `ash_snow` open; the plan's
  fixture set has no dream-free Tending state, so *tending-hud* is covered by
  golden-modal-open.png with the modal overlay noted).

Headless PNGs (`TC-05.png`, `TC-09b.png`, `TC-10.png`, `TC-12.png`) are 64×64
plumbing proofs only (dummy renderer null pixel store — BACKLOG-005 split).

## Deviations

- **D1 (TC-07):** F1's `feed 12 7` was rejected `InsufficientCompost — need 10
  Compost, wallet holds 0` at tick 100. The plan already pinned that feed does not
  raise fertility; band 1 is proven by the starting fert 0.2 regardless. Script
  continued; dump matches the plan exactly (tick 258, Combat, fert 0.2).
- **D2 (TC-09):** the plan pinned the off-grid rejection as `BadTile`, but
  `PlantRejection` (GameCommand.cs:18-28) has no `BadTile` member — the actual
  deterministic rejection is `NotRootNode — tile (99, 99) is not a Root Node`.
  Plan pin error; the mechanical criterion (rejection logged verbatim with reason,
  script continues) holds.
- **D3 (TC-09):** one script cannot carry both a parse error and a valid sequence:
  `QaScriptParser.Parse` throws on the first bad line and Boot `Quit(1)`s
  (Boot.cs:103-124). Executed as two runs — TC-09a (arity parse error verbatim) +
  TC-09b (`NotRootNode` + `DreamPending` rejections + final dump fert 0.64 /
  rot {(12,4),(12,6)}).
- **D4 (TC-10):** the plan pinned `RotTiles` empty for the rot-short fixture, but
  CorpseDecaySystem.cs:69-89 converts piles to rot tiles after `RotThresholdSeconds`
  regardless of the 0.6 bloom latch — actual: 2 rot tiles {(12,7),(14,8)}, bloom
  false, fert 0.56, DEVIATION hatch fired exactly as designed. Plan pin error.
- **D5 (TC-11):** the plan's `--filter QaScriptTests` matches no test class
  (classes are `QaScriptParserTests`/`QaRunnerTests`/`QaCheckpointTests`/
  `QaFixtureTests`/`QaBootHookTests`/`SpriteQaHookTests`). Ran
  `--filter FullyQualifiedName~Qa` instead: 31/0 green.
- **D6 (TC-12):** the plan's ≥10 `Bloomfall sim tick` pin is incompatible with the
  QA hook — advancing stops after capture by design (Boot.cs:559-567, BACKLOG-005
  Cycle 4), so a `--qa-script` run logs 1 tick line. Ran the c2 fixture for
  preflight + capture + 0 SCRIPT ERROR/shader/texture-load errors + exit 143; the
  ≥10-tick requirement is covered by the plain boots in TC-01/TC-02 (13 ticks each).

## Out of scope (carried from the plan)

Aesthetic grading (squint test, painterly style-match, band-hue distinguishability
on textured ground, BoxMesh side-UV wrap taste, Heartwood amber read) → step 6c.