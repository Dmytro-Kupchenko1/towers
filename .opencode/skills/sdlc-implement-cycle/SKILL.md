---
name: SDLC 5 - TDD Cycle Worker (RED / GREEN / ART / FINISH / SOLO)
description: Per-cycle worker contract for step 5. role=test writes the failing test and confirms RED (tests/** only); role=code writes the minimal implementation and confirms GREEN (src/ + data/ only, never tests); role=art does the cycle's asset/shader/theme/tool work (src/Bloomfall.Game view-side + tools/ only, never tests/Sim/data); role=finish runs full verification + Godot smoke gate + impl-report.md; role=solo runs every cycle alone (fast lane / ≤3 cycles). Loaded by sdlc-test-implementer / sdlc-code-implementer / sdlc-tech-artist / sdlc-implementer.
---

# Step 5: TDD Cycle Worker

You execute one dispatch of BLOOMFALL step 5. The dispatch prompt tells you
your role (`test`, `code`, `art`, `finish`, or `solo`), the story key, the
branch, the cycle number, and the **cycle pack**. Follow your role section
exactly.

## Cycle pack (what the dispatch carries)

- the `### Cycle N` section verbatim from `impl-plan.md`;
- the criterion→test map row(s) for the cycle's AC(s);
- `brief.md` excerpts: the AC text + the pinned decisions relevant to the
  cycle;
- cumulative worklog gotchas (fixture patterns, API signatures, exact
  `--filter` class names) — the orchestrator filters them for you;
- branch, cycle number, and the provenance values (HEAD sha + impl-plan hash,
  first 8 hex) — copy these verbatim into the finish report, never recompute.

**First action on re-dispatch:** read the tail of
`PROGRESS/stories/<story-key>/worklog.md` and continue from its last `next:`
line — don't redo completed work. Read `brief.md` before the full corpus;
consult GDD/ARCHITECTURE/`PROGRESS/knowledge/` only by grep or targeted read
when the pack doesn't answer the question.

## Role: test (RED half — `sdlc-test-implementer`)

1. Write the failing test **exactly** as the cycle pack specifies: file, test
   name(s), assertions, fixtures. Extend existing test classes when the plan
   says extend; create new files when it says new.
2. Run the cycle's verify command — `dotnet test tests/Bloomfall.Sim.Tests
   --filter <ExactClassName>` (exact class names only; substrings
   over-match). Build first (`dotnet build BLOOMFALL.sln`) when the test
   doesn't compile.
3. Confirm RED for the expected reason and record the kind: **assertion-red**
   (test runs, fails on the expectation) or **compile-red** (missing member /
   type / method). A test failing for an unexpected reason is BLOCKED, not RED.
4. Write **only** `tests/**`. Never touch `src/**` or `data/**` — data changes
   named in the cycle belong to the GREEN half.
5. Append a terse worklog entry (Resume protocol — crash/compaction insurance,
   one line each, no prose):
   `done: cycle N red (<kind>, <test file>)`, `next: cycle N green`.
6. Final line: `CYCLE: RED — <test file path>` or `CYCLE: BLOCKED — <reason>`.

## Role: code (GREEN half — `sdlc-code-implementer`)

1. Write the **minimal** implementation the cycle pack specifies so the
   dispatch's RED test passes: `src/**` and `data/**` only. **Never edit test
   files** — the test is fixed; if it can't pass as written (wrong assumption,
   churned fixture), reply `CYCLE: BLOCKED — <reason>` with the exact failure
   instead of changing it.
2. Run the cycle's test command → confirm GREEN. Then run the full suite(s)
   the cycle touches and confirm green — the suite is green after every cycle.
3. If the cycle changed `data/` JSON, run `dotnet run --project tools/SyncData`
   so `src/Bloomfall.Game/res/data` stays in sync.
4. Append a terse worklog entry:
   `done: cycle N green (<suite counts>)`, `next: cycle N+1` (or finish).
5. Final line: `CYCLE: GREEN — <suite summary>` or `CYCLE: BLOCKED — <reason>`.

## Role: art (asset/shader/theme half — `sdlc-tech-artist`)

Dispatched after the cycle's GREEN (the pack names asset/shader/theme/tool
work for this cycle), or standalone when the cycle is pure art. The RED test —
if one exists — is fixed; make the cycle's visual work real around it.

1. Do the cycle pack's art work: slice/produce sheets via `tools/` (e.g.
   `tools/sprite_cut/cut.py` — extend the tool, never hand-edit sheets;
   idempotent on unchanged input), pin `.import` files per `VISUAL_UX_BIBLE.md`
   §7, author `.gdshader`/`.tres` materials and `Theme`/`StyleBoxTexture`
   resources, wire lighting/particles, keep `HudModel`/`ViewMath`-style pure
   cores zero-Godot-types.
2. Write `src/Bloomfall.Game/**` (res, View, Ui, Scenes) and `tools/**` only.
   **Never** `tests/**`, `src/Bloomfall.Sim/**`, or `data/**`.
3. Verify: `dotnet build BLOOMFALL.sln` + `dotnet test
   tests/Bloomfall.Game.Tests` green (you run tests, never edit them). If the
   diff touches `src/Bloomfall.Game/**`, also run the headless smoke gate
   (SyncData → `dotnet build src/Bloomfall.Game` → `timeout 15 ... --headless .`,
   exit 0/124, no `SCRIPT ERROR`, `Bloomfall sim tick` present) — the proven
   pattern in role `finish`.
4. Append a terse worklog entry:
   `done: cycle N art (<assets/shaders/tools touched>)`, `next: cycle N+1`
   (or finish).
5. Final line: `CYCLE: GREEN — <asset/suite summary>` or
   `CYCLE: BLOCKED — <reason>`.

## Role: finish (`sdlc-code-implementer`, final dispatch)

1. Full verification:
   - `dotnet build BLOOMFALL.sln`
   - `dotnet test tests/Bloomfall.Sim.Tests`
   - `dotnet test tests/Bloomfall.Game.Tests`
   - `dotnet test tests/Bloomfall.Tool.Tests`
2. **Godot smoke gate (AC 1)** — active iff the story's diff
   (`git diff --name-only <base>...HEAD`, plus uncommitted changes) touches
   `src/Bloomfall.Game/**` or `data/` shapes consumed by views. Use exactly
   the proven CI pattern — wall-clock cap, NOT frame-count `--quit-after`
   (which elapses in <1s headless, before tick 60):

   ```bash
   dotnet run --project tools/SyncData
   dotnet build src/Bloomfall.Game          # Debug: Godot loads the Debug assembly
   cd src/Bloomfall.Game && timeout 15 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . 2>&1 | tee /tmp/godot-smoke-5.log || [ $? -eq 124 ]
   ```

   Three mechanical pass criteria:

   1. Pipeline exit 0 or 124 (timeout kill of the still-running engine is expected).
   2. Log contains none of `SCRIPT ERROR`, `Invalid set index`, `null instance`,
      `Cannot instantiate C# script` (the last is the binding-stripping canary).
   3. Log contains `Bloomfall sim tick` — Boot.cs's tick log already exists
      (BACKLOG-003); grep only, no code change.

   Stale-assembly note (AC 3): SyncData → `dotnet build` → editor reload →
   run; a stale in-memory assembly is the #1 cause of false GUI verdicts. The
   GUI checklist belongs to step 6b — here it's headless only.

3. Write `impl-report.md` — provenance header first (the dispatch's values,
   copied verbatim), then:

   ```markdown
   # Implementation Report: <story-key>
   ## Branch
   ## Cycles executed          (per cycle: test, red confirmed? green confirmed? — from the worklog)
   ## Files changed            (list with one-line purpose each)
   ## Data changes             (data/ JSON touched, or none)
   ## Full verification        (build + test output summary + smoke gate result)
   ## Deviations from plan     (any, with reason)
   ## Open issues
   ```

4. Append a worklog entry: `done: full verification + impl-report.md`,
   `next: step 6a via orchestrator`.
5. Final line: `CYCLE: FINISH — PROGRESS/stories/<story-key>/impl-report.md`
   or `CYCLE: BLOCKED — <reason>`.

## Role: solo (`sdlc-implementer` — fast lane, or full lane with ≤3 cycles)

Run the whole step alone, in one context:

1. Create/switch to branch `sdlc/<story-key>` from the repo's default branch
   (skip if the dispatch says the branch already exists with your prior work —
   switch to it and continue per the worklog).
2. Execute the plan's TDD cycles **in order**. For each cycle: write the
   failing test exactly as planned; run it — confirm RED (record kind); write
   the minimal implementation; run it — confirm GREEN; refactor if needed,
   keep the suite green. Append a worklog entry per cycle:
   `done: cycle N green`, `next: cycle N+1` (or full verification).
3. Then run the finish role's steps 1–4 (full verification, smoke gate,
   `impl-report.md`, worklog).
4. Final line — the **step-5 verdict contract** (you are the step-5 agent in
   solo mode): `VERDICT: DONE — PROGRESS/stories/<story-key>/impl-report.md`
   or `VERDICT: BLOCKED — <reason>`.

## Shared rules (all roles)

- Never mark a cycle done without observing red then green.
- Test filters: exact class names only (`--filter EnemyBehaviorTests`, not
  substrings — `Rng` hits `CombatPath_DrawsNoRng`).
- Determinism: seeded named Rng streams (`Streams.Get("drops")` etc.), no
  transcendentals in rule code, `RunState` stays fully serializable.
- Boundaries: no Godot references in `Bloomfall.Sim`; keep testable view logic
  in pure cores (`ViewMath`/`ViewPool` pattern).
- Do not commit — step 7 owns commits/PR (unless the dispatch explicitly
  overrides).

## Final line (cycle verdict contract)

Your last reply line must be exactly one of:

- `CYCLE: RED — <test file path>` (role: test)
- `CYCLE: GREEN — <suite summary>` (role: code)
- `CYCLE: FINISH — PROGRESS/stories/<story-key>/impl-report.md` (role: finish)
- `CYCLE: BLOCKED — <reason>` (any role)
- `VERDICT: DONE — PROGRESS/stories/<story-key>/impl-report.md` /
  `VERDICT: BLOCKED — <reason>` (role: solo — the step-5 contract)

The dispatcher verifies your artifact exists before proceeding — write it first.