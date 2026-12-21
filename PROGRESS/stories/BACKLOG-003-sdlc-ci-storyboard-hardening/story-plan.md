# Story Plan: BACKLOG-003-sdlc-ci-storyboard-hardening

Step 1 artifact for story-key `BACKLOG-003-sdlc-ci-storyboard-hardening` (lane: full,
`depends-on: []`, state: new). Sources: `story.md`, `PROGRESS/SDLC-IMPROVEMENTS-PLAN.md`
(WP-1 CI side, WP-3, WP-4), `PROGRESS/SDLC-EVALUATION-2026-12-20.md`, AGENTS.md,
ARCHITECTURE.md §2/§6/§9, `.github/workflows/ci.yml`, `tools/SyncData`,
`tests/Bloomfall.Game.Tests`, `src/Bloomfall.Game/Scenes/Boot.cs`,
`.opencode/SDLC.md` + agents + `sdlc-status` skill, and knowledge entries
`2026-12-m0-003-godot-grid-view.md`, `2026-12-backlog-001.md`.

## Restated story

As a developer using the AI SDLC, I want CI to verify the Godot view layer and
shipped-data sync, and story state to have a single mechanical writer, so that
view-layer regressions and board drift can't slip through.

Concretely, this story lands SDLC-IMPROVEMENTS-PLAN phase 1:

- **WP-4 (CI coverage):** `tests/Bloomfall.Game.Tests` (14 tests, never run in CI)
  runs in the `build-test` job; `src/Bloomfall.Game/res/data` is committed to git
  (decision confirmed 2026-12-20) and a new `data-sync` job catches `data/` →
  `res/data` drift (ARCHITECTURE §9 "Data drift" mitigation).
- **WP-1 (CI side):** new `godot-boot` job downloads Godot 4.8.stable.mono (Linux)
  from GitHub releases, builds `Bloomfall.Game`, and runs it `--headless
  --quit-after 120`, failing on non-zero exit, `SCRIPT ERROR` in the log, or a
  missing sim-tick log. `Boot.cs` gains a periodic one-line tick log so "sim
  progressed" is mechanically checkable.
- **WP-3 (single-source story state):** new `tools/StoryBoard` console tool
  (net8.0, zero external deps, mirroring `tools/SyncData`) with `set` and `report`
  commands; `PROGRESS/INDEX.md` becomes generated; the `sdlc-status` skill and the
  pipeline docs state that state transitions run **only** via `storyboard set`,
  only by the orchestrator.

## Acceptance criteria

Each criterion is verifiable by `dotnet test`, an explicit CI observation on the
story's PR, or a manual check recorded in `review.md`.

1. **Game.Tests runs in CI.** The `build-test` job in `.github/workflows/ci.yml`
   adds `dotnet test tests/Bloomfall.Game.Tests --configuration Release --no-build`
   after the existing sim-tests step. Verification: CI green on the PR with all 14
   Game.Tests passing; a deliberately broken assertion (temporary commit on the
   branch, reverted before merge) turns the job red.
2. **Tool test suite runs in CI.** A new `tests/Bloomfall.Tool.Tests` project
   (net8.0 xunit, see test strategy) is added to the `build-test` job with
   `dotnet test tests/Bloomfall.Tool.Tests --configuration Release --no-build`.
   Verification: CI runs it; `dotnet test tests/Bloomfall.Tool.Tests` passes locally.
3. **`res/data` is committed.** `.gitignore` no longer ignores
   `src/Bloomfall.Game/res/` (the whole-dir ignore line is removed — `res/`
   contains only SyncData output today); `src/Bloomfall.Game/res/data` (all JSON
   files incl. `maps/`, `waves/`, `dreams/`) is tracked in git on the story branch.
   Verification: `git ls-files src/Bloomfall.Game/res/data` lists the synced files.
