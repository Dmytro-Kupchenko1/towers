# Implementation Plan: BACKLOG-003-sdlc-ci-storyboard-hardening

Step 3 artifact for story-key `BACKLOG-003-sdlc-ci-storyboard-hardening` (lane: full).
Grounded in: `story.md`, `story-plan.md`, `story-evaluation.md` (APPROVED — all 9
implementer notes folded in), `PROGRESS/SDLC-IMPROVEMENTS-PLAN.md` (WP-1 CI side, WP-3,
WP-4), real sources (`tools/SyncData`, `tests/Bloomfall.Sim.Tests`,
`tests/Bloomfall.Game.Tests`, `src/Bloomfall.Game/Scenes/Boot.cs`,
`src/Bloomfall.Sim/Core/Sim.cs` + `RunState.cs`, `.github/workflows/ci.yml`,
`BLOOMFALL.sln`, `.gitignore`, `.opencode/` docs), and knowledge entries
`2026-12-m0-003-godot-grid-view.md`, `2026-12-backlog-001.md`.

Baseline verified at plan time: `dotnet build BLOOMFALL.sln` green (0 errors);
`data/` = 8 top-level JSON + 3 subdirs (`dreams/`, `maps/`, `waves/`, each with
`heartwood.json`) = **11 JSON files** (evaluator note 2 — the touchpoints table's
"10 JSON + 2 subdirs" is wrong; AC 3's wording is correct). `RunState.Phase`
defaults to **Scouting** (`RunState.cs:12`) and `Sim.Step` is not phase-gated, so
ticks advance from boot regardless of phase (evaluator note 3 — no Combat/wave
assumptions pinned anywhere).

## Criterion → test map

| AC | Criterion | Test / check |
|----|-----------|--------------|
| 1 | Game.Tests runs in CI | CI inspection on the PR (`build-test` job runs `dotnet test tests/Bloomfall.Game.Tests --configuration Release --no-build`; deliberate broken assertion turns it red — probe recorded in review.md). No new xunit; existing 14 tests unchanged. |
| 2 | Tool test suite runs in CI | `dotnet test tests/Bloomfall.Tool.Tests` (local, every cycle) + CI inspection (new step in `build-test`). |
| 3 | `res/data` committed | `git ls-files src/Bloomfall.Game/res/data` lists 11 JSON files (manual check on branch; recorded in review.md). |
| 4 | `data-sync` drift job | CI inspection on the PR + deliberate-red probe (un-synced `data/` edit turns the job red; review.md). |
| 5 | `godot-boot` job passes | CI inspection: job green on the story PR against current main. |
| 6 | Tick log in `Boot.cs` | No xunit (Node2D crashes headless xunit — knowledge m0-003 #2). Verified by local headless smoke run (`grep "Bloomfall sim tick"`) + godot-boot job log. |
| 7 | `tools/StoryBoard` exists | `ProjectShapeTests` (xunit): csproj is net8.0/Exe/zero `PackageReference`s (XML comments stripped first — knowledge backlog-001); `dotnet build BLOOMFALL.sln` includes it; `dotnet run --project tools/StoryBoard -- report` runs. |
| 8 | `storyboard set` | `StorySetTests` + `CliTests` (xunit): state replace, branch/pr add, key/state validation, error paths, INDEX regen in same call. |
| 9 | `storyboard report` | `ReportTests` (xunit): states summary, pipeline position/resume, drift, unsatisfied deps, stale-knowledge count. |
| 10 | StoryBoard tests | The suite itself: `FrontmatterParserTests`, `StorySetTests`, `IndexGeneratorTests`, `ReportTests`, `ProjectShapeTests`, `CliTests` in `tests/Bloomfall.Tool.Tests`. |
| 11 | INDEX.md is generated + seeding | `IndexGeneratorTests` (idempotency, order, header, titles, placeholders) + manual row-by-row diff on the branch + `storyboard report` shows zero drift. Seeding covers **six** stories (evaluator note 1 — its "seven" is an arithmetic slip; its own enumeration lists six, confirmed against the live INDEX). |
| 12 | Docs rewrite | Manual diff review of the doc files (recorded in review.md). |

## TDD cycles

Cycles 1–5 grow the new `tests/Bloomfall.Tool.Tests` suite test-first; cycles 6–10
are CI/asset/doc work whose "test" is an explicit mechanical probe or inspection
(not xunit, per the AC map). The existing suites (`Sim.Tests`, `Game.Tests`) are
untouched until cycle 7's Boot.cs change (which adds no test and breaks none), so
the suite stays green between every cycle.

### Cycle 1: Project scaffolding + frontmatter parser + project-shape guard

- **Failing test:** `tests/Bloomfall.Tool.Tests/FrontmatterParserTests.cs` +
  `ProjectShapeTests.cs`.
  - `ProjectShapeTests.StoryBoard_Csproj_MirrorsSyncData`: reads
    `tools/StoryBoard/StoryBoard.csproj` (path resolved relative to the test's repo
    root), asserts `TargetFramework=net8.0`, `OutputType=Exe`, `Nullable`/
    `ImplicitUsings` enabled, and **zero `<PackageReference` elements — strip XML
    comments before scanning** (knowledge backlog-001: the Sim guard failed on its
    own XML comment; same trap applies here). Also asserts
    `tests/Bloomfall.Tool.Tests/Bloomfall.Tool.Tests.csproj` references
    `tools/StoryBoard` and mirrors Sim.Tests pins (Test.Sdk 17.11.1, xunit 2.9.2,
    runner 2.8.2).
  - `FrontmatterParserTests`: parse a `---`-fenced `key: value` block — all current
    keys (`story-key`, `state`, `lane`, `depends-on`, plus optional `branch`, `pr`);
    inline `[a, b]` and empty `[]` lists; missing optional keys → absent, not error;
    absent frontmatter → empty parse; malformed line (no colon) → flagged/skipped;
    round-trip fidelity (parse → serialize → parse is identical).
- **Minimal implementation:**
  - `tools/StoryBoard/StoryBoard.csproj` — byte-for-byte mirror of
    `tools/SyncData/SyncData.csproj` (net8.0, `OutputType Exe`, `Nullable`/
    `ImplicitUsings`, zero `PackageReference`s).
  - `tools/StoryBoard/Frontmatter.cs` — pure class: `Frontmatter.Parse(string text)`
    (split on leading `---` fences; `key: value` split on first `:`; value trimmed;
    `[...]` parsed as list; `[]` → empty list), `Frontmatter.Serialize()` preserving
    key order. No console host, no Godot (knowledge m0-003 #2: pure text logic).
  - `tools/StoryBoard/Program.cs` — minimal `Main` returning 0 (fleshed out in
    Cycle 5).
  - `tests/Bloomfall.Tool.Tests/Bloomfall.Tool.Tests.csproj` — net8.0, mirrors
    Sim.Tests package pins, `ProjectReference Include="../../tools/StoryBoard/StoryBoard.csproj"`.
  - `BLOOMFALL.sln` — add both projects: `Project(...)` entries with two new GUIDs
    (`uuidgen`), full config blocks (Debug/Release × Any CPU/x64/x86, ActiveCfg +
    Build.0 = 12 lines each, mirroring the existing entries), `NestedProjects`:
    StoryBoard → tools folder `{781ABC59-438F-4AEA-B028-32635D96FB16}`,
    Bloomfall.Tool.Tests → tests folder `{97DC4F96-37B2-46FF-AACA-72D412AF638D}`.
- **Data changes:** none.
- **Verify:** `dotnet build BLOOMFALL.sln` (must now include StoryBoard +
  Bloomfall.Tool.Tests) → `dotnet test tests/Bloomfall.Tool.Tests` red (tests
  reference not-yet-implemented classes → compile fail) → implement → green.
  Regression: `dotnet test tests/Bloomfall.Sim.Tests` and
  `dotnet test tests/Bloomfall.Game.Tests` still green.

### Cycle 2: BoardStore + INDEX generator

- **Failing test:** `tests/Bloomfall.Tool.Tests/IndexGeneratorTests.cs` — over
  temp-dir fixture boards (write `PROGRESS/stories/<key>/story.md` files):
  - lexicographic story-key sort order (reproduces current INDEX ordering:
    BACKLOG-* before M0-*);
  - header block contains exactly `Generated by tools/StoryBoard — do not edit`;
  - table columns `Story key | Title | State | Depends on | Branch | PR`;
  - title derived from the story's `# User Story: <title>` H1 (text after
    `User Story:`), slug fallback (`story-key` slug words) when H1 absent;
  - `depends-on` rendered as short keys (`milestone-NNN`, first two segments,
    frontmatter order preserved) matching the current INDEX convention
    (`M1-003, M0-003`), `—` when empty; `—` placeholders for empty branch/pr/depends;
  - **idempotency:** `regen(regen(x)) == regen(x)` byte-identical, and regenerating
    an already-generated INDEX yields identical output (no timestamps anywhere);
  - all 30 real stories parse (smoke: `BoardStore.Load` on the live repo root
    returns 30 records, every key passes the `^(M[0-7]|BACKLOG)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$`
    regex).
- **Minimal implementation:**
  - `tools/StoryBoard/BoardStore.cs` — `Load(repoRoot)`: enumerate
    `PROGRESS/stories/*/story.md`, parse frontmatter + H1 title + slug fallback;
    `StoryRecord` (key, title, state, lane, dependsOn, branch, pr, dir).
  - `tools/StoryBoard/IndexGenerator.cs` — `Generate(IReadOnlyList<StoryRecord>) -> string`
    (pure; deterministic; sorted; no timestamps).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Tool.Tests --filter IndexGeneratorTests`
  red → green; full suite green.

### Cycle 3: `storyboard set` command

- **Failing test:** `tests/Bloomfall.Tool.Tests/StorySetTests.cs` — temp-dir fixture
  repos:
  - state replacement (`todo` → `in progress`) preserves every other frontmatter
    line and all story body text byte-for-byte;
  - `--branch <b>` / `--pr <url>` add the `branch:`/`pr:` keys when absent, update
    when present;
  - state vocabulary validation: only `todo | new | in progress | code review |
    in test | done | blocked` accepted; anything else → non-zero exit, **no writes**;
  - story-key regex validation; unknown story-key (no `story.md`) → error, no writes;
    malformed story.md (no frontmatter) → error, no writes;
  - `PROGRESS/INDEX.md` is regenerated in the same invocation (single writer: the
    fixture's INDEX reflects the new state immediately after one call).
- **Minimal implementation:** `tools/StoryBoard/SetCommand.cs` — pure
  `Set(repoRoot, key, state, branch?, pr?) -> int` (exit code): validate first,
  compute the full new story.md content in memory, write story.md then regenerate +
  write INDEX.md; any validation failure exits before any write.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Tool.Tests --filter StorySetTests` red →
  green; full suite green.

### Cycle 4: `storyboard report` command

- **Failing test:** `tests/Bloomfall.Tool.Tests/ReportTests.cs` — temp-dir fixtures:
  - summary line `STATUS — <n> stories (<done> done, <blocked> blocked, <in flight>
    in flight)` (counts the sdlc-status skill and verdict contract consume);
  - pipeline position = last existing artifact in order `story.md → story-plan.md →
    story-evaluation.md → impl-plan.md → impl-plan-evaluation.md → impl-report.md →
    review.md`; `ESCALATION.md` present ⇒ blocked;
  - concrete resume action for every non-done story (e.g. "state 'in progress', last
    artifact impl-plan-evaluation.md (APPROVED) → dispatch step 5");
  - INDEX-vs-frontmatter drift detection (story missing from INDEX; state mismatch);
  - unsatisfied `depends-on` (dependency not `state: done`);
  - stale-knowledge count — **pinned formula (risk 4):** a knowledge entry block
    (each `## ` section in `PROGRESS/knowledge/*.md`, README.md excluded) lacking
    `verified-on:` is stale; the "within 10 stories" proxy is deferred (stories carry
    no dates). Current board: all four story knowledge entries carry
    `verified-on: 2026-12-20` → count **0** (evaluator note 6 — align wording with
    `PROGRESS/knowledge/README.md`);
  - read-only: fixture tree unchanged after report; exit 0.
- **Minimal implementation:** `tools/StoryBoard/ReportCommand.cs` — pure
  `Report(repoRoot) -> string` reusing `BoardStore` + `IndexGenerator` (drift =
  compare parsed INDEX rows vs frontmatter). Output carries the counts the
  sdlc-status skill prints (risk 8 / evaluator note 8).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Tool.Tests --filter ReportTests` red →
  green; full suite green.

### Cycle 5: CLI host (`set` / `report` / `regen`)

- **Failing test:** `tests/Bloomfall.Tool.Tests/CliTests.cs` — `StoryBoardCli.Run(args,
  repoRoot)` over a temp fixture repo (fixture root contains a `BLOOMFALL.sln` marker):
  - `Run(["set", "M9-001-test-story", "in progress", "--branch", "sdlc/M9-001-test-story"], root)`
    → exit 0, frontmatter updated, INDEX regenerated with the row;
  - invalid state → exit non-zero, no writes; unknown command / missing args → usage
    on stderr, exit 2;
  - `Run(["report"], root)` → exit 0, output contains the STATUS summary line;
  - `Run(["regen"], root)` → regenerates INDEX.md from frontmatter only (the
    one-shot migration path AC 11 needs; no state change).
- **Minimal implementation:** `tools/StoryBoard/StoryBoardCli.cs` — `Run(string[]
  args, string repoRoot) -> int` parsing `set`/`report`/`regen`, delegating to Cycles
  3–4 cores; `tools/StoryBoard/Program.cs` — thin host: `FindRepoRoot` walking up to
  `BLOOMFALL.sln` (mirror `tools/SyncData/Program.cs`), `return
  StoryBoardCli.Run(args, root)`.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Tool.Tests --filter CliTests` red → green;
  full suite green; manual: `dotnet run --project tools/StoryBoard -- report` runs on
  the live board.

### Cycle 6: `.gitignore`, commit `res/data`, CI workflow (AC 1, 2, 3, 4, 5)

No xunit; verified by git inspection + CI run (probes recorded in review.md).

- **Probe (red state):** on the branch, `git check-ignore src/Bloomfall.Game/res/data/maps/heartwood.json`
  succeeds today (ignored) — the thing we're removing; CI has no Game.Tests/Tool.Tests/
  data-sync/godot-boot jobs (`.github/workflows/ci.yml` is 27 lines, build-test only).
- **Minimal implementation:**
  1. `.gitignore`: delete the `src/Bloomfall.Game/res/` line and its comment; run
     `dotnet run --project tools/SyncData`; `git add src/Bloomfall.Game/res/data`.
     Check: `git ls-files src/Bloomfall.Game/res/data` lists **11** JSON files
     (incl. `maps/`, `waves/`, `dreams/` — evaluator note 2).
  2. `.github/workflows/ci.yml`:
     - `build-test` gains, after the sim-tests step:
       `dotnet test tests/Bloomfall.Game.Tests --configuration Release --no-build`
       and `dotnet test tests/Bloomfall.Tool.Tests --configuration Release --no-build`.
     - New job `data-sync` (ubuntu-latest): checkout → setup-dotnet `10.0.x` →
       `dotnet run --project tools/SyncData` → fail if
       `git status --porcelain -- src/Bloomfall.Game/res/data` is non-empty
       (porcelain, not the draft's `git diff --exit-code` — evaluator note 4: porcelain
       catches untracked additions too; divergence already recorded in story-plan risk 5).
     - New job `godot-boot` (ubuntu-latest): setup-dotnet `10.0.x` → download
       `https://github.com/godotengine/godot/releases/download/4.8-stable/Godot_v4.8-stable_mono_linux_x86_64.zip`
       (underscores confirmed; pin sha256
       `f470bda737ca82c46049b8a94886f56242652b3d65e3dae40606a34a53d60324` and verify
       with `sha256sum -c`) → extract to `/opt/godot` → `dotnet run --project tools/SyncData`
       → `dotnet build src/Bloomfall.Game --configuration Release` → from
       `src/Bloomfall.Game` run the binary `--headless --quit-after 120 .`, teeing the
       log (`set -o pipefail` so the Godot exit code propagates). Locate the binary
       robustly: `find /opt/godot -name 'Godot_v4.8-stable_mono_linux.x86_64' -type f`
       + `chmod +x` (exact in-zip path is not pre-verifiable on macOS — risk 1).
       Fail conditions: exit ≠ 0, `SCRIPT ERROR` in the log, or the AC 6 tick line
       `Bloomfall sim tick` absent.
- **Data changes:** none (`data/` untouched; `res/data` is derived output).
- **Verify:** local — `dotnet build BLOOMFALL.sln` + all three suites green;
  `git ls-files src/Bloomfall.Game/res/data | wc -l` = 11;
  `dotnet run --project tools/SyncData && git status --porcelain -- src/Bloomfall.Game/res/data`
  prints nothing. CI (on the PR): `build-test` green with 14 Game.Tests + Tool.Tests;
  `data-sync` green; `godot-boot` green. Deliberate-red probes on the branch (each
  reverted before merge, recorded in review.md): break one Game.Tests assertion →
  `build-test` red; edit a `data/` file without SyncData → `data-sync` red.

### Cycle 7: Boot.cs tick log (AC 6)

- **Probe (red state):** local headless smoke before the change shows only the
  `Bloomfall boot — ...` line, no tick line:
  `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless --quit-after 120 . 2>&1 | tee /tmp/godot-boot.log; grep "Bloomfall sim tick" /tmp/godot-boot.log` → no match.
- **Minimal implementation:** `src/Bloomfall.Game/Scenes/Boot.cs` — add a
  `private long _lastLoggedTick` field; in `_Process`, after `_run.Sim.Advance(...)`,
  when `Sim.Tick` crosses a multiple of 60, emit one line
  `GD.Print($"Bloomfall sim tick — tick={_run.Sim.Tick}")`. Reads the existing public
  `Sim.Tick` (long) only — no sim-state change, no new Sim API, no RNG (knowledge
  m0-003 #1: use only existing GodotSharp/Sim API).
  **Phase note (evaluator note 3):** `RunState.Phase` defaults to Scouting and
  `Sim.Step` is not phase-gated, so ticks flow from boot regardless of phase; do not
  pin wave/march behavior in the log expectation. Revisit the "sim progressed"
  criterion when M3-001's phase machine lands (story-plan risk 2 trigger).
- **Data changes:** none.
- **Verify:** no xunit (Node2D crashes headless xunit — knowledge m0-003 #2).
  Local smoke run → tick line present; `dotnet test tests/Bloomfall.Game.Tests` still
  green (14 tests untouched); CI `godot-boot` job is the proof on the PR.

### Cycle 8: Live board: seed six stories' frontmatter, regenerate INDEX (AC 11)

- **Probe (red state):** `dotnet run --project tools/StoryBoard -- report` on the live
  board reports drift (INDEX Branch/PR values have no frontmatter counterpart) and the
  INDEX still carries the hand-written header.
- **Prerequisite (risk 6 / evaluator note 7):** the orchestrator must commit the
  phase-0 hygiene changes (`PROGRESS/INDEX.md`, the knowledge correction, the story
  dir) to main **before** the implementer branches, or rebase first.
- **Minimal implementation:**
  1. Seed `branch:`/`pr:` frontmatter keys **verbatim from INDEX** for the **six**
     stories carrying non-`—` values (evaluator note 1 — its headline "seven" is an
     arithmetic slip; its own enumeration lists six keys, and the live INDEX confirms
     exactly six rows — lines 8–13 — with non-`—` Branch/PR values. The substantive
     point stands: the story plan's touchpoint table omits BACKLOG-003's own dir, so
     its Branch must be seeded too):
     - `BACKLOG-001-sdlc-p0-hardening`: `branch: sdlc/BACKLOG-001-sdlc-p0-hardening`,
       `pr: landed via main, branch empty (closed 2026-12-20)`
     - `BACKLOG-002-sdlc-p1-agents-fastlane`: `pr: landed via main, branch never
       created (closed 2026-12-20)` (no branch)
     - `BACKLOG-003-sdlc-ci-storyboard-hardening`: `branch:
       sdlc/BACKLOG-003-sdlc-ci-storyboard-hardening`
     - `M0-001-data-driven-map-load`, `M0-002-flow-field-enemy-march`,
       `M0-003-godot-grid-view`: `branch: sdlc/<key>` + merged PR URLs
       (`https://github.com/Dmytro-Kupchenko1/towers/pull/1|2|3 (merged)`) verbatim.
  2. Run `dotnet run --project tools/StoryBoard -- regen` (Cycle 5) → regenerate
     `PROGRESS/INDEX.md` with the "Generated by tools/StoryBoard — do not edit" header.
     (State transitions themselves stay with the orchestrator via `storyboard set`;
     this cycle is the one-time migration, not a state change.)
- **Known expected diffs in the row-by-row review** (title column takes H1 wording;
  verified at plan time — 7 rows differ in title text only): BACKLOG-001,
  BACKLOG-002, M1-001, M3-003, M3-005, M4-002, M6-001. All other columns (state,
  depends-on short keys, branch, PR) must match the pre-change INDEX row-for-row;
  30 rows, lexicographic order preserved.
- **Data changes:** none (`data/` untouched).
- **Verify:** `dotnet run --project tools/StoryBoard -- report` → zero INDEX drift,
  zero unsatisfied deps; `git diff PROGRESS/INDEX.md` reviewed row-by-row (manual,
  review.md); all three suites still green.

### Cycle 9: Docs rewrite (AC 12)

No xunit; manual diff review (review.md).

- **Minimal implementation** (8 files):
  1. `.opencode/skills/sdlc-status/SKILL.md` — rewrite: run
     `dotnet run --project tools/StoryBoard -- report` and format its output; keep
     read-only behavior and the verdict line exactly
     `VERDICT: DONE — <n> stories (<done> done, <blocked> blocked)` (risk 8 — the
     orchestrator's artifact-verification logic depends on it; `report` output carries
     the counts).
  2. `.opencode/SDLC.md` — progress-tracking section: state transitions run **only**
     via `storyboard set`, **only** by the orchestrator; `PROGRESS/INDEX.md` is
     generated (do-not-edit header), not hand-mirrored.
  3. `.opencode/agents/sdlc-orchestrator.md` — step 2 (state tracking) uses
     `storyboard set`; step 1c "add a row to INDEX.md" becomes "INDEX is generated —
     `storyboard set` adds/updates the row" (abort-recovery already references
     `storyboard report`).
  4. `.opencode/agents/sdlc-planner.md`, `sdlc-implementer.md`,
     `sdlc-reviewer.md` — explicitly forbid editing frontmatter `state` and
     hand-editing `PROGRESS/INDEX.md` (path permissions can't express this — WP-3);
     default verification commands gain `dotnet test tests/Bloomfall.Tool.Tests`
     (currently only `dotnet test tests/Bloomfall.Sim.Tests` — implementer.md:17,
     reviewer.md:15).
  5. `.opencode/skills/sdlc-implement/SKILL.md` + `.opencode/skills/sdlc-review/SKILL.md`
     — same verification-command addition (their generic Sim.Tests line would
     otherwise never run the new suite — story-plan test-strategy caveat).
  6. `.opencode/templates/story.md` — add commented optional `branch:`/`pr:` keys.
- **Data changes:** none.
- **Verify:** `git diff` of the 8 doc files reviewed manually (review.md); suites
  unaffected (green).

### Cycle 10: Final sweep + knowledge entry

- **Full verification (all commands pinned for this story):**

  ```bash
  dotnet build BLOOMFALL.sln
  dotnet test tests/Bloomfall.Sim.Tests
  dotnet test tests/Bloomfall.Game.Tests
  dotnet test tests/Bloomfall.Tool.Tests
  dotnet run --project tools/StoryBoard -- report          # live board: zero drift
  dotnet run --project tools/SyncData && git status --porcelain -- src/Bloomfall.Game/res/data
  cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless --quit-after 120 . 2>&1 | tee /tmp/godot-boot.log
  grep "Bloomfall sim tick" /tmp/godot-boot.log            # local smoke; CI godot-boot is the proof
  ```

- CI-only things (godot-boot job, data-sync job, Game.Tests/Tool.Tests in CI, the two
  deliberate-red probes) are verified by CI run on the PR + inspection, recorded in
  review.md — they are not local xunit criteria.
- **Knowledge entry** appended at story end per pipeline convention (step 6/orchestrator):
  StoryBoard usage, INDEX-as-generated rule, Godot CI download pin.
- **Verify:** all commands above green; `impl-report.md` carries the red/green evidence.

## Branch

`sdlc/BACKLOG-003-sdlc-ci-storyboard-hardening`, branched from `main` **after** the
orchestrator commits the phase-0 hygiene follow-up (INDEX.md modification, knowledge
correction, story dir — currently uncommitted on main; risk 6 / evaluator note 7).
INDEX already records this branch for the story; Cycle 8 seeds it into frontmatter.

## Out of scope for this task

- `Bloomfall.Sim` rule code, GDD numbers, `data/` schemas (plan non-goal).
- WP-1 **pipeline side**: Godot smoke gates in `sdlc-implement`/`sdlc-review`, the
  `.tscn` binding test, stale-assembly checklist → BACKLOG-004.
- WP-2 provenance headers → BACKLOG-004. WP-5 knowledge-format backfill already
  landed (all entries carry `verified-on`; this story only consumes it in `report`);
  the "within 10 stories" stale formula is deferred (pinned default: missing
  `verified-on` = stale). WP-6 lane criteria → BACKLOG-005. WP-9 worktrees → later.
- Godot editor automation beyond headless; GUI screenshot gate → BACKLOG-004.
- `tools/BalanceExport` work.

## Risks / fallbacks

1. **Godot headless C# boot in CI (main risk).** The Linux mono binary must import
   the project and run the C# assembly; `dotnet build src/Bloomfall.Game` beforehand
   mirrors the known-good local flow (knowledge m0-003: build → headless run works;
   stale assemblies are the #1 false verdict). Whether Godot's CLI run rebuilds the
   assembly itself (SDK on PATH via setup-dotnet) or consumes the `dotnet build`
   output can't be fully pre-verified on macOS — the PR's CI run is the proof (AC 5).
   Fallback if flaky: `--import` pass first, or `godot --headless --editor --quit`
   pre-pass. Binary located via `find` (exact in-zip path unverified), sha256 pinned.
2. **Tick log vs phase:** default phase is Scouting (`RunState.cs:12`) and `Sim.Step`
   is not phase-gated — ticks advance from boot regardless of phase (evaluator note
   3; the story plan's "boots into Combat" rationale is stale, conclusion sound).
   Revisit the "sim progressed" criterion when M3-001's phase machine lands.
3. **INDEX migration fidelity:** seeding copies INDEX Branch/PR values verbatim into
   frontmatter for all **six** stories (evaluator note 1 — "seven" is its own
   arithmetic slip; the enumeration and the live INDEX agree on six); title column
   takes H1 wording with 7 known text diffs enumerated in Cycle 8; reviewer diffs
   row-by-row.
4. **Stale-knowledge formula pinned:** entries lacking `verified-on` are stale;
   current count 0 (all four story entries verified 2026-12-20). Align wording with
   `PROGRESS/knowledge/README.md` (evaluator note 6).
5. **`git status --porcelain` supersedes the draft's `git diff --exit-code`**
   (evaluator note 4): strictly stronger (catches untracked additions); divergence
   documented in story-plan risk 5.
6. **Uncommitted main state (risk 6):** orchestrator commits phase-0 hygiene before
   the implementer branches, or rebases.
7. **Single-writer concurrency:** `storyboard set` assumes the serial orchestrator;
   WP-9 worktrees will need regenerate-on-merge — don't design for parallel writes.
8. **sdlc-status verdict contract:** the `VERDICT: DONE — <n> stories (<done> done,
   <blocked> blocked)` line must survive the AC 12 rewrite; `report` output carries
   the counts (evaluator note 8).
9. **CI auth:** `data-sync` needs only checkout-provided git; godot-boot downloads a
   public release asset unauthenticated — fine at this volume.
10. **csproj-scanning guards:** any test scanning `StoryBoard.csproj` (e.g.
    `ProjectShapeTests`) must strip XML comments before asserting (knowledge
    backlog-001 — the Sim arch guard failed on its own comment).