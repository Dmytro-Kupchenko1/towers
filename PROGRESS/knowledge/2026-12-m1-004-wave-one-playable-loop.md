# Knowledge — M1-004 wave-1 playable loop (2026-12-21)
verified-on: 2026-12-21

Story: M1-004-wave-one-playable-loop (branch sdlc/M1-004-wave-one-playable-loop,
step 5 complete; PR lands at step 6).

Reusable learnings:

1. **D1 billboard sprites are resolved as static `res://` paths, not scene
   instances** (ARCHITECTURE §10 Q2 reading): `SpriteRegistry.PathFor(kind, id,
   stage)` is pure string math; `SpriteTextures` does the guarded
   `ResourceLoader.Exists/Load` once per key and returns null on miss so Node
   wrappers fall back to placeholder rects instead of crashing the headless
   boot (CI greps SCRIPT ERROR). Frames use stage-suffixed stems
   (`bulb_s0`), enemies unsuffixed (`cinderling`) — the stem convention is
   shared with `tools/sprite_cut/cut.py` output filenames and
   `OrganismView.SpriteKey` (`"{frameId}_s{stage}"`).
2. **Sprite cell convention: 96×96, bottom-center anchored at the tile center.**
   `DrawTexture(tex, new Vector2(-48, -96), Colors.White)` in `_Draw`; the cut
   script normalizes every sprite into a 96×96 transparent cell with a 4 px
   pad (story-plan D4). Tile size stays 64 px (ViewMath.TileSizePx) — sprites
   deliberately overhang the tile upward.
3. **Sprite cut pipeline**: `tools/sprite_cut/cut.py` (python3 + Pillow only —
   no ImageMagick on this machine). Committed region table in the script maps
   sprite → (sheet, x, y, w, h) on the two 2688×1512 concept sheets
   (`assets/Organism_Frames.jpeg`: 5 frame columns × 4 stage rows, top row =
   stage 0; `assets/The_Ashen_Basic_Roster.jpeg`: bottom row = full bodies,
   cinderling = 1st ember quadruped, husk = 2nd stone golem). Crop → flat-bg
   trim (tol 28) → 96×96 normalize → PNG. Deterministic: two runs give
   byte-identical sha256s. Risk 2 materialized: generous boxes caught row-2
   neighbors and adjacent roster enemies — tighten widths after eyeballing,
   don't trust first-pass boxes.
4. **Boot-side kickoff is the sanctioned pattern** (Risk 3 deviation, M1-001
   knowledge #2 precedent): no WaveDirector until M3-002, so Boot sets
   `State.Phase = RunPhase.Combat; State.Wave = 1;` in `_Ready`. The sim's
   existing Combat machinery (spawn releases, sap trickle, planting phase
   gate) then runs as-is; HUD shows an honest `Wave: 1`.
5. **Wave reward gate approximation** (Risk 7): `SpawnQueue` exposes no pending
   query (only `VentTile` + `ReleaseDue`), so Boot derives
   `lastDueTick = (count−1) × spawn_interval_ticks` from
   `data/waves/heartwood.json` via `WaveRewardGate.ParseWave1Schedule` (wave 1
   pin: 6 × cinderling, interval 30 → 150) and tracks `everSpawned` by
   observing `State.Enemies` becoming non-empty. One-shot
   `Sim.GrantWaveReward(1)` (+30 Sap) when the gate first goes true. When M3-002
   lands the real director, replace the derivation, keep the gate shape.
6. **Husk is sprite-only until M3b** (Risk 6): cut and registered, but
   `data/enemies.json` carries no husk stats, so it never spawns in M1. Same
   guarded-load path means adding stats later needs no view changes.
7. **Click-to-plant chain**: `_UnhandledInput` left click →
   `GetGlobalMousePosition()` → `ViewMath.TileFromWorld` (floor px/64) →
   `Sim.PlantOrganism(new GameCommandPlantOrganism(tile, "bulb", ["thorn"]))`.
   Rejections surface the sim's own detail string (`PlantOutcome.Detail`) in
   the HUD hint line — no duplicated validation in the view layer. The golden
   map's root ring is [[11,7],[12,7],[13,7],[11,8],[13,8],[11,9],[12,9],[13,9]]
   around heartwood (12,8); the [11,8]+[13,8] pair feeds the (12,7) pile merge
   pinned in WaveOneLoopTests (no D5 fallback needed).
8. **Empirical wave-1 pins superseded evaluator predictions**: predicted deaths
   ~105/164/188 and leaks ~249/279/309 with SapLevel 94; actuals (Cycle 1,
   pinned in `WaveOneLoopTests`): spawns [1,30,60,90,120,150], kills at
   (100,(12,5)), (160,(12,6)), (215,(12,7)), (276,(12,7)), leaks (249,2),
   (309,2), SapLevel 96, wallet 40 (trickle never crosses 1.0 in 5.67 s).
   Always pin empirical values, not predictions.

9. **GUI QA clicks: System Events `click at` never reaches Godot windows**
   (found in retroactive step-6b QA, 2026-12-21). AppleScript/System Events
   posts to the wrong event sink for Godot's window; inject raw CoreGraphics
   mouse events via JXA instead (`osascript -l JavaScript`:
   `$.CGEventCreateMouseEvent(NULL, kCGEventLeftMouseDown/Up, point, 0)` +
   `$.CGEventPost(kCGHIDEventTap, evt)`). Also calibrate tile→screen coords
   from a live screenshot before clicking — the plan's root-ring tiles
   (11,8)/(13,8)/(10,8) needed a remap against the actual viewport offset.
   GUI verdicts stayed best-effort with headless equivalents backing each.
