---
story-key: VIS-003-environment-repin
step: 7
subject: PROGRESS/stories/VIS-003-environment-repin/impl-plan.md + PROGRESS/stories/VIS-003-environment-repin/impl-report.md + PROGRESS/stories/VIS-003-environment-repin/test-report.md
subject-revision: 03610e5 + 3f54123e + 3b8c7828 + eada69e7
produced-at: 2026-12-26 10:06
---

# Review: VIS-003-environment-repin

## Verdict: APPROVED

Full lane. Step 5 ran 3 loops (base + QA loop 1 BUG-01..03 + QA loop 2 BUG-04..07
+ human-authorized Option A loop 3 BUG-08..10); QA re-ran 3 times, final re-run
(REV 4 plan) PASSED 8/8 with BUG-01..10 all dispositioned FIXED. Escalation
(ESCALATION.md) resolved — human chose Option A, implemented and verified.

## Findings

- **MINOR (recorded, not blocking):** impl-report.md `produced-at` is
  non-standard ("2026-12-26 (solo mode, QA loop 3 — ...)") instead of a plain
  timestamp. Key present; orchestrator accepted at dispatch; noted for the record.
- **MINOR (recorded, not blocking):** QA thin margins, all passing — row seam
  (547,502) delta −2.03 vs the −2 bar (0.03 margin); vent R−G 13.4/11.0 vs the
  8 bar (impl predicted ~23.5 — fog R-cooling consumed ~10 points of ember hue);
  far−near fog delta 2.9 vs the 2 bar. All clear their bars with the recorded
  values; future changes that darken the soil band (SSAO up, ambient down) tighten
  these, per the QA report's note.
- **NIT:** the GroundVoid slab (grid + 2×96f margin) extends ~32 units past the
  fat custom AABB (min (−64,−80,−64), size grid+128) on X/Z. QA's GUI frames
  confirm it renders (column seams −4.5/−4.6/−3.3, ring −5.3/−7.3), so no
  culling issue in practice; worth remembering if the AABB is ever tightened.
- **project.godot:** step 5 loop 1 documented restoring a stray pre-existing
  editor edit (Godot had dropped `rendering_method="forward_plus"`, breaking the
  M3a-003 `Renderer_IsForwardPlus` pin; no story owned it). Verified at review:
  `git diff --stat -- project.godot src/Bloomfall.Game/project.godot` is EMPTY —
  the restore returned the file to its committed state, matching QA TC-08.

### Diff review (7-file story set — matches impl-report exactly)

- `src/Bloomfall.Game/Scenes/Boot.cs`: warm env re-pin verified line-by-line —
  BG (0.30,0.21,0.12) solid, ambient (0.75,0.62,0.38), AgX + TonemapExposure
  1.0, glow 0.35/0.10, exp fog density 0.00004 + warm FogLightColor
  (0.72,0.60,0.38) + FogLightEnergy 1.0, SSAO 20f/3.0f; KeyLight −55°/1.25/
  (0.90,0.80,0.55) shadows Orthogonal 4000 declared FIRST, FillLight −90°/0.35
  shadows off. M3a-007 pins intact (ortho 4000, extrusion untouched).
- `src/Bloomfall.Game/View/GridRenderer.cs`: AmbientCompensation 1.5f → 1.0f
  (re-derivation in comments), SeamGap 8f + BoxMesh `TileSizePx − SeamGap` inset,
  LaneColor (0.34,0.26,0.16), VentColor (0.22,0.12,0.08), Heartwood G/R 2.4,
  RootNode G/R 2.12, GroundVoid slab (VoidMargin 96f, VoidColor (0.045,0.05,0.04),
  top y = −16.25, BoxMesh not PlaneMesh per the Cycle-6 flat-AABB trap).
- `src/Bloomfall.Game/Ui/HudModel.cs`: band-1 hue "#8b5a2b" → "#6e7a30"
  (G-dominant, R−G = −12); history comments kept.
- Tests: GridContrastTests re-pinned + 5 new facts (9 total), ViewNodeBindingTests
  SSAO/light pins re-pinned (9), SoilTintTests + Band1_Hue_NotEmberWarm_BUG07 (4),
  new BootEnvironmentRepinTests.cs (11 facts). Source-text pin pattern preserved
  (RepoRoot() walk, no Godot instantiation) — tests assert behavior/values, not
  incidental structure. TDD evidence complete in impl-report (cycles 1–3 + R1–R3
  + L4–L9 + L8–L9, each with RED/GREEN records).

### Boundary gates (AGENTS.md)