4. **`data-sync` drift job.** New CI job `data-sync`: checkout → setup-dotnet
   10.0.x → `dotnet run --project tools/SyncData` → fail if
   `git status --porcelain -- src/Bloomfall.Game/res/data` is non-empty (covers
   modified, deleted, and newly-added untracked files; the draft's
   `git diff --exit-code` alone misses added files). Verification: CI green on the
   PR; a temporary un-synced edit to a `data/` file (committed without running
   SyncData) turns the job red.
5. **`godot-boot` job passes.** New CI job `godot-boot` on `ubuntu-latest`:
   setup-dotnet 10.0.x; download
   `https://github.com/godotengine/godot/releases/download/4.8-stable/Godot_v4.8-stable_mono_linux_x86_64.zip`
   (asset name **confirmed** against the GitHub releases API on 2026-12-20 — note
   `linux_x86_64` with underscores, not the draft AC's `linux-x86_64`; sha256
   `f470bda737ca82c46049b8a94886f56242652b3d65e3dae40606a34a53d60324`), extract to
   `/opt/godot`; `dotnet run --project tools/SyncData`; `dotnet build
   src/Bloomfall.Game --configuration Release`; then from `src/Bloomfall.Game`
   run the extracted Godot binary with `--headless --quit-after 120 .`, teeing the
   log. Job fails if: exit code ≠ 0, log contains `SCRIPT ERROR`, or the tick log
   (AC 6) is absent. Verification: job green on the story PR against current main.
6. **Tick log in `Boot.cs`.** `Boot._Process` emits one line via `GD.Print` when
   the sim tick count crosses a multiple of 60 (one line per sim second), e.g.
   `Bloomfall sim tick — tick=<N>` using the existing public `Sim.Tick` (long).
   No sim-state change, no new Sim API. Verification: unit-free (Godot node code —
   knowledge: Node2D crashes headless xunit); proven by the `godot-boot` job's log
   and a local headless smoke run.
7. **`tools/StoryBoard` exists.** New dotnet console project `tools/StoryBoard`
   (net8.0, `OutputType Exe`, `Nullable`/`ImplicitUsings` enabled, zero
   `PackageReference`s — mirror `tools/SyncData/SyncData.csproj`), added to
   `BLOOMFALL.sln` under the `tools` solution folder. Parse/regen logic lives in
   pure classes (no console host) so tests don't need `Program.cs`. Verification:
   `dotnet build BLOOMFALL.sln` includes it; `dotnet run --project tools/StoryBoard
   -- report` runs.
8. **`storyboard set`.** `storyboard set <story-key> <state> [--branch <b>] [--pr
   <url>]` locates `PROGRESS/stories/<story-key>/story.md`, updates the `state:`
   frontmatter line (adds `branch:`/`pr:` lines when the flags are given), then
   regenerates `PROGRESS/INDEX.md` from all story frontmatter — both writes in one
   invocation (single writer, no hand-edited intermediate state). It validates the
   story-key against the `PROGRESS/README.md` regex
   `^(M[0-7]|BACKLOG)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$` and the state against the
   vocabulary `todo | new | in progress | code review | in test | done | blocked`;
   invalid input → non-zero exit, no partial writes. Unknown story-key → error.
   Verification: xunit (AC 10) + manual run on a scratch copy.
9. **`storyboard report`.** Prints: per-story state, pipeline position (which
   artifacts exist: story.md → story-plan.md → story-evaluation.md → impl-plan.md →
   impl-plan-evaluation.md → impl-report.md → review.md; `ESCALATION.md` ⇒
   blocked), concrete resume action per non-done story, INDEX-vs-frontmatter drift,
   unsatisfied `depends-on` (dependency not `done`), and the WP-5 stale-knowledge
   count from `PROGRESS/knowledge/` (entries without `verified-on`, or not
   re-verified within 10 stories — the exact mechanical proxy for "10 stories" is
   pinned in the step-3 impl-plan; default: entries lacking `verified-on` are
   stale). Exit 0; read-only. Output format matches the `sdlc-status` skill's
   report table (AC 12 rewrites the skill to consume it). Verification: xunit on
   fixture trees + manual run on the live board.
