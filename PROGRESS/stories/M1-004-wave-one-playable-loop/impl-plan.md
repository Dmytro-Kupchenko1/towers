---
story-key: M1-004-wave-one-playable-loop
step: 3
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/story.md + PROGRESS/stories/M1-004-wave-one-playable-loop/story-plan.md + PROGRESS/stories/M1-004-wave-one-playable-loop/story-evaluation.md
subject-revision: 19c7989 + 0e80ca52 + 65786416 + 21343e96
produced-at: 2026-12-21 20:41
---

# Implementation Plan: M1-004-wave-one-playable-loop

Grounded against the repo at `19c7989`. Key verified surfaces:

- `ViewSync` (pure core, keyed by `Enemy.Id`) + `ViewSyncNode`/`EnemyViewNode` (Node2D
  wrappers) + `ViewPool<T>` + `ViewMath` (TileSizePx = 64, `TileCenter`,
  `EnemyRenderPosition`) — the M0-003 pattern all new view code follows.
- `Sim.PlantOrganism(GameCommandPlantOrganism)` — phase gate (Combat/Tending only),
  validation order phase → frame → organs → root node → occupancy → sockets → sap cost,
  `PlantOutcome(bool Ok, PlantRejection, string? Detail)` (`Sim.cs:94-172`).
- `Sim.GrantWaveReward(int wave)` exists (`Sim.cs:78`, table-driven +30 for wave 1);
  `SpawnQueue` exposes only `VentTile` + `ReleaseDue(long)` — **no pending/exhausted
  query** (evaluator note confirmed).
- `RunState`: `Phase`, `Wave`, `Sap` (wallet, `Amount`), `SapLevel` (100, map-sourced),
  `Enemies`, `Organisms`, `Projectiles`, `CorpsePiles` — all serializable lists.
