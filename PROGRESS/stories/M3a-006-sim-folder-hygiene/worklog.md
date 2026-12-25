# Worklog — M3a-006-sim-folder-hygiene

## 2026-12-25 — step 5 (solo)

- done: cycle 1 red (assertion-red, tests/Bloomfall.Sim.Tests/ArchitectureTests.cs `SimFolderLayout_MatchesArchitectureSection2` — fails on "ToolCatalog.cs must live in src/Bloomfall.Sim/Tools/")
- next: cycle 1 green (git mv ToolCatalog→Tools/, SampleRack→Grafting/, namespace+using alignment, Mutation/README.md)
- done: cycle 1 green (git mv ×2, namespaces Bloomfall.Sim.Tools/Bloomfall.Sim.Grafting, usings aligned in Sim.cs/RunState.cs/ToolBeltTests.cs, Mutation/README.md added; build green, ArchitectureTests 6/6, full suites 309+120+57=486 passed)
- next: full verification + smoke gate + impl-report.md
- done: full verification (build green; Sim 309 / Game 120 / Tool 57 all passed; smoke gate: exit 143 wall-clock kill of live engine, 0 error patterns, 5 tick lines; lane re-check fast-lane class confirmed) + impl-report.md
- next: step 6a via orchestrator

## 2026-12-25 — step 7 (review, fast lane: 6a/6b skipped)

- done: review of `git diff main` — two git mv renames + namespace/using glue
  only, no logic edits; grep confirms no stray consumers in Game/tools;
  M3a-007 untracked dir correctly left unstaged
- done: re-verification — build green (0 errors); Sim 309 / Game 120 / Tool 57
  = 486/486 passed; smoke gate re-run (SyncData → build → headless): exit 143
  wall-clock kill, 0 error patterns, 5 tick lines
- done: commit 7f5c5b0 (story work) + PR https://github.com/Dmytro-Kupchenko1/towers/pull/23
- done: PR URL recorded via `storyboard set` (state stays `code review`, not done);
  pipeline.json updated (7-review done, pr); review.md written — verdict APPROVED;
  CI pending at PR creation (best-effort, non-blocking)
- next: none (step 7 complete)

## Gotchas

- RED test resolves ToolCatalog/SampleRack by reflection (simple name) so it compiles pre-move — assertion-red, not compile-red.
- ToolCatalog.cs has `using Bloomfall.Sim.Tools;` (for ToolDef/Attunement) — becomes a self-import once the namespace flips to Bloomfall.Sim.Tools; remove it.
- SampleRack.cs cref `<see cref="CompostWallet"/>` needs `using Bloomfall.Sim.Economy;` after the namespace moves to Grafting.
- Consumers needing using updates: Core/Sim.cs (+Tools), Core/RunState.cs (+Grafting), ToolBeltTests.cs (+Tools). Run.cs already imports Bloomfall.Sim.Tools — no change.
- MapLoadException lives in Bloomfall.Sim.Grid (ToolCatalog's Grid using stays).
## 2026-12-25 11:20 — close (orchestrator)
- done: PR #23 merged (871c938); state set to done via storyboard; branch deleted local+remote; knowledge entry appended; pipeline.json finalized.
- next: none — story complete.
