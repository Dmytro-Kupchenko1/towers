# Implementation Report: M3a-006-sim-folder-hygiene

## Provenance

Fast lane — steps 1–4 skipped, so no `impl-plan.md` hash exists. Branch
`sdlc/M3a-006-sim-folder-hygiene` was pre-checked-out by the orchestrator at
HEAD `f5183d32` (story state set to `in progress` via `storyboard set`). All
work is uncommitted (step 7 owns the commit).

## Branch

`sdlc/M3a-006-sim-folder-hygiene` (from `main`).

## Cycles executed

Solo mode, 1 cycle (fast lane):

- **Cycle 1** — test: `ArchitectureTests.SimFolderLayout_MatchesArchitectureSection2`
  (new fact in `tests/Bloomfall.Sim.Tests/ArchitectureTests.cs`; resolves
  `ToolCatalog`/`SampleRack` by reflection so it compiles pre-move).
  RED confirmed: assertion-red — failed on "ToolCatalog.cs must live in
  src/Bloomfall.Sim/Tools/ (ARCHITECTURE §2)". GREEN confirmed after the
  moves: 6/6 ArchitectureTests pass. No refactor needed.

## Files changed

- `src/Bloomfall.Sim/Economy/ToolCatalog.cs` → `src/Bloomfall.Sim/Tools/ToolCatalog.cs`
  (git mv; namespace `Bloomfall.Sim.Economy` → `Bloomfall.Sim.Tools`; dropped
  the now-self `using Bloomfall.Sim.Tools;`, kept `using Bloomfall.Sim.Grid;`
  for `MapLoadException`).
- `src/Bloomfall.Sim/Economy/SampleRack.cs` → `src/Bloomfall.Sim/Grafting/SampleRack.cs`
  (git mv; namespace `Bloomfall.Sim.Economy` → `Bloomfall.Sim.Grafting`; added
  `using Bloomfall.Sim.Economy;` so the `<see cref="CompostWallet"/>` doc ref
  still resolves).
- `src/Bloomfall.Sim/Core/Sim.cs` — added `using Bloomfall.Sim.Tools;` (1 line;
  `ToolCatalog Tools` property + cref unchanged).
- `src/Bloomfall.Sim/Core/RunState.cs` — added `using Bloomfall.Sim.Grafting;`
  (1 line; `SampleRack Samples` property unchanged).
- `tests/Bloomfall.Sim.Tests/ToolBeltTests.cs` — swapped `using
  Bloomfall.Sim.Economy;` → `using Bloomfall.Sim.Tools;` (ToolCatalog was the
  only Economy type it used; `ToolCatalog.Load` call sites unchanged).
- `tests/Bloomfall.Sim.Tests/ArchitectureTests.cs` — new hygiene fact
  (+29 lines): folder locations, namespace equality, and Mutation/README.md
  presence.
- `src/Bloomfall.Sim/Mutation/README.md` — new placeholder (reserved for M5-002
  FeralTriggerSystem/ContagionSystem/FeralResolution per ARCHITECTURE §2; no
  compile impact).
- `src/Bloomfall.Sim/Run.cs` — **no change needed**: already imported
  `Bloomfall.Sim.Tools` (line 7), so `ToolCatalog.Load` at ~line 326 resolves.

Grep verification (`ToolCatalog|SampleRack` across `src/`, `tests/`, `tools/`,
including Bloomfall.Game): only the known consumers above referenced them.

## Data changes

None. `tools/SyncData` run anyway per the stale-assembly checklist — no diffs.

## Full verification

- `dotnet build BLOOMFALL.sln` — **succeeded, 0 errors** (19 pre-existing warnings).
- `dotnet test tests/Bloomfall.Sim.Tests` — **309 passed, 0 failed**.
- `dotnet test tests/Bloomfall.Game.Tests` — **120 passed, 0 failed**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **57 passed, 0 failed**.
  (Total 486 ≥ the story's 284+ expectation.)
- **Godot smoke gate** (headless, 10 s wall-clock cap): engine stayed running
  and was killed (exit 143 = SIGTERM of a live engine, the wall-clock-cap
  equivalent of the 124 timeout-kill criterion); log has **0** occurrences of
  `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate
  C# script`; **5** `Bloomfall sim tick` lines (ticks 60–300). Boot + `_Draw` +
  sim progress all executed. Log: `/tmp/godot-smoke-m3a006.log`.
- **Zero behavior diff**: reviewed `git diff main` — only file moves, namespace
  lines, using lines, the new README.md, and the new ArchitectureTests fact.
  No logic edits. Checkpoint/RunState serialization is System.Text.Json
  (namespace-agnostic); the checkpoint and serializability tests passing (in
  the 309-test Sim suite) proves it.

## AC checklist

1. ✅ ToolCatalog.cs moved Economy/ → Tools/, namespace → `Bloomfall.Sim.Tools`;
   self-import removed, `Bloomfall.Sim.Grid` using kept (no duplicate/self-import).
2. ✅ SampleRack.cs moved Economy/ → Grafting/, namespace → `Bloomfall.Sim.Grafting`.
3. ✅ All references updated (Sim.cs, RunState.cs, ToolBeltTests.cs; Run.cs
   already had the right using). Grep confirms no other consumers, including
   Bloomfall.Game.
4. ✅ `Mutation/` empty + `README.md` placeholder naming M5-002's
   FeralTriggerSystem/ContagionSystem/FeralResolution per ARCHITECTURE §2.
5. ✅ Boss/ contains Soloist.cs (M3a-004 done) — no action taken (see deviations).
6. ✅ ArchitectureTests.cs had no folder-layout assertion; the new hygiene fact
   adds one (additive, not a rewrite of existing asserts).

## Deviations from plan

- **Boss/ note (AC 5):** the story's original context implied Boss/ might need
  attention; it already contains `Soloist.cs` from M3a-004 (done). No action
  needed — recorded here per the dispatch.
- **Fast lane, no impl-plan.md:** steps 1–4 were skipped, so provenance is the
  dispatch's branch/HEAD only; the cycle pack came from the dispatch's refined
  AC list verbatim.
- **New test added:** AC 6 says ArchitectureTests needs no *update*, but a
  fast-lane TDD cycle requires a red test; the folder/namespace/README hygiene
  fact is the natural mechanical enforcement and lives in the existing
  ArchitectureTests class.

## Lane re-check (WP-6)

`git diff main --stat`: 6 files, +36/−4 — two file moves, two single-line
using additions (Sim.cs, RunState.cs), one using swap (ToolBeltTests.cs),
namespace/using glue in the two moved files, +29-line mechanical test, new
README.md. Still fast-lane class (moves + using glue + README + hygiene test);
no promotion needed.

## Open issues

None.

## Verdict

DONE — build green, 486/486 tests passed (Sim 309, Game 120, Tool 57), headless
smoke gate clean, zero behavior diff, lane re-check confirms fast lane.