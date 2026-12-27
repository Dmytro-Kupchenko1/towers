---
story-key: VIS-002-ground-tile-art
step: 7
subject: PROGRESS/stories/VIS-002-ground-tile-art/impl-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/impl-report.md + PROGRESS/stories/VIS-002-ground-tile-art/test-report.md
subject-revision: b145384 + 7b5cfc01 + b70110af + 40842724
produced-at: 2026-12-27 04:36
---

# Review: VIS-002-ground-tile-art

## Verdict: APPROVED

Full lane (6 TDD cycles, split-mode RED/GREEN/ART). No BLOCKER/MAJOR findings.
Six MINOR polish items carried (all from the 6c visual gate, none blocking),
two NITs documented. PR opened; state set to `in test` via storyboard.

## Findings

| Sev | Where | Note |
|-----|-------|------|
| MINOR M1 | RotTileView.cs + rot_patch.png | Rot purple-black identity washed to warm brown-olive on screen by the VIS-003 warm ambient (blue channel crushed; R−B +28.7 vs pinned purple-black (48,34,56)). Texture itself is correctly purple (mean (0.188,0.133,0.220)); the rig fights it. Polish: raise rot_patch blue/vein contrast or exempt rot decals from the ambient crush. Taste call escalated in visual-evaluation.md. |
| MINOR M2 | HudModel.cs SoilHues | Band 1 vs band 3 map-tint shift subtle on textured ground (SW ΔLum ≈ 3/255); the HUD meter carries the §15 readout (mechanical separation pinned by BandSeparationTests ≥ 0.04 ΔLum floor). Polish: widen hue/lum separation or TintAlpha-on-change. |
| MINOR M3 | GridRenderer.cs variants | Per-tile variation at the 39×25 px diamond is seam-carried rather than value-carried (bucket spread 89/89/89/91 + 3/4/5/3, non-degenerate per tests). Accepted tension with the ux-spec low-frequency-noise load flag; slight per-variant value jitter would help. |
| MINOR M4 | vent.png | East vent not legible in the band-1 golden (dark albedo + band tint swallow it); vent (12,0) is also occluded by the wave-1 enemy cluster in the golden frame. Ember pins pass mechanically (GridContrastTests). Polish: brighten vent body/ember accent. |
| MINOR M5 | heartwood.png | Heartwood *ground* tile reads as flat saturated green square under the amber orb marker; texture variation weaker than the marker ring. Polish noted. |
| MINOR M6 | Hud belt + dream modal (pre-existing) | Gray-rectangle belt slots / flat dark modal — default-ish chrome vs the bible's "UI is grown, not drawn". Pre-existing M3a-002/VIS-001 surfaces, out of VIS-002 scope; flagged for a future UI-craft story. |
| NIT | SoilTintView.cs | GodotSharp 4.8.0's `BaseMaterial3D.TransparencyEnum` has no `Multiply` member; the view-namespace name-shadow exposing `Multiply` (= blend-enabled Alpha route) paired with the genuine `BlendMode = Mul` is the real Godot 4.8 multiply blend. Verified via metadata dump + GUI goldens; documented in worklog cycle 4. |
| NIT | test-report.md D1–D6 | Six plan-pin errors found by 6b (BadTile class, RotTiles-empty pin vs CorpseDecaySystem, QaScriptTests filter name, ≥10-tick QA-hook incompatibility, feed rejection, TC-09 split) — all plan-side, zero product bugs. |

Process note: the worklog carries two 6c entries — a 03:31 **REVISE** (late parallel dispatch, 3-defect payload) and the canonical 04:24 **APPROVED** matching the on-disk `visual-evaluation.md` (verdict APPROVED, all three axes PASS with MINOR defects). The REVISE entry is superseded; its rot/vent/tint defects survive as MINOR M1/M4/M2 above.

## Verification

Re-run at review time (post-commit tree, evidence `PROGRESS/shared/VIS-002/evidence/TC-08-review-rerun.txt`):

