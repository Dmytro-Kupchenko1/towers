---
story-key: M3a-003-25d-view-conversion
step: 6
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: 381be7a + 40e714f2 + 818e376e + 4e58d13e
produced-at: 2026-12-24 18:46
---

# Manual Test Plan: M3a-003-25d-view-conversion

View-conversion story: Node2D/_Draw → Node3D 2.5D stack (ortho `Camera3D` at 60°-from-
vertical pitch, `MultiMesh` ground, billboard `Sprite3D` entities), renderer
`gl_compatibility` → `forward_plus`, exact screen-px→tile picking. Sim/data changes:
ZERO. What manual QA adds over the 102 automated facts in `tests/Bloomfall.Game.Tests`:
the **actually rendered 2.5D frame** (angled grid, feature-kind distinction, sprite
visibility/motion, HUD over the world — M0-003 bug-1 lesson: logs alone can't prove
pixels), the **runtime picking chain** through `GetViewport().GetMousePosition()` +
the live `_fit` (xunit only proves the pure `ViewMath` math), and the **renderer-switch
boot gates** under `forward_plus` (risk 1).

## Environment contract

- **Branch:** `sdlc/M3a-003-25d-view-conversion` @ `381be7a` (HEAD of main). Story
  changes are **uncommitted** in the working tree (17 tracked files modified — step 7
  owns the commit). QA throwaway hooks below live on top; remove ONLY the QA hook
  blocks when done. NEVER `git checkout --` the story files (that would wipe the
  uncommitted implementation).
- **Stale-assembly checklist (every Godot case):** `dotnet run --project tools/SyncData`
  → `dotnet build BLOOMFALL.sln` → fresh run. GUI additionally: restart/reload the Godot
  editor (or Build → Reload Current Project) after the build — a stale in-memory
  assembly is the #1 cause of false GUI verdicts (AGENTS.md AC 3).
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`. Headless:
  `--headless .`; GUI: no flag (both from `src/Bloomfall.Game`).
- **macOS has no `timeout`:** every capped Godot run uses
  `cmd & pid=$!; sleep N; kill $pid` (exit 143 = expected SIGTERM, not a failure).
- **Harness:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`, state dump) is NOT
  available yet. Cases use current tooling: headless log greps, exact-filter
  `dotnet test` probes of the pure cores, the throwaway QA hooks below, GUI runs +
  PIL pixel checks. When BACKLOG-005 lands, TC-10 screenshot mechanics collapse
  into `--qa-screenshot`.
- **Test filters:** use exact `--filter FullyQualifiedName=Bloomfall.Game.Tests.<Class>`
  (substring filters over-match — M3-003 knowledge gotcha 6).
- **Seed:** Boot pins `new Run(seed: 1234)` (Boot.cs:68). Determinism makes every
  case re-runnable; the seed is part of the evidence.
- **Window/viewport:** no display override in project.godot → default **1152×648**.
  QA hooks print the actual viewport (`QA-VIEWPORT`); screen math below uses it.
- **Pixel checks:** `python3` + Pillow (`pip install pillow` if missing). Tolerances
  absorb gamma/alpha-blend/lit-material drift (cycle 6 baked kind colors into lit
  albedos with ×3 ambient compensation — no absolute-hue pins, only difference- and
  ordering-based criteria).
- **GUI clicks:** CoreGraphics JXA injection, not AppleScript (M1-004 knowledge).
  Window bounds via System Events (`process "Godot" window 1`); Retina: window pt =
  viewport px ÷ 2, plus the title-bar offset (~32 pt) — self-correct with the
  `QA-PICK screen=(x,y)` log line (max 2 attempts).
- **Evidence dir:** `PROGRESS/shared/M3a-003-25d-view-conversion/evidence/`
  (`TC-NN.log`, `TC-NN.<name>.png`). Create before first run. Step 5's capture stays
  at `PROGRESS/stories/M3a-003-25d-view-conversion/evidence/ac9-wave1-2.5d.png`.

## Screen math for pixel checks (3D camera, viewport 1152×648)

