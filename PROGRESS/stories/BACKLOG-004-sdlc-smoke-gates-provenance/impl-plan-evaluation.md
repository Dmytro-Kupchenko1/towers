---
story-key: BACKLOG-004-sdlc-smoke-gates-provenance
step: 4
subject: PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/impl-plan.md
subject-revision: f983111 + dcc774c4
evaluated-at: 2026-12-21 08:38
---

# Implementation Plan Evaluation: BACKLOG-004-sdlc-smoke-gates-provenance

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 7 ACs map to ≥1 cycle in the criterion→test map: AC 1 →
   Cycles 4/5/8 (grep probes + manual dormant-gate run), AC 2 → Cycle 5 (rule documented;
   exercise deferred to the next view-touching story per eval note 5), AC 3 → Cycles 4/5/7,
   AC 4 → Cycle 2 (SceneBindingTests + red probe), AC 5 → Cycle 3, AC 6 → Cycle 6,
   AC 7 → Cycle 8 + header presence at every dispatch. The pre-existing Tool.Tests red
   (intake commit f983111 added story #31) is handled count-agnostically in Cycle 1 —
   verified sound: `BoardStore_LiveRepo_LoadsThirtyStoriesWithValidKeys` asserts
   `Assert.Equal(30, records.Count)` (IndexGeneratorTests.cs:131), `PROGRESS/stories/`
   holds exactly 31 story dirs, and `BoardStore.Load` loads every dir with a `story.md`
   (BoardStore.cs:32-36), so the pin is red at baseline and the floor form
   (`>= 30`, actual count in the message) keeps the smoke intent while being immune to
   future intakes. The rename touches no other references (grep: only the test file and
   this plan mention the name).

2. **TDD ordering — PASS.** Cycle 1 records the pre-existing red before the fix
   (red → green). Cycle 2 is the one real xunit cycle: test written first, green against
   the intact fixture, then a genuine red state via the `da28b41`-shape strip of both
   Boot.tscn binding lines (the story-plan/eval-note-3 procedure), restore → green, with
   `git restore` + empty-`git diff` hygiene so the PR shows Boot.tscn untouched. A pin
   test cannot be red against an intact fixture; the fixture-strip probe is the correct
   way to demonstrate red, matching the BACKLOG-003 precedent for mechanical probes.
   Doc cycles 3–7 state concrete failing grep probes first (all confirmed failing at
   baseline — verified below), then the minimal edit, then the passing probe; suites are
   docs-only and stay green between cycles.

3. **Realism — PASS.** Every referenced file exists or is clearly new:
   `tests/Bloomfall.Tool.Tests/IndexGeneratorTests.cs` (pin test at :128),
   `tests/Bloomfall.Game.Tests/ViewSyncTests.cs` (`RepoRoot()` walk at :19, the pattern
   Cycle 2 mirrors), `SceneBindingTests.cs` clearly new, `src/Bloomfall.Game/Scenes/Boot.tscn`
   carries the exact golden shape the plan pins (`[ext_resource type="Script"
   path="res://Scenes/Boot.cs" id="1_boot"]` + `script = ExtResource("1_boot")`), and it
   is the only `.tscn` in the project. `Boot.cs:83` emits `Bloomfall sim tick — tick=N`
   (AC 1's grep target exists). ci.yml verified: `godot-boot` job with the exact
   `timeout 15 … || [ $? -eq 124 ]` wall-clock pattern, `Game.Tests` and `Tool.Tests`
   already in `build-test`, `data-sync` job present — no new jobs needed. Command-set
   mismatch (risk 8) is real but handled adequately: the skill's "exactly build +
   Sim.Tests" default is meaningless for a story whose deliverables are Game.Tests/Tool.Tests
   changes; the plan's set (build + Sim + Game + Tool) is what `sdlc-implement` Process §3
   and `sdlc-review` Process §1 already prescribe (verified at sdlc-implement/SKILL.md:28-31
   and sdlc-review/SKILL.md:19-21), the dispatch pins it, and the BACKLOG-003 step-4 gate
   approved the same full set under this skill. Baseline test counts (Sim 58, Game 14,
   Tool 56) are consistent with the static `[Fact]`/`[Theory]` census (Game.Tests = 14
   facts exactly; Sim/Tool totals depend on theory case expansion, which only a run can
   confirm — the plan states these were run at planning time; nothing contradicts them).

4. **Boundaries — PASS.** No `Bloomfall.Sim` changes (docs + tests only); no game numbers
   introduced (nothing hardcoded — the test parses scene/text files); `data/` untouched
   (Cycle 8's SyncData run produces no commit-worthy diff since res/data is tracked and
   in sync per the CI data-sync job). `SceneBindingTests.cs` is pure text parsing — no Godot
   types instantiated — consistent with knowledge m0-003 note 2 (Node2D crashes headless
   xunit) and the existing Game.Tests pattern. No new sim system, so no `Run.cs` wiring
   applies. Agent docs inspected as the plan claims: `sdlc-implementer.md`/`sdlc-reviewer.md`
   list only a subset of suites (Sim/Tool) but defer to their skills' full-verification
   lists, which include Game.Tests — no contradiction, no change needed.

5. **Determinism — PASS (N/A).** Docs + parsing tests only; no RNG, no seeded-stream
   changes, `RunState` untouched and serializable. SceneBindingTests reads files
   deterministically (no timestamps, no ordering assumptions beyond glob).

6. **Size — PASS.** One coherent PR on `sdlc/BACKLOG-004-sdlc-smoke-gates-provenance`:
   six skill docs + orchestrator agent doc + AGENTS.md + one new test file + one pin fix,
   exactly SDLC-IMPROVEMENTS-PLAN phase 2 (WP-1 pipeline side + WP-2), with out-of-scope
   items (WP-3 board state, ci.yml, agent docs) explicitly deferred.

## Verification evidence (claims checked against the repo)

- Baseline red probes all confirmed failing: `subject-revision` appears in zero `.opencode`
  files; `timeout 15` in zero; `avfoundation` in zero; `Stale-assembly` in zero in
  AGENTS.md (AGENTS.md carries only the partial un-named version — plan's framing correct);
  orchestrator doc has no header rule (its dispatch template is Procedure §3, gate §4
  "trust artifacts, not replies" at line 103 — the exact extension points Cycle 6 targets,
  including the max-2-loops-then-escalate rule at lines 112-113).
- `IndexGeneratorTests.cs:131` pins `Assert.Equal(30, records.Count)`; 31 story dirs exist
  (incl. BACKLOG-004's own intake) → red at baseline, Cycle 1 premise confirmed. Class
  doc-comment "live 30-story parse smoke" (line 11) matches the plan's update target.
- `Boot.tscn` (6 lines) matches the plan's pinned golden shape exactly; sole scene file.
- ci.yml: `timeout 15 "$GODOT_BIN" --headless . … || [ $? -eq 124 ]` (line 105), Debug-build
  rationale + "Cannot instantiate C# script" canary comment (lines 89-94), `Bloomfall sim
  tick` grep (line 110), sha256-pinned Godot download, data-sync porcelain check — the
  skill's AC 1 command block and pass criteria copy this pattern faithfully.
- `Boot.cs:83`: `GD.Print($"Bloomfall sim tick — tick={tick}")` — AC 1 grep target exists.
- Knowledge `2026-12-m0-003-godot-grid-view.md`: note 2 (Node2D/headless-xunit crash),
  note 3 (`res://` → project root), `da28b41` binding-stripping, stale-assembly lesson —
  all as the plan cites. (Note 3's "res/ is gitignored" is superseded by the WP-4 decision
  landed in BACKLOG-003 — ci.yml's data-sync comment confirms res/data is committed; the
  plan correctly relies on ci.yml, not the stale knowledge line.)
- BACKLOG-003 dependency: `story.md` frontmatter `state: done`, PR #4 — satisfied.
- Game.Tests census: 4+1+1+2+4+2 = 14 `[Fact]`, no theories → the plan's "14 + 5 = 19"
  full-verification figure is right.
- AC 5 subject convention table in the plan matches story-plan AC 5 row-for-row; timestamp
  keys (evaluated-at steps 2/4, produced-at steps 1/3/5/6) are consistent, and this
  artifact's dispatch header (step 4, `evaluated-at`) follows the step-4 gate row.

## Notes for implementer (non-blocking)

1. **Cycle 2 green-first ordering is fine but record it honestly:** the test passes
   against the intact fixture before the strip probe; the red state is created by the
   probe, not by writing a failing test against current code. Capture the strip-phase
   failure output verbatim in `impl-report.md` so the red evidence is unambiguous.
2. **Keep the convention block byte-identical** across all six skills + orchestrator doc
   (story-plan risk 3 / eval note 2): the AC 7 grep pair only works if the
   `subject-revision` format is unambiguous. Cycle 3's greps (`evaluated-at` in exactly
   the two gate skills, `produced-at` in exactly the four producing skills) are the right
   mechanical check — run them.
3. **Step-6 HEAD drift rule is load-bearing:** when editing the orchestrator doc, keep
   the "compare against recorded dispatch-time values, never recompute" wording (eval
   note 6); Cycle 6's `grep -c "recorded"` probe covers it.
4. **Boot.tscn hygiene:** `git restore` + empty `git diff` before ending step 5 (risk 3) —
   the PR diff must show Boot.tscn untouched.
5. **Tool.Tests/Sim.Tests baseline counts** (56/58) come from the planning-time run, not
   from static census; if the implementer's run diverges, record the actual numbers in
   `impl-report.md` rather than forcing the plan's figures.