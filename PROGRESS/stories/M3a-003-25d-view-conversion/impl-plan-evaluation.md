---
story-key: M3a-003-25d-view-conversion
step: 4
subject: PROGRESS/stories/M3a-003-25d-view-conversion/impl-plan.md
subject-revision: 381be7a + 818e376e
evaluated-at: 2026-12-24 16:05
---

# Implementation Plan Evaluation: M3a-003-25d-view-conversion

## Verdict: APPROVED

Subject verified live: HEAD `381be7a` confirmed via `.git/refs/heads/main`
(`381be7a402e0a2e1c98a4abf31dfb585c883d6a2`); impl-plan.md sha256-first-8 `818e376e`
copied verbatim per the dispatch supply rule (read-only evaluator, no shell to
recompute — no mismatch observed; plan header's own subject hashes
`47291b2c + 40e714f2 + 0288623c` are step-3 provenance, not re-verified here).

## Checklist results

1. **Coverage — PASS.** All 10 story ACs map to ≥1 cycle (plan's Criterion→test
   map, lines 91–104): AC 1 → Cycle 6 knowledge entry + D1–D4 constants pinned by
   Cycles 1/5; AC 2 → `ProjectConfigTests` (C5) + local headless boot (C5); AC 3 →
   `SceneBindingTests.Boot_Tscn_Root_IsNode3D` + `OrthoFit_*` pins (C1/C2); AC 4 →
   `GridMeshLayoutTests` (C3) + `GridFeatureLayoutTests`/`SoilTintTests`/
   `RotDecalTests` unchanged-green; AC 5 → `ViewNodeBindingTests` (C4) +
   `ViewSyncTests`/`ViewSyncEntityTests`/`ViewPoolTests`/`SpriteRegistryTests`
   unchanged-green + AC 9 screenshot; AC 6 → ViewMath 3D pins + 384-tile
   round-trip (C1) + `ClickToPlantTests` screen-px chain (C2); AC 7 → `Hud*` suite
   incl. `HudSnapshotTests.cs` (eval note 7 adopted) + layering screenshot (C6);
   AC 8 → local boot + `--scripted-loop` gates (C5) + CI `godot-boot` (C6);
   AC 9 → GUI screenshot (C6); AC 10 → build + 3 suites + `git diff --stat --
   src/Bloomfall.Sim` empty, re-checked every cycle (C6).

2. **TDD ordering — PASS.** Cycles 1–5 each state failing tests before the
   implementation slice (C1/C3 compile-red on the missing 3D API/`GridMeshLayout`;
   C2 red root-type + missing screen-chain API; C4 assertion-red source pins; C5
   red `project.godot` text pin) with RED→GREEN verify commands and "full suite
   green" at every cycle end. Cycle 6 is explicitly an evidence/regression cycle
   ("no new xunit tests … RED = any failing gate or missing evidence") — a sound,
   stated deviation for a verification-only cycle.

3. **Realism — PASS.** Every referenced file/folder verified at HEAD 381be7a:
   `project.godot:25–26` both renderer keys `gl_compatibility` ✓; `Boot.tscn` bare
   Node2D root, uid `uid://c7a7f78tftdew`, `ExtResource("1_boot")` →
   `res://Scenes/Boot.cs` ✓; `Boot.cs` `: Node2D` (line 21), Camera2D (768, 512)
   (line 116), `_fitPending` zoom-fit block (lines 165–175),
   `ViewMath.TileFromWorld(GetGlobalMousePosition())` (line 324), scripted-loop
   hook (lines 152–160) + `ScriptedStep` (lines 232–273), log lines "Bloomfall
   boot" / "Bloomfall sim tick — tick=N" / "… wave 2 active" ✓; `ViewMath.cs` pure
   static with `TileSizePx = 64` ✓; `GridFeatureLayout` pure at `GridRenderer.cs:15`,
   `GridRenderer : Node2D` with `_Draw` rects ✓; `ViewSyncNode.cs` Node2D wrapper +
   `DrawTexture(tex, (-48, -96))` 96×96 bottom-center sprite draw with guarded
   `SpriteTextures.Get` + placeholder ✓; `SoilTintView : Node2D`, `RotTileView :
   Node2D`, `Hud : CanvasLayer`, `DreamModal : Control` ✓; all four view records
   carry `Node2D? Node` ✓; `heartwood.json` 24×16, heartwood (12,8), vents
   (12,0)/(23,8), 8-tile root ring, lanes (12,1)→(12,6) and (22,8)→(14,8), no
   overlaps ✓; `ViewMathTests.cs` pins (800, 129.6) at lines 41–55 ✓;
   `SceneBindingTests` allowlist already contains `Node3D` (line 31) and the golden
   binding test exists ✓; `TickClock.Dt = 1/60` ✓; no test touches `.Node` (grep:
   zero hits) so the Node2D→Node3D field swap is wrapper-level ✓; `HudSnapshotTests.cs`
   exists ✓; ci.yml godot-boot matches the plan's description (ubuntu-latest, Debug
   build from `.godot/mono/temp/bin/Debug/`, 15 s/60 s wall-clock caps, exit-124
   expected, SCRIPT ERROR grep, required log lines) ✓; all 5 sprites present
   (`res/sprites/frames/{bulb_s0,stalk_s0,maw_s0}`, `res/sprites/enemies/{cinderling,husk}`)
   ✓; all three test projects (Sim/Game/Tool) in `BLOOMFALL.sln` ✓; M0-003 knowledge
   bug numbering (1 invisible view, 2 tscn strip, 3 zero-viewport fit) matches the
   plan's references ✓. New files (`GridMeshLayoutTests.cs`, `ViewNodeBindingTests.cs`,
   `ProjectConfigTests.cs`) are clearly new. Commands are the repo's exact forms
   (`dotnet build BLOOMFALL.sln`, `dotnet test tests/Bloomfall.Game.Tests --filter …`).

