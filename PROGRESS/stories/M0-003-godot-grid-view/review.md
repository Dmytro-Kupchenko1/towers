# Review: M0-003-godot-grid-view

## Verdict: APPROVED

## Findings

No BLOCKER/MAJOR findings. The implementation matches the approved story plan (ACs 1–8) and
the 8-cycle TDD impl plan; all six plan deviations are recorded in `impl-report.md` and
verified as sound against the code.

- **MINOR (deferred, noted in PR):** `ViewSync.Sync` alive-check is O(views × enemies) linear
  scan (`ViewSync.cs:51-64`). Fine at M0 scale (6 Cinderlings); revisit with an id-set when
  enemy counts grow (M1+).
- **NIT:** `Hud.cs:47` casts `Sim.Tick` (long) to int for display — deviation 5, documented;
  fine for M0.
- **NIT:** `Boot.cs` has no trailing newline; `GridRenderer._Draw` does per-tile
  `HashSet.Contains` (redraw-only, static grid — acceptable).
- **Hygiene fixes applied by reviewer:**
  - `src/Bloomfall.Game/res/` (derived SyncData output, previously untracked and not ignored)
    added to `.gitignore`; regenerate with `dotnet run --project tools/SyncData` before any
    Godot export build.
  - `project.godot` tweak included: `config_version=5` + `"C#"` feature flag are required for
    the editor to attach the `Boot.cs` C# script — the deliverable of deferred AC 9.
  - Story state set to `in test` at PR-open time (M0-002 knowledge note 6).
- **AC 9 deferral judged acceptable:** no Godot 4.8 editor on this machine; both evaluations
  pre-approved the deferral. Satisfied by build-green + headless view tests; flagged for the
  human reviewer in the PR. `.pck` caveat: exported builds require SyncData to have run
  (`res/data` must exist) — noted in the PR description.

## Verification

Re-run independently by the reviewer (not taken from impl-report):

- `dotnet build BLOOMFALL.sln` — **green** (0 warnings, 0 errors; all 6 projects incl.
  Bloomfall.Game net10.0 and Bloomfall.Game.Tests).
- `dotnet test tests/Bloomfall.Sim.Tests` — **58/58 passed** (incl. 5 new RunDataRootTests).
- `dotnet test tests/Bloomfall.Game.Tests` — **14/14 passed** (new net10.0 xunit project).
- CI (best-effort, once, right after PR open): `gh pr checks` → `build-test pass` (20s,
  https://github.com/Dmytro-Kupchenko1/towers/actions/runs/50673246412).

AC coverage: AC 1 (GridFeatureLayout golden-map pins), AC 2 (ViewPool/ViewSync reuse pins),
AC 3 (ViewMath float-exact interpolation pins incl. (800, 129.6) px worked example),
AC 4 (HudLabels + change-only re-text), AC 5 (RunDataRootTests explicit/null root +
per-file exception behavior), AC 6 (RunState JSON round-trip smoke + M0-002 identity tests),
AC 7 (view layer reads only; no data/ changes; 64 px sole constant), AC 8 (above). AC 9
deferred — see Findings.

Conventions check: `Bloomfall.Sim` stays zero-Godot (Run.cs uses only System.IO/JSON);
no unseeded RNG introduced; no transcendentals; fixed 60 Hz tick assumptions preserved
(tests drive `TickClock.Dt` exactly); `RunState` serializable (round-trip test); view layer
is read-only projection (ARCHITECTURE §9).

## Commit

- `8903987` — `feat(game): Godot grid view — static grid, pooled enemy views, Alpha
  interpolation, HUD, data-root wiring (M0-003-godot-grid-view)` (20 files, +1087/−16)
- Docs commit (PROGRESS artifacts + this review + state `in test`) follows.

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/3 (open, base `main`)

## Escalation

None — APPROVED. Human follow-up for AC 9: on a machine with Godot 4.8, open
`Scenes/Boot.tscn`, run, and watch Cinderlings spawn from `vent_north`, march down column 12
to the Heartwood, and HUD Sap Level drop 100 → 98 → … → 88 (M0 exit criterion). Run
`dotnet run --project tools/SyncData` first for export builds.