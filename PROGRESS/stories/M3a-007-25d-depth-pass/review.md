---
story-key: M3a-007-25d-depth-pass
step: 7
subject: PROGRESS/stories/M3a-007-25d-depth-pass/impl-plan.md + PROGRESS/stories/M3a-007-25d-depth-pass/impl-report.md + PROGRESS/stories/M3a-007-25d-depth-pass/test-report.md
subject-revision: f749d8d + 254cf72b + f1e64fe0 + 502ef425
produced-at: 2026-12-25 14:56
---

# Review: M3a-007-25d-depth-pass

## Verdict: APPROVED

Full lane (steps 1–7). 5/5 TDD cycles green in split mode per the approved
impl-plan; manual QA PASS 7/7, 0 bugs; all step-7 gates re-run green at review
time. No BLOCKER/MAJOR findings.

## Findings

| Severity | File:line | Note |
|----------|-----------|------|
| — | — | No BLOCKER/MAJOR findings. |
| NIT | src/Bloomfall.Game/Scenes/Boot.cs:177-180 | Comment "shadows on — orthogonal mode (the straight-down light casts the extruded boxes' side/top shading)" is loose: shadows cast contact shadows onto the ground; the side/top shading comes from N·L geometry, not the shadow map. Knowledge entry field 2 states it correctly. Cosmetic only. |
| NIT | tests/Bloomfall.Game.Tests/ViewNodeBindingTests.cs (EOF) | File lacks a trailing newline (pre-existing style carried through the diff). No action. |

### Plan conformance (diff vs approved impl-plan)

- **5 cycles as planned**, split mode: C1 ViewMath constants + FitCamera
  (pitch 50°/yaw 10°, Size 1045.985/1394.646, camera (1034.044, 1285.575,
  2020.813)); C2 yaw-aware WorldToScreen/TileFromScreen dot-product form +
  corner/oblique-ray pins; C3 GridMeshLayout ExtrusionDepth = 16f + BoxCenterWorld
  + BoxMesh ground build + fat-AABB re-derivation (−64, −80, −64)/(1664, 144,
  1152), markers stay flat quads (orchestrator ambiguity resolution, recorded);
  C4 Boot.cs rotation (−40, 10, 0) + ShadowEnabled/Orthogonal/MaxDistance 4000f
  + SSAO 32f/2.0f via source pins; C5 knowledge record + gate sweep + GUI
  evidence + contrast re-measurement (worst 11/255 ≥ 8, no retune).
- **TDD evidence:** 9 new Game tests (120 → 129): `PitchAndYaw_RePinned`,
  `WorldToScreen_YawAware_TilePitchAndCorners`, `TileFromRay_PinnedOblique_FromNewCamera`,
  `ExtrusionDepth_Pinned16_QuarterTile`, `BoxGeometry_TopFaceAtZero_ExtrudesDownward`,
  `GridRenderer_ExtrudedBoxBuild`, `Boot_Light_ShadowsEnabled_ExtentsCoverGrid`,
  `Boot_Environment_SsaoEnabled`, `Boot_Camera_RotationUsesPitchAndYaw`; 3 OrthoFit
  tests re-pinned (not deleted); golden guards 358/15/2/8/1 = 384 + GridContrastTests ×4
  + SpriteQaHookTests all stay green. Tests assert behavior/geometry pins, not
  implementation internals. Worklog has per-cycle RED (compile-red/assertion-red
  observed) and GREEN entries.
- **Deviations (all recorded in impl-report.md, all benign):** C1↔C2 compile-fix
  split (flagged at step 4, no pins lost); marker quad-vs-box ambiguity resolved
  by orchestrator; `--resolution` flag didn't take on host (content crop still
  exactly 1152×648, ortho Size exactly the pinned 1045.985 — verified via the
  pil.log Python port); heightExtent 819.663 vs 819.661 unpinned rounding.

### AGENTS.md conventions / hard boundaries

- `Bloomfall.Sim` untouched — `git diff --stat -- src/Bloomfall.Sim` empty at
  review time (determinism contract unaffected; view-only change).
- ViewMath stays a pure core (zero Godot types, float trig is view projection
  only); GridMeshLayout amended to "zero Godot **node** types" — only the
  Vector3 struct added, consistent with the pattern.
- No `data/` changes; all new numbers are view tuning recorded in
  `PROGRESS/knowledge/2026-12-m3a-007-25d-depth-pass.md` (M3a-003 precedent).
  SyncData re-run at review produced no diff.
