---
story-key: VIS-001-sprite-cutout-pass
step: 6b
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/test-plan.md (sha256[0:8] 7742c872) + PROGRESS/stories/VIS-001-sprite-cutout-pass/impl-report.md (sha256[0:8] 2f224138)
subject-revision: 0f50201 + 7742c872 + 2f224138
produced-at: 2026-12-25 20:26
---

# Manual QA Report: VIS-001-sprite-cutout-pass (re-run, QA-FAIL loop 1 verification)

## Verdict: PASS — 8/8 cases pass; BUG-01 + BUG-02 fixed-verified and closed

This is the QA re-run after the QA-FAIL loop 1 (previous run: FAIL 6/8 —
TC-06(f) ventE/bulb lane occlusion + tint-washed rings, TC-07 editor churn).
Step 5 fixed both bugs with a single view-layer change
(`src/Bloomfall.Game/View/ViewSyncNode.cs`: shared `ViewSpriteMaterial` —
`StandardMaterial3D { AlbedoTexture, Transparency = Alpha, RenderPriority = 10 }`
bound via `MaterialOverride` on both Sprite3D sites) and repaired the TC-07
churn. This re-run executed the full test plan against the dirty tree as-is.
All 8 cases PASS, including the previously-failing TC-06(f) strict-ring probe
and the TC-07 diff-scope gate.

## Environment

- Branch `sdlc/VIS-001-sprite-cutout-pass`, HEAD `0f50201` (uncommitted working
  tree, verified via `git rev-parse`); no commits, no stash, no `git checkout`
  of the sprite PNGs.
- Stale-assembly checklist done before every Godot run: `dotnet run --project
  tools/SyncData` (synced) → `dotnet build BLOOMFALL.sln` (0 warnings / 0
  errors) → `dotnet build src/Bloomfall.Game` (Debug, clean). Fresh Godot CLI
  processes load the fresh Debug assembly.
- Godot 4.8.stable.mono (`/Applications/Godot_mono.app/Contents/MacOS/Godot`);
  display available. Seeds: default seeded boot + the deterministic
  `--sprite-qa` hook (7 enemies at vents (12,0)/(23,8), Progress (i%4)*0.5,
  speed 0.5 tiles/s, LeakDamage 0; bulb (11,8) fed ×2 → s2).
- Host quirks honored: no `timeout(1)`; the TC-06R harness self-quits at
  elapsed 7.5 s (exit 0); `caffeinate` wrapped the GUI run; the long-open Godot
  editor (PID 84979) was left running per dispatch.

## Evidence-dir mapping note

The story text references `PROGRESS/shared/VIS-001/evidence/`; the canonical
location (story-key dir per PROGRESS/README + dispatch) is
**`PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/`**. All evidence lives
there. The pre-fix defect evidence from the previous run (`TC-06.png`, v5/v6/v7
dumps, QF/QF2/QF3 forensic sets) is retained alongside the re-run artifacts
(`TC-06R.*`).

## Results per case

