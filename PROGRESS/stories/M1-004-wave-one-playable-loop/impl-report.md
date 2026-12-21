story-key: M1-004-wave-one-playable-loop
step: 5
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/story.md, PROGRESS/stories/M1-004-wave-one-playable-loop/story-plan.md, PROGRESS/stories/M1-004-wave-one-playable-loop/story-evaluation.md, PROGRESS/stories/M1-004-wave-one-playable-loop/impl-plan.md, PROGRESS/stories/M1-004-wave-one-playable-loop/impl-plan-evaluation.md
subject-revision: 19c7989 + 0e80ca52 + 65786416 + 21343e96 + de3082a2 + 3c23dbf6
produced-at: 2026-12-21 21:38

# Impl report — M1-004 wave-1 playable loop

Branch: `sdlc/M1-004-wave-one-playable-loop` (from 19c7989). 12 commits,
not pushed — step 6 owns commit/PR finalization.

## Verification (all green at report time)

- `dotnet build BLOOMFALL.sln` — Build succeeded, 0 warnings, 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — **134/134 passed** (net8.0).
- `dotnet test tests/Bloomfall.Game.Tests` — **37/37 passed** (net10.0).
- Headless smoke (post-SyncData, fresh assembly): exit 124 (timeout kill,
  accepted), 0 × `SCRIPT ERROR`/`Invalid set index`/`null instance`/
  `Cannot instantiate C# script`, 5 × `Bloomfall sim tick` lines, boot line
  shows `phase=Combat` (kickoff live).
- GUI run (8 s, fresh build): 0 script errors, boot line `phase=Combat`,
  sim ticks advancing. Stale-assembly checklist honored: SyncData → build →
  fresh-assembly run before any verdict.
- **AC 9 hard constraint**: `git diff --stat src/Bloomfall.Sim data` is empty —
  zero sim/data changes. Bloomfall.Sim untouched (net8.0, zero Godot).

## Cycle log (TDD red→green per cycle)

1. **715a92c** — `WaveOneLoopTests`: full wave-1 playthrough pinned
   (spawns [1,30,60,90,120,150]; kills (100,(12,5)), (160,(12,6)),
   (215,(12,7)), (276,(12,7)); leaks (249,2), (309,2); final piles (12,5)×1
   age 4.0 + (12,7)×3 age 64/60; SapLevel 96; wallet 40; organisms 2;
   projectiles empty) + same-seed double-run identity. RED→GREEN.
2. **a332911** — `ViewMath.TileFromWorld` (floor px/64 per axis). RED→GREEN.
3. **69a451f** — `EnemyView.SpriteKey` = enemy table id on acquire. RED→GREEN.
4. **ca3e50b** — `OrganismView` keyed by tile + pool release/reacquire. RED→GREEN.
5. **9d49471** — `CorpsePileView` keyed by tile, members/age passthrough. RED→GREEN.
6. **76fd23e** — `ProjectileView` keyed by Projectile.Id, travel/speed
   passthrough, released on resolution. RED→GREEN.
7. **c87a214** — `tools/sprite_cut/cut.py` (python3 + Pillow): committed region
   table, flat-bg trim, 96×96 normalize (D4). Five sprites cut:
   `frames/{bulb_s0,stalk_s0,maw_s0}`, `enemies/{cinderling,husk}`.
   Deterministic: two runs → byte-identical sha256. Risk 2 materialized —
   first-pass boxes caught row-2/adjacent-enemy bleed; tightened after
   eyeball inspection. PNGs committed (res/ is not gitignored).
8. **ff43df1** — `SpriteRegistry` pure path map (`frame`→`{id}_s{stage}`,
   `enemy`→`{id}`) + on-disk existence walk. RED (CS0103)→GREEN.
9. **5edb596** — Cycle 9 wiring:
   - `WaveRewardGate` (pure static): `IsComplete` + `ParseWave1Schedule`
     (heartwood.json wave 1 → count 6, interval 30, lastDueTick 150).
     RED (CS0103)→GREEN. SpawnQueue has no pending query (verified), so Boot
     derives the schedule and tracks `everSpawned` via `State.Enemies`.
   - `Hud`: hint Label + `ShowHint`/`ClearHint`; `Wave1_Format_AfterKickoffShape`
     test pins honest `Wave: 1`.
   - `Boot`: D2 kickoff (`Phase = Combat; Wave = 1` — Risk 3 deviation,
     M1-001 knowledge #2 precedent), `_UnhandledInput` left-click →
     `TileFromWorld` → `PlantOrganism(bulb, [thorn])` with sim-detail hints,
     one-shot `GrantWaveReward(1)` (+30 Sap) via the gate.
   - `ViewSyncNode` extended: `OrganismViewNode`/`CorpsePileViewNode`/
     `ProjectileViewNode` wrappers; 96×96 bottom-center anchoring at tile
     centers; `SpriteTextures` guarded `ResourceLoader` cache (Risk 5) with
     placeholder-rect fallback; pile mound scales by Members; Cinderling
     sprite replaces the M0 ember dot.
   - `ClickToPlantTests` (a7659ef): root-node plant (11,8) ok + sap 80,
     occupied rejection detail, non-root (10,8) rejection — the exact Boot
     chain, contract-pinned.
10. **a7659ef + 6ccfec7** — regression pins, xUnit2013 cleanup, knowledge entry
    `PROGRESS/knowledge/2026-12-m1-004-wave-one-playable-loop.md`.

## TDD deviations (documented per M1-003 knowledge #6)

- Cycles 8–10 contract-pinning tests went green immediately where the shape was
  forced by earlier cycles (SpriteRegistry paths fixed by Cycle 7 filenames;
  click chain fixed by Cycles 2/9). RED was confirmed for every genuinely new
  symbol (CS0103/CS0246 observed before implementation).

## AC coverage

- AC 1 (click-to-plant): Cycle 9 + ClickToPlantTests pins.
- AC 2 (wave runs end-to-end, +30 once): Cycle 1 pins + reward gate.
- AC 3 (view sync organisms/piles/projectiles): Cycles 3–6.
- AC 4 (sprites visible): Cycles 7–8 + GUI run (sprite paths resolve; guarded
  fallback prevents headless crashes).
- AC 9 (no sim/data changes): diff empty, verified above.

## Manual GUI checks (step 6 re-verify after editor reload)

Plant [11,8] and [13,8] (bulb sprites appear bottom-center); click the same
tile again → "already has an organism" hint; click off-ring (e.g. [10,8]) →
"not a Root Node" hint; projectiles/pile mound visible during the run; HUD
shows `Wave: 1`; wallet hits +30 exactly once after tick 150 with lane empty.