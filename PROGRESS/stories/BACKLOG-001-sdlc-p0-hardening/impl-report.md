# Implementation Report: BACKLOG-001-sdlc-p0-hardening

## Branch

`sdlc/BACKLOG-001-sdlc-p0-hardening` (local only — no git remote configured yet,
so no PR; push + `sdlc-create-pr` once a remote exists).

## Cycles executed

Direct implementation (no TDD pipeline run — this is workflow/meta tooling, not
sim code; the new guard tests ARE the verification):

1. `tests/Bloomfall.Sim.Tests/ArchitectureTests.cs` — boundary enforcement:
   - Sim csproj: zero "Godot", net8.0.
   - Sim sources: no `new System.Random` / `new Random(` / `Random.Shared`.
   - Sim sources: no transcendentals (`Math.Sin|Cos|Tan|Exp|Log|Pow|…`; Abs/Sqrt
     allowed per ARCHITECTURE §1).
   - `data/**/*.json` parses; known files keep expected top-level keys
     (`enemies`, `frames`, `organs`, `tools`, `combos`, `bands`, `archetypes`,
     `fertility_bands`; maps need `id`+`grid`, waves need `waves`).
2. `tests/Bloomfall.Sim.Tests/SimTests.cs` — added `SameSeed_Advance_IdenticalState`
   and `RunState_SerializesAndRoundTrips`.
3. `.github/workflows/ci.yml` — build Release + run sim tests on push(main)/PR
   with .NET 10 SDK (Godot.NET.Sdk 4.8 requirement).
4. Verdict contract: strict `VERDICT: <value> — <artifact path>` final line in all
   9 skills + new `sdlc-status` helper; orchestrator verifies artifact existence
   and verdict-line match before proceeding (trust artifacts, not replies).
5. `blocked` state: template, `PROGRESS/README.md`, `.opencode/SDLC.md`,
   orchestrator (set on escalate with blocked step recorded in INDEX; restored
   on resume).
6. Orchestrator: status-first on session start; REVISE re-dispatch reads existing
   artifact + evaluator's Required revisions; step 6 records `gh pr checks`
   best-effort.

## Files changed

- `tests/Bloomfall.Sim.Tests/ArchitectureTests.cs` (new) — boundary guards.
- `tests/Bloomfall.Sim.Tests/SimTests.cs` — determinism + serializability tests.
- `.github/workflows/ci.yml` (new) — CI build/test.
- `.opencode/SDLC.md` — verdict contract table, status helper, blocked state, CI note, updated gaps.
- `.opencode/agents/sdlc-orchestrator.md` — status-first, artifact verification, blocked state, revise context.
- `.opencode/skills/*/SKILL.md` (all 9) — verdict-contract final lines; review skill adds CI check.
- `.opencode/skills/sdlc-status/SKILL.md` (new) — read-only board/resume report.
- `.opencode/templates/story.md`, `PROGRESS/README.md` — `blocked` state.
- `PROGRESS/stories/BACKLOG-001-sdlc-p0-hardening/` — this story.
- `PROGRESS/INDEX.md` — story row.

## Data changes

None.

## Full verification

- `dotnet build BLOOMFALL.sln` — see commit message / CI.
- `dotnet test tests/Bloomfall.Sim.Tests` — 9 tests (4 new), all pass.

## Deviations from plan

None (no formal impl-plan — direct implementation of the evaluated P0 batch).

## Open issues

- No git remote configured → PR flow untested end-to-end; run `sdlc-create-pr`
  once a remote is added.
- CI untested on GitHub until first push (workflow targets ubuntu-latest +
  .NET 10; Godot.NET.Sdk restore from NuGet assumed to work headless).