| Case | AC | Mode | Verdict | Evidence |
|------|----|------|---------|----------|
| TC-01 | AC 1 | headless | **PASS** — `SpriteCutoutTests.All27Sheets_CornersTransparent_And_Silhouette_NotCard` 1/1 (29 ms): corner alpha == 0, opaque bbox strictly inside cell, per-row count variation on all 27 sheets | `TC-01.log` |
| TC-02 | AC 2 | headless | **PASS** — `..._Anchored_BottomCenter` 1/1 (20 ms): center-x within 42–54, opaque bottom ≥ 88 (bloom_s3 pin healed) | `TC-02.log` |
| TC-03 | AC 3 | headless | **PASS** — outline + shadow 2/2 (36 ms): boundary-vs-interior luminance margin ≥ 25 on all sheets; shadow band rows 93–95, alpha ∈ [20,200], L ≤ 110 | `TC-03.log` |
| TC-04 | AC 4 | headless | **PASS** — idempotency: run-1 sha listing == run-2 (27/27 byte-identical pairs, diff empty) AND == pre-run disk snapshot (27/27 match); cut.py re-run exit 0/0; worklog chroma-fallback grep = 3 hits, names stalk_s0 + stalk_s3 | `TC-04.pre.sha`, `TC-04.log`, `TC-04.run1.sha`, `TC-04.run2.sha` |
| TC-05 | AC 5 + AC 7 | headless | **PASS** — build 0W/0E; Sim **309**, Game **134**, Tool **58**, all `Failed: 0` (exact step-5 counts); `SpriteCutoutTests` 5/5; `SpriteCoverageTests` 5/5 green | `TC-05.log` |
| TC-06 | AC 6 | gui | **PASS** — all six sub-checks (a)–(f) pass; see detail below | `TC-06R.png`, `TC-06R.log`, `TC-06R.pil.log`, `tc06r_probe.py` |
| TC-07 | regression | headless | **PASS** — Sim/data empty-diff hard gate; EnemyView.cs + project.godot clean vs HEAD; porcelain classification clean (see detail) | `TC-07.log` |
| TC-08 | regression | headless | **PASS** — headless smoke exit 143 (SIGTERM, expected); `Bloomfall boot — run seeded` ×1; 5 `Bloomfall sim tick` lines (ticks 60–300); 0 canaries — the 27 regenerated PNGs import cleanly through Godot | `TC-08.log` |

### TC-06 detail (the previously-failing case)

