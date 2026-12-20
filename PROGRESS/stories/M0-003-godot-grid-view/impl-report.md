# Implementation Report: M0-003-godot-grid-view

## Branch

`sdlc/M0-003-godot-grid-view` (created from `main`). Not committed — step 6
reviews/commits. Unrelated dirty files left untouched: the `src/Bloomfall.Game/project.godot`
tweak carried over from main, and modified `PROGRESS/INDEX.md` /
`PROGRESS/stories/M0-003-godot-grid-view/story.md` (out of story scope per impl-plan §Branch).

## Cycles executed

All 8 impl-plan cycles, each red → green (red observed before implementation in every cycle):

1. **Scaffold `tests/Bloomfall.Game.Tests`** — red: project didn't exist (MSB1003).
   Green: csproj (net10.0, Microsoft.NET.Sdk, xunit 2.9.2 / Test.Sdk 17.11.1,
   ProjectReference → Bloomfall.Game) + `dotnet sln add`. Smoke test passes:
   transitive `Bloomfall.Sim` resolves, GodotSharp structs work headless,
   `RunState` JSON round-trips. **Risk 1 probe:** `new Godot.Node2D()` + `AddChild`
   **crashes the xunit test host** ("Test host process crashed") — the pinned
   pure-core fallback is in force: all testable logic lives in pure types; node
   attachment (`ViewSyncNode`, `GridRenderer._Draw`, `Hud`, `Boot`) is build-verified
   only, deferred to the editor run (AC 9).
2. **`ViewMath`** — red: namespace missing. Green: `TileSizePx = 64f`, `TileCenter`,
   `EnemyRenderPosition` (clamp-extrapolation formula). 4/4 pass, incl. the
   (800, 129.6) px extrapolation pin (±0.01 px) and exact `t == 1` clamp case.
3. **`ViewPool<T>`** — red: type missing. Green: generic pool (`Acquire`/`Release`,
   `FreeCount`, `TotalCreated`). 2/2 pass; reuse-by-reference and the
   `TotalCreated == max-concurrent` invariant hold.
4. **`Run` dataRoot overload** (the only sim change) — red: no `dataRoot` parameter.
   Green: `Run(int seed, string? dataRoot = null)` in `Run.cs`; three `Path.Combine`
   sites use `dataDir`. 5 new `RunDataRootTests` pass; full Sim.Tests suite 58/58
   (ArchitectureTests + EnemyMarchTests stay green — Sim remains net8.0, zero Godot).
5. **`ViewSync`** — red: types missing. Green: pure `ViewSync` core
   (`Dictionary<int, EnemyView>` + `ViewPool`, release-on-leak, acquire-on-spawn,
   positions via `Field.NextStep` + `run.Sim.Alpha`), `EnemyView`, and the
   `ViewSyncNode : Node2D` wrapper. 4/4 pass: pinned tick counts (1→1, 30→2, 150→6,
   160→5 active+1 pooled, 309→0 active+6 pooled, `TotalCreated == 6`), render
   positions match `ViewMath` (±0.01 px), per-sync RunState byte-identical (AC 6),
   repeated same-tick sync creates nothing new.
6. **`GridFeatureLayout` / `GridRenderer`** — red: types missing. Green: pure
   `BuildLayout(MapGrid)` (24×16, 2 vents, 8 root nodes, Heartwood [12,8], 15 lane
   tiles from `Grid.Lanes` union) + `GridRenderer : Node2D` with `_Draw` (64 px tile
   quads, lane tint, marker quads; placeholder colors, M1-004 replaces). 1/1 pass.
7. **HUD + Boot wiring** — red: `Bloomfall.Game.Ui` missing. Green: pure
   `HudLabels.Format` + `Hud : CanvasLayer` with change-cached label text; Boot
   `_Ready` resolves `res://res/data` (fall back to repo-root walk), builds
   `GridRenderer` / `ViewSyncNode` / `Hud` / `Camera2D` at (768, 512) in code
   (Boot.tscn untouched), `_Process` = Advance → SyncViews → Refresh. 2/2 pass;
   Game.Tests 14/14, Sim.Tests 58/58.
8. **Final verification + SyncData** — `dotnet run --project tools/SyncData` populated
   `src/Bloomfall.Game/res/data` (derived copy, left uncommitted per plan). All three
   verification commands green (below).

## Files changed

- `BLOOMFALL.sln` — added `tests/Bloomfall.Game.Tests` project entry.
- `src/Bloomfall.Sim/Run.cs` — `Run(int seed, string? dataRoot = null)`; `dataDir`
  replaces the three `root/data` sites. Only sim change in the story.
