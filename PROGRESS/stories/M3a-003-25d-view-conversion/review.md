---
story-key: M3a-003-25d-view-conversion
step: 7
subject: PROGRESS/stories/M3a-003-25d-view-conversion/impl-plan.md + PROGRESS/stories/M3a-003-25d-view-conversion/impl-report.md + PROGRESS/stories/M3a-003-25d-view-conversion/test-report.md
subject-revision: 381be7a + 818e376e + cdbe1db9 + e21c9eeb
produced-at: 2026-12-24 21:05
---

# Review: M3a-003-25d-view-conversion

## Verdict: APPROVED

## Findings

No BLOCKER, no MAJOR. Two MINOR/NIT items found and fixed in this step (all
in commit `776c7b7`):

| Severity | File | Note | Disposition |
|----------|------|------|-------------|
| MINOR | `PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md` | Cycle-6 pins stale vs loop 1: D2 said ortho `size` 475.2 half-extent (superseded by full-height 950.4 @ 1152×648), D3 said `PixelSize = 96` (actual: `SpriteCellPx / texel-width` = 1), ground described as one 384-instance MultiMesh with `UseColors` (actual: per-kind MultiMeshes, lit albedo × AmbientCompensation 1.5), no mention of the WorldEnvironment/lighting fix, suite count 102 (actual 107). | **Fixed** — appended a "loop-1 corrections" section superseding the stale facts; AC 1 knowledge entry now complete. |
| NIT | `src/Bloomfall.Game/View/GridRenderer.cs` | Comment said DirectionalLight "energy 1.0"; Boot uses 1.25 (loop-1 tuning). | **Fixed** — comment corrected + consolidated. |
| NIT | `src/Bloomfall.Game/Scenes/Boot.cs` | Unused `using System.Globalization` (leftover from QA-hook scaffolding); two stray blank lines in `_Process`. | **Fixed** — dead using removed, blank lines tidied. |

Diff review notes (all clean):

- **AC 10 / sim boundary:** `git diff 381be7a -- src/Bloomfall.Sim` **empty**; `data/`
  and `src/Bloomfall.Game/res/data` also untouched. Zero Godot refs added to
  `Bloomfall.Sim`; determinism untouched (no new Rng streams needed — view-only story).
- **Boot.tscn:** root Node2D → Node3D; `[ext_resource type="Script"]` + `script =`
  binding lines byte-identical (editor-stripping canary clean; `.uid` files: 14
  tracked, none modified/added).
- **project.godot:** both renderer keys → `forward_plus` (ProjectConfigTests 2/2).
- **ViewMath:** pure 3D XZ math (no Godot types); `FitCamera` full-height ortho
  semantics (Godot 4.8 convention, BUG-01 root cause) pinned by
  `OrthoFit_FullHeightSemantics_GodotConvention`; `WorldToScreen`/`TileFromScreen`
  use explicit half-extents; `TileFromRay` sentinel. All-384-tile screen
  round-trip test green.
- **GridRenderer:** `GridMeshLayout` pure flattening (index = y·Width + x, kind
  precedence Heartwood > Vent > RootNode > Lane > Base — defensive, golden map has
  no overlaps); per-kind `MultiMeshInstance3D` with lit `StandardMaterial3D` albedo ×
  AmbientCompensation 1.5; fat custom AABB (y-thickness 128) defeats the pitched
  ortho frustum cull. Godot 4.8 MultiMesh traps documented in-file.
- **ViewSyncNode / sprite views:** Node3D conversion uniform across
  CorpsePile/Enemy/Organism/Projectile views; `Sprite3D` YBillboard with
  `PixelSize = SpriteCellPx / texel-width`; guarded `SpriteTextures` load →
  placeholder quad (M3a-005 fills the sprite set). ViewSync/ViewPool patterns kept.
- **Boot.cs:** programmatic WorldEnvironment (dark-night bg (0.04, 0.05, 0.09),
  AmbientSource.Color 1.0) + straight-down DirectionalLight3D energy 1.25; camera
  ortho rot −30° (60° from vertical), Near 1 / Far 6000; deferred `FitCamera` in
  `_Process` (M0-003 bug 3 pattern); picking via `GetViewport().GetMousePosition()`
  → `TileFromScreen`. **No QA hooks** (`--qa-pick`/`--qa-shot` grep: 0 refs — QA
  stripped them after captures, as planned).
