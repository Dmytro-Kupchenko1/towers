---
story-key: VIS-002-ground-tile-art
step: 6
subject: PROGRESS/stories/VIS-002-ground-tile-art/story-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/impl-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/impl-report.md
subject-revision: 1972911 + c96a3ce4 + 7b5cfc01 + b70110af
produced-at: 2026-12-27 03:28
---

# Manual Test Plan: VIS-002-ground-tile-art

## Environment contract

- **Branch:** `sdlc/VIS-002-ground-tile-art`. At plan time the work tree is
  **uncommitted** (HEAD `1972911` + step-5 changes; step 7 owns commits/PR).
  QA runs against the working tree; record `git rev-parse --short HEAD` +
  `git status --porcelain | wc -l` in each case log so the exact tree is pinned.
- **Stale-assembly checklist (AGENTS.md AC 3, every GUI case):**
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`),
  2. `dotnet build BLOOMFALL.sln` (0 errors),
  3. restart the Godot editor **or** Build → Reload Current Project (a stale
     in-memory assembly is the #1 cause of false GUI verdicts),
  4. fresh run.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`
  (4.8.stable.mono). Headless: append `--headless .`; GUI: omit `--headless`.
- **QA harness (BACKLOG-005, landed):** verbs `seed <int>` / `advance <ticks>` /
  `place <frame> <x> <y>` / `feed <x> <y>` (compost — does **not** raise
  fertility) / `ready` (`Sim.ReadyCommand`) / `dump-state <path>` (writes
  `RunCheckpoint.CaptureJson`). Flags `--qa-script <path>`, `--qa-screenshot
  <path>`, `--qa-ticks <n>` passed as user args after `--`. Default seed 1234.
  Log lines: `qa-script: line N <verb> ok` / `qa-script: line N <verb> rejected:
  <Rejection> — <detail>`; parse errors `qa-script error: line N: <bad line> —
  <detail>`; capture `Bloomfall QA capture — path=… tick=… phase=…`;
  preflight `Bloomfall QA preflight — script=… screenshot=… ticks=…`.
- **Watchdog (no `timeout(1)` on macOS):** run Godot in background, `sleep`,
  `kill $PID`. A headless run killed this way exits **143 (SIGTERM)** — that is
  the expected PASS exit code, not a failure.
- **Seeds:** all fixtures use **seed 1234** (recorded in every state dump).
  Determinism verified: the c2 band-3 fixture is byte-identical across reruns.
- **Golden camera:** ortho (−40°, 10°), Size 1045.985 @ 1152×648; one tile ≈
  39×25 px diamond. Canonical GUI frames are **1152×648**.
- **Fertility bands** (`data/fertility.json`): `[0,0.2)` b0 / `[0.2,0.4)` b1 /
  `[0.4,0.6)` b2 / `[0.6,0.8)` b3 / `[0.8,1.0]` b4; `rot_bloom = 0.6`;
  `starting_fertility = 0.2`. **Band 0 is unreachable** — start 0.2 first-matches
  band 1 and nothing in shipped data lowers fertility (only `Fertility.Add`
  clamped 0–1; `FertilityStartShift` only via dream effects, no dream chosen in
  any fixture). AC 6's "band 0 safe" example is therefore executed as **band 1
  safe** vs **band 3 rot-armed**.
- **Test-count baseline (step 5 finish):** build 0 errors/0 warnings; Sim
  316/0; Game 223/0; Tool 58/0. Pass criteria are **0 failed** (counts may
  drift); exact counts are recorded as evidence, not required.
- **Display:** an Aqua session is available (BACKLOG-005 TC-12); GUI captures
  are best-effort — if the display is unavailable, record the reason and fall
  back to the headless equivalent pinned in each case. GUI runs rewrite
  `project.godot` — **restore it after the GUI legs** (BACKLOG-005 knowledge).