Golden grid 1536×1024 px (24×16 × 64); fit = `ViewMath.FitCamera(1536, 1024, (1152,648))`
→ **Size 475.2** (vertical half-extent; width binds), **CameraPosition (768, 1000,
2244.05)**, `RotationDegrees = (−30, 0, 0)` (elev 30°: sin = 0.5, cos = 0.8660254).
Tile (x, y) center world = `(64x + 32, 0, 64y + 32)`; `WorldToScreen` at 1152×648:

```
screenX = 74.2 + 43.6·x        (column pitch 43.6 px; grid x-span ≈ [52, 1100])
screenY = 160.4 + 21.8·y       (row pitch 21.8 px; grid y-span ≈ [149, 499])
```

General viewport `w×h`: `Size = max(844.8·h/w, 281.6)`;
`screenX = w/2 + (worldX − 768)/(Size·w/h)·w/2`;
`screenY = h/2 − (240 − 32y)/Size·h/2` (upDot = −866.03 − (worldZ − 2244.05)·0.5).
Sprite cell: 96 world units → **65.5 px wide** (±32.7 px about tile center),
**56.7 px overhang** above tile center (world y ∈ [0, 96]).

Key pins: vent (12,0) → (598, 160); lane_north (12,1)→(12,6) column x = 598,
y = 182→291; heartwood (12,8) → (598, 335); plant tile (11,8) → (554, 335);
off-root (10,8) → (510, 335); corner (0,0) → (74, 160); corner (23,15) → (1078, 488).
HUD (CanvasLayer, screen coords): left labels x = 16, y ∈ {16, 40, …, 160}; fertility
meter (396, 12) 360×28, fill at 0.20 → green-dominant pixel at (432, 26); fertility
label (396, 44); belt y = 580.

## Throwaway QA hooks (apply once, remove after evidence capture)

User args after `--` (Godot convention, as `--scripted-loop`). Both hooks live in
`src/Bloomfall.Game/Scenes/Boot.cs`; add `using System.Globalization;` if missing
(`using System.Linq;` is present at line 4). Fields: `private bool _qaPickDone;
private int _qaFrames;`

**Hook A — synthesized screen-px pick.** In `_Process`, immediately after the
deferred-fit block (after `_fitPending = false; }`):

```csharp
if (!_qaPickDone)
{
    string[] qaArgs = OS.GetCmdlineUserArgs();
    string? pick = qaArgs.FirstOrDefault(a => a.StartsWith("--qa-pick=", null))?
        .Substring("--qa-pick=".Length);
    if (pick is not null && !_fitPending)
    {
        _qaPickDone = true;
        string[] xy = pick.Split(',');
        Vector2 screen = new(float.Parse(xy[0], CultureInfo.InvariantCulture),
                             float.Parse(xy[1], CultureInfo.InvariantCulture));
        Vec2i tile = ViewMath.TileFromScreen(screen, _fit);
        ResolvedClick click = _mapper.ResolveClick(tile, _run.Sim.State, InputButton.Left);
        GD.Print($"QA-VIEWPORT w={GetViewport().GetVisibleRect().Size.X} h={GetViewport().GetVisibleRect().Size.Y}");
        GD.Print($"QA-PICK screen=({xy[0]},{xy[1]}) tile=({tile.X},{tile.Y}) action={click.Action}");
        if (click.Action == ClickAction.Plant && click.FrameId is not null)
        {
            PlantOutcome plant = _run.Sim.PlantOrganism(
                new GameCommandPlantOrganism(tile, click.FrameId, new[] { "thorn" }));
            GD.Print($"QA-PLANT tile=({tile.X},{tile.Y}) ok={plant.Ok} orgs={_run.Sim.State.Organisms.Count}");
        }
        else
            GD.Print($"QA-PLANT skipped action={click.Action} orgs={_run.Sim.State.Organisms.Count}");
    }
}
```

**Hook A2 — real-click log.** In `_UnhandledInput`, mouse branch, after the
`ResolveClick` call (line ~349), add:

```csharp
GD.Print($"QA-PICK screen={GetViewport().GetMousePosition()} tile=({tile.X},{tile.Y}) action={click.Action}");
```

