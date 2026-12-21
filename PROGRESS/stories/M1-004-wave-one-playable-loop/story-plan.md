---
story-key: M1-004-wave-one-playable-loop
step: 1
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/story.md
subject-revision: 19c7989 + a1ccc1d0
produced-at: 2026-12-21 20:25
---

# Story Plan: M1-004-wave-one-playable-loop

## Restated story

As a player, I boot the Godot client (Heartwood, seed 1234), **click a Root Node to plant a
Bulb+Thorn**, and watch **wave 1 play out end-to-end**: 6 Cinderlings release from the North
vent (`data/waves/heartwood.json`: due ticks 0/30/60/90/120/150 → released on ticks
1/30/60/90/120/150, M0-002 pins), march 20 ticks/tile down column 12 toward the Heartwood
[12,8], get shot by Thorn projectiles (12 DMG, 2 hits per 20 HP Cinderling), and die —
**corpses accumulate and merge into a visible pile on the lane**. Real organism/enemy sprites
replace the M0-003 placeholder quads/dots (the §9 art risk: "budget the sprite-sheet cut pass
in M1, not M7"). This is the M1 exit condition (ARCHITECTURE §8): *"Wave 1 playable
end-to-end with production sprites."*

What already exists (verified against the repo at `19c7989`):

- **Sim side is complete for wave 1.** `Run.cs` wires `SpawnQueue` from
  `data/waves/heartwood.json` (wave 1: 6 × cinderling, `vent_north` [12,0], interval 30);
  `Sim.Step` releases due entries (ticks 1/30/…/150), marches enemies, runs combat
  (Thorn projectiles, DamagePipeline), resolves leaks (−2 SapLevel each) and records
  corpse deaths → `CorpsePile` entries (merge: ≥3 members within Chebyshev ≤1 of the
  triggering death's tile, M1-003). Undefended wave 1 is pinned: first leak tick 160,
  all 6 leaked by tick 309, SapLevel 100→88 (`EnemyMarchTests`).
- **View side is placeholders.** `GridRenderer` draws placeholder quads/circles ("production
  sprites are M1-004" — its own comment); enemies are ember dots (`EnemyViewNode._Draw`);
  there are **no OrganismView / CorpsePileView / ProjectileView**, **no input handling**
  (nothing in `src/Bloomfall.Game` handles clicks), and **no sprites** (concept sheets in
  `assets/` are 2688×1512 JPEGs; `src/Bloomfall.Game/res/sprites/` does not exist).
- **Phase gap:** no phase transitions exist until M3-001 (M1-001 knowledge #2) — a fresh
  run sits in `RunPhase.Scouting`, and `Sim.PlantOrganism` **rejects Scouting** (Combat/Tending
  only). Tests set `State.Phase` directly. M1-004 must add a minimal wave-1 kickoff.
- **Husk has no sim stats** (`data/enemies.json`: husk carries only sample fields; hp/leak/
  speed land in M3b) — it cannot spawn in wave 1, but ARCHITECTURE §8 budgets its sprite in
  the M1 cut pass. Sprite-only asset, no sim change.

This story is therefore **view + input + art + tests**: zero sim rule changes (the AC says
"sim unchanged except view wiring"), with the wave-1 kickoff (phase → Combat, `Wave = 1`)
done Boot-side as run setup — the full Scouting→Combat→Tending director is M3-001/M3-002.

## Acceptance criteria

Each AC is individually verifiable via `dotnet test` or an explicit manual check.

1. **Headless defended wave-1 loop completes** (`dotnet test tests/Bloomfall.Sim.Tests`):
   a new test (e.g. `WaveOneLoopTests`) builds a golden-data run, sets `Phase = Combat` /
   `Wave = 1`, plants 2 × Bulb+Thorn via `GameCommandPlantOrganism` (sap 120 → 80 spent,
   40 left), and advances wave 1 to completion. It pins: release ticks 1/30/60/90/120/150;
   ≥3 kills with exact tick + death tile per kill; the corpse entries/pile state (members,
   tile, age); leak count and final SapLevel (100 − 2 × leaks); Sap wallet (starting 120 −
   80 planted + combat trickle). Existing undefended M0-002 pins (first leak 160, all leaked
   by 309, SapLevel 88) stay green.
2. **A merged corpse pile (≥3 members) forms in the defended wave-1 scenario.** Pinned by the
   AC-1 test (merge rule: members within Chebyshev ≤1 of the triggering death's tile, count
   including members ≥3 — M1-003). Recommended flanking layout [11,8] + [13,8] (derived
   below); the implementer pins the actual outcome empirically and adjusts layout if needed.
3. **View sync cores cover organisms, enemies, corpse piles, projectiles**
   (`dotnet test tests/Bloomfall.Game.Tests`): pure headless-testable cores (ViewSync/ViewMath
   pattern — no Node2D in the core): `OrganismView` keyed by tile (frame id, growth stage),
   `CorpsePileView` keyed by tile (member count, age seconds), `ProjectileView` keyed by
   projectile id (origin/target/travel), `EnemyView` extended with a sprite key (enemy type
   id). View counts/keys match `RunState` after each sync; pooling bookkeeping stays honest
   (`ViewPool.TotalCreated`/`FreeCount`).
4. **Sprite-sheet cut pass lands** (manual + file checks): a deterministic, re-runnable cut
   script (python3 + PIL 11.3.0 are available; no ImageMagick on this machine) crops
   **Bulb / Stalk / Maw** frames (from `assets/Organism_Frames.jpeg`) and **Cinderling /
   Husk** (from `assets/The_Ashen_Basic_Roster.jpeg`) into PNG sprites committed under
   `src/Bloomfall.Game/res/sprites/` (res/ is committed in this repo, like `res/data`).
   Manual check: sprites render in the GUI run (plant via click; Cinderlings show the
   Cinderling sprite; the planted organism shows its frame sprite), region table eyeball-
   verified against the concept sheets. A Game.Tests check asserts every registry sprite file
   exists on disk.
5. **Click-to-plant works in the GUI** (manual check in the Godot editor, stale-assembly
   checklist first: SyncData → `dotnet build` → editor reload → run): clicking an empty Root
   Node during Combat plants Bulb+Thorn through `Sim.PlantOrganism` (cost 40, GDD Appendix A
   pin); occupied nodes / insufficient sap / non-Combat phase are rejected with visible
   feedback (minimal: a HUD hint line or `GD.Print`). Clicking non-root tiles is a no-op.
6. **Corpse piles are visible on screen** (manual check): after the first kills, corpse
   entries render on the lane at their death tiles (merged pile visibly larger — scale by
   member count); this is the "Sickle-less harvest loop visible" AC (harvest/decay is
   M2-001; piles are inert here).
7. **HUD is honest for wave 1** (`dotnet test tests/Bloomfall.Game.Tests` + manual): Wave
   label reads `Wave: 1` (Boot kickoff sets `RunState.Wave = 1`); Sap Level / Tick labels keep
   refreshing; `HudLabels` format tests stay green.
8. **Build + CI green:** `dotnet build BLOOMFALL.sln`, `dotnet test tests/Bloomfall.Sim.Tests`,
   `dotnet test tests/Bloomfall.Game.Tests`, and the headless smoke
   `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
   all pass; the CI `godot-boot` job's tick log line still emits (new views must not crash
   headless boot — guard texture loads).
9. **Sim unchanged except view wiring:** `git diff` shows no changes under `src/Bloomfall.Sim/`
   (the phase/Wave kickoff lives in `Boot._Ready`; if the implementer finds a one-line sim
   helper unavoidable, it must be pinned by a test and documented in the impl-report).
   Determinism holds: seed 1234, no new RNG streams, combat path stays RNG-free (M1-003
   knowledge #5).
10. **Art pipeline decision recorded** (ARCHITECTURE §10 Q2): a `PROGRESS/knowledge/` entry
    (append-only format per `PROGRESS/knowledge/README.md`, `verified-on:` mandatory) states
    the settled decision — **billboard sprites on the existing 2D Node2D view layer** (see
    Decision D1 below) — with rationale, the sprite cell/anchor convention, and the cut-pass
    region table.

## Scope

**In:**

- View layer (`src/Bloomfall.Game/View/`): `OrganismView`, `CorpsePileView`,
  `ProjectileView`, a pure `SpriteRegistry` (kind/id/stage → sprite path), `EnemyView`
  sprite key; sync cores extended following the `ViewSync`/`ViewSyncNode` split (pure core +
  Node2D wrapper).
- `Boot.cs`: wave-1 kickoff (`Phase = Combat`, `Wave = 1` after run construction), click-to-
  plant input (`_UnhandledInput` → tile → `GameCommandPlantOrganism(tile, "bulb", ["thorn"])`),
  optional one-shot wave-1 reward grant (`Sim.GrantWaveReward(1)` exists since M1-001 but is
  never called; Boot may grant it once when the queue is exhausted and the lane is empty —
  minimal, view-side; full wave-completion detection is M3-002).
- Sprite cut pass: new `tools/` script (python3 + PIL) with an explicit region table for the
  two concept sheets; PNG output to `src/Bloomfall.Game/res/sprites/{frames,enemies}/`;
  committed. Stalk/Maw sprites are cut (ARCHITECTURE §8 budgets them) even though wave 1 only
  plants Bulb.
- `GridRenderer`: keep the static placeholder grid; root-node/vent/Heartwood markers may stay
  (sprites are for entities). Optional: tint root nodes to signal plantable tiles.
- Tests: `WaveOneLoopTests` (Sim.Tests) + view-core/registry tests (Game.Tests).
- Knowledge entry (AC 10).

**Out:**

- WaveDirector / waves 2–11 composition, tending phase, wave-completion detection, season
  schedule (M3-001/M3-002). `RunState.Wave` stays a single honest `1` for wave 1.
- Husk sim stats (hp/leak/speed/armor — M3b); husk is sprite-only here.
- Planting Stalk/Maw or organ choice via input (Bulb+Thorn only; the rack/graft UI is M4).
- Sickle, corpse decay → Compost/Fertility, rot tiles, fertility meter (M2-001/M2).
- Growth-stage sprite *content* beyond Sprout: the registry is stage-keyed and
  growth-stage-ready (AC 3), but only stage 0 (Sprout) sprites are produced (stages land
  M2-002).
- 2.5D angled camera / MultiMesh tile art (ARCHITECTURE §4.1 upgrade path, post-M1).
- Audio, ferals, dreams, hybrids.

## Touchpoints

| File | Change |
|---|---|
| `src/Bloomfall.Game/View/OrganismView.cs` | new — pure view data (tile, frame id, stage, sprite key), pooled |
| `src/Bloomfall.Game/View/CorpsePileView.cs` | new — pure view data (tile, members, age), pooled/keyed by tile |
| `src/Bloomfall.Game/View/ProjectileView.cs` | new — pure view data (id, origin, target, travelled), keyed by projectile id |
| `src/Bloomfall.Game/View/SpriteRegistry.cs` | new — pure (kind, id, stage) → `res://res/sprites/...` path map |
| `src/Bloomfall.Game/View/ViewSync.cs` / `ViewSyncNode.cs` | extend sync to organisms/piles/projectiles; `EnemyView` gains sprite key; keep zero-alloc steady state |
| `src/Bloomfall.Game/View/EnemyView.cs`, new `OrganismViewNode`/`CorpsePileViewNode`/`ProjectileViewNode` | Node2D wrappers: sprite textures (bottom-center anchored), drawn via `Sprite2D`/`_Draw` texture; replace the ember-dot-only render |
| `src/Bloomfall.Game/Scenes/Boot.cs` | kickoff (Combat/Wave=1), `_UnhandledInput` click-to-plant, optional one-shot `GrantWaveReward(1)`, sprite preload guard |
| `src/Bloomfall.Game/Ui/Hud.cs` | optional: plant-rejection hint line (minimal feedback for AC 5) |
| `tools/` (new, e.g. `tools/sprite_cut/cut.py`) | deterministic PIL crop script + region table |
| `src/Bloomfall.Game/res/sprites/` | new committed PNGs: `frames/bulb*.png`, `frames/stalk*.png`, `frames/maw*.png`, `enemies/cinderling.png`, `enemies/husk.png` |
| `tests/Bloomfall.Sim.Tests/WaveOneLoopTests.cs` | new — AC 1/2/9 pins |
| `tests/Bloomfall.Game.Tests/` | new view-core + sprite-registry-existence tests |
| `PROGRESS/knowledge/2026-12-m1-004-*.md` | new — AC 10 entry |
| **Untouched** | `src/Bloomfall.Sim/**` (AC 9), `data/**` (wave-1 composition and cinderling stats are already pinned; husk stats are M3b), `tools/SyncData` (sprites live in `res/sprites`, not `data/`) |

## Dependencies & constraints

- **Depends-on (both done):** M1-003 (projectiles/corpse piles — sim combat + pile merge +
  pins) and M0-003 (grid view — ViewSync/ViewPool/ViewMath pattern, `res://res/data` path,
  headless-boot lessons, stale-assembly checklist).
- **Determinism (ARCHITECTURE §1/§3.14):** seeded `Rng` only; combat is currently RNG-free —
  keep it that way; no transcendentals in rule code; fixed 60 Hz tick; `RunState` stays fully
  serializable (no view-side state may leak into it).
- **Boundaries:** `Bloomfall.Sim` is net8.0, zero Godot — all new code here is in
  `Bloomfall.Game` (net10.0, Godot.NET.Sdk 4.8). Node2D crashes headless xunit → keep sync
  logic in pure cores (ViewSync pattern), Node2D only in wrappers.
- **Data pins (never invent numbers):** wave 1 = 6 × cinderling / `vent_north` / interval 30 /
  +30 sap reward (`data/waves/heartwood.json`, GDD Appendix B); cinderling hp 20 / leak 2 /
  speed 3.0 (= 20 ticks/tile) (`data/enemies.json`, M0-002 tuning pin); Bulb cost 40, Thorn
  12 DMG / 1.0 RATE / rng 4 / projectile speed 10 (`data/frames.json`, `data/organs.json`);
  starting sap 120 (`data/fertility.json`, M1-001); root nodes [11,7]–[13,9] ring, Heartwood
  [12,8], vent [12,0] (`data/maps/heartwood.json`).
- **Combat arithmetic pins (M1-003 knowledge #1):** single marching Cinderling vs Bulb+Thorn
  at [12,7]: range entry tick 60, first hit tick 84, second hit/death tick 126; charged
  cooldown 60 ticks (fires on first eligible tick, refills in 60 ticks while a target is
  eligible); 20 HP Cinderling needs 2 × 12 DMG; pile merge at trigger tile ≥3 members
  Chebyshev ≤1; pile age = `Max` on merge (docstring "min" is a known NIT, fix at M2-001).
- **Phase gate:** `PlantOrganism` rejects Scouting; no transitions exist until M3-001 →
  Boot-side kickoff is the M1-004 path into Combat (documented deviation: the view normally
  never writes RunState — run *setup* at boot is the accepted exception, note it in the
  knowledge entry).
- **Runtime paths:** data resolves at `res://res/data` (SyncData copies `data/` →
  `src/Bloomfall.Game/res/data`); sprites resolve at `res://res/sprites/...` (committed, not
  SyncData-managed). Godot binary: `/Applications/Godot_mono.app/Contents/MacOS/Godot`.
- **Art assets:** concept sheets are 2688×1512 JPEGs (`assets/Organism_Frames.jpeg`: 5 frames
  × 3 growth stages grid; `assets/The_Ashen_Basic_Roster.jpeg`: 6 enemies + close-ups). No
  fixed grid → region table is hand-defined and eyeball-tuned. python3 + PIL 11.3.0 available;
  ImageMagick is not.
- **CI:** `.github/workflows/ci.yml` runs build + tests + sha256-pinned headless Godot boot on
  every PR — new views must boot headless without crashing (guard missing textures).

## Risks & open questions

**Risks:**

1. **Death-tile spread may defeat the merged pile.** Kills land where the enemy *is* when the
   projectile arrives (~24 ticks / 1.2 tiles past range entry), and the 60-tick cooldown spaces
   kills ~3 tiles apart along column 12. Derivation for 2 × Bulb+Thorn at **[11,8] + [13,8]**
   (flanking the Heartwood approach; both within Chebyshev 4 of column-12 tiles y ≥ 4):
   enemy 1 (released tick 1) fires at range entry ~tick 60 → dies ~tick 84 at tile [12,5];
   enemy 2 (released 30) takes 24 DMG at the tick-120 volley → dies ~tick 145 at [12,5];
   enemy 3 (released 60) dies ~tick 205 at [12,6] → **merged pile of 3 at [12,6]** (trigger
   tile, Chebyshev ≤1 members); enemies 4–6 leak (−6 SapLevel → 94). A single plant at [12,7]
   instead yields only 2 kills (both at [12,7], no merge — count < 3) and 4 leaks. The test
   pins whatever the real run produces; if the derived layout misbehaves, the implementer
   adjusts plant tiles (root-node ring only) and re-pins.
2. **Concept sheets are not sprite grids.** Regions must be eyeballed; crops may include
   background/neighbors. Mitigation: generous crop boxes + PIL trim/normalize to a fixed cell,
   iterate the region table until the GUI looks right; commit the table so the pass is
   reproducible.
3. **Phase-gate deviation.** Boot writing `Phase`/`Wave` at setup bends "views are read-only
   projections" (ARCHITECTURE §9). Accepted as run setup (M1-001 knowledge #2 precedent: tests
   set phase directly); document in the knowledge entry so M3-001's director supersedes it
   cleanly.
4. **Stale assemblies in GUI verification** (AGENTS.md AC 3): SyncData → build → editor reload
   → run, or GUI verdicts are false. M0-003 deferred its manual AC and found 4 real bugs —
   do the manual checks here, don't defer.
5. **Headless boot fragility:** sprite `ResourceLoader` misses must not crash the CI godot-boot
   job; guard loads and keep `_Draw` paths null-safe.
6. **Husk sprite without stats:** husk cannot spawn (no hp/leak/speed until M3b) — the sprite
   is an asset-only deliverable; note it in the knowledge entry so nobody "fixes" wave 1 to
   include husks.

**Open questions / decisions to make in step 5 (recommendations given):**

- **D1 — Art pipeline (ARCHITECTURE §10 Q2): recommend billboard sprites.** The M0-003 view
  layer is flat Node2D + Camera2D; billboard sprites (static PNGs on tile-centered nodes,
  bottom-center anchor) match it exactly, keep the pure-core testability pattern, and need no
  rigging. 3D cutouts / hand-drawn 2D-over-3D planes defer with the §4.1 2.5D camera upgrade.
  Record the decision + rationale in `PROGRESS/knowledge/` (AC 10).
- **D2 — Wave-1 kickoff location:** Boot-side (`Phase = Combat`, `Wave = 1` in `_Ready`) vs a
  one-line sim helper. Recommend Boot-side (AC 9 keeps `src/Bloomfall.Sim/` untouched).
- **D3 — +30 sap reward now or M3-002:** `GrantWaveReward(1)` exists; a Boot-side one-shot
  (queue exhausted + lane empty) is cheap and makes the Appendix B reward visible. Recommend
  include; it is view-side glue, not wave-completion detection.
- **D4 — Sprite cell size/anchor:** recommend 96×96 px cells, bottom-center anchor at tile
  center (TileSizePx = 64 is the only presentation constant); tune against the concept art.
- **D5 — Plant feedback:** minimal HUD hint line vs `GD.Print` only. Recommend a tiny HUD hint
  (rejection reason string from `PlantOutcome.Detail`), no new scene.

## Suggested test strategy

TDD, two suites, pins before/alongside implementation (M1-003 knowledge #6: contract-pinning
tests that go green immediately are acceptable when the shape was forced — document in
impl-report).

1. **`tests/Bloomfall.Sim.Tests/WaveOneLoopTests.cs` (new, AC 1/2/9):** golden data root
   (reuse the `MakeTempDataRoot`/catalog-copy helper pattern — M1-002 knowledge #1: copy *all*
   catalog files). Set `Phase = Combat`, `Wave = 1`, plant 2 × Bulb+Thorn at [11,8]+[13,8]
   (tick 0, before any Advance), then `Advance(TickClock.Dt)` per tick (the pinned
   float-exact convention). Pin: release ticks; per-kill tick + death tile; `CorpsePiles`
   state (members/tile/age at completion); leaks + final SapLevel; Sap wallet (120 − 80 +
   trickle); pile merge ≥3. Keep `EnemyMarchTests` (undefended 160/309/88) green untouched.
2. **`tests/Bloomfall.Game.Tests` (new, AC 3/4/7):** pure-core sync tests — after syncing a
   hand-built `RunState` (organisms/piles/projectiles/enemies), assert view counts, keys
   (tile/id), member counts, stage passthrough; pooling bookkeeping; `SpriteRegistry` maps
   every (frame × stage 0) and (cinderling, husk) to a path that **exists on disk** under
   `src/Bloomfall.Game/res/sprites/`; `HudLabels` wave-1 formatting. No Node2D instantiation
   (headless xunit constraint).
3. **Sprite cut script (AC 4):** deterministic re-run (`python3 tools/sprite_cut/cut.py`
   twice → identical PNGs); output files committed; manual eyeball pass in the GUI run.
4. **Manual GUI pass (AC 5/6/7), stale-assembly checklist first:** plant via click (both
   flanking nodes + a rejection case: click an occupied node), watch projectiles fly, corpses
   accumulate and the pile grows, HUD reads Wave: 1 / Sap / Tick. Headless smoke
   (`--headless .`, kill after a few seconds) proves CI boot stays green.
5. **Regression gates:** `dotnet build BLOOMFALL.sln`; both test projects; `git diff` shows
   no `src/Bloomfall.Sim/` or `data/` changes (AC 9).