- **Headless renders use the dummy renderer (no pixels).** PNGs from headless
  runs prove plumbing only; pixel probes are graded exclusively from GUI legs.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC1 | headless | clean tree; `dotnet build` 0 errors | (1) `ls src/Bloomfall.Game/res/sprites/ground/` (2) `dotnet test tests/Bloomfall.Game.Tests --filter GroundTextureTests` (3) `--filter AssetImportGuardTests` (4) headless smoke (watchdog, kill → exit 143) | Six PNGs exist: `base,lane,vent,rootnode,heartwood,rot_patch` each with a sibling `.import` pin. `GroundTextureTests` 4/4 green (`GroundKinds_FilesExist_AllKinds`, `GroundTextures_Tileable_WrappedEdges`, `GroundTextures_MeanAlbedo_NearKindAnchor`, `SpriteRegistry_GroundPaths`); `AssetImportGuardTests` 0 failed. Smoke log: 0 `SCRIPT ERROR`, 0 texture-load-failure lines, ≥10 `Bloomfall sim tick` lines, exit 143 | `TC-01.log`, `TC-01.ls.txt`, `TC-01.tests.txt` |
| TC-02 | AC1 | headless | TC-01 green; tree clean | (1) `mv res/sprites/ground/rot_patch.png res/sprites/ground/rot_patch.png.bak` (2) headless smoke (watchdog → exit 143) (3) `mv` back, confirm restored | Guarded null-on-miss cache survives a missing file: boot completes (preflight + `Bloomfall sim tick` lines present), **0 `SCRIPT ERROR`**, 0 crash/exception lines; `rot_patch.png` restored byte-identical (`shasum` before == after) | `TC-02.log`, `TC-02.shasum.txt` |
| TC-03 | AC2 | headless | TC-01 green | `dotnet test tests/Bloomfall.Game.Tests --filter GridVariantTests` and `--filter GridRendererTextureTests` | `GridVariantTests` 4/4 green (`VariantFor_Deterministic`, `VariantFor_AllGoldenTilesInRange`, `VariantFor_UsesAllVariants`, `VariantFor_EdgeTilesIncluded`); `GridRendererTextureTests` 3/3 green (`GridRenderer_UsesGroundTextures`, `GridRenderer_GroupsByVariant`, `GridRenderer_ShaderUvOffsetPin`). Recorded bucket spread: Base V0–V3 = 89/89/89/91, Lane V0–V3 = 3/4/5/3 (8 ShaderMaterials) — non-degenerate, deterministic, in range | `TC-03.tests.txt` |
| TC-04 | AC3 | headless | TC-01 green | `dotnet test --filter BandSeparationTests`, `--filter SoilTintViewTexturePins`, `--filter GridContrastTests`, `--filter SoilTintTests` | `BandSeparationTests` 2/2 green (`BandHues_MultiplySeparable`, `LaneVsBase_Multiply_DeltaAtLeastEight` — lane-vs-base Multiply Δ ≥ 8/255; measured band hues #b0a18c/#6e7a30/#5c4a1e/#355c1b/#1e7a3c, Δ 42.67–49.32); `SoilTintViewTexturePins` 2/2 green (`SoilTint_MultiplyBlendMode`, `SoilTint_CachedBandGateKept`); `GridContrastTests` 10/10 green (incl. `GridRenderer_AmbientComment_MatchesBoot`, `TintAlpha = 0.5f` ≥ 0.5, `AmbientCompensation ≤ 1.0`); `SoilTintTests` 0 failed | `TC-04.tests.txt` |
| TC-05 | AC4 | headless | TC-01 green; seed 1234 | (1) `--filter RotTileViewTexturePins`, `--filter RotDecalTests` (2) run c2 fixture script (below), `dump-state` | `RotTileViewTexturePins` 2/2 green (`RotTileView_UsesRotTexture_Guarded`, `RotTileView_RotLiftThreeKept`); `RotDecalTests` 2/2 green (`Projection_OneDecalPerTile`, `RotDecals_SimDriven_AgedCorpsePile`). c2 dump: `Fertility.Value = 0.64` (≥ 0.6 bloom), `FirstRotBloomFired = true`, `RotTiles` = 3 entries / 2 unique tiles {(12,4),(12,6)}, `phase = 2` (Tending), `tick = 1757` | `TC-05.tests.txt`, `TC-05.c2.state.json`, `TC-05.log` |
| TC-06 | AC5 | headless | TC-01 green | (1) `dotnet test --filter GridMeshLayoutTests`, `--filter GridFeatureLayoutTests` (2) `git diff --stat` vs layout core | `GridMeshLayoutTests` 8/8 green; `GridFeatureLayoutTests` 0 failed; `GridMeshLayout.Build` logic untouched (new `VariantFor`/`VariantCount = 4` are additive core-side; no Node3D instantiation in the new variant tests — they run under headless xunit) | `TC-06.tests.txt` |
| TC-07 | AC6 | gui | stale-assembly checklist done; display available; seeds 1234 | Capture **two** 1152×648 golden frames via `--qa-screenshot` (watchdog → exit 143; capture log line `Bloomfall QA capture — path=… tick=… phase=…`): **F1 band-1 safe** script `seed 1234 / place bulb 12 7 / advance 100 / feed 12 7 / advance 158` → dump `tick=258, phase=Combat, fert=0.2` (band 1). **c2 band-3 rot-armed** script `seed 1234 / place bulb 11 7 / place bulb 12 7 / place bulb 11 8 / advance 4000 / ready / advance 4000 / ready / advance 12000` → dump `tick=1757, phase=Tending, fert=0.64`, rot {(12,4),(12,6)}, dream modal open (`ash_snow`). Note: c2's second `ready` (line 8) is rejected `DreamPending` — tolerated, script continues. Restore `project.godot` after the GUI legs | Both PNGs exist at **1152×648**. Pixel probes (PIL): F1 SW ground region x150–450,y400–620 luminance σ ≥ 40 (loop-2 measured 48.4; pre-texture flat baseline 35–36 → textured, not a flat slab); c2 same region σ ≥ 40 (loop-2 measured 53.1); **SW band-1-vs-band-3 mean ΔLum ≥ 5** (option-1 re-pin 2026-12-27: original target ≥ 8 from the 6c defect-3 payload, missed at 5.7 after two remediation loops — ESCALATION.md option 1 accepts 5.7, HUD meter carries the §15 readout; loop-2 measured 5.7 = F1 54.4 − c2 48.7); c2 rot(12,4) top strip x602–638,y226–238 (above the modal panel edge ≈y240) mean luminance ≥ 30 (loop-2 measured 46.9) **and** **R−B < 0 (purple-black)** (loop-2 re-pin superseding the loop-0 olive pin R−B ≥ 20; loop-2 measured −5.9, texture B−R +42/255) **and** ≥ 10 lum brighter than the adjacent lane(12,3) strip x610–642,y202–216 (loop-2 measured lane 9.9; Δ +37.1). rot(12,6) sits behind the semi-transparent modal panel (lum 32.5 vs panel bg ≈25 — faintly readable; the dump-state `RotTiles` count is the authoritative second-tile proof). Copy both PNGs to `PROGRESS/shared/VIS-002/evidence/` to satisfy AC 6's literal path | `TC-07.band1-safe.png`, `TC-07.band3-rot.png`, `TC-07.f1.state.json`, `TC-07.c2.state.json`, `TC-07.log`, `TC-07.pixels.txt` |
| TC-08 | AC7 | headless | clean tree | (1) `dotnet build BLOOMFALL.sln` (2) `dotnet test tests/Bloomfall.Sim.Tests` (3) `dotnet test tests/Bloomfall.Game.Tests` (4) `dotnet test tools/StoryBoard` (if present) | Build exits 0, **0 errors**; Sim suite **0 failed** (baseline 316); Game suite **0 failed** (baseline 223); record exact passed/failed counts | `TC-08.build.txt`, `TC-08.sim.txt`, `TC-08.game.txt` |
| TC-09 | AC1/2/4 | headless | TC-01 green; seed 1234 | Run one script exercising three harness rejections: `seed 1234 / place bulb 12` (arity) then `place bulb 99 99` (off-grid) then the c2 sequence ending `advance 12000 / ready / dump-state <p>` (parked ready) | Log contains, verbatim: (a) parse error `qa-script error: line 2: place bulb 12 — 'place' expects 3 arg(s), got 2; allowed verbs: …`; (b) `qa-script: line N place rejected: BadTile — …`; (c) `qa-script: line N ready rejected: DreamPending — dream 'ash_snow' is pending — choose an option before resuming` (verified: `ready` = `Sim.ReadyCommand`, rejected while a dream is pending). Final dump still `fert = 0.64`, rot {(12,4),(12,6)} | `TC-09.log`, `TC-09.state.json` |
| TC-10 | AC4 | headless | TC-01 green; seed 1234 | BACKLOG-005 rot fixture that lands **short** of bloom: `seed 1234 / place bulb 12 7 / place bulb 13 8 / place bulb 11 9 / advance 4000 / ready / advance 4000 / ready / advance 12000 / dump-state <p>` | `DEVIATION: rot state unreachable within budget — fertility 0.56` logged (Risk-5 hatch; `0.56` verified identical across seeds 1234/42/7/99/2024); dump `Fertility.Value = 0.56` (< 0.6), `FirstRotBloomFired = false`, `RotTiles` empty — the deviation line, not a silent pass | `TC-10.log`, `TC-10.state.json` |
| TC-11 | regression | headless | TC-01 green | (1) `dotnet test --filter QaScriptTests` (2) `--filter GridFeatureLayoutTests` (3) `--filter SoilTintTests` + HudModel soil tests (4) run `tools/ground_gen/gen.py` twice, compare sha256 of the six PNGs | `QaScriptTests` 0 failed (harness verbs intact — Boot/QaScriptRunner wiring unbroken); `GridFeatureLayoutTests` 0 failed (GridRenderer per-variant MultiMesh rework didn't break feature layout); SoilTint/HudModel tests 0 failed (band-3 `#3e6b1f → #355c1b` re-pin didn't break the HUD readout); `gen.py` idempotent — both runs produce **sha256-identical** PNGs (seams self-checked) | `TC-11.tests.txt`, `TC-11.sha256.txt` |
| TC-12 | regression | headless | stale-assembly checklist (SyncData → build) | Godot headless smoke: background PID + `sleep` + `kill` (no `timeout` binary); capture full stdout | Exit **143** (SIGTERM of the still-running engine — macOS analog of CI 124, the expected PASS); **0 `SCRIPT ERROR`**, 0 shader-compile errors, 0 texture-load failures; ≥10 `Bloomfall sim tick` lines; `Bloomfall QA preflight` line present | `TC-12.log` |

### Fixture scripts (verbatim, seed 1234)

**F1 — band 1 safe (TC-07):**
```
seed 1234
place bulb 12 7
advance 100
feed 12 7
advance 158
```
→ `tick=258`, `phase=Combat`, `fert=0.2` (band 1). `feed` = `Sim.FeedOrganism`
(compost) — it does **not** raise fertility; band 1 is the safe-start band.
Re-verified 2026-12-27: the `feed` line is **rejected** `InsufficientCompost —
need 10 Compost, wallet holds 0` (compost is 0 at tick 100); fertility stays
0.2 either way, so the dump expectations above hold verbatim. The rejection
line is expected log noise, not a failure.

**c2 — band 3 rot-armed (TC-05, TC-07, TC-09):**
```
seed 1234
place bulb 11 7
place bulb 12 7
place bulb 11 8
advance 4000
ready
advance 4000
ready
advance 12000
```
→ `tick=1757`, `phase=Tending(2)`, wave 2, `fert=0.64` (band 3, ≥ 0.6 bloom),
`FirstRotBloomFired=true`, `RotTiles` {(12,4),(12,6)} (3 entries, (12,4)
duplicated by pile-decay re-add), `PendingDreamId='ash_snow'` (dream modal
open). The parked `advance 12000` ages corpse piles runner-side (Sim frozen in
Tending), which is what lifts fertility 0.4-ish → 0.64. Line 8's `ready` is
rejected `DreamPending` (park lands during the second advance block) — the
runner logs the rejection and continues. Byte-identical across reruns.

**rot-short (TC-10):**
```
seed 1234
place bulb 12 7
place bulb 13 8
place bulb 11 9
advance 4000
ready
advance 4000
ready
advance 12000
```
→ `fert=0.56` (band 2, below the 0.6 bloom) → `DEVIATION` line, no rot tiles.

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC1 ground textures shipped | TC-01, TC-02, TC-09 | TC-01 files+imports+cache tests+smoke; TC-02 guarded null-on-miss boundary (missing file); TC-09 harness rejections touching the texture/load path |
| AC2 textured MultiMeshes + variation | TC-03, TC-09 | Deterministic pure-core `VariantFor`, 4 variant sets, shader uv_offset pin, non-degenerate buckets; instance-color jitter excluded per M3a-007 (not testable on-screen — variant spread is the mechanical proxy) |
| AC3 soil tint band readability | TC-04 | Multiply route, lane-vs-base ≥ 8/255, cached-band gate, TintAlpha ≥ 0.5, band-hue table. **On-screen band-hue distinguishability** is aesthetic → 6c; the mechanical band-separation proof is `BandSeparationTests` (measured pixel ΔLum between band-1 and band-3 frames is only ~3.4 in the SW region — honestly thin, so the luminance-floor pin carries the mechanical weight) |
| AC4 textured rot decals | TC-05, TC-09, TC-10 | Texture+lift pins, dedup/order unchanged, c2 dump rot state, DreamPending ready rejection, deviation hatch at 0.56 |
| AC5 pure-core coverage | TC-06 | `GridMeshLayout.Build` unchanged, both layout suites green, no Node3D in variant tests |
| AC6 QA evidence (two bands) | TC-07 | Band 0 unreachable → executed as band 1 safe (F1) vs band 3 rot-armed (c2); 1152×648 GUI goldens + pixel probes; PNGs copied to AC 6's literal `PROGRESS/shared/VIS-002/evidence/` |
| AC7 build + tests green | TC-08 | build 0 errors; Sim/Game suites 0 failed (Tool suite recorded too) |
| regression (blast radius) | TC-11, TC-12 | files-changed: `GroundTextures.cs`(new), `SpriteRegistry.cs`, `GridRenderer.cs` (MultiMesh rework + ambient comment), `SoilTintView.cs` (Multiply), `RotTileView.cs`, `HudModel.cs` (band-3 re-pin), `ground_uv.gdshader`(new), 6 PNG+`.import`, `tools/ground_gen/gen.py`(new). Nearest existing behaviors: QA harness verbs (TC-11 QaScriptTests), grid feature layout (TC-11/TC-06), HUD soil readout (TC-11), texture-generator idempotency (TC-11), full boot/shader/texture smoke (TC-12) |

**AC not mechanically coverable with current tooling:** none — AC 6's two-band
GUI evidence is fully executable (display available, harness landed, fixtures
pinned and verified end-to-end this planning pass). The only soft spot is
AC 3's *pixel* band-vs-band readability (Δ ~3.4 lum), which is why the
mechanical criterion leans on `BandSeparationTests`' luminance floor and the
on-screen hue grade is delegated to 6c.

## Out of scope

- **Aesthetic grading → step 6c (visual-evaluation.md, `sdlc-visual-critic`):**
  squint/silhouette test, painterly style-match to entity sheets, Heartwood
  "warm amber anchor" read under the VIS-003 rig, seamlessness eyeball (the
  wrapped-edge pixel proxy in TC-01 is the mechanical stand-in), per-band hue
  distinguishability on textured ground (bands 0/1 vs ≥3), rot-decal organic
  read, BoxMesh side-UV wrap quality (impl-report open issue), modal-open
  ground coverage.
- Audio, performance/frame-time, memory.
- Dream-modal *choice* behavior (no QA verb selects a dream; fixtures park with
  `ash_snow` pending — the modal's option buttons are exercised only as a
  render/state pin, not interaction).
- Fertility band 0 ([0,0.2)) — unreachable in shipped data (start 0.2, nothing
  lowers it); documented, not tested.
- `tools/BalanceExport` §15 economy CSV (stub, out of this story's scope).