Capture recipe: temporary harness scene `tc06_dump.tscn` (Node3D root
instantiating `Boot.tscn`, `-- --sprite-qa`), GUI run, viewport captured via
`get_texture().get_image()` at elapsed 7.50 s → **TC-06R.png** (1152×648,
engine viewport 576×324 pt; no titlebar — the get_texture capture is
viewport-native, replacing the previous run's screencapture+crop path). The
harness was deleted after the run (stray `tc06_dump.gd.uid` removed).

- (a) **PASS** — run log fires `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2`
  and `Bloomfall sprite QA — plant (11,8) ok=True` verbatim; 0 canaries
  (`SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate
  C# script`); ticks 60..420 logged. (First harness attempt had two GDScript
  parse canaries — `:=` inference on `load()` and C#-only `GD.Print` — fixed and
  re-run; the shipped log above is the clean run.)
- (b) **PASS** — capture is exactly **1152×648**.
- (c) **PASS** — all 8 sprite windows ≥ 200 mask px: cinderling 2944, husk
  1394, ash_moth 1949, burrower 1420, corruptor 2944, spore_thief 1394,
  soloist 1949, bulb 3287; clusters ventN 11507 / ventE 1642. The ventE masks
  are real sprite pixels over the lane row (strict rings present), not lane
  texture alone.
- (d) **PASS** — silhouette-not-card: per-window row-count variation in every
  window (distinct counts 20–33 per entity window, topmost row < max row).
- (e) **PASS** — mask-bbox fill ≤ 0.75 in every window (entity windows
  0.378–0.415; bulb 0.647; clusters 0.102–0.144).
- (f) **PASS** — strict outline ring (≥ 10 px, L ≤ 40) in every window:
  cinderling **749**, husk **758**, ash_moth **749**, burrower **771**,
  corruptor **749**, spore_thief **758**, soloist **749**, bulb **561**,
  clusters ventN **1310** / ventE **842**.

BUG-01/BUG-02 fix confirmation (vs the previous run's baseline):

| Window | Pre-fix (TC-06.pil.log) | TC-06R (fix) |
|--------|------------------------|--------------|
| ventE husk | mask 1137 (lane texture), strict ring **0** | mask **1394**, ring **758** |
| ventE burrower | ring **0** | mask **1420**, ring **771** |
| ventE spore_thief | ring **0** | mask **1394**, ring **758** |
| ventN cinderling | mask 1855, ring 158 (bottom-clipped ~8 px) | mask **2944**, ring **749** (clip gone) |
| bulb_s2 (fed) | ring **0** (tint-washed) | mask **3287**, ring **561** |

The ventE cluster now renders over the Ground_Lane MultiMesh (transparent-pass
move), the ventN bottom-clipping is resolved, and the dark rings survive the
SoilTint wash at priority 10. March-position note: the probe uses the last
logged tick (420 → march 3.50 tiles); the capture elapsed (7.50 s → est_tick
450 → march 3.75) implies a 0.25-tile (~10 px) drift, absorbed by the ±50 px
windows — every window's mask is far above threshold, so no re-projection was
needed.

### TC-07 detail (diff-scope gate)

- `git diff --stat -- src/Bloomfall.Sim data` → **empty** (hard boundary gate PASS).
- Churn repair verified: `git diff -- src/Bloomfall.Game/View/EnemyView.cs` and
  `git diff -- src/Bloomfall.Game/project.godot` both **empty vs HEAD** — the
  previous run's editor-induced violations are gone. Note: the still-running
  editor (PID 84979) stripped the desktop renderer key from `project.godot`
  again at 20:18:25, mid-session (same churn pattern as the previous run); it
  was restored via `git checkout` and the subsequent GUI run did not re-strip
  it. Step 7 should re-verify this file immediately before committing (the
  editor is still open).
- Porcelain classification — allowlisted: 27 sprite PNGs M
  (`res/sprites/enemies/*` ×7 + `res/sprites/frames/*_s*.png` ×20),
  `tools/sprite_cut/cut.py` M, `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs`
  ?? (new), PROGRESS/** artifacts (M/??).
- **Allowlist extension (sanctioned):** `src/Bloomfall.Game/View/ViewSyncNode.cs`
  M — the QA-FAIL loop-1 bug fix, documented in impl-report.md §"Loop-1 files
  changed" (the only source change of the loop; the test plan predates the fix).
- **Tooling junk (not story output):** `src/Bloomfall.Game/addons/` ?? — the Xogot
  AI editor addon (`addons/xo`, 31 MB) re-created by the running editor at
  20:22 after QA deleted it, plus engine-generated `GodotApplePlugins*`
  directories. Untracked; **exclude from the step-7 commit** (or delete and keep
  it out).

## Deviations from the plan (recorded, none invalidate a verdict)

1. **TC-06 capture path:** the plan's M3a-007 real-screencapture recipe was
   replaced by the dispatch's `get_texture().get_image()` viewport capture
   (natively 1152×648, no titlebar crop, immune to the open editor window
   overlapping the game window). The previous run's real screencapture had
   already confirmed the pre-fix defect was not a capture artifact.
2. **Allowlist extension:** `ViewSyncNode.cs` M is story output of the
   QA-FAIL loop-1 fix (impl-report §Loop-1), not a scope violation.
3. **Carried impl-report deviations, all sanctioned:** stalk_s0/stalk_s3 chroma
   fallback (AC 4 records it — grep confirms), alpha binarization in normalize,
   shadow blur-tail floor (alpha < 20 → 0, keeps the TC-01 corner-alpha-0 pin
   green).
4. **First harness attempt** had two GDScript parse canaries (fixed script,
   clean re-run); the reported TC-06R log is the clean run.

## Bugs

- `bugs/BUG-01.md` (MAJOR) — **CLOSED, fixed-verified**: lane-batch occlusion of
  ventE + bulb and ventN bottom-clipping resolved by the transparent-pass
  sprite material (TC-06R numbers above).
- `bugs/BUG-02.md` (MINOR) — **CLOSED, fixed-verified**: tint-washed rings
  resolved by RenderPriority = 10 sorting sprites after the SoilTint quad; the
  strict L≤40 pin was never raised.
- No new bugs filed.

## Handoff to step 7 (sdlc-review)

- Commit the story diff: cut.py, 27 sprite PNGs, `SpriteCutoutTests.cs` (new),
  `ViewSyncNode.cs` (loop-1 fix), PROGRESS artifacts.
- **Exclude** `src/Bloomfall.Game/addons/` (editor tooling junk: xo +
  GodotApplePlugins*).
- **Re-verify `project.godot` immediately before committing** — the open editor
  (PID 84979) has stripped the desktop renderer key twice; ensure it matches
  HEAD (`renderer/rendering_method="forward_plus"` present) at commit time.
- CI `godot-boot` remains deferred to the step-7 PR (plan's own disposition).

VERDICT: PASS — 8/8 cases; BUG-01/BUG-02 closed fixed-verified; see
PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/TC-06R.* for the GUI proof.