- **TDD evidence:** tests assert behavior, not implementation — 107 Game tests
  (88 base + 7 ViewMath 3D + 1 SceneBinding + 5 GridMeshLayout + 6 ViewNodeBinding +
  2 ProjectConfig + 1 FullHeightSemantics + 4 GridContrastTests); ClickToPlant chain
  re-pinned through the 3D screen path with identical sim assertions.
- **Conventions:** no scope creep; HUD/DreamModal untouched (AC 7); numbers remain
  in `data/` (view tuning constants — 1.25 light energy, 1.5 compensation, 0.5 tint
  alpha — are rendering-only, GDD pins no colors).

## Verification

Re-run at step 7 (post-review-fixes, all green):

- Build: `dotnet build BLOOMFALL.sln` — **0 warnings / 0 errors**.
- Tests: `Bloomfall.Sim.Tests` **284/284** ✅ · `Bloomfall.Game.Tests` **107/107** ✅
  · `Bloomfall.Tool.Tests` **57/57** ✅ (counts match the pinned expectations).
- Godot smoke gate (SyncData → `dotnet build src/Bloomfall.Game` → forward_plus,
  macOS background+sleep+kill pattern; no `timeout` on this host):
  - Headless boot: `Bloomfall boot — run seeded, phase=Combat` + 5 ×
    `Bloomfall sim tick` lines, **0** `SCRIPT ERROR`/`Invalid set index`/`null
    instance`/`Cannot instantiate C# script`. Pass criteria 1–3 met.
  - `--scripted-loop`: `planted (11,8) ok=True`, `Ready issued (ok=True)`,
    `Bloomfall scripted loop — wave 2 active`, `wave advance — wave 1 cleared,
    wave 2 active`, 0 SCRIPT ERROR/FAILED.
- Provenance hashes re-verified: impl-plan `818e376e`, impl-report `cdbe1db9`,
  test-report `e21c9eeb` — match dispatch values and pipeline.json.
- CI (`gh pr checks`, best-effort, recorded once): `build-test` **pass** (43s),
  `data-sync` **pass** (18s), `godot-boot` **pending** at review time — this is
  TC-13 (the deferred CI-only smoke case); `in test` state covers awaiting it.

## Manual QA

- `test-report.md` verdict: **PASS** (step 6b, loop-1 re-dispatch after BUG-01).
  13 cases: 12 PASS + TC-13 deferred to CI per the test plan's own disposition.
- Evidence spot-check: TC-01…TC-12 logs + loop-1 re-runs (`*.loop1.log`) + GUI
  captures (`TC-10.loop1.wave1.*.png`, `TC-07.cursor2.png`) all present under
  `PROGRESS/shared/M3a-003-25d-view-conversion/evidence/` and committed.
- **BUG-01** (`bugs/BUG-01.md`, MAJOR — TC-10 render/pick 2× mismatch +
  Ground_Base == clear color): **FIXED** in step 5 loop 1 (L1-A full-height ortho
  re-pin, L1-B WorldEnvironment + DirectionalLight3D 1.25 + AmbientCompensation
  3→1.5 + TintAlpha 0.35→0.5) and **re-verified** by the QA loop-1 re-run: all 10
  TC-10 pixel criteria pass with wide margins (south row 101 ≥ 10, lane-vs-base
  12 ≥ 8, heartwood 70, vents on-screen at x 194/192, corners ~101). No unresolved
  bug reports remain.
- AC 9 GUI evidence: `evidence/ac9-wave1-2.5d.png` (pre-BUG-01, superseded by the
  loop-1 captures) + `PROGRESS/shared/M3a-003-25d-view-conversion/evidence/
  TC-10.loop1.wave1.*.png`.

## Commit

- `776c7b7` — `feat(game): 2.5D view conversion — Camera3D over MultiMesh grid,
  billboard sprites (M3a-003-25d-view-conversion)` — 77 files, +4524/−181
  (view code, tests, story artifacts, knowledge entry, QA evidence, INDEX.md).
- Review-fix docs commit (review.md + worklog + pipeline.json) follows, per the
  M3a-002 step-7 precedent (`52ea90d`).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/20 — base `main`, head
`sdlc/M3a-003-25d-view-conversion`. Standard SDLC description with AC checklist,
verification, QA links, and plan deviations (loop 1, QA-hook scaffolding, test
filters, TC-09 count 15 vs pin 14, TC-07 GUI injection, frontmatter hash drift).
Not merged — human/orchestrator owns the merge gate.

## Escalation

None — no BLOCKER/MAJOR outstanding; CI `godot-boot` (TC-13) pending at review
time is covered by the `in test` state.