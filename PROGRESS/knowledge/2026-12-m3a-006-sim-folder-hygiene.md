# Knowledge: M3a-006-sim-folder-hygiene

## 2026-12-25 — M3a-006-sim-folder-hygiene — fast-lane folder hygiene pattern
verified-on: main 871c938 (PR #23, merge commit; story work 7f5c5b0 + bookkeeping fa60c18)
systems: sim/tools, sim/grafting, sim/mutation, tests/sim

- **Layout enforcement pattern:** folder-hygiene stories can pin ARCHITECTURE §2 layout
  mechanically with an additive `ArchitectureTests` fact (reflection-resolves the moved
  types so the test compiles pre-move → assertion-red, not compile-red).
  `SimFolderLayout_MatchesArchitectureSection2` now asserts ToolCatalog ∈ `Tools/`,
  SampleRack ∈ `Grafting/`, namespace-equals-folder, and `Mutation/README.md` presence.
- **Namespace moves are ripple-manageable:** `Bloomfall.Sim.Economy.ToolCatalog` →
  `Bloomfall.Sim.Tools` and `SampleRack` → `Bloomfall.Sim.Grafting` touched only using
  glue in `Core/Sim.cs`, `Core/RunState.cs`, `ToolBeltTests.cs` (`Run.cs` already
  imported `Bloomfall.Sim.Tools`). Checkpoint/RunState serialization is System.Text.Json
  → namespace-agnostic; checkpoint tests passing proves zero serialization diff.
- **Gotcha:** a doc `<see cref="CompostWallet"/>` in a moved file keeps its namespace
  resolvable only if the old namespace's using is kept (SampleRack/Grafting kept
  `using Bloomfall.Sim.Economy;`).
- **Bookkeeping gotcha:** `storyboard set` run after the reviewer's commit leaves
  story.md/INDEX.md dirty; carry them to main via stash and commit as post-merge
  hotfix-lane bookkeeping.
- **Fast-lane result:** 486/486 tests (Sim 309 / Game 120 / Tool 57), headless smoke
  gate clean, diff +36/−4 across 6 files, zero behavior diff.