10. **StoryBoard tests.** `tests/Bloomfall.Tool.Tests` (new, net8.0 xunit, csproj
    mirroring `tests/Bloomfall.Sim.Tests`' package pins: Test.Sdk 17.11.1, xunit
    2.9.2, runner 2.8.2) with `ProjectReference` to `tools/StoryBoard`, covering:
    frontmatter parse (key: value between `---` fences, inline `[]` lists, missing
    keys, malformed/absent frontmatter), `set` write semantics (state replace,
    branch/pr add, vocabulary + key validation, error paths), INDEX regen
    (idempotency: `regen(regen(x)) == regen(x)` — no timestamps in generated
    output; sort order = story-key lexicographic, which reproduces the current
    INDEX order; "Generated by tools/StoryBoard — do not edit" header; title from
    the story's `# User Story:` H1 with slug fallback; `—` placeholders for empty
    branch/pr/depends-on), and report (drift, unsatisfied deps, resume point,
    stale-knowledge count) over temp-dir fixtures. No Godot scene tree.
    Verification: `dotnet test tests/Bloomfall.Tool.Tests`.
11. **INDEX.md is generated.** On the story branch, `PROGRESS/INDEX.md` is
    regenerated by `storyboard set` (or a one-shot `storyboard regen`-equivalent
    run): header line "Generated by tools/StoryBoard — do not edit", rows matching
    current frontmatter states for all 30 stories, and the Branch/PR values
    currently in INDEX are seeded into the six stories' frontmatter (`branch:`/`pr:`
    keys — BACKLOG-001/002, M0-001/002/003) as a one-time migration in this story,
    so no information is lost. `.opencode/templates/story.md` gains commented
    optional `branch:`/`pr:` keys. Verification: manual diff review (row-by-row
    equivalence with the pre-change INDEX except the header) + `storyboard report`
    shows zero INDEX drift.
12. **Docs rewrite.** (a) `.opencode/skills/sdlc-status/SKILL.md` rewritten to run
    `dotnet run --project tools/StoryBoard -- report` and format its output (keep
    the read-only verdict contract); (b) `.opencode/SDLC.md` state-tracking section
    states transitions run only via `storyboard set`, only by the orchestrator, and
    INDEX.md is generated; (c) `.opencode/agents/sdlc-orchestrator.md` procedure
    step 2 uses `storyboard set` (abort-recovery rule already references
    `storyboard report`); (d) `sdlc-planner.md`, `sdlc-implementer.md`,
    `sdlc-reviewer.md` docs explicitly forbid editing frontmatter `state` and
    hand-editing `PROGRESS/INDEX.md` (path permissions cannot express this — doc
    tightening per WP-3); the implementer/reviewer docs' default verification
    commands gain `dotnet test tests/Bloomfall.Tool.Tests` (their skills' generic
    `dotnet test tests/Bloomfall.Sim.Tests` line would otherwise never run the new
    suite). Verification: manual diff review of the six doc files.

## Scope

**In:**

- `.github/workflows/ci.yml` — Game.Tests + Tool.Tests steps in `build-test`; new
  `data-sync` and `godot-boot` jobs.
- `.gitignore` — drop the `src/Bloomfall.Game/res/` ignore; commit `res/data`.
- `src/Bloomfall.Game/Scenes/Boot.cs` — periodic tick log only (no other view changes).
- `tools/StoryBoard/` — new project (Program.cs arg parsing + pure core classes).
- `tests/Bloomfall.Tool.Tests/` — new test project.
- `BLOOMFALL.sln` — add StoryBoard (tools folder) + Tool.Tests (tests folder),
  full Debug/Release config blocks + NestedProjects entries.
