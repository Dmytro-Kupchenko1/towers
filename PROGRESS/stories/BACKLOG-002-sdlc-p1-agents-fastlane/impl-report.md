# Implementation Report: BACKLOG-002-sdlc-p1-agents-fastlane

## Branch

`sdlc/BACKLOG-002-sdlc-p1-agents-fastlane` (local only — no git remote configured).

## Cycles executed

Fast lane (lane: fast — workflow/meta tooling, no sim code; no TDD cycles, the
changed files are Markdown agent/skill definitions):

1. `.opencode/agents/sdlc-planner.md` (new) — steps 1+3; permissions: broad allow,
   then deny `edit` `*`, allow `edit` `PROGRESS/stories/**` (last match wins).
2. `.opencode/agents/sdlc-evaluator.md` (new) — steps 2+4; read-only: deny edit
   outside story dirs, deny `shell`, deny `subagent`.
3. `.opencode/agents/sdlc-implementer.md` (new) — step 5; full allow.
4. `.opencode/agents/sdlc-reviewer.md` (new) — step 6; full allow (git/gh/dotnet).
5. `.opencode/agents/sdlc-orchestrator.md` — pipeline table gained an Agent column;
   Lanes section (fast-lane criteria, user confirmation, promotion rule); dispatch
   prompts include lane + relevant knowledge entries; intake fills `lane`.
6. `.opencode/SDLC.md` — agents tree, How-to-run, Lanes, Knowledge read-back,
   frontmatter `lane`, gaps list updated.
7. `.opencode/templates/story.md` — `lane: full | fast` frontmatter field.
8. All six step skills — inputs now include scanning `PROGRESS/knowledge/`.

## Files changed

See list above; 13 files (4 new agents, 9 edited).

## Data changes

None.

## Full verification

No code touched — `dotnet build BLOOMFALL.sln` + `dotnet test tests/Bloomfall.Sim.Tests`
unchanged from BACKLOG-001 (11/11 pass). Agent frontmatter validated against the
OpenCode V2 agents docs (ordered permissions, last match wins; no deprecated fields).

## Deviations from plan

None.

## Open issues

- Dedicated agents untested end-to-end until the orchestrator runs a real story
  (no git remote yet, so no PR/CI either).
- Permission resources use repo-relative globs (`PROGRESS/stories/**`); if OpenCode
  resolves edit resources differently (e.g. absolute), the planner/evaluator write
  scope needs a real-run check.
