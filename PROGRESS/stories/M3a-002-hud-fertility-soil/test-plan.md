---
story-key: M3a-002-hud-fertility-soil
step: 6
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: b38f8b2 + 876c68d8 + 5a76719a + 6af640ea
produced-at: 2026-12-24 13:40
---

# Manual Test Plan: M3a-002-hud-fertility-soil

View-layer story: HUD (wallets, giant fertility meter + band markers, wave/phase,
preview panel, 7-slot belt), soil tint band→hue, rot decals, Victory/Defeat overlays,
snapshot caching. Sim/data changes: ZERO. What manual QA adds over the 23 automated
facts in `tests/Bloomfall.Game.Tests`: the **actually rendered GUI** (meter band
markers, tint shift across bands, rot decals, overlay panels + back action) and the
**no-per-frame-retext** observation (AC 8), which automated snapshot-diff tests can't
prove at the node level.

## Environment contract

- **Branch:** `sdlc/M3a-002-hud-fertility-soil` @ b38f8b2. Story changes are
  **uncommitted** (step 7 owns the commit) — QA throwaway patches below live on top
  of them; remove ONLY the QA hook blocks when done. NEVER `git checkout --` the
  story files (that would wipe the uncommitted implementation).
- **Stale-assembly checklist (AC 3, every GUI case):**
  `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` → fresh Godot
  run (standalone; in-editor: Build → Reload Current Project first). A stale
  in-memory assembly is the #1 cause of false GUI verdicts.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`.
  Headless: `--headless .`; GUI: no flag (run from `src/Bloomfall.Game`).
- **macOS has no `timeout`:** every capped Godot run uses
  `cmd & pid=$!; sleep N; kill $pid` (exit 143 = expected SIGTERM, not a failure).
- **Harness:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`, state dump) is NOT
  available yet. Cases use current tooling: headless log greps, exact-filter
  `dotnet test` probes of the pure core, the throwaway QA hooks below, and GUI
  screenshots + PIL pixel checks. When BACKLOG-005 lands, TC-02/06/07 screenshot
  mechanics collapse into `--qa-screenshot`.
- **Test filters:** use exact `--filter FullyQualifiedName=Bloomfall.Game.Tests.<Class>`
  (substring filters over-match — M3-003 knowledge gotcha 6).
- **Seed:** Boot pins `Run(seed: 1234)` (Boot.cs:67); pure probes use
  `new Run(1234, GoldenDataDir)`. Determinism makes every case re-runnable.
- **Window/viewport:** no display override in project.godot → default 1152×648.
  QA hooks print the actual viewport size (`QA-VIEWPORT`); screen math below uses it.
- **Pixel checks:** `python3` + Pillow (`pip install pillow` if missing). Tolerances
  below absorb gamma/alpha-blend drift; criteria are difference- and ordering-based.
- **Evidence dir:** `PROGRESS/shared/M3a-002-hud-fertility-soil/evidence/`
  (`TC-NN.log`, `TC-NN.state.json`, `TC-NN.<name>.png`). Create before first run.

## Throwaway QA hooks (apply once, remove after evidence capture)

One patch block, user args after `--` (Godot convention, as `--scripted-loop`).

**`src/Bloomfall.Game/Ui/Hud.cs`:**

1. Fields: `private Button? _qaBackButton; private bool _qaBackFired; public int QaApplyCount;`
   — in ctor assign `_qaBackButton = backButton;`; in `Apply` increment `QaApplyCount`.
2. At the END of `Apply`, append:

```csharp
string[] qaArgs = OS.GetCmdlineUserArgs();
if (qaArgs.Contains("--qa-hud-dump"))
    GD.Print($"QA-HUD wallets={_sapLabel.Text}|{_compostLabel.Text}|{_sapLevelLabel.Text} " +
             $"wave={_waveLabel.Text} phase={_phaseLabel.Text} tick={_tickLabel.Text} " +
             $"fertility={_fertilityLabel.Text} " +
             $"preview={(_previewLabel.Visible ? "shown:" + _previewLabel.Text.Replace("\n", "\\n") : "hidden")} " +
             $"belt={string.Join("|", snapshot.Belt.Select(s => $"{s.Name}:{(s.CooldownSeconds > 0 ? $"{s.CooldownSeconds:F1}s" : "Ready")}{(s.Selected ? "*" : "")}")} " +
             $"overlay={HudModel.OverlayFor(snapshot.Phase).Kind}:{_overlayTitle.Text}");
