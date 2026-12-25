# Worklog — M3a-006-sim-folder-hygiene

## 2026-12-25 — step 5 (solo)

- done: cycle 1 red (assertion-red, tests/Bloomfall.Sim.Tests/ArchitectureTests.cs `SimFolderLayout_MatchesArchitectureSection2` — fails on "ToolCatalog.cs must live in src/Bloomfall.Sim/Tools/")
- next: cycle 1 green (git mv ToolCatalog→Tools/, SampleRack→Grafting/, namespace+using alignment, Mutation/README.md)
- done: cycle 1 green (git mv ×2, namespaces Bloomfall.Sim.Tools/Bloomfall.Sim.Grafting, usings aligned in Sim.cs/RunState.cs/ToolBeltTests.cs, Mutation/README.md added; build green, ArchitectureTests 6/6, full suites 309+120+57=486 passed)
- next: full verification + smoke gate + impl-report.md
- done: full verification (build green; Sim 309 / Game 120 / Tool 57 all passed; smoke gate: exit 143 wall-clock kill of live engine, 0 error patterns, 5 tick lines; lane re-check fast-lane class confirmed) + impl-report.md
- next: step 6a via orchestrator

## Gotchas

- RED test resolves ToolCatalog/SampleRack by reflection (simple name) so it compiles pre-move — assertion-red, not compile-red.
- ToolCatalog.cs has `using Bloomfall.Sim.Tools;` (for ToolDef/Attunement) — becomes a self-import once the namespace flips to Bloomfall.Sim.Tools; remove it.
- SampleRack.cs cref `<see cref="CompostWallet"/>` needs `using Bloomfall.Sim.Economy;` after the namespace moves to Grafting.
- Consumers needing using updates: Core/Sim.cs (+Tools), Core/RunState.cs (+Grafting), ToolBeltTests.cs (+Tools). Run.cs already imports Bloomfall.Sim.Tools — no change.
- MapLoadException lives in Bloomfall.Sim.Grid (ToolCatalog's Grid using stays).