**Hook B — 3-frame screenshot capture.** In `_Process`, at the end (after
`_hud.Refresh(...)`); reuses Hook A's `qaArgs` pattern:

```csharp
string[] qaArgs = OS.GetCmdlineUserArgs();
string? shot = qaArgs.FirstOrDefault(a => a.StartsWith("--qa-shot=", null))?
    .Substring("--qa-shot=".Length);
if (shot is not null && !_scriptedLoop)
{
    _qaFrames++;
    int tick = (int)_run.Sim.Tick;
    // GetTexture().GetImage() returns the LAST RENDERED frame (cycle-6 gotcha):
    // set visibility at frame N−2, dump at frame N.
    if (_qaFrames == 28)
        foreach (Node3D v in _viewSync.GetChildren()) v.Visible = false;
    if (_qaFrames == 30)
    {
        GD.Print($"QA-VIEWPORT w={GetViewport().GetVisibleRect().Size.X} h={GetViewport().GetVisibleRect().Size.Y} tick={tick}");
        GetViewport().GetTexture().GetImage().SavePng(shot + ".ref.png");
        GD.Print($"QA-SHOT ref tick={tick}");
    }
    if (_qaFrames == 148)
        foreach (Node3D v in _viewSync.GetChildren()) v.Visible = true;
    if (_qaFrames == 150)
    {
        GetViewport().GetTexture().GetImage().SavePng(shot + ".a.png");
        GD.Print($"QA-SHOT a tick={tick}");
    }
    if (_qaFrames == 330)
    {
        GetViewport().GetTexture().GetImage().SavePng(shot + ".b.png");
        GD.Print($"QA-SHOT b tick={tick}");
        GetTree().Quit();
    }
}
```