if (qaArgs.Contains("--qa-back") && showOverlay && !_qaBackFired)
{
    _qaBackFired = true;
    GD.Print("QA-BACK pressed");
    _qaBackButton!.EmitSignal("pressed"); // fires the real Back button handler
}
```

(Needs `using System.Linq;` and `using Godot;` — both already present or add.)

**`src/Bloomfall.Game/Scenes/Boot.cs`** — in `_Ready`, after the `BeginWave()` call
and before the boot `GD.Print`, insert:

```csharp
string[] qa = OS.GetCmdlineUserArgs();
string? qaArg(string name) => qa.FirstOrDefault(a => a.StartsWith(name + "="), null)?
    .Substring(name.Length + 1);
if (qa.Contains("--qa-fertility"))
{
    double v = double.Parse(qaArg("--qa-fertility")!, System.Globalization.CultureInfo.InvariantCulture);
    _run.Sim.State.Fertility.Value = v;
    GD.Print($"QA-FERTILITY set={v} band={Bloomfall.Game.Ui.HudModel.MeterBand(v, _run.Sim.FertilityBands).BandIndex}");
}
if (qa.Contains("--qa-rot"))
{
    _run.Sim.State.CorpsePiles.Add(new Bloomfall.Sim.Entities.CorpsePile
    { Tile = new Vec2i(11, 8), Members = 1, AgeSeconds = 90.0 - TickClock.Dt });
    _run.Sim.Advance(TickClock.Dt); // CombatStep ages +Dt BEFORE CorpseDecaySystem → rot at (11,8)
    GD.Print($"QA-ROT tiles={_run.Sim.State.RotTiles.Count} last=(11,8)");
}
string? qaPhase = qaArg("--qa-phase");
if (qaPhase == "Victory") { _run.Sim.State.Phase = RunPhase.Victory; GD.Print("QA-PHASE=Victory"); }
if (qaPhase == "Defeat")
{
    _run.Sim.State.SapLevel = 0;
    _run.Sim.Advance(TickClock.Dt); // sim step 6: SapLevel <= 0 → Defeat (real transition)
    GD.Print($"QA-PHASE={_run.Sim.State.Phase}");
}
if (qa.Contains("--qa-tending"))
{
    for (int i = 0; i < 4000 && _run.Sim.Phase == RunPhase.Combat; i++)
        _run.Sim.Advance(TickClock.Dt);
    GD.Print($"QA-TENDING tick={_run.Sim.Tick} phase={_run.Sim.Phase}");
}
```

In `_Process`, append at the end (after `_hud.Refresh(...)`):

```csharp
string[] qaArgs = OS.GetCmdlineUserArgs();
if (qaArgs.Contains("--qa-apply-count") && _run.Sim.Phase == RunPhase.Tending)
{
    _qaCountFrames++;
    if (_qaCountFrames == 1) GD.Print($"QA-APPLY at-tending={_hud.QaApplyCount}");
    if (_qaCountFrames == 300) GD.Print($"QA-APPLY after-300={_hud.QaApplyCount}");
}
string? shot = qaArgs.FirstOrDefault(a => a.StartsWith("--qa-screenshot="), null)
    ?.Substring("--qa-screenshot=".Length);