- `git diff --stat -- src/Bloomfall.Sim` — **EMPTY** (verified at review).
- `git diff --stat -- src/Bloomfall.Game/View/ViewMath.cs` — **EMPTY**; camera
  pins (Size 1045.985 / 1394.646) untouched, ViewMathTests 16/16 green.
- `data/` untouched (SoilTintView also untouched — TintAlpha 0.5f); SyncData
  re-run clean at review.
- Determinism untouched: no sim/RNG changes at all; no unseeded RNG, no
  transcendentals introduced.
- Changed set = exactly the 7-file story set (+ PROGRESS artifacts); `.local/`
  and `Library/` cache dirs excluded from the commit.

## Verification

Re-run fresh at review (2026-12-26 10:05):

- `dotnet build BLOOMFALL.sln` — 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — **309/309** PASS.
- `dotnet test tests/Bloomfall.Game.Tests` — **151/151** PASS.
- `dotnet test tests/Bloomfall.Tool.Tests` — **58/58** PASS.
- Godot headless smoke gate (skill AC 1, fresh run): SyncData → Game build →
  `--headless` 8 s → `Bloomfall boot` ×1, `Bloomfall sim tick` ×5, 0 error
  markers (SCRIPT ERROR / Invalid set index / null instance / Cannot instantiate),
  SIGTERM kill of the still-running engine (expected). PASS.
- GUI frame captures (AC 2): owned by QA final re-run — AC 5 screenshots in
  `PROGRESS/shared/VIS-003/evidence/` (TC-06.day.png, TC-07.vent.png,
  TC-06b.day-nofog.png), frame 150 seed 1234, stale-assembly checklist documented
  in test-report.md. Step 7 did not re-capture (QA evidence is fresh, < 1 h old).
- CI: checked once after PR creation (best effort) — build-test / data-sync /
  godot-boot all **pending** at 2026-12-26 10:08; merge gate waits on CI green.

## Manual QA

- `test-report.md` verdict: **PASS** (loop 3, REV 4 plan — the human-authorized
  final re-run). 8/8 cases; evidence: 17 files under
  `PROGRESS/shared/VIS-003/evidence/` (TC-01..08 logs, TC-05.boot.log,
  TC-06/06b/07 logs + PNGs, TC-06-07.pil.txt, check scripts). Spot-checked:
  every PASS case links evidence that exists on disk.
- Bug dispositions: BUG-01..BUG-10 all **FIXED** (test-report.md table; BUG-02/05
  fixed via geometric SeamGap + slab rather than SSAO itself — SSAO stays weak
  but every criterion met, recorded). No deferred bugs.
- Escalation resolved: human Option A implemented (loop 3), final QA PASS — no
  open escalation.

## AC checklist

1. **Env re-pin + decision record** — PASS (Boot.cs warm rig; solid-over-gradient
   choice + values recorded in worklog decision records).
2. **Angled key + fill + SSAO re-tune** — PASS (KeyLight −55° elevation 55 ∈
   [50,60], FillLight 0.35 ≤ 0.5, SSAO 20/3.0; GUI confirms side/contact shaping).
3. **AmbientCompensation resolved** — PASS (1.5 → 1.0, re-derived budget ≈1.76×
   vs 2.44× old; marker separation kept and GUI-verified).
4. **Contrast tests re-pinned deliberately** — PASS (GridContrastTests 9 facts
   with worklog rationale; lane-vs-base re-measured from NEW GUI evidence:
   lane_north 29 / lane_east 21 ≥ 8; old 12/255 navy not carried forward).
5. **QA evidence** — PASS (3 screenshots in PROGRESS/shared/VIS-003/evidence/,
   stale-assembly checklist followed).
6. **Gates** — PASS (build + 3 suites green; `Bloomfall sim tick` contract intact
   and re-verified fresh; Sim diff empty; ViewMath pins unchanged and green).

## Commit

- `e582212` — feat(game): warm Eternal-Summer environment re-pin — AgX rig,
  angled key, void slab (VIS-003-environment-repin) — the 7-file story set
  (Boot.cs, HudModel.cs, GridRenderer.cs; GridContrastTests.cs,
  SoilTintTests.cs, ViewNodeBindingTests.cs, new BootEnvironmentRepinTests.cs).
- `00b394a` — docs(progress): VIS-003-environment-repin step 7 — review
  APPROVED, QA PASS 8/8, evidence + artifacts — story dir (incl. bugs/,
  ESCALATION.md, pipeline.json), PROGRESS/shared/VIS-003/evidence/, INDEX.md +
  story.md state transitions as-is. `.local/`/`Library/` caches excluded.

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/26 — opened 2026-12-26,
base main. NOT merged: human merges in daytime after CI green; `done` is set
only after merge confirmation.

## Escalation

None — APPROVED.