- Boot.cs InputMapper/`--sprite-qa` wiring untouched (M3a-001 constraint) —
  TC-07 regression confirms `plant (11,8) ok=True` still fires.
- No dead code / scope creep: Boot.cs diff limited to camera/light/environment;
  GridRenderer diff limited to the box build + AABB + docs.
- No `.tscn` changes (`git diff -- '*.tscn'` empty) — no binding-stripping risk.

## Verification

Re-run at step 7 (2026-12-25 14:53–14:56), on the dirty working tree as-is:

- `dotnet build BLOOMFALL.sln` → **0 Warning(s), 0 Error(s)** ✅
- `dotnet test tests/Bloomfall.Sim.Tests` → **309/309** ✅ (matches expectation)
- `dotnet test tests/Bloomfall.Game.Tests` → **129/129** ✅ (baseline 120 + 9 new)
- `dotnet test tests/Bloomfall.Tool.Tests` → **57/57** ✅ (matches expectation)
- `git diff --stat -- src/Bloomfall.Sim` → **empty** ✅
- SyncData → no diff in `src/Bloomfall.Game/res/data`; `data/` untouched ✅
- **Headless smoke gate (AC 1) PASS:** SyncData + Debug build, then headless run
  (background + SIGTERM at 8 s, exit **143 expected**): boot line
  `Bloomfall boot — run seeded, phase=Combat` + **5× `Bloomfall sim tick`**
  (ticks 60–300), **0** occurrences of SCRIPT ERROR / Invalid set index / null
  instance / Cannot instantiate C# script. Log:
  `/private/var/folders/ff/…/opencode/godot-smoke-review-M3a007.log`.
- CI `godot-boot`: recorded after PR creation (see PR section); `in test` state
  covers awaiting CI.

## Manual QA

- **test-report.md verdict: PASS** — 7/7 test cases, 0 bugs
  (`PROGRESS/stories/M3a-007-25d-depth-pass/test-report.md`).
- Evidence spot-check — every PASS case has a linked evidence file under
  `PROGRESS/shared/M3a-007-25d-depth-pass/evidence/`: TC-01.log, TC-02.log,
  TC-03.tests.log + TC-03.smoke.log, TC-04.log, TC-05.log, TC-06.png +
  TC-06.log + TC-06.pil.log, TC-07.log — all present on disk. Story-side
  evidence `PROGRESS/stories/M3a-007-25d-depth-pass/evidence/depth-pass-wave1.png`
  + `.pil.log` present.
- **BUG-NN dispositions:** none — no bugs found (test-report "Bugs: None").
- Key QA measurements: lane-vs-base contrast worst **11/255 ≥ 8** (fresh
  re-measurement on TC-06.png, not copied from cycle 5); x=300 ordered bands prove
  the extrusion side strip (top max lum 85.0 → side 72.3 → bg); top-edge slope
  0.1135 ≈ 0.1134 (yaw proof); all 4 corner pins on board; sprites face camera
  (no edge-on degeneracy, Risk 6 clear); SceneBindingTests pin count corrected
  5/5 → 6/6 in report (worklog miscount fixed).

## Commit

- `194f7fb` — `feat(view): M3a-007-25d-depth-pass — extruded tiles, shadows/SSAO, pitch-50°/yaw-10° camera`
  (27 files, +1841/−156: src ×3, tests ×3, knowledge entry, both evidence dirs,
  all story artifacts, pipeline.json, worklog steps 1–6b, story.md/INDEX.md state
  `code review`).
- This review.md + the step-7 worklog entry + the `storyboard set … "in test"
  --pr …24` state change (story.md/INDEX.md/pipeline.json) ride in the follow-up
  docs commit on the same branch.

## PR

- https://github.com/Dmytro-Kupchenko1/towers/pull/24 — opened via
  sdlc-create-pr (base `main`, head `sdlc/M3a-007-25d-depth-pass`), description
  links `test-report.md` + evidence dir `PROGRESS/shared/M3a-007-25d-depth-pass/evidence/`.
- CI (best-effort, one `gh pr checks` at 2026-12-25 15:00): `build-test`,
  `data-sync`, `godot-boot` all **pending** — not blocking; the `in test` state
  covers awaiting CI/human verification.

## Escalation

None — verdict APPROVED.