4. **Boundaries — PASS.** No `Bloomfall.Sim` changes (diff gate at every cycle);
   all edits land in `Bloomfall.Game`, `tests/Bloomfall.Game.Tests`, and
   `project.godot`. New math (mapping/fit/unprojection/plane-intersect) lives in
   zero-scene-tree pure `ViewMath` + pure `GridMeshLayout` — no Godot types beyond
   Vector2/Vector3/Vec2i structs, consistent with the existing pure-core pattern
   (M0-003 rule). 64 px tile / 96 px cell / camera constants are presentation
   constants in ViewMath (the established `TileSizePx` precedent), not game numbers;
   golden-map pins derive from `data/maps/heartwood.json`, no hardcoded geometry.
   View wiring stays in `Boot.cs` (the only Godot wiring; InputMapper seam
   untouched — picking feeds it identical tile semantics).

5. **Determinism — PASS.** View-only: no new RNG or streams; interpolation keeps the
   deterministic `TickClock.Dt` formula; `RunState` untouched; scripted-loop remains
   fixed-delta deterministic. Sim contracts (AGENTS.md) unaffected.

6. **Size — PASS.** One coherent view-layer conversion (~10 Game files + 3 test
   files updated + 3 new test files + project.godot), one PR on
   `sdlc/M3a-003-25d-view-conversion`; 6 cycles ≥ 4 → step 5 split orchestrator, and
   each cycle is dispatchable with explicit RED/GREEN boundaries and verify commands.

## Geometry spot-checks (internally consistent)

- **Pitch convention:** 60° from vertical = 30° above horizon; Godot
  `rotation_degrees.X = -30` → forward (0, −sin30°, −cos30°) = (0, −0.5, −0.866) ✓;
  basis up = (0, cos30°, −sin30°) = backward × right ✓.
- **Projected footprint:** 1536 × (1024·sin30° = 512) px; width 1536 binds the
  1152×648 viewport ✓ (matches approved eval note 4).
- **Ortho fit @ (1152, 648), margin 1.1:** aspect 1152/648 = 1.7778; width term
  1536·1.1/(2·1.7778) = 1689.6/3.5556 = **475.2** > height term 512·1.1/2 = 281.6
  → `Size == 475.2` ✓; camera position (768, 2000·sin30° = 1000, 512 +
  2000·cos30° ≈ 2244.05) ✓.
- **Resize (800, 600):** aspect 4/3 → 1689.6/(2·4/3) = **633.6** ✓.
- **Interpolation re-pin:** tile [12,1]→[12,2], t = clamp(0.5 + 3.0·(1/60)·0.5) =
  0.525; world z = 1.5·64 + 0.525·64 = 96 + 33.6 = **129.6** → (800, 0, 129.6) ✓
  (float-exact t ≈ 0.525000002 stays within ±0.01; worklog gotcha 4 "re-pin, don't
  delete" honored).
- **TileCenterWorld pins:** (0,0)→(32,0,32), (12,8)→(800,0,544), (23,15)→(1504,0,992) ✓.
- **Ray pins:** straight-down (800,100,96)/(0,−1,0) → hit (800,0,96) → tile (12,1) ✓;
  oblique from camera (768,1000,2244.05)/(0,−0.5,−0.866) → t = 2000 → hit
  (768,0,512) → tile (12,8) ✓; parallel sentinel ✓. Screen round-trip for (12,8)
  re-derived by hand through the plan's WorldToScreen/TileFromScreen formulas →
  (12,8) ✓; sub-tile ±30 px < 32 px half-tile ✓.
- **QuadOffset (0, 48, 0):** 96 px cell half = 48 → sprite occupies y ∈ [0, 96]
  bottom-center at tile center ✓; `PixelsToUnits` 1 ✓.
- **Golden kind counts:** Lane 6+9 = 15, Vent 2, RootNode 8, Heartwood 1, Base
  384−26 = 358; sums to 384 ✓.

## Notes for step 5 (non-blocking)

1. **Godot ortho `Size` semantics:** the plan's fit treats `Camera3D.Size` as the
   vertical half-extent (horizontal = Size·aspect). Self-consistent and pinned in
   `OrthoFit_*` tests; the actual Godot convention is confirmed by the AC 9
   screenshot (plan Risk 2 covers tuning margin/fit constants, not the convention).
2. **Cycle 5 ordering is load-bearing:** SyncData → build → local headless boot +
   `--scripted-loop` (macOS background-kill cap, no `timeout`) must run *before*
   merge to confirm forward_plus under the local dummy rasterizer — the plan does
   not assume CI; fallback (mobile, D4 amended) is recorded.
3. **Stale-assembly checklist** (SyncData → build → editor restart/reload) is
   enforced in Cycles 5 and 6 per AGENTS.md AC 3; GUI screenshot must follow it.
4. **tscn diff discipline:** Boot.tscn root swap keeps uid + `1_boot` binding
   (golden test survives); diff against git after any editor save (M0-003 bug 2).
5. **Provenance:** dispatch HEAD `381be7a` verified live; `818e376e` copied verbatim
   (supply rule). Step-3's worklog gotcha about story.md hash drift (`47291b2c`) is
   step-3 provenance only and does not affect this gate.

VERDICT: APPROVED — PROGRESS/stories/M3a-003-25d-view-conversion/impl-plan-evaluation.md