if (shot is not null && ++_qaFrames == 30)
{
    GD.Print($"QA-VIEWPORT w={GetViewport().GetVisibleRect().Size.X} h={GetViewport().GetVisibleRect().Size.Y}");
    GetViewport().GetTexture().GetImage().SavePng(shot);
    GD.Print($"QA-SHOT saved {shot}");
    GetTree().Quit();
}
```

(fields: `private int _qaCountFrames; private int _qaFrames;`)

**Screen math for pixel checks** (viewport `w×h` from `QA-VIEWPORT`, default 1152×648):
grid world = 24×16 tiles × 64 px = 1536×1024; camera at (768, 512),
`zoom = min(w/1536, h/1024)` (Boot's fit); world→screen:
`screen = (world − (768, 512)) × zoom + (w/2, h/2)`. HUD CanvasLayer widgets are in
raw screen coords (no camera transform).

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | seed 1234; hooks applied; SyncData+build done | `cd src/Bloomfall.Game && Godot --headless . -- --qa-hud-dump & pid=$!; sleep 5; kill $pid`; grep last `QA-HUD` line | Line contains `wallets=Sap: 120\|Compost: 0\|Sap Level: 100` (three DISTINCT labels, M1-001) and `fertility=Fertility: 0.20 (band 1, ×1.25)` (0.2 → [0.2,0.4) first-match-wins) | TC-01.log |
| TC-02 | AC 1 | gui | seed 1234; stale-assembly checklist; hooks applied | GUI run: `Godot . -- --qa-screenshot=evidence/TC-02.meter.png & pid=$!; sleep 8; kill $pid`; PIL check on the png | Viewport 1152×648 (or recorded actual): white band-marker tick pixels (R,G,B ≥ 230) at screen x = 396 + boundary×360 → x ∈ {468, 540, 612, 684} (0.2/0.4/0.6/0.8 of full scale 1.0), y ∈ [12,40]; fill pixel at (432, 26) (0.2×360=72 px fill) is NOT white (fill color ≈ (0.30,0.45,0.20,0.85) → green-dominant); meter root spans x ∈ [396, 756] — "giant" ≥ 360 px wide | TC-02.meter.png + PIL output in TC-02.log |
| TC-03 | AC 2 | headless | seed 1234; hooks applied | (1) fresh boot `--qa-hud-dump` headless run (5 s kill); (2) `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName=Bloomfall.Game.Tests.HudLabelTests` | (1) `QA-HUD` line contains `wave=Wave: 1` and `phase=Phase: Combat` (honest passthrough; Boot BeginWave in _Ready) + `tick=Tick: <n>` present; (2) `Passed! Failed: 0, Passed: 5` (existing 4-tuple facts untouched) | TC-03.log |
| TC-04 | AC 3 | headless | seed 1234; hooks applied | (1) fresh boot `--qa-hud-dump` (Combat); (2) `--qa-tending --qa-hud-dump` (5 s may need 10 s — wave-1 clear unpinned, budget 4000 ticks); (3) `dotnet test ... --filter FullyQualifiedName=Bloomfall.Game.Tests.WavePreviewHudTests` | (1) `preview=hidden` (Q3: Combat hides); (2) `preview=shown:Wave: 2\nSap: +35\nvent_north: 8 cinderling\nvent_east: 2 cinderling` (heartwood.json wave-2 pin: 8N+2E, reward 35) and `QA-TENDING tick=<n> phase=Tending`; (3) `Passed: 4` (incl. Scouting wave-1 pin: 6 cinderling vent_north reward 30 + pressure flag formats) | TC-04.log |
| TC-05 | AC 4 | headless | seed 1234; hooks applied | (1) fresh boot `--qa-hud-dump`; (2) `dotnet test ... --filter FullyQualifiedName=Bloomfall.Game.Tests.ToolBeltHudTests` | (1) `belt=Sickle:Ready\|Prune Shears:Ready\|Graft Knife:Ready\|Lantern:Ready\|Wheelbarrow:Ready\|Rain Calling:Ready\|Seed Cache:Ready` — exactly 7 slots, data/tools.json array order, JSON display names, all Ready (fresh cooldowns 0, Run.cs:302), no `*` (SelectedToolId null, M1-004); (2) `Passed: 4` (order/cooldowns-from-state/frozen-in-Tending/selection) | TC-05.log |
| TC-06 | AC 5 | gui + headless | seed 1234; stale-assembly checklist; hooks applied | (1) `dotnet test ... --filter FullyQualifiedName=Bloomfall.Game.Tests.SoilTintTests`; (2) GUI run `-- --qa-fertility=0.2 --qa-screenshot=evidence/TC-06.band1.png`; (3) `--qa-fertility=0.6` → `TC-06.band3.png`; (4) boundary pair `--qa-fertility=0.39` → `TC-06.b039.png`, `--qa-fertility=0.4` → `TC-06.b040.png`; PIL medians over 12 soil sample points (tile centers x∈{2,3,4}, y∈{13,14,15} → screen via the world→screen formula) | (1) `Passed: 3` (9+ boundary pins, sim-multiplier sweep agreement, 5 distinct hues); (2–4) band1 vs band3 medians differ by |ΔR| ≥ 15 AND ordering flips: band1 sample R>G>B (hue #8b5a2b ≈ (139,90,43)), band3 sample G>R>B (hue #3e6b1f ≈ (62,107,31)); boundary pair 0.39 vs 0.40 medians differ by ≥ 8 in any channel (hue #8b5a2b vs #5c4a1e) — tint shifts AT band boundaries; GDD pins no exact hues, so no absolute-color pin | TC-06.band1.png, TC-06.band3.png, TC-06.b039.png, TC-06.b040.png + PIL output in TC-06.log |
| TC-07 | AC 6 | gui + headless | seed 1234; stale-assembly checklist; hooks applied | (1) `dotnet test ... --filter FullyQualifiedName=Bloomfall.Game.Tests.RotDecalTests`; (2) GUI run `-- --qa-rot --qa-screenshot=evidence/TC-07.rot.png` (hook: pile aged 90−Dt at (11,8) → one tick → rot tile); PIL: pixel at tile (11,8) center (world (736,544) → screen via formula) vs tile (12,8) center (world (800,544)) | (1) `Passed: 2` (one deduped decal per tile; sim-driven aged-pile → RotTile → decal, threshold 90 s from data/fertility.json); (2) log shows `QA-ROT tiles=1 last=(11,8)`; the two pixels differ by ≥ 10 in any channel; rot pixel R>G>B with R ∈ [70,130] (RotColor (0.38,0.32,0.14) opaque ≈ (97,82,36), tolerances absorb gamma/blend) — decal visibly distinct from surrounding tinted soil | TC-07.rot.png + PIL output in TC-07.log |
| TC-08 | AC 7 | headless + gui | seed 1234; hooks applied | (1) `dotnet test ... --filter FullyQualifiedName=Bloomfall.Game.Tests.OverlayHudTests`; (2) headless `-- --qa-phase=Victory --qa-hud-dump` (5 s kill); (3) headless `-- --qa-phase=Defeat --qa-hud-dump`; (4) headless `-- --qa-phase=Defeat --qa-back --qa-hud-dump` (10 s kill); (5) GUI `-- --qa-phase=Victory --qa-screenshot=evidence/TC-08.victory.png` | (1) `Passed: 4` (phase mapping, SapLevel≤0 Defeat via real sim step 6, Victory phase pin Q4, wave-12 no-reward golden pin); (2) `overlay=Victory:Victory — the Heartwood blooms`; (3) `overlay=Defeat:Defeat — the Heartwood withered` (QA-PHASE=Defeat via real drain); (4) log contains `QA-BACK pressed` AND `Bloomfall boot — run seeded` appears ≥ 2 times (ReloadCurrentScene re-ran Boot._Ready — the minimal back action, Q6); (5) png exists, non-trivial size (> 10 KB), overlay shade darkens frame | TC-08.victory.png + TC-08.log |
| TC-09 | AC 8 | headless | seed 1234; hooks applied | (1) `dotnet test ... --filter FullyQualifiedName=Bloomfall.Game.Tests.HudSnapshotTests`; (2) headless `-- --qa-tending --qa-apply-count` (15 s kill — Tending reached, then 300 frames observed) | (1) `Passed: 2` (identical snapshots → no update; any field change → update); (2) log contains BOTH `QA-APPLY at-tending=<n>` and `QA-APPLY after-300=<n>` with **equal values** — during parked Tending the sim does not advance (Tick frozen), the snapshot never changes, and `Hud.Apply` runs zero extra times over 300 frames: value-change-only updates, no per-frame re-text/allocation churn at the node level | TC-09.log |
| TC-10 | AC 9 | headless | clean build | `dotnet test tests/Bloomfall.Game.Tests` (full suite) | `Passed! Failed: 0, Passed: 79` — the entire HUD core (HudModel/wallets/meter/preview/belt/tint/rot/overlay/snapshot + HudLabelTests) runs with NO scene tree and no Godot runtime (M0-003 pattern); any Godot-node leak into the core would crash this | TC-10.log |
| TC-11 | AC 10 | headless | clean checkout of branch state | (1) `dotnet build BLOOMFALL.sln`; (2) `dotnet test tests/Bloomfall.Sim.Tests`; (3) `dotnet test tests/Bloomfall.Tool.Tests`; (4) `dotnet run --project tools/SyncData`; (5) headless boot 5 s kill; (6) scripted-loop `Godot --headless . -- --scripted-loop` 20 s kill; (7) optional state dump: throwaway fact writing `RunCheckpoint.CaptureJson(new Run(1234, GoldenDataDir))` to `TC-11.state.json` | (1) `Build succeeded. 0 Warning(s) 0 Error(s)`; (2) `Failed: 0, Passed: 284`; (3) `Failed: 0, Passed: 57`; (4) sync completes; (5) log has `Bloomfall boot — run seeded, phase=Combat` + ≥ 2 `Bloomfall sim tick — tick=` lines, ZERO canaries (`SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`), exit 143; (6) log has `Bloomfall scripted loop — planted (11,8) ok=True`, `Ready issued (ok=True)`, and the CI contract line **`Bloomfall scripted loop — wave 2 active`**, zero canaries; (7) state JSON parses, `schemaVersion: 1`, RunState present (serializability intact — view added no non-serializable state) | TC-11.log, TC-11.state.json |

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| 1 — economy + giant meter w/ data bands | TC-01, TC-02 | Labels/readout headless; band-marker geometry + fill GUI pixels |
| 2 — wave/phase labels retained | TC-03 | HudLabelTests 5 facts untouched + honest passthrough dump |
| 3 — preview Scouting/Tending vs heartwood.json | TC-04 | Combat-hidden (Q3), Tending wave-2 pin GUI-side; Scouting wave-1 + pressure via pure probe (Scouting preview only reachable in pure tests — Boot BeginWave in _Ready, eval note 2) |
| 4 — belt order/cooldowns/selection | TC-05 | Order/names/Ready headless dump; selection + frozen-in-Tending via pure probes |
| 5 — band→tint, boundary shifts | TC-06 | Pure 9-pin sweep + GUI shift at boundaries incl. 0.39/0.40 pair; no absolute hue pin (Q5) |
| 6 — rot decals | TC-07 | Pure projection + sim-driven aging + GUI decal pixel |
| 7 — Victory/Defeat overlays + back | TC-08 | Pure mapping + both overlays + real Defeat drain + back-reload (boot line ≥ 2) |
| 8 — value-change-only updates | TC-09 | Pure snapshot diff + GUI/headless apply-count equality in Tending |
| 9 — pure headless core | TC-10 (+ all probes) | Full suite, no scene tree |
| 10 — no regressions | TC-11 | Build + 3 suites + SyncData + boot + scripted-loop gate |

ACs not separately covered: none. Harness gaps noted: no `--qa-script` input
synthesis (BACKLOG-005) → belt hotkey selection and live input-driven states are
covered by pure probes (InputMapper/ToolBeltHudTests) instead of GUI interaction;
GUI cases are best-effort — if no display is available, record the reason and the
headless equivalents (TC-01/03/04/05/08/09/10/11) still stand.

## Out of scope

- Audio (M7-003 owns AudioDirector).
- ARCH §4.3 HUD remainder: sample rack (6 slots), Feral chips + count (C.7), Tree
  Mood indicator — M7-002 (Q1 ruling).
- DreamModal behavior (untouched this story); Dream B feral-cap chip (M5).
- Menu/grove shell + real overlay navigation (M7-002; Q6 — back = scene reload only).
- Production sprite art for soil/rot (placeholder hues/quads; M7-002).
- Full 12-wave run to live Victory (Q4: phase pin + sim-tested terminality).
- Performance/framerate (no FPS AC in this story).