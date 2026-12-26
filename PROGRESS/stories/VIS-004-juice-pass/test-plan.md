---
story-key: VIS-004-juice-pass
step: 6a
subject: PROGRESS/stories/VIS-004-juice-pass/story-plan.md + PROGRESS/stories/VIS-004-juice-pass/impl-plan.md + PROGRESS/stories/VIS-004-juice-pass/impl-report.md
subject-revision: 897733a + c119bd41 + 0b8e35dd + ab842af0
produced-at: 2026-12-26 13:14
---

# Manual Test Plan: VIS-004-juice-pass

## Environment contract

- **Branch:** `sdlc/VIS-004-juice-pass`, with uncommitted work as-is (step 7 owns
  commits — QA does not commit, does not stash).
- **Stale-assembly checklist (AC 8 / AGENTS.md standing item), before every Godot run:**
  1. `dotnet run --project tools/SyncData` (no-op this story — no data changes — but run it)
  2. `dotnet build BLOOMFALL.sln`
  3. Fresh run: CLI launches load the freshly built assembly; if the Godot **editor** is
     open, Build → Reload Current Project first (stale in-memory assembly = #1 false verdict).
- **Seed:** fixed **1234** (`Boot.cs:82–83`, `new Run(seed: 1234)`) — every headless and
  GUI run uses it; there is no CLI seed override. Determinism makes cases re-runnable.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
- **Harness reality:**
  - `--sprite-qa` **exists** (Boot.cs:416–450): seeds all 7 wave-reachable enemy types
    incl. soloist at the vents (12,0)/(23,8), plants a bulb at (11,8) and feeds it to s2,
    LeakDamage 0, slow march; logs `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2`
    and the juice marker `Bloomfall juice QA — embers at vents, spores drifting`.
  - `--qa-script` / `--qa-screenshot` / state dump (**BACKLOG-005**) do **NOT** exist —
    gap flagged; cases below use only current tooling.
  - **No in-code screenshot hook** (zero `get_texture`/`save_png` in the project). GUI
    capture = macOS `screencapture -x` full-screen grabs on a timed loop, best-effort
    (knowledge m1-004: GUI verdicts stay best-effort with headless equivalents; m3-005:
    wrap the session in `caffeinate` — the display sleeps mid-session — and keep frames
    minimal).
- **Evidence dir:** `PROGRESS/shared/VIS-004/evidence/` (story AC 9 names this path;
  the skill's `PROGRESS/shared/<story-key>/evidence/` convention resolves to the same
  story — use the AC-9 path, `TC-NN.<suffix>` file names).
- **Kill pattern for long Godot runs:** macOS has no `timeout` — launch in background,
  record PID, `sleep N`, `kill <PID>`; expect exit 143 (SIGTERM) on still-running engines.
- **Frame-diff mechanical criterion:** two captured PNGs pass if both exist, each >10 KB,
  and `shasum` differs (breathing/particles guarantee byte-level change between frames
  captured ≥1 s apart in Combat).

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 8 | headless | branch checked out; stale-assembly checklist | `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests` (tee all output) | build exit 0, 0 errors 0 warnings; Sim.Tests `Passed: 309, Total: 309`; Game.Tests `Passed: 170, Total: 170` (baseline 151 + 19 new) | `TC-01.log` |
| TC-02 | AC 8 | headless | TC-01 green | `cd src/Bloomfall.Game && Godot --headless .` background, kill after ~7 s (exit 143 expected); tee stdout to log | log contains `Bloomfall boot — run seeded` and `Bloomfall sim tick — tick=`; `grep -cE 'SCRIPT ERROR\|Invalid set index\|null instance\|Cannot instantiate C# script'` = **0**; exit code 143 | `TC-02.log` |
| TC-03 | AC 1 | headless | TC-01 green | `dotnet test tests/Bloomfall.Game.Tests --filter JuiceMathTests` then `--filter JuiceWiringTests` | both exit 0: JuiceMathTests 5/5 (incl. `PhaseSeed_DiffersPerEntity_IsStable`, `BreatheScale_StaysWithinAmplitude_IsPeriodic_PhaseOffset`); JuiceWiringTests 13/13 (incl. `Boot_AnimClock_AdvancesOnlyInCombatPhase` = Tending freeze pin, `ViewSyncNode_AppliesBreathingToSpriteChildren_BottomEdgePinned`, `SyncViews_TakesAnimTime`) | `TC-03.log` |
| TC-04 | AC 2 | headless + gui (best-effort) | TC-03 green; sprite-QA GUI run per TC-10 procedure | headless: `--filter JuiceMathTests` (pop overshoot pin) + `--filter JuiceWiringTests` (pop setter pin). GUI: during the TC-10 sprite-QA run, grab frames at t≈1 s (bulb fed to s2 in `_Ready` → pop plays post-Ready) and t≈6 s (settled) | headless: both filters exit 0 (`PopScale_OverShootsThenSettlesExactlyToOne`; `OrganismViewNode_GrowthStageSetter_StartsPopTween`). GUI: both PNGs exist, >10 KB, `shasum` differs | `TC-04.log`, `TC-04.pop-t1.png`, `TC-04.pop-t6.png` |
| TC-05 | AC 3 | headless + gui (best-effort) | TC-03 green; sprite-QA GUI run ≥60 s (thorn at (11,8) kills seeded/wave enemies → morph ghost + mound) | headless: `--filter JuicePoolSteadyTests` (kill→pile, pool reuse, **leak-without-pile** cycle, 3 kill/respawn cycles, `TotalCreated` flat) + `--filter JuiceWiringTests` (morph-ghost/leak-fade pin + `CorpsePileViewNode_MoundIsStack_NotSingleFlatQuad`). GUI: grab a frame at t≈60 s after the run starts | headless: filters exit 0 (JuicePoolSteadyTests 1/1; wiring pins green). GUI: `death-morph.png` exists, >10 KB, shasum differs from the TC-04 t1 frame. If no kill lands in 60 s, extend to 120 s and record the reason (kills are not logged — see coverage gaps) | `TC-05.log`, `TC-05.death-morph.png` |
| TC-06 | AC 4 | headless + gui (best-effort) | TC-03 green; same sprite-QA GUI run as TC-04/TC-05 | headless: `--filter JuiceWiringTests` (`ProjectileViewNode_TracerStretchedQuad_NotEightPxDot`, `ProjectileRelease_FlashesTargetEnemy_OrRidesMorphGhost`, `Boot_VentEmberParticles_AtBothVents`, `Boot_SporeDrift_AmbientParticles`) + `--filter JuiceMathTests` (`Tracer_LengthClamped_YawAligned_ZeroAndUnitCases` = zero/unit boundary). GUI: grep the run log for the marker lines; grab a particles frame | headless: filters exit 0 (wiring 13/13 incl. the 4 cycle-6/5 pins; tracer boundary pin green). GUI log contains BOTH `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` AND `Bloomfall juice QA — embers at vents, spores drifting`; `vents-embers-spores.png` exists >10 KB | `TC-06.log`, `TC-06.vents.png` |
| TC-07 | AC 5 | headless + gui (best-effort) | TC-03 green; sprite-QA GUI run (hook seeds soloist at a vent) | headless: `--filter JuiceWiringTests` (`EnemyViewNode_Soloist_CarriesGrayOrganOverlay_PlaceholderPinned` — gray quad (0.55,0.55,0.58) 24×24 + M6-001 hand-off comment + filesystem pin: no thorn* art in `res/sprites/frames`). GUI: grab a frame showing the seeded soloist | headless: filter exits 0 with the soloist pin green. GUI: `soloist-overlay.png` exists >10 KB, shasum differs from baseline frame | `TC-07.log`, `TC-07.soloist.png` |
| TC-08 | AC 6 | headless | TC-01 green | `dotnet test tests/Bloomfall.Game.Tests --filter JuiceMathTests`; `grep -q "using Godot" src/Bloomfall.Game/View/JuiceMath.cs; echo $?` | filter exits 0 (5/5 pure-math tests, zero Godot instantiation); grep exit code **1** (no `using Godot` in JuiceMath.cs — zero-Godot guard also pinned in-test by `JuiceMath_HasZeroGodotDependencies`) | `TC-08.log` |
| TC-09 | AC 7 | headless | TC-01 green | `dotnet test tests/Bloomfall.Game.Tests --filter JuicePoolSteadyTests`; full-suite regression covered by TC-01 (170/170 incl. ViewPoolTests/ViewSyncEntityTests) | filter exits 0, 1/1 (`MorphCycle_TotalCreatedStaysFlat`: ghosts never touch ViewPool, `TotalCreated` flat across kill/respawn cycles); TC-01 total 170 confirms existing pool tests stay green | `TC-09.log` |
| TC-10 | AC 9 | gui (best-effort) + headless backing | full stale-assembly checklist; `caffeinate -dims` wrapping the session; display awake | Launch `Godot --sprite-qa .` (GUI, not headless) in background; tee stdout to `TC-10.log`; grab full-screen frames with `screencapture -x` at t≈1 s, t≈2 s (breathe pair), t≈6 s (pop settled), t≈60 s (death morph), plus soloist + vents frames; kill at ~90 s | All files exist in `PROGRESS/shared/VIS-004/evidence/`, each >10 KB: `breathe-offset-1.png` + `breathe-offset-2.png` (shasums **differ** = distinct phase offsets mid-breath), `stage-pop.png`, `death-morph.png`, `soloist-overlay.png`, `vents-embers-spores.png`; log contains both sprite-QA lines + juice marker. Headless backing if GUI fails: TC-02 (smoke), TC-03 (breathing/gate pins), TC-05 (morph pins) — record the GUI failure reason | `TC-10.log` + 6 PNGs |
| TC-11 | AC 8 (regression) | headless | TC-01 green | `dotnet test tests/Bloomfall.Game.Tests --filter SpriteQaHookTests`; `--filter ViewNodeBindingTests` (pins the pile members formula `MathF.Min(2f, 0.6f + 0.25f*Members)` and projectile node base that the diff touched) | both filters exit 0 — the pre-existing sprite-QA hook lines and pile-formula/pool bindings are unchanged by the juice diff | `TC-11.log` |

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC 1 breathing + Combat-gated clock | TC-03 (mechanical), TC-10 (breathe-offset pair) | Tending freeze is mechanically observable **only** via the `Boot_AnimClock_AdvancesOnlyInCombatPhase` source pin — vent/spore GPUParticles keep animating in every phase, so frame diffs cannot isolate the frozen idle clock. GUI Tending-freeze frame is best-effort only. |
| AC 2 stage pop | TC-04 | Overshoot magnitude is pinned by `PopScale_OverShootsThenSettlesExactlyToOne`; screenshot proves the tween fires (frame diff), not the exact curve. |
| AC 3 death→pile morph + leak fallback | TC-05 | Leak-without-pile fallback covered headlessly by the JuicePoolSteadyTests leak cycle + wiring pin. **Kill occurrences are not logged** — GUI death-morph capture relies on thorn kills landing within the run window; extend to 120 s if needed and record. A state dump (BACKLOG-005) would make this exact. |
| AC 4 tracer/flash/embers/spores | TC-06 | Tracer zero/unit-length boundary in JuiceMathTests; particle presence pinned in Boot.cs source pins + headless smoke (GPUParticles ran clean 300 ticks at step 5 finish). |
| AC 5 Soloist gray overlay | TC-07 | Placeholder identity (gray thorn) is pinned; real organ waits for M6-001 — out of scope here. |
| AC 6 pure-core testability | TC-08 | Zero-Godot guard both in-test and by grep. |
| AC 7 pool flatness | TC-09, TC-05 | `TotalCreated` flat across morph cycles is the mechanical contract. |
| AC 8 build/tests/logs | TC-01, TC-02, TC-11 | Boot log lines unchanged; zero SCRIPT ERROR; regression pins on the touched bindings. |
| AC 9 QA evidence | TC-10 | All three required items (breathe offset, stage pop, death morph) captured to `PROGRESS/shared/VIS-004/evidence/`. |

**Gaps (flag, don't silently drop):**

1. **BACKLOG-005 (`--qa-script`/`--qa-screenshot`/state dump) does not exist.** Evidence
   capture rides the real `--sprite-qa` hook + `screencapture`. If BACKLOG-005 lands
   before step 6b executes, re-plan TC-04/05/06/07/10 onto the harness.
2. **No in-code screenshot hook** — GUI captures are full-screen `screencapture`, not
   viewport-exact; window-focus drift can spoil a grab (m1-004 lesson: GUI verdicts are
   best-effort, every GUI case has a headless equivalent above).
3. **No kill/death logging** — death-morph timing in the GUI run is inferred from frame
   capture, not from a log line; a state dump would fix this.
4. **Tending freeze** is not observable via frame diff (particles animate in all phases);
   the unit pin is the mechanical proof.

## Out of scope

- Audio (M7-003), performance/framerate measurement.
- Pixel-exact overshoot/morph-curve measurement from screenshots (unit pins cover the curves).
- VIS-002 pile art quality (placeholder 3-quad mound is what shipped), M6-001 real organ identity.
- Sim-core behavior beyond what the existing 309 Sim.Tests already pin (story touched no Sim code).