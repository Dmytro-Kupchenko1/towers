---
story-key: VIS-004-juice-pass
step: 7
subject: PROGRESS/stories/VIS-004-juice-pass/impl-plan.md + PROGRESS/stories/VIS-004-juice-pass/impl-report.md + PROGRESS/stories/VIS-004-juice-pass/test-report.md
subject-revision: 897733a + 0b8e35dd + ab842af0 + b841acde
produced-at: 2026-12-26 13:39
---

# Review: VIS-004-juice-pass

## Verdict: APPROVED

Full-lane story (6 TDD cycles, split mode, orchestrator-verified). QA step 6b
verdict PASS 11/11 with evidence. No BLOCKER/MAJOR findings.

## Findings

No BLOCKER or MAJOR findings. Notes:

- **MINOR (documented, accepted):** `ViewSyncNode.cs` ends without a trailing
  newline (pre-existing file convention carried through the diff). No action.
- **NIT:** `ApplyGhostFade` calls `node.GetChildren()` and allocates a new
  `Color` per ghost per frame. Ghosts are transient (bounded `MaxMorphGhosts = 16`,
  retire at 0.35 s morph), deaths are sparse, and the steady path (no ghosts)
  allocates nothing — AC 7 pool flatness is unaffected. Acceptable.
- **Boundary checks all pass:**
  - `src/Bloomfall.Sim` untouched (diff is Bloomfall.Game + Game.Tests only);
    no Godot refs added to Sim (net8.0).
  - `View/JuiceMath.cs` is pure: only `using System;`, zero `Godot` tokens
    (also pinned in-test by `JuiceMath_HasZeroGodotDependencies`).
  - Steady-state per-frame allocs: plain float accumulates (`_animTime`,
    `_popElapsed`, `_growElapsed`, `_flashElapsed`), cached `_flashColor`
    mutated in place; morph ghosts are wrapper-side records that never touch
    ViewPool (AC 7 flatness pinned by `JuicePoolSteadyTests`).
  - Tending freeze: Boot's `_animTime` increments only in `RunPhase.Combat`
    (mirrors Sim.Advance gate); pop/grow/flash/morph deltas all derive from
    that clock → frozen in Tending.
  - Boot log contract unchanged: `Bloomfall boot — run seeded` + `Bloomfall
    sim tick` lines intact (verified in the headless smoke run below).
  - No `.tscn` changes (AC 4 N/A); no `data/` changes (SyncData run was a
    no-op, re-verified at step 7).
- **Plan conformance:** all 6 cycles delivered as approved (impl-plan.md);
  deviations are documented in impl-report.md and all benign: Godot 4.8
  `GpuParticles3D` rename handled via `using GPUParticles3D = Godot.GpuParticles3D;`
  alias; Game.Tests baseline corrected 129 → 151 (orchestrator-verified);
  manual lerp (GodotSharp 4.8 lacks 3-arg static `Vector3.Lerp`); two-param
  `SyncViews(Run, float animTime)` convention held; Godot 4 particle API
  details (Amount/Lifetime on the node, `Direction` property name).
- **AC 4 record:** GPUParticles3D chosen over MultiMesh (looping ambient
  effects; MultiMesh would need per-frame transform updates). Proof point:
  headless dummy rasterizer ran both vent embers + SporeDrift clean for 300
  ticks (step 5 finish + step 7 re-run).
- **AC 5 / M6-001 hand-off:** Soloist gray-organ is a pinned gray placeholder
  quad (no thorn art exists — filesystem pin keeps it from being a
  missing-texture Sprite3D); hand-off comment in `EnemyViewNode` pins the
  M6-001 upgrade path. Correct per plan/evaluator note.
- **AC 9 / BACKLOG-005:** `--qa-script` does not exist (BACKLOG-005 `todo`);
  evidence rides the real `--sprite-qa` GUI hook + `screencapture` grabs as
  the plan specifies. Gap flagged in impl-report/test-report, not silently
  dropped. Acceptable.

## Verification

Re-run independently at step 7 (2026-12-26 ~13:35–13:39, branch
`sdlc/VIS-004-juice-pass`, uncommitted working tree as QA verified it):

- `dotnet run --project tools/SyncData` — synced (no content change).
- `dotnet build BLOOMFALL.sln` — **succeeded, 0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed! 309/309** (expected 309 ✓).
- `dotnet test tests/Bloomfall.Game.Tests` — **Passed! 170/170** (expected
  170 = baseline 151 + 19 new: JuiceMathTests 5, JuiceWiringTests 13,
  JuicePoolSteadyTests 1 ✓).
- `dotnet test tests/Bloomfall.Tool.Tests` — **Passed! 58/58** ✓.
- **Godot smoke gate (AC 1, ACTIVE — diff touches src/Bloomfall.Game/**):**
  stale-assembly checklist followed (SyncData → build → headless run).
  Exit 143 (SIGTERM kill after 8 s — expected). Log: `Bloomfall boot — run
  seeded` present; `Bloomfall sim tick — tick=` ×5 through tick 300;
  grep `SCRIPT ERROR|Invalid set index|null instance|Cannot instantiate C#
  script` = **0 occurrences**. PASS.
- CI status: see PR section (checked best-effort after PR creation).

## Manual QA

- `test-report.md` verdict: **PASS** — all 11 cases green, no bugs filed.
- Evidence spot-check: every TC has a linked log under
  `PROGRESS/shared/VIS-004/evidence/` (TC-01…TC-11 logs + 17 PNGs incl. the
  6 mapped AC-9 frames: breathe-offset-1/2, stage-pop, death-morph,
  soloist-overlay, vents-embers-spores). All files committed with the story.
- `bugs/` — none filed, none to disposition.
- QA deviations (documented in test-report.md, accepted): GUI focus drift
  re-runs with frontmost assertion; no mid-pop GUI frame possible (0.25 s pop
  < ~3 s draw latency — AC 2 carried by the two pop pins); death-morph is
  frame-inferred (kills not logged — mechanics carried by JuicePoolSteadyTests
  + wiring pins); Tending freeze observable only via the source pin;
  BACKLOG-005 absent (evidence via real `--sprite-qa`).

## Commit

- `81ee98b7c98445c017c6a8c8f44684321e69f01a` — `feat(game): juice pass —
  breathing idle, stage pop, death→pile morph, tracer + hit flash, vent embers
  + spore drift (VIS-004-juice-pass)` (57 files: src/Bloomfall.Game ×3,
  tests/Bloomfall.Game.Tests ×3, story artifacts + QA evidence, board state).
- Docs commit (review.md + worklog) follows; see `git log`.

## PR

- https://github.com/Dmytro-Kupchenko1/towers/pull/27 (OPEN,
  `sdlc/VIS-004-juice-pass` → main). Daytime mode: PR opened only, not merged
  (merge gate runs on green CI).
- CI status (best-effort, checked once at ~13:41): `build-test`, `data-sync`,
  `godot-boot` all **pending** — not blocking; the `in test` board state
  covers awaiting CI/human verification.

## Escalation

None — APPROVED.