- `dotnet build BLOOMFALL.sln` — 0 errors / 0 warnings.
- `dotnet test tests/Bloomfall.Sim.Tests` — 316 passed / 0 failed.
- `dotnet test tests/Bloomfall.Game.Tests` — 223 passed / 0 failed.
- `dotnet test tests/Bloomfall.Tool.Tests` — 58 passed / 0 failed.
- Godot smoke gate (diff touches `src/Bloomfall.Game/**` → active): SyncData clean → build 0/0 → `Godot --headless` background PID + sleep 15 + kill → exit 143 (SIGTERM of still-running engine; macOS analog of CI exit 124), 0 `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`, 14 `Bloomfall sim tick` lines. PASS.
- `.tscn` eyeball: `git diff origin/main...HEAD -- '*.tscn'` — no scene-file changes (all view wiring is code-side Boot), nothing to strip.
- Knowledge cross-check: M3a-003 learnings honored — per-kind MultiMeshes (no single GroundMesh), instance colors ignored in Transform3D draws so variation goes through the UV-quadrant `ground_uv.gdshader` route, lit (not unshaded) shader material, fat AABB per MultiMesh. VIS-004: no ground-MultiMesh fallback needed.
- AGENTS.md conventions: Sim untouched (zero Godot deps intact); no data/ changes (SoilHues are view constants per M3a-002 Q5; data/fertility.json untouched) → no SyncData obligation beyond the smoke-gate run; no new RNG streams (VariantFor is pure integer mix, + × % only); RunState untouched/serializable; fixed-tick assumptions intact.
- Scope/dead code: diff is additive per the approved plan (VariantFor additive-only, GridMeshLayout.Build untouched — GridMeshLayoutTests 8/8 + GridFeatureLayoutTests 1/1 green). EnemyView.cs whitespace-only churn reverted before commit (zero functional diff under `git diff -w`). No scope creep beyond the 6 plan cycles + the cycle-4 SoilHues re-pin contingency (plan-sanctioned).
- CI: `gh pr checks` run once after PR creation (best effort; `in test` covers awaiting CI).

## Manual QA

`test-report.md` verdict **PASS** — 12/12 cases (TC-01..TC-12), no `bugs/` dir, no product bugs. Evidence: `PROGRESS/shared/VIS-002/evidence/` (authoritative 6b set, incl. the three GUI goldens) + `PROGRESS/shared/VIS-002-ground-tile-art/evidence/` (6a probe set + duplicate 6b captures; both dirs committed). Spot-checks green: TC-08 suites exact baseline (316/223/58), TC-11 gen.py sha256-identical reruns, TC-07 goldens 1152×648 real pixels with exact plan pins (SW σLum 48.4/51.1, rot strip lum 35.8 / R−B 28.7 / Δ16.7), project.godot unchanged by GUI runs. Deviations D1–D6 documented in the report (plan-pin errors).

## Visual gate (6c)

`visual-evaluation.md` verdict **APPROVED** (subject-revision `1972911 + 40842724 + af715995`). Graded: `golden-wave-combat.png` (F1 band-1, tick 258 Combat), `golden-high-fertility-rot.png` + `golden-modal-open.png` (c2 band-3, tick 1757 Tending, fert 0.64) — all present under `PROGRESS/shared/VIS-002/evidence/`. All three axes PASS with MINOR defects M1–M6 (above). Taste calls escalated for a future human art pass: (a) warm-toxic rot identity vs forced purple-black under the VIS-003 rig; (b) band-tint punch vs entity-pop priority.

## Commit

- `b145384` — feat(view): painterly ground tiles — six tileable textures, variant MultiMeshes, Multiply soil tint, textured rot decals (VIS-002-ground-tile-art). 134 files, +5042/−59.
- Follow-up docs commit (review.md + pipeline/worklog/state) lands with the PR.

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/30 (base main, head sdlc/VIS-002-ground-tile-art; story state `in test` via storyboard). CI: `gh pr checks` run once post-creation — best effort, `in test` covers awaiting CI/human verification.

## Escalation

None — APPROVED.
## Loop 1–2 follow-up review (2026-12-27 resume, APPROVED)

PR #30 merged at 08:14 CET (c16983f) with the loop-0 + cycle-7 tree. The loops 1–2
remainder (fb8ab8b) was reviewed against main on resume:

- Diff scope `origin/main...HEAD`: view-layer only — `View/SoilTintView.cs`
  (HighBandTintScale = 0.55f RGB-darkening ladder, bands ≥ 3), `res/sprites/ground/
  vent.png` + `rot_patch.png` (gen.py regens), 3 test files re-pinned (GroundTextureTests
  vent-blob + rot B−R ≥ 0.118 pins, SoilTintViewTexturePins RGB-mechanism ladder pin,
  BandSeparationTests Mul-faithful model), `tools/ground_gen/gen.py`. **Sim core and
  data/ untouched** (`git diff --name-only origin/main...HEAD -- src/Bloomfall.Sim data`
  empty). GridMeshLayout core untouched (loop-0 AC-5 pin still green).
- Verification on the merged tree: build 0 errors; Game 226/0; Sim 316/0 (exact
  loop-2 baselines, orchestrator re-run 08:35). Tool 58/0 per loop-2 finish record.
- QA: test-report PASS 12/12 (loop-2 canonical + option-1 resolution; SW ΔLum 5.7
  independently PIL-re-verified on the loop-2 goldens). Visual gate: visual-evaluation.md
  **APPROVED** (08:40 re-grade; all three axes PASS; loop-0's three defects resolved —
  BUG-02 fixed, BUG-01 accepted per ESCALATION option 1, vent blobs landed).
- Escalation: ESCALATION.md option 1 executed and decided (banner added); no open
  NEEDS_HUMAN.

Verdict: **APPROVED** — proceed to follow-up PR + merge gate.