- Corpse merge (`Sim.cs:398-409`): solo entry per death; entries within Chebyshev ≤ 1 of
  the trigger tile merge into one pile at the trigger tile when members-inclusive ≥ 3;
  age = `Max` on merge (docstring "min" is the known NIT, M1-003 knowledge #3).
- `HudLabels.Format(sapLevel, wave, tick)` + `Hud.Refresh(run)` (Ui/Hud.cs);
  `HudLabelTests` exists in Game.Tests.
- `CombatTests.MakeCombatRun`/`MakeTempDataRoot` (Sim.Tests) — the golden-data Run +
  full-catalog-copy helper pattern to reuse (M1-002 knowledge #1).
- Concept sheets confirmed 2688×1512 JPEG (`assets/Organism_Frames.jpeg`,
  `assets/The_Ashen_Basic_Roster.jpeg`); python3 + PIL available; `res/` is **not**
  gitignored (`.gitignore` commits `res/data`; M0-003 knowledge #3's "res/ gitignored"
  line is stale per the evaluation) — sprites under `src/Bloomfall.Game/res/sprites/`
  can be committed.
- CI: build-test (both suites) + data-sync + sha256-pinned `godot-boot` headless job.

## Criterion → test map

| AC | Test(s) | Where |
|---|---|---|
| 1 — defended wave-1 loop completes | `WaveOneLoopTests.DefendedWaveOne_Completes_WithPinnedReleaseKillLeakTicks` | Sim.Tests |
| 1 — determinism holds | `WaveOneLoopTests.SameSeed_DoubleRun_IdenticalState` | Sim.Tests |
| 2 — merged corpse pile ≥3 | `WaveOneLoopTests.MergedCorpsePile_Forms_AtTriggerTile` (same scenario, pinned pile state) | Sim.Tests |
| 3 — view sync cores (organisms/piles/projectiles/enemies) | `ViewSyncEntityTests.OrganismViews_KeyedPerTile_StagePassthrough`, `CorpsePileViews_KeyedPerTile_MembersAge`, `ProjectileViews_KeyedById_OriginTargetTravelled`, `EnemyView_CarriesSpriteKey`, `Pool_Bookkeeping_StaysHonest` | Game.Tests |
| 4 — sprite cut pass | `SpriteRegistryTests.EveryRegistrySprite_ExistsOnDisk` + cut-script determinism (`sha256` of re-run, manual/command check) | Game.Tests + command |
| 5 — click-to-plant | `ViewMathTests.TileFromWorld_MapsPixelToTile` (pure mapping) + manual GUI check (stale-assembly checklist) | Game.Tests + manual |
| 6 — corpse piles visible | manual GUI check (piles render at death tiles, scale by members) | manual |
| 7 — HUD honest for wave 1 | `HudLabelTests.Wave1_Format_AfterKickoffShape` (Wave=1 set directly, M1-001 knowledge #2 pattern) + manual | Game.Tests + manual |
| 8 — build/CI green | commands: build, both suites, headless smoke, CI grep (no new test) | commands |
| 9 — sim unchanged | `git diff --stat src/Bloomfall.Sim data` empty + determinism test above | command + Sim.Tests |
| 10 — art decision recorded | knowledge-entry document check (`verified-on:` present) | manual/doc |

## TDD cycles

Ordered so the suite stays green between cycles. Cycles 1–2 are Sim.Tests; 3–8 are
Game.Tests (pure cores only — no Node2D instantiation, M0-003 knowledge #2); 9–10 are
wiring/manual/command gates.

### Cycle 1: Wave-1 defended loop pins (AC 1, 2, 9)

- **Failing test:** `tests/Bloomfall.Sim.Tests/WaveOneLoopTests.cs` (new), reusing the
  `CombatTests` helpers (`RepoRoot`, `GoldenDataDir`, `MakeCombatRun`, float-exact
  `AdvanceTicks`). Scenario: `new Run(seed: 1234, dataRoot: GoldenDataDir)`, set
  `State.Phase = RunPhase.Combat`, `State.Wave = 1`, plant `GameCommandPlantOrganism(
  new Vec2i(11,8), "bulb", ["thorn"])` and `[13,8]` at tick 0 (before any Advance), then
  advance wave 1 to completion (~320 ticks). Assert:
  - releases on ticks 1/30/60/90/120/150 (M0-002 pin);
  - per-kill exact tick + death tile for every kill (≥3 kills);
  - `State.CorpsePiles` at completion: pile tile(s), `Members`, `AgeSeconds` — the
    merged ≥3 pile at the trigger tile (evaluator's re-derivation: deaths ~ticks
    105/164/188 at [12,5]/[12,6]/[12,6] → merged pile of 3 at [12,6]; **pin the real
    run's values**, adjust plant tiles within the root ring [11,7]–[13,9] if the layout
    misbehaves — story-plan Risk 1);
  - leaks: remaining enemies leak at their pinned ticks, `SapLevel` final = 100 − 2 ×
    leaks (evaluator: 3 leaks → 94);
  - Sap wallet: 120 − 80 planted + Combat trickle (0.125 Sap/s, M1-001 knowledge #1 —
    pin the real accumulated amount, do not assume 40);
  - `EnemyMarchTests` undefended pins (160/309/88) untouched and green.
  Run once **unpinned** first (print actuals), then pin the real values — first run is
  red against the derived estimates, green once pinned (M1-003 knowledge #6 pattern:
  document the empirical pin in the impl-report).
- **Failing test (determinism, same file):** `SameSeed_DoubleRun_IdenticalState` — two
  `Run(1234, GoldenDataDir)` runs with identical inputs advanced to completion produce
  identical `RunState` (enemy ids/tiles, pile state, wallets, SapLevel). AC 9: no new RNG
  streams; combat stays RNG-free (M1-003 knowledge #5).
- **Minimal implementation:** none needed — the sim already does all of this (M1-003).
  The test *is* the deliverable. If the derived [11,8]+[13,8] layout yields <3 kills or
  no merge, try alternative root-ring pairs and re-pin.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter WaveOneLoopTests` — red
  (pins mismatch) → green after pinning actuals; then full
  `dotnet test tests/Bloomfall.Sim.Tests` green.

### Cycle 2: `ViewMath.TileFromWorld` (AC 5 pure part)

- **Failing test:** `tests/Bloomfall.Game.Tests/ViewMathTests.cs` (extend existing
  file): `TileFromWorld(new Vector2(11*64 + 32, 8*64 + 32)) == new Vec2i(11, 8)`;
  edge pins: `(0,0) → [0,0]`, `(63.9, 63.9) → [0,0]`, `(64, 0) → [1,0]`, negative px →
  clamped/floored deterministically (pick floor, pin it).
- **Minimal implementation:** `src/Bloomfall.Game/View/ViewMath.cs` — add
  `public static Vec2i TileFromWorld(Vector2 worldPx)` = floor of px / TileSizePx per
  axis. Pure static, no allocation, no transcendentals.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter TileFromWorld` red →
  green; full Game.Tests green.

### Cycle 3: `EnemyView` sprite key (AC 3)

- **Failing test:** `tests/Bloomfall.Game.Tests/ViewSyncEntityTests.cs` (new file):
  build a golden-map `Run`, advance 1 tick (first spawn), `ViewSync.Sync(run)` →
  `Views[1].SpriteKey == "cinderling"` (from `Enemy.TypeId`).
- **Minimal implementation:** `EnemyView` gains `public string SpriteKey = "";`;
  `ViewSync.Sync` sets `view.SpriteKey = enemy.TypeId` on acquire (reset on release via
  pool acquire path). Steady-state zero-alloc preserved.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter ViewSyncEntityTests` red
  (compile error = red) → green; full Game.Tests green.

### Cycle 4: `OrganismView` + sync (AC 3)

- **Failing test:** same file: plant 2 × Bulb+Thorn on a Combat run (golden data root,
  phase set directly), sync → `OrganismViews` count 2, keyed by tile ([11,8], [13,8]),
  each carries `FrameId == "bulb"`, `GrowthStage == 0`, `SpriteKey == "bulb"` (stage-0
  key). Remove an organism from `RunState.Organisms` → view released, pool
  `TotalCreated` unchanged on re-add (reuse).
- **Minimal implementation:** new `src/Bloomfall.Game/View/OrganismView.cs` (pure data:
  `Tile`, `FrameId`, `GrowthStage`, `SpriteKey`, `Node2D? Node` — same shape as
  `EnemyView`); extend `ViewSync` with a pooled dictionary keyed by tile + release/acquire
  logic mirroring the enemy path (list-scan alive-check is fine at this scale, M0-003
  nit 7 precedent).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter OrganismViews` red →
  green; full Game.Tests green.

### Cycle 5: `CorpsePileView` + sync (AC 3)

- **Failing test:** same file: hand-build a `RunState` with `CorpsePiles` = [{Tile
  [12,6], Members 3, AgeSeconds 1.5}, {Tile [12,4], Members 1, AgeSeconds 0.2}] (or drive
  a real run to first kills), sync → `CorpsePileViews` count 2 keyed by tile; members and
  age passthrough exact; pile removed from state → view released.
- **Minimal implementation:** new `src/Bloomfall.Game/View/CorpsePileView.cs` (pure:
  `Tile`, `Members`, `AgeSeconds`, `Node?`); `ViewSync` gains the third pooled dictionary
  keyed by tile.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter CorpsePileViews` red →
  green; full Game.Tests green.

### Cycle 6: `ProjectileView` + sync (AC 3)

- **Failing test:** same file: golden Combat run with one Bulb+Thorn planted, advance to
  a tick where a projectile is in flight (M1-003 pins: fire ~tick 81 with the flanking
  layout; or hand-build `RunState.Projectiles` with a known `Projectile`), sync →
  `ProjectileViews` keyed by `Projectile.Id`, carrying `OriginTile`, `TargetEnemyId`,
  `Travelled` passthrough; projectile resolved (removed from state) → view released and
  pooled.
- **Minimal implementation:** new `src/Bloomfall.Game/View/ProjectileView.cs` (pure:
  `Id`, `OriginTile`, `TargetEnemyId`, `Travelled`, `Speed`, `Node?`); `ViewSync` gains
  the fourth pooled dictionary keyed by projectile id.
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter ProjectileViews` red →
  green; full Game.Tests green.

### Cycle 7: sprite cut script (AC 4)

- **Failing check (command-level, deterministic):** `python3 tools/sprite_cut/cut.py`
  run twice → `sha256sum` of every output PNG identical between runs; outputs exist:
  `src/Bloomfall.Game/res/sprites/frames/{bulb_s0,stalk_s0,maw_s0}.png` and
  `src/Bloomfall.Game/res/sprites/enemies/{cinderling,husk}.png`.
- **Minimal implementation:** new `tools/sprite_cut/cut.py` — python3 + PIL 11.3.0 (no
  ImageMagick on this machine). Explicit committed region table (dict of
  sprite → (sheet, x, y, w, h)) for the two 2688×1512 concept sheets: Bulb/Stalk/Maw
  frames from `assets/Organism_Frames.jpeg` (5 frames × 3 growth stages grid — cut stage 0
  only per story-plan scope), Cinderling/Husk from
  `assets/The_Ashen_Basic_Roster.jpeg`. Crop → trim background → normalize to a fixed
  96×96 cell (D4) → save PNG. Eyeball-tune the table against the sheets (Risk 2: crops
  may include neighbors — generous boxes + trim, iterate). Stalk/Maw cut even though
  wave 1 only plants Bulb (ARCHITECTURE §8 budgets them). Husk is sprite-only (no sim
  stats until M3b — Risk 6; note in the knowledge entry).
- **Data changes:** none (`data/` untouched; sprites live in `res/sprites`, not
  SyncData-managed — the CI data-sync job only checks `res/data`).
- **Verify:** run script twice, `sha256sum` identical; `ls` shows all 5 PNGs; commit them.

### Cycle 8: `SpriteRegistry` + on-disk existence (AC 3, 4)

- **Failing test:** `tests/Bloomfall.Game.Tests/SpriteRegistryTests.cs` (new):
  `SpriteRegistry.PathFor("frame", "bulb", 0)` → `"res://res/sprites/frames/bulb_s0.png"`
  (same for stalk/maw stage 0); `PathFor("enemy", "cinderling", 0)` /
  `("enemy", "husk", 0)` → `res://res/sprites/enemies/<id>.png`. Existence test walks
  from the repo root (same `RepoRoot()` pattern) to `src/Bloomfall.Game/res/sprites/...`
  and asserts `File.Exists` for every registry entry — red until Cycle 7's PNGs are
  committed/present.
- **Minimal implementation:** new `src/Bloomfall.Game/View/SpriteRegistry.cs` — pure
  static (kind, id, stage) → `res://res/sprites/...` path map; no Godot calls (path
  strings only; Node wrappers resolve with `ResourceLoader` and guard misses — Cycle 9).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests --filter SpriteRegistryTests` red →
  green; full Game.Tests green.

### Cycle 9: Boot kickoff + click-to-plant + one-shot reward + HUD hint (AC 5, 7, D2/D3/D5)

- **Failing tests (Game.Tests, pure parts):**
  - `WaveRewardGateTests` (new file): pure static
    `WaveRewardGate.IsComplete(enemyCount, tick, lastDueTick, everSpawned)` →
    `enemyCount == 0 && tick > lastDueTick && everSpawned`. Pins: false at tick 0
    (never spawned), false mid-wave (enemy alive), false when pending spawns remain
    (tick ≤ lastDueTick), true after the last release + lane empty. `SpawnQueue` exposes
    no pending query (verified), so Boot derives `lastDueTick`/count from
    `waves/heartwood.json` (same file `Run` wires — no invented numbers) and tracks
    `everSpawned` by observing `State.Enemies` becoming non-empty.
  - `HudLabelTests.Wave1_Format_AfterKickoffShape` (extend existing file): a run with
    `Phase = Combat`, `Wave = 1` set directly (M1-001 knowledge #2 pattern — Boot does
    the same at setup) → `HudLabels.Format` yields `Wave: 1`, Sap/Tick refresh honestly.
- **Minimal implementation (Node2D wiring, build-verified + manual GUI):**
  - `Boot._Ready`: after run construction, `State.Phase = RunPhase.Combat;
    State.Wave = 1;` (D2 Boot-side kickoff — documented deviation, Risk 3; AC 9 keeps
    `src/Bloomfall.Sim/` untouched). Parse wave-1 entries from the data root for
    `lastDueTick`/count; preload sprites via `SpriteRegistry` with `ResourceLoader.Load`
    guarded (null on miss — Risk 5, CI greps SCRIPT ERROR).
  - `Boot._UnhandledInput`: left-button press → global mouse position → world px →
    `ViewMath.TileFromWorld` → `Sim.PlantOrganism(new GameCommandPlantOrganism(tile,
    "bulb", ["thorn"]))`; on `!outcome.Ok` show `outcome.Detail` via a new minimal HUD
    hint label (D5); non-root tiles fall through to the same rejection path
    (`NotRootNode`) — no-op otherwise.
  - One-shot reward (D3): when `WaveRewardGate.IsComplete(...)` first true →
    `Sim.GrantWaveReward(1)` once (idempotent bool; must not fire mid-wave).
  - `Hud`: add a hint `Label` + `ShowHint(string)`/clear; keep the changed-value caching
    pattern (no per-frame allocation).
  - Node wrappers `OrganismViewNode`/`CorpsePileViewNode`/`ProjectileViewNode` (extend
    `ViewSyncNode` or siblings): sprite textures bottom-center anchored at tile center
    (D4: 96×96 cells), guarded loads, fallback to the existing placeholder draws on miss;
    pile scales by `Members`; replace ember-dot-only enemy render with the
    `SpriteRegistry` Cinderling texture (guard → dot fallback).
- **Data changes:** none.
- **Verify:** `dotnet test tests/Bloomfall.Game.Tests` green (pure gates);
  `dotnet build BLOOMFALL.sln` green; headless smoke
  `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
  (kill after a few seconds) — boot + tick log line still emit, no SCRIPT ERROR.

### Cycle 10: manual GUI pass + knowledge entry + regression gates (AC 6, 8, 10)

- **Stale-assembly checklist first (mandatory, AGENTS.md AC 3):** SyncData →
  `dotnet build` → editor restart/Build → Reload Current Project → run.
- **Manual GUI checks:** click [11,8] and [13,8] → Bulb+Thorn planted (sprites visible);
  click an occupied node → rejection hint shows `Occupied` detail; click a non-root tile →
  no-op/hint; watch projectiles fly, Cinderling sprite marches, kills accumulate, merged
  pile visibly larger at its tile (AC 6); HUD reads `Wave: 1` / Sap / Tick; +30 reward
  lands once after the lane clears.
- **Knowledge entry (AC 10):** `PROGRESS/knowledge/2026-12-m1-004-*.md` (append-only
  format per `PROGRESS/knowledge/README.md`, `verified-on:` mandatory): settled decision
  **billboard sprites on the flat Node2D view layer** (D1, ARCHITECTURE §10 Q2) with
  rationale (matches M0-003 layer, pure-core testability, no rigging; 3D cutouts defer
  with the §4.1 2.5D camera upgrade); sprite cell/anchor convention (96×96, bottom-center
  at tile center); the cut-pass region table; the Boot-side phase/Wave kickoff deviation
  (Risk 3, M3-001 supersedes); husk-is-sprite-only note (Risk 6); the reward-gate
  approximation (no `SpawnQueue` pending query).
- **Regression gates:** `dotnet build BLOOMFALL.sln`; `dotnet test
  tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`; headless smoke;
  `git diff --stat` shows no `src/Bloomfall.Sim/` or `data/` changes (AC 9).
- **Verify:** commands above green; knowledge entry exists with `verified-on:`.

## Branch

`sdlc/M1-004-wave-one-playable-loop` (commit via the `sdlc-commit` skill; PR at step 6).

## Out of scope for this task

- WaveDirector / waves 2–11, tending phase, wave-completion detection, season schedule
  (M3-001/M3-002). `RunState.Wave` stays an honest `1`.
- Husk sim stats (M3b) — sprite-only here.
- Stalk/Maw planting or organ-choice input (Bulb+Thorn only; rack/graft UI is M4).
- Sickle, corpse decay → Compost/Fertility, rot tiles, fertility meter (M2-001/M2).
- Growth-stage sprite *content* beyond stage 0 (Sprout); registry is stage-keyed and
  ready, stages land M2-002.
- 2.5D angled camera / MultiMesh tile art (post-M1, §4.1).
- Audio, ferals, dreams, hybrids.
- `src/Bloomfall.Sim/**` and `data/**` (AC 9; the one-line sim-helper escape hatch stays
  unused — the reward gate is Boot-side).

## Risks / fallbacks

1. **Death-tile spread vs merged pile (Risk 1):** derived ticks are approximate
   (evaluator re-derivation: deaths ~105/164/188, merged pile of 3 at [12,6], 3 leaks →
   SapLevel 94). Fallback: pin the real run's values; if the layout yields no ≥3 merge,
   try other root-ring pairs ([11,7]/[13,9], [12,7]+[11,8], …) and re-pin. `EnemyMarchTests`
   undefended pins stay untouched.
2. **Concept sheets are not grids (Risk 2):** regions eyeballed; generous crop boxes +
   PIL trim/normalize to 96×96; committed region table makes the pass reproducible;
   iterate until the GUI looks right.
3. **Phase-gate deviation (Risk 3):** Boot writes `Phase`/`Wave` at setup — accepted run
   setup (M1-001 knowledge #2 precedent), documented in the knowledge entry.
4. **Stale assemblies (Risk 4):** SyncData → build → editor reload → run before any GUI
   verdict; M0-003 deferred its manual AC and found 4 real bugs — do the manual checks
   here.
5. **Headless boot fragility (Risk 5):** all `ResourceLoader` texture loads guarded
   (null → placeholder fallback); `_Draw` paths null-safe; CI `godot-boot` tick-line grep
   must still pass.
6. **Husk without stats (Risk 6):** sprite-only asset; nobody "fixes" wave 1 to include
   husks — noted in the knowledge entry.
7. **Reward-gate approximation:** `SpawnQueue` has no pending query; the
   `enemies empty && tick > lastDueTick && everSpawned` gate is sound for wave 1 (last
   release tick 150, march ≥160 ticks, kills end ~188 < 309) but is wave-1-specific —
   M3-002's director supersedes it. Gate logic is pure-tested; the Boot wiring is
   build-verified + manual.
8. **TDD deviation precedent:** contract-pinning tests that go green immediately are
   acceptable when the shape was forced (M1-003 knowledge #6) — document any in the
   impl-report.