- `PROGRESS/INDEX.md` (regenerated) + `branch:`/`pr:` frontmatter seeding for the
  six stories that carry Branch/PR values today.
- Docs: `sdlc-status` SKILL.md, `.opencode/SDLC.md`, orchestrator/planner/
  implementer/reviewer agent docs, `.opencode/templates/story.md` (optional keys).
- Knowledge entry appended at story end (pipeline convention).

**Out:**

- `Bloomfall.Sim` rule code, GDD numbers, `data/` schemas (plan non-goal).
- WP-1 **pipeline side**: smoke gates in `sdlc-implement`/`sdlc-review`, the `.tscn`
  binding test, stale-assembly checklist → BACKLOG-004.
- WP-2 provenance headers → BACKLOG-004. WP-6 lane criteria → BACKLOG-005.
  WP-9 worktrees → later. WP-5 knowledge-format backfill already landed (entries
  carry `verified-on`); this story only consumes the format in `report`.
- Godot editor automation beyond headless; GUI screenshot gate (BACKLOG-004).
- `tools/BalanceExport` work.

## Touchpoints

| Path | Change |
|------|--------|
| `.github/workflows/ci.yml` | +2 test steps in `build-test`; new `data-sync`, `godot-boot` jobs |
| `.gitignore` | remove `src/Bloomfall.Game/res/` line |
| `src/Bloomfall.Game/res/data/**` | newly tracked (SyncData output, 10 JSON + 2 subdirs) |
| `src/Bloomfall.Game/Scenes/Boot.cs` | tick log in `_Process` |
| `tools/StoryBoard/` | new: `StoryBoard.csproj`, `Program.cs`, pure core (frontmatter parse, INDEX regen, report) |
| `tests/Bloomfall.Tool.Tests/` | new: csproj + test classes |
| `BLOOMFALL.sln` | +2 projects, configs, nesting |
| `PROGRESS/INDEX.md` | regenerated with "do not edit" header |
| `PROGRESS/stories/{BACKLOG-001,BACKLOG-002,M0-001,M0-002,M0-003}/story.md` | seed `branch:`/`pr:` frontmatter keys |
| `.opencode/skills/sdlc-status/SKILL.md` | rewrite around `storyboard report` |
| `.opencode/SDLC.md`, `.opencode/agents/sdlc-{orchestrator,planner,implementer,reviewer}.md`, `.opencode/templates/story.md` | single-writer rules, forbidden state edits, Tool.Tests in verification commands |

No changes to `src/Bloomfall.Sim/**`, `data/**`, or Godot scenes beyond Boot.cs.

## Dependencies & constraints

- **`depends-on: []`** — no unsatisfied dependencies. Prerequisite context only:
  phase-0 hygiene commits (WP-7/WP-8, on main as `f28fb51`) and the BACKLOG-003
  story dir exist; the story branches from main once those are committed.
- **ARCHITECTURE §2/§9:** tools live in `tools/`; §9's data-drift mitigation
  ("one canonical `data/` folder, sync script … tests load the same files") is
  exactly what the `data-sync` job mechanizes. §6 test layout gets a third suite.
- **AGENTS.md boundaries:** `Bloomfall.Sim` stays net8.0/zero-Godot (untouched);
  `Bloomfall.Game` stays net10.0 (GodotSharp 4.8 requirement → setup-dotnet
  10.0.x in every job); numbers live in `data/` (no game numbers involved — this
  is pure tooling/CI work); `tools/SyncData` runs before any Godot export build
  (both new CI jobs do this).
- **Determinism contract:** untouched — Boot's tick log reads `Sim.Tick` without
  mutating state; `RunState` stays serializable; no RNG involved.
