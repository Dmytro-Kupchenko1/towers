---
story-key: BACKLOG-004-sdlc-smoke-gates-provenance
step: 6
subject: PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/impl-plan.md + PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/impl-report.md
subject-revision: f983111 + dcc774c4 + 00b1c71a
produced-at: 2026-12-21 09:21
---

# Review: BACKLOG-004-sdlc-smoke-gates-provenance

## Verdict: APPROVED

## Findings

No BLOCKER / MAJOR findings. Two NITs, neither affecting the shipped behavior:

1. **NIT — impl-report.md:76,136 cites convention-block sha256 prefix `49217645`,**
   which I could not reproduce under any natural extraction window. The substantive
   claim IS verified: the Subject-convention + Supply-rule block is byte-identical
   across all six skills (sha256 `91dce2bf`, indent-stripped) and identical in
   `.opencode/agents/sdlc-orchestrator.md` modulo list indentation (also `91dce2bf`).
   The cited hash prefix is simply wrong/irrelevant; the AC 5 byte-identity requirement
   (story-plan risk 3) holds.
2. **NIT — `timeout 15` in the AC 1 command block** depends on coreutils, absent on this
   macOS box (impl-report deviation #1). The equivalent wall-clock kill used at step 5
   (`godot & ; (sleep 15; kill $!) ; wait` → exit 143 = SIGTERM) has identical
   timeout-kill semantics; the canonical recipe stays correct for the Linux CI runners.
   Sound deviation, honestly recorded.

Review focus results (all pass):

- **SceneBindingTests.cs (AC 4):** pure text parsing — no Godot types instantiated,
  mirrors `ViewSyncTests.RepoRoot()` walk; 5 facts cover AC 4 items 1–5 including the
  explicit Node-base allowlist (eval note 1) and the `Boot.tscn → Scenes/Boot.cs` golden
  pin. The da28b41-class full-strip case (zero Script ext_resources) is caught by
  `EveryScene_DeclaresAtLeastOneScriptExtResource`. Red probe recorded in impl-report
  (2 failed / 3 passed at strip time), restore via `git restore`, and
  `git diff -- src/Bloomfall.Game/Scenes/Boot.tscn` is **empty** vs origin/main —
  Boot.tscn untouched in the PR diff (hygiene requirement met; `.tscn` diff eyeball:
  zero tscn changes).
- **Smoke gate (AC 1)** in `sdlc-implement` + `sdlc-review`: trigger condition
  (`src/Bloomfall.Game/**` or view-consumed `data/`), wall-clock pattern (explicit
  NOT-frame-count `--quit-after` rationale), the proven command block
  (`SyncData → dotnet build src/Bloomfall.Game → timeout 15 … || [ $? -eq 124 ]`),
  and all three mechanical pass criteria (exit 0/124; canary sweep incl. the
  `Cannot instantiate C# script` binding-stripping canary; `Bloomfall sim tick` grep)
  are present in both skills. Gate is correctly **dormant on this diff** (no
  `src/Bloomfall.Game/**` or `data/` changes — verified against the diff file list);
  the approved mitigation (single manual run) was executed: evidence log
  `/tmp/godot-smoke-backlog004.log` present — 14 `Bloomfall sim tick` lines, 0 canary
  matches, exit 143 (wall-clock kill).
- **AC 2 GUI frame capture:** rule documented in `sdlc-review` (ffmpeg avfoundation /
  screenshot under `PROGRESS/shared/<story-key>/`, best-effort with headless gate as
  the hard requirement). Not exercised here: this story has no "see X" AC and the diff
  is docs/tests-only — recorded as the reason; first real exercise is the next
  view-touching story (per plan).
- **AC 3 stale-assembly checklist:** named standing item present in `AGENTS.md`
  (Commands section) and echoed verbatim-worded in both `sdlc-implement` and
  `sdlc-review` GUI sections.
- **AC 5 convention block:** byte-identical across all six skills (verified by hash,
  see NIT 1); timestamp keys split exactly per the table (`evaluated-at` in exactly
  sdlc-evaluate-story + sdlc-evaluate-plan; `produced-at` in exactly the four producing
  skills — grep-verified); `subject-revision` count 5 in each skill. Subject table is
  coherent: every artifact's header matches its step's row (hash chain verified below).
- **AC 6 orchestrator doc:** dispatch-time computation bullet (`git rev-parse --short
  HEAD` + `shasum -a 256 … | cut -c1-8`, values **recorded**), header verification for
  all six step artifacts (gate + producing alike), and the step-6 HEAD-drift rule
  ("compare against recorded values — never recompute; at step 6 the reviewer has
  committed, so HEAD has moved") all present. Grep counts match impl-report:
  `subject-revision` ×5, `recorded` ×3, `shasum` ×2.
- **Tool.Tests floor-30 fix:** count-agnostic, not a silent weaken — `Assert.Equal(30)`
  → `Assert.True(records.Count >= 30, …)` with actual count in the message; key regex
  and non-empty-state assertions kept; doc-comment updated; rationale comment explains
  the floor provenance (BACKLOG-003 merge). Rename has no other references.
- **AC 7 dogfood:** grep pair re-executed at review (verbatim results in Verification
  below); header hash chain verified for every artifact.

## Verification

Re-run independently at review time (2026-12-21, working tree = post-step-5 state):

- `dotnet build BLOOMFALL.sln` → **0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` → **58 passed, 0 failed** (matches plan).
- `dotnet test tests/Bloomfall.Game.Tests` → **19 passed, 0 failed**
  (14 baseline + 5 SceneBindingTests — matches plan's 14+5 target).
- `dotnet test tests/Bloomfall.Tool.Tests` → **56 passed, 0 failed**
  (55 baseline + repaired pin — matches plan).

Mechanical probes re-run at review:

- AC 7 positive: `grep -n "^subject-revision: f983111 + f8019e1b" …/story-evaluation.md`
  → matches line 5 → **PASS**.
- AC 7 negative: temp copy with `subject-revision: 0000000 + deadbeef` → same grep
  **fails (exit 1)** → stale header rejected, as designed.
- Header hash chain (all verified against current files):
  `story.md` = `996a5efd` (story-plan header ✓); `story-plan.md` = `f8019e1b`
  (story-evaluation header ✓); `story-evaluation.md` = `8aafab2c` (impl-plan header ✓);
  `impl-plan.md` = `dcc774c4` (impl-plan-evaluation + impl-report headers ✓);
  `impl-report.md` = `00b1c71a` (this review's dispatch header ✓).
- Convention block identity: sha256 `91dce2bf` identical across all six skills and the
  orchestrator doc (indent-stripped).
- `git diff origin/main -- '*.tscn'` → empty; Boot.tscn byte-identical to origin/main.
- Smoke-gate dormancy: diff file list contains no `src/Bloomfall.Game/**` and no
  `data/` paths → trigger correctly false; manual-run evidence re-checked
  (`/tmp/godot-smoke-backlog004.log`: 14 tick lines, 0 canary hits).
- CI check: `gh pr checks` run once after PR creation — see Commit/PR section note
  below (recorded post-PR; CI may still be running).

## Commit

- Branch: `sdlc/BACKLOG-004-sdlc-smoke-gates-provenance`
- Work commit SHA: `284b4ef` —
  `feat(sdlc): Godot smoke gate, .tscn binding guard, provenance headers (BACKLOG-004-sdlc-smoke-gates-provenance)`
  (15 files: 6 skills + orchestrator agent doc + AGENTS.md + SceneBindingTests.cs (new) +
  IndexGeneratorTests.cs (floor-30 fix) + 5 story artifacts).
- This review.md is committed as a follow-up docs commit on the same branch
  (`docs(sdlc): BACKLOG-004 review.md (step 6)`), so the PR carries both.
- Nothing else staged: no `.godot/`, no bin/obj, no editor caches; `data/` untouched
  (step-5 SyncData run produced no commit-worthy diff).

## PR

- **PR:** https://github.com/Dmytro-Kupchenko1/towers/pull/5 (opened via `sdlc-create-pr`
  from branch `sdlc/BACKLOG-004-sdlc-smoke-gates-provenance` → `main` on
  `git@github.com:Dmytro-Kupchenko1/towers.git`). No duplicate existed (`gh pr list` empty).
- CI check (`gh pr checks`) run once at creation (best-effort): `build-test`,
  `data-sync`, `godot-boot` all **pending** (queued) at record time; awaiting CI is
  the expected state for a fresh PR. Merging is a human action.

## Escalation

None — no BLOCKER/MAJOR findings; the two NITs are recorded above and need no fix
(NIT 1 is a wrong hash citation in a report, NIT 2 is an environment deviation with
identical semantics, both already honestly documented in impl-report.md).