(`_viewSync` is the `ViewSyncNode` field, Boot.cs:27; its children are the Node3D
view nodes — if pooling places nodes elsewhere, adjust the traversal.)

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | none | (1) `test -f PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md`; (2) grep the file for D1–D4 markers: `64 px` (D1), `orthographic` + `60°` (D2), `YBillboard\|FixedY` + `96` + `bottom-center\|bottom` (D3), `forward_plus` (D4) | File exists; all four greps match ≥ 1 line | TC-01.log |
| TC-02 | AC 2 | headless | clean checkout of branch state | (1) `grep -c 'renderer/rendering_method="forward_plus"' src/Bloomfall.Game/project.godot`; (2) `grep -c 'renderer/rendering_method.mobile="forward_plus"'` same file; (3) `grep -c gl_compatibility` same file; (4) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.ProjectConfigTests` | (1) `1`; (2) `1` (both keys switched — step 2 gotcha 2); (3) `0`; (4) `Passed: 2, Failed: 0` | TC-02.log |
| TC-03 | AC 2, AC 8 (local boot half), AC 3/4 boot-safety | headless | seed 1234; hooks applied; stale-assembly checklist done | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . & pid=$!; sleep 5; kill $pid`; grep log | Contains `Bloomfall boot — run seeded, phase=Combat` AND ≥ 2 `Bloomfall sim tick — tick=` lines; ZERO `SCRIPT ERROR` / `FAILED` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`; exit 143. Proves forward_plus boots clean headless (dummy rasterizer — risk 1) and the Node3D/Camera3D/MultiMesh stack doesn't crash | TC-03.log |
| TC-04 | AC 8 (local scripted-loop half), AC 6 (mapper plant path) | headless | seed 1234; hooks applied; SyncData+build done | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- --scripted-loop & pid=$!; sleep 30; kill $pid`; grep log | Contains ALL of: `Bloomfall scripted loop — planted (11,8) ok=True`, `Bloomfall scripted loop — Ready issued (ok=True)`, **`Bloomfall scripted loop — wave 2 active`** (CI contract line), `Bloomfall wave advance — wave 1 cleared, wave 2 active`; ZERO `FAILED` / `SCRIPT ERROR`; exit 143 | TC-04.log |
| TC-05 | AC 3 | headless | clean build | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.SceneBindingTests`; (2) `grep -c 'type="Node3D"' src/Bloomfall.Game/Scenes/Boot.tscn`; (3) `grep -c 'Boot : Node3D' src/Bloomfall.Game/Scenes/Boot.cs`; (4) `grep -c Camera2D src/Bloomfall.Game/Scenes/Boot.cs`; (5) `grep -c 'ProjectionType.Orthogonal' src/Bloomfall.Game/Scenes/Boot.cs`; (6) `grep -c 'RotationDegrees = new Vector3(-(90f - ViewMath.PitchDegreesFromVertical)' src/Bloomfall.Game/Scenes/Boot.cs` | (1) `Passed: 6, Failed: 0` (incl. `Boot_Tscn_Root_IsNode3D`; uid/binding byte-identical); (2) `1`; (3) `1`; (4) `0` (Camera2D + zoom hack gone); (5) `1`; (6) `1` (pitch derived from the constant, not hardcoded) | TC-05.log |
| TC-06 | AC 6 (pure math + boundaries) | headless | clean build | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.ViewMathTests`; (2) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.ClickToPlantTests` | (1) `Passed: 12, Failed: 0` — 5 legacy + 7 new: XZ mapping, interpolation re-pin **(800, 0, 129.6)** (re-pinned, not deleted — step 1 gotcha 4), fit pins Size 475.2 @1152×648 / 633.6 @800×600 + camera (768, 1000, 2244.05), **all-384-tile screen round-trip** + ±30 px sub-tile corners, ray pins (12,1) straight-down / (12,8) oblique, parallel-ray sentinel `Vec2i(-99999,-99999)`; (2) `Passed: 3, Failed: 0` — ClickScreenPx plant (11,8) round-trip (sap 120−40=80), **occupied-tile rejection** ("already has an organism"), **off-root rejection** ("not a Root Node", empty organisms) | TC-06.log |
| TC-07 | AC 6 (runtime picking chain) | headless + gui | seed 1234; hooks A+A2 applied; SyncData+build done | Headless (3 runs, each `--headless . -- --qa-pick=<x>,<y>`, 5 s kill): (a) `554,335`; (b) `510,335`; (c) `74,160` then `1078,488` (separate runs). GUI best-effort: stale-assembly checklist → GUI run with hooks → JXA click at window origin + (277, 168) pt ((554,335)÷2 Retina, + title bar; self-correct from `QA-PICK screen=` log, ≤ 2 attempts) | (a) `QA-PICK screen=(554,335) tile=(11,8) action=Plant` + `QA-PLANT tile=(11,8) ok=True orgs=1`; (b) `tile=(10,8)` + `orgs=0` (plant rejected — not a Root Node); (c) `tile=(0,0)` and `tile=(23,15)` exactly (corner/edge exactness through the live `_fit`); GUI: log shows `QA-PICK ... tile=(11,8)` from a REAL mouse event through `GetViewport().GetMousePosition()`. If no display: record reason — headless runs stand | TC-07.log |
| TC-08 | AC 4 | headless | clean build | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.GridMeshLayoutTests`; (2) `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName=Bloomfall.Game.Tests.GridFeatureLayoutTests\|FullyQualifiedName=Bloomfall.Game.Tests.SoilTintTests\|FullyQualifiedName=Bloomfall.Game.Tests.RotDecalTests"` | (1) `Passed: 5, Failed: 0` — row-major Build (index = y·24+x, all 384 tiles), golden feature pins, kind counts **Base 358 / Lane 15 / Vent 2 / RootNode 8 / Heartwood 1 = 384**, precedence **Heartwood > Vent > RootNode > Lane > Base** (boundary case); (2) `Failed: 0` (known: GridFeatureLayout 1 + SoilTint 3 incl. 0.39/0.40 boundary pins + RotDecal 2 — pure cores untouched by the 3D port) | TC-08.log |
| TC-09 | AC 5 | headless | clean build | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.ViewNodeBindingTests`; (2) `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~ViewSync\|FullyQualifiedName~ViewPool\|FullyQualifiedName~SpriteRegistry"`; (3) `ls src/Bloomfall.Game/res/sprites/frames/bulb_s0.png src/Bloomfall.Game/res/sprites/frames/stalk_s0.png src/Bloomfall.Game/res/sprites/frames/maw_s0.png src/Bloomfall.Game/res/sprites/enemies/cinderling.png src/Bloomfall.Game/res/sprites/enemies/husk.png` | (1) `Passed: 6, Failed: 0` (Node3D bases, `BillboardMode.YBillboard`/FixedY, PixelSize, `SpriteQuadOffset` bottom-center anchor, members-scaled corpse mound, projectile placeholder); (2) `Passed: 14, Failed: 0` (ViewSync/ViewPool/SpriteRegistry pure cores byte-identical — cycle-4 keep-green set); (3) all 5 PNGs exist (guarded load will hit real sprites, not placeholders) | TC-09.log |
| TC-10 | AC 9 (+ AC 3/4/5/7 visual) | gui | seed 1234; hooks A+B applied; stale-assembly checklist (SyncData → build → restart/reload editor) | (1) `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot . -- --qa-shot=/Users/admin/Development/software/AI/towers/towers/PROGRESS/shared/M3a-003-25d-view-conversion/evidence/TC-10.wave1 & pid=$!; sleep 12; kill $pid` (hook quits ~frame 330 ≈ 5.5 s; sleep is backstop); (2) PIL checks on `TC-10.wave1.{ref,a,b}.png` at viewport 1152×648 (else recompute via the screen-math section) | Log has `QA-SHOT ref/a/b` + `QA-VIEWPORT w=1152 h=648`; (1) three pngs exist, each > 10 KB; (2) **angled grid**: pixel(598,335) differs from background pixel(5,5) by ≥ 10 in any channel; pixel(598,100) (above grid top ≈149) matches background (< 10); pixel(598,488) (south row) differs from background ≥ 10; (3) **feature kinds**: heartwood(598,335) vs base(554,313) differ ≥ 8; lane(598,226) vs base(554,226) differ ≥ 8; (4) **sprites visible**: band x∈[565,631], y∈[90,292] (lane_north sprite column + overhang) — ≥ 30 pixels where \|a−ref\| ≥ 15 in any channel (entities on/off diff; ground/tint identical in both frames); (5) **march motion**: same band, ≥ 10 pixels where \|b−a\| ≥ 10 (Cinderlings moved between frames 150 and 330); (6) **HUD over world**: ≥ 15 pixels with R,G,B ≥ 200 in x∈[16,240], y∈[12,170] (left label column); meter fill (432,26) green-dominant (G > R+10 AND G > B+10, fertility 0.20 → 20% fill); ≥ 10 pixels R,G,B ≥ 200 in x∈[396,700], y∈[44,64] (fertility label); (7) fresh `b.png` recorded as visually equivalent to step-5's `ac9-wave1-2.5d.png` (grid + sprites + readable HUD). If no display: record reason — TC-03/04/06–09 stand | TC-10.wave1.ref.png, TC-10.wave1.a.png, TC-10.wave1.b.png + PIL output in TC-10.log |
| TC-11 | AC 7 | headless | clean build; hooks not required | (1) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~Hud`; (2) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.HudSnapshotTests`; (3) `git diff --stat -- src/Bloomfall.Game/Ui/Hud.cs src/Bloomfall.Game/Scenes/DreamModal.cs` | (1) `Failed: 0` (all Hud* core classes — HudModel/HudLabel/Overlay/ToolBelt/WavePreview/BandMarker; M3a-002 behavior intact); (2) `Passed: 2, Failed: 0` (snapshot diff caching); (3) **empty** (HUD + DreamModal files untouched — CanvasLayer screen-space layering needs no change; DreamModal attachment verified by TC-03 boot with no scene-load error) | TC-11.log |
| TC-12 | AC 10 | headless | clean checkout of branch state | (1) `git diff --stat -- src/Bloomfall.Sim` AND `git diff 381be7a -- src/Bloomfall.Sim`; (2) `git diff --stat -- data`; (3) `git status --porcelain src/Bloomfall.Game/res/data`; (4) `dotnet build BLOOMFALL.sln`; (5) `dotnet test tests/Bloomfall.Sim.Tests`; (6) `dotnet test tests/Bloomfall.Game.Tests`; (7) `dotnet test tests/Bloomfall.Tool.Tests` | (1) **empty both** (sim untouched — determinism contract; HEAD is 381be7a so both diffs equal the uncommitted story diff); (2) empty (no data changes); (3) empty (SyncData copy target clean); (4) `Build succeeded. 0 Warning(s) 0 Error(s)`; (5) `Failed: 0, Passed: 284`; (6) `Failed: 0, Passed: 102`; (7) `Failed: 0, Passed: 57` | TC-12.log |
| TC-13 | AC 8 (CI half) | deferred — step 7 PR | step-7 PR pushed | After step 7 pushes `sdlc/M3a-003-25d-view-conversion`, check the CI `godot-boot` job (ubuntu-latest, Debug build, 15 s boot / 60 s scripted-loop caps, `SCRIPT ERROR` grep + required log lines) | Job green with `forward_plus` both keys. NOT locally executable (CI-only) — local neutrality already confirmed by TC-03/TC-04 (risk 1); record run URL + result in TC-13.log at step 7 | TC-13.log (filled at step 7) |

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| 1 — §10 decisions (D1–D4) in knowledge entry | TC-01 | File + four decision greps |
| 2 — forward_plus renderer; clean headless boot | TC-02, TC-03 | Both keys (desktop + mobile), zero `gl_compatibility` left; boot gate |
| 3 — Boot Node3D, Camera2D gone, Camera3D deferred fit | TC-05, TC-03, TC-10 | Text pins (tscn root, `Boot : Node3D`, no Camera2D, ortho + pitch-from-constant); boot-safety; visual angle (row pitch 21.8 px, grid top/bottom edges, background above grid) |
| 4 — MultiMesh ground, feature kinds, tint/rot port | TC-08, TC-10 | Pure core 5 tests incl. precedence boundary + kind counts; keep-green GridFeatureLayout/SoilTint/RotDecal; GUI feature-kind pixel differences |
| 5 — entity billboard sprites via guarded load | TC-09, TC-10 | 6 binding pins + 14 keep-green + 5 real sprite assets; GUI sprite on/off diff + march motion |
| 6 — ViewMath 3D mapping, exact picking, all 384 tiles | TC-06, TC-07, TC-04 | Pure 12 tests (round-trip, ray pins, sentinel, re-pin, resize pin) + 3 ClickScreenPx (incl. occupied/off-root rejections); runtime chain through live `_fit` + corners; scripted-loop mapper plant |
| 7 — HUD + DreamModal over 3D world | TC-11, TC-10 | Hud* filters + files untouched; GUI HUD pixels (labels/meter/label region) |
| 8 — headless gates + CI godot-boot | TC-03, TC-04, TC-13 | Local halves executable now; **CI half deferred to step 7 PR** (step 5 owns no commits) — recorded, not blocked |
| 9 — GUI screenshot 2.5D wave-1 march | TC-10 | Three-frame capture + PIL; re-verifies step 5's `ac9-wave1-2.5d.png` |
| 10 — no regressions | TC-12 (+ TC-11) | Sim/data/res-data diffs empty, build 0/0, suites 284/102/57; nearest-behavior regression = HUD/M3a-002 keep-green set |

ACs not separately covered: none. Harness gaps: no `--qa-script` (BACKLOG-005) →
live mouse interaction is covered by JXA injection (TC-10/TC-07 GUI) with the
headless `--qa-pick` equivalent always standing; GUI cases are best-effort — if no
display is available, record the reason and the headless equivalents stand.

## Out of scope

- Sprite coverage completion (M3a-005): corpse piles / projectiles / missing-frame
  entities render the unshaded placeholder quad by design — not a bug.
- Audio (M7-003 AudioDirector), performance/framerate (no FPS AC).
- DreamModal *interaction* (attachment + boot-safety only; untouched per scope).
- Soil-tint/HUD logic redesign (M3a-002 ports as-is; boundary pins 0.39/0.40 in TC-08).
- The Crown z-axis grid (post-MVP), Godot editor scene-authoring beyond the Boot.tscn
  root swap, wave-2+ content.
- Absolute-hue pins for MultiMesh albedos (lit materials + ×3 ambient compensation —
  difference/ordering-based criteria only).