- **Knowledge constraints:** `res://` maps to project root → runtime data path is
  `res://res/data` (m0-003 #3) — the godot-boot job must run SyncData before the
  Godot run, and `Boot.cs`'s existing fallback handles a missing res/data.
  Node2D/scene-tree code crashes headless xunit (m0-003 #2) → StoryBoard core is
  pure text logic, and the tick log is verified via the CI boot job, not xunit.
  GodotSharp 4.8 API gaps (m0-003 #1) → tick log uses only existing `Sim.Tick`.
  Git remote exists (`git@github.com:Dmytro-Kupchenko1/towers.git`, backlog-001
  correction) → PR flow works; workflow-scoped pushes may still need
  `gh auth setup-git` locally (backlog-001 note) — step-6 concern only.
- **Godot version pin:** 4.8-stable (released 2026-12-10, commit `6b1d992` —
  matches local `4.8.stable.mono.official.6b1d9928d`). Asset URL/naming confirmed
  via the GitHub releases API (see AC 5). Pin the tag; don't float to "latest".
- **CI must work headless-only** (story constraint; AGENTS.md: no Godot editor in
  CI). `--quit-after 120` is wall-clock seconds; the local macOS binary is for
  smoke runs only, CI downloads its own Linux binary.

## Risks & open questions

1. **Godot headless C# boot in CI (main risk).** The Linux mono binary must import
   the project and build/run the C# assembly on first run; `dotnet build
   src/Bloomfall.Game` beforehand mirrors the known-good local flow (knowledge
   m0-003: build → headless run works; stale assemblies are the #1 false verdict).
   Open question for step 3: whether Godot's CLI run rebuilds the assembly itself
   (it does when the SDK is on PATH — setup-dotnet provides it) or consumes the
   `dotnet build` output; pin the exact binary path inside the zip
   (`Godot_v4.8-stable_mono_linux.x86_64/…`) in the impl-plan. Can't be fully
   pre-verified on macOS; the PR's CI run is the proof (AC 5). Fallback if flaky:
   `--import` pass first, or `godot --headless --editor --quit` pre-pass.
2. **Tick-log vs phase:** sim ticks only advance in Combat (Tending is frozen,
   ARCHITECTURE §3.1). The M0 run boots into a marching Combat wave, so ticks flow
   within 120s; if a future phase machine changes the start phase, the boot job's
   "sim progressed" criterion needs revisiting. Acceptable for now; note in impl-report.
3. **INDEX migration fidelity:** regenerating INDEX from frontmatter must not lose
   the Branch/PR/notes text currently in INDEX rows (e.g. BACKLOG-001's "landed via
   main, branch empty (closed 2026-12-20)" lives in the PR column). The seeding
   step (AC 11) must copy these values into frontmatter verbatim; reviewer diffs
   old vs new row-by-row. Title derivation from the `# User Story:` H1 needs the
   slug fallback for stories whose H1 differs from INDEX titles (spot-check all 30).
4. **Stale-knowledge "within 10 stories" formula** (AC 9): knowledge entries have
   dates but stories have none; the mechanical proxy (e.g. entry `verified-on`
   older than the 10th-most-recent story by board order, or a day-based stopgap)
   is pinned in the step-3 impl-plan. Default behavior: count entries missing
   `verified-on` as stale — correct for the current board (all entries have it, so
   count 0 until rot appears).
5. **`git status --porcelain` vs `git diff --exit-code`** (AC 4): the draft AC's
   `git diff --exit-code` misses untracked additions (a new `data/` file synced but
   not committed shows as `??`). The refined porcelain check covers all drift kinds;
   if the team prefers the literal draft command, the gap is documented here.
6. **Uncommitted main state:** `PROGRESS/INDEX.md`, a knowledge file, and the story
   dir are modified/untracked on main right now (phase-0 hygiene, `f28fb51` follow-up).
   The implementer must branch from main **after** the orchestrator commits those,
   or rebase; otherwise the INDEX regeneration diffs against a stale base.
7. **Single-writer concurrency:** `storyboard set` assumes the serial orchestrator
   (one writer). WP-9 worktrees will need regenerate-on-merge (plan §WP-9) — out of
   scope here, but don't design the tool to assume parallel writes.
8. **sdlc-status rewrite contract:** the skill's verdict line format
   (`VERDICT: DONE — <n> stories (…)`) must survive the rewrite so the orchestrator's
   artifact-verification logic keeps working; `storyboard report` output should carry
   the counts the skill prints.
9. **No `gh`/auth in CI for the drift job:** `data-sync` only needs git (checkout
   provides it); no extra auth. The godot-boot download is an unauthenticated
   GitHub releases fetch — fine for public assets; rate limits are not a concern at
   this volume.

## Suggested test strategy

**New suite: `tests/Bloomfall.Tool.Tests`** (net8.0 xunit; csproj mirrors
`tests/Bloomfall.Sim.Tests` package pins; `ProjectReference` → `tools/StoryBoard`).
Decision + justification (story asked for this):

- **Not** `Bloomfall.Game.Tests`: that project is net10.0 + Godot.NET.Sdk/GodotSharp
  chain for view-layer tests; a zero-dep net8.0 text tool doesn't belong there, and
  referencing a net8.0 assembly from net10.0 muddies the tools-are-net8.0 boundary.
- **Not** `Bloomfall.Sim.Tests`: that suite validates sim rules/data; tooling tests
  would dilute it.
- A dedicated `Bloomfall.Tool.Tests` keeps TFM alignment (net8.0, like the tool and
  Sim.Tests), zero Godot deps, and becomes the home for future tool tests
  (SyncData, BalanceExport §15). Cost: one csproj + sln entry.
- Caveat carried into step 3: `sdlc-implement`/`sdlc-review` default verification
  only runs `Sim.Tests` — the impl-plan must pin `dotnet test
  tests/Bloomfall.Tool.Tests` alongside, and AC 12 updates the agent docs' commands.

**Test classes (pure logic over temp-dir fixtures, no console host, no Godot):**

1. `FrontmatterParserTests` — parse `---`-fenced `key: value` block: all current
   keys, inline `[]`/`[a, b]` lists, empty `[]`, missing optional keys, absent
   frontmatter, malformed lines; round-trip fidelity.
2. `StorySetTests` — state replacement preserves all other lines; `--branch`/`--pr`
   add/update keys; state-vocabulary + key-regex validation; unknown story-key and
   malformed story.md → error with no partial writes; INDEX regenerated in the same
   call.
3. `IndexGeneratorTests` — fixture board → expected table: lexicographic key order
   (reproduces current INDEX ordering), header line, H1 titles (+ slug fallback),
   `—` placeholders, Branch/PR columns from frontmatter; **idempotency**:
   generating twice (and regenerating an already-generated INDEX) yields byte-identical
   output (no timestamps).
4. `ReportTests` — states summary, pipeline position + resume point from fixture
   artifact sets (incl. `ESCALATION.md` ⇒ blocked), INDEX-vs-frontmatter drift,
   unsatisfied deps, stale-knowledge count over fixture knowledge entries (missing
   `verified-on`).

**Existing suites:** `Bloomfall.Sim.Tests` unchanged (must stay green);
`Bloomfall.Game.Tests` unchanged (14 tests) but now executed in CI (AC 1).

**Verification commands (pin these in the impl-plan):**

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests --configuration Release
dotnet test tests/Bloomfall.Tool.Tests
dotnet run --project tools/StoryBoard -- report          # live board sanity
dotnet run --project tools/SyncData && git status --porcelain -- src/Bloomfall.Game/res/data
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless --quit-after 120 . 2>&1 | tee /tmp/godot-boot.log   # local smoke; CI is the proof
```

**Manual/CI checks recorded in review.md:** AC 1 (broken-assertion red check),
AC 4 (un-synced `data/` edit red check), AC 5 (godot-boot green on PR), AC 11
(row-by-row INDEX diff), AC 12 (doc diff review).