- `src/Bloomfall.Game/Scenes/Boot.cs` — wiring: data-root resolution
  (`ProjectSettings.GlobalizePath("res://res/data")` + existence check → fallback),
  code-built children (GridRenderer, ViewSyncNode, Hud, Camera2D @ (768, 512)),
  `_Process`: Advance → SyncViews → Refresh.
- `src/Bloomfall.Game/View/ViewMath.cs` (new) — tile→px mapping + interpolation.
- `src/Bloomfall.Game/View/ViewPool.cs` (new) — generic pooled views.
- `src/Bloomfall.Game/View/EnemyView.cs` (new) — pure pooled view data.
- `src/Bloomfall.Game/View/ViewSync.cs` (new) — pure sync core (headless-testable).
- `src/Bloomfall.Game/View/ViewSyncNode.cs` (new) — Node2D attachment wrapper.
- `src/Bloomfall.Game/View/GridRenderer.cs` (new) — `GridFeatureLayout` + Node2D draw.
- `src/Bloomfall.Game/Ui/Hud.cs` (new) — `HudLabels.Format` + change-cached `Hud`.
- `tests/Bloomfall.Game.Tests/` (new project) — csproj + `TestProjectSmokeTests`,
  `ViewMathTests`, `ViewPoolTests`, `ViewSyncTests`, `GridFeatureLayoutTests`,
  `HudLabelTests` (14 tests).
- `tests/Bloomfall.Sim.Tests/RunDataRootTests.cs` (new) — 5 tests.
- `src/Bloomfall.Game/res/data/` — SyncData output (untracked derived copy; step 6
  decides whether to commit or gitignore).

## Data changes

None. `data/` golden files untouched; 64 px tile size is the only new constant
(presentation). `Boot.tscn` and `project.godot` untouched.

## Full verification

- `dotnet build BLOOMFALL.sln` — **Build succeeded** (0 errors, 0 warnings in story
  code; the pre-existing CS8600 in `Sim.cs(82)` is untouched M0-001 code).
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed: 58, Failed: 0** (incl.
  ArchitectureTests boundary guards and EnemyMarchTests pins).
- `dotnet test tests/Bloomfall.Game.Tests` — **Passed: 14, Failed: 0** (new project).

## Deviations

1. **Cycle 2 vent_north pin corrected:** impl-plan says `TileCenter([12,0]) == (768, 32)`
   but its own pinned formula `(x+0.5, y+0.5)×64` gives **(800, 32)** — 768 is the
   tile's top-left corner. The story-plan formula and the (800, 129.6) working pin
   both corroborate the formula; test asserts (800, 32).
2. **AC 6 test restructured:** the plan's "serialize → sync at ticks 1/30/160/309 →
   re-serialize → byte-identical" is impossible as written because the sim
   legitimately changes RunState between sync ticks (leaks drain Sap 100→88). The
   test now serializes immediately before and after *each* Sync call at the pinned
   ticks — isolating view writes, which is the actual AC 6 claim.
3. **`Project.GetResourcePath` doesn't exist in GodotSharp 4.8** (verified against
   the 4.8.0 assembly): Boot uses `ProjectSettings.GlobalizePath("res://res/data")`,
   the res://→absolute-path equivalent. Same AC 5 behavior.
4. **Cycle 4 missing-map test:** a data root with no `maps/` dir at all throws raw
   `DirectoryNotFoundException` (Run.cs only wraps `FileNotFoundException`); the
   test creates an empty `maps/` dir so the documented `map_file_missing`
   `MapLoadException` path is exercised. Same per-file behavior as enemies/waves.
5. **`Sim.Tick` is `long`:** Hud/test cast to `int` for the HUD labels (M0 tick
   counts are far below int range).
6. **Risk 1 realized:** `new Godot.Node2D()` crashes the xunit host, so the pinned
   pure-core fallback is the actual design (not just a fallback); node attachment
   is build-verified only.

## Open issues (for step 6)

- **AC 9 deferred — no Godot editor on this machine.** Manual editor run pending:
  watch the wave march (6 Cinderlings, spawns ticks 1–150, first leak 160, Sap
  100→88 by tick 309) and the HUD labels. `.pck` caveat (evaluator note): exported
  builds pack `res/` by default and `ProjectSettings.GlobalizePath` may return a
  path `File.Exists`/`File.ReadAllText` can't see — if the exported run fails to
  load data, mark `res/data` loose-exported or bridge through `FileAccess.get_file`
  into a temp dir before constructing `Run`.
- `src/Bloomfall.Game/res/` (SyncData output) is untracked — commit or gitignore at
  step 6's discretion; the story code does not depend on it (repo-root fallback).
- Unrelated dirty files (project.godot tweak, PROGRESS/INDEX.md, story.md) must be
  excluded from the story commit.