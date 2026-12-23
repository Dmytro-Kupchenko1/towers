---
story-key: M3-004-enemy-roster-behaviors
step: 6
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/story-plan.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/impl-plan.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/impl-report.md
subject-revision: 6959785 + 9e1f4784 + 8a27ea32 + a4319aed  (HEAD 6959785; story-plan.md 9e1f4784; impl-plan.md 8a27ea32; impl-report.md a4319aed)
produced-at: 2026-12-23 21:44
---

# Manual Test Plan: M3-004-enemy-roster-behaviors

## Environment contract

- **Branch:** `sdlc/M3-004-enemy-roster-behaviors` (HEAD `6959785`, step-5 commit `74a49c9`). All cases run here.
- **Stale-assembly checklist (every Godot case):** `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` → fresh Godot process (CLI run = fresh process; editor runs additionally need Build → Reload Current Project). `data/enemies.json` + `data/organs.json` changed this story — SyncData is mandatory before any Godot run.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono). Headless: `--headless .` from `src/Bloomfall.Game`.
- **Seeds:** `1234` everywhere (Boot hardcodes seed 1234; probes use it too). The dual-run determinism case compares seed 1234 against seed 1234 (byte-identity is the criterion, not divergence).
- **Harness status:** BACKLOG-005 (`--qa-script` / `--qa-screenshot` / state dump) is **not available**. Current tooling used instead:
  1. **Throwaway xunit probes** — QA creates `tests/Bloomfall.Sim.Tests/M3004WaveProbe.cs` (UNTRACKED, delete after evidence capture), run with `dotnet test tests/Bloomfall.Sim.Tests --filter M3004WaveProbe` (exact class name). Fixture patterns to copy verbatim from existing tests: `DeterminismTests.Determinism_Wave11Checkpoint_RestoreBitIdentical` (leak-only wave drive + auto-Ready + heal), `EnemyBehaviorTests.PlantBulb` (GrowthStage pin), `DropTests` (direct `ResolveDrops`), `EnemyBehaviorTests.SealedGoldenGrid` (cols 11–13, rows 0–7 sealed).
  2. **Godot headless log greps** — `Bloomfall sim tick — tick=N` (every 60 ticks), `Bloomfall wave advance — wave N cleared, wave M active` (Boot.cs:98), `Bloomfall boot — run seeded ...` (Boot.cs:72). Plus a throwaway Boot patch (exact code below) for wave advancement past the wave-1 Tending park — Boot has no Ready input, so a bare headless run parks after wave 1 forever.
  3. **GUI run with the same throwaway Boot patch** (CLI Godot without `--headless`; QA cannot click, so the patch does all planting via sim API).
- **Throwaway Boot patch (TC-09 headless / TC-10 GUI; uncommitted, revert with `git checkout -- src/Bloomfall.Game/Scenes/Boot.cs` after capture):**

  In `src/Bloomfall.Game/Scenes/Boot.cs`:

  (a) After `_run.Sim.BeginWave();` in `_Ready()`:
  ```csharp
  // M3-004 QA throwaway: fixtures + 6x sim speed (headless runs at ~20 ticks/s otherwise)
  for (int i = 0; i < 6; i++) _run.Sim.Advance(Bloomfall.Sim.Core.TickClock.Dt); // warm, no-op
  var bare = _run.Sim.PlantOrganism(new GameCommandPlantOrganism(new Vec2i(13, 8), "bulb", System.Array.Empty<string>()));
  var steal = _run.Sim.PlantOrganism(new GameCommandPlantOrganism(new Vec2i(12, 7), "bulb", new[] { "lure" }));
  _run.Sim.State.Organisms[^1].GrowthStage = 2; // Mature — thief steal target
  // TC-10 (GUI) ONLY — seal the north corridor so flying-over-walls is observable:
  // for (int x = 11; x <= 13; x++) for (int y = 0; y <= 7; y++) _run.Sim.Grid.Blocked[x, y] = true;
  // _run.Sim.Field.Recompute();
  ```
  (`Vec2i` lives in `Bloomfall.Sim.Grid` — add the using if the compiler asks; `GameCommandPlantOrganism`/`TickClock` are already in scope via Boot's usings.)

  (b) Replace `_run.Sim.Advance((float)delta);` in `_Process` with:
  ```csharp
  for (int i = 0; i < 6; i++) _run.Sim.Advance((float)delta); // M3-004 QA throwaway: 6x speed
  ```

  (c) After the wave-advance block in `_Process`:
  ```csharp
  // M3-004 QA throwaway: auto-Ready parks + heal (DeterminismTests harness pattern)
  if (_run.Sim.State.Phase == Bloomfall.Sim.Core.RunPhase.Tending)
  {
      _run.Sim.Ready();
      if (_run.Sim.State.Wave >= 5) _run.Sim.State.SapLevel = 100;
  }
  foreach (var e in _run.Sim.State.Enemies)
  {
      if (e.Movement == "flying" && _run.Sim.Grid.Blocked[e.Tile.X, e.Tile.Y])
          GD.Print($"Bloomfall QA — flying {e.TypeId} id={e.Id} on blocked tile ({e.Tile.X},{e.Tile.Y})");
      if (e.TypeId == "burrower" && e.PassedFirstLine && !_qaLatched.Contains(e.Id))
      { _qaLatched.Add(e.Id); GD.Print($"Bloomfall QA — burrower id={e.Id} surfaced at ({e.Tile.X},{e.Tile.Y})"); }
      if (e.TypeId == "spore_thief" && e.CarriedSample is not null && !_qaCarrying.Contains(e.Id))
      { _qaCarrying.Add(e.Id); GD.Print($"Bloomfall QA — thief id={e.Id} carrying {e.CarriedSample}"); }
  }
  ```
  with fields `private readonly System.Collections.Generic.HashSet<int> _qaLatched = new();` and `... _qaCarrying = new();`.

- **Wave-8 spawn arithmetic (from `data/waves/heartwood.json`, T0 = wave arm tick = `WaveActiveSinceTick`):** wave 8 = spore_thief×4 vent_north dues 0/30/60/90 (spawn T0+1/31/61/91), cinderling×8 vent_east start_due 120 (dues 120…330), husk×3 vent_north start_due 360 (dues 360/390/420). Spawn tick = T0 + due + 1. March speeds: thief 4.0 t/s (15 ticks/tile), cinderling 3.0 (20), husk 1.5 (40), burrower 2.0 (30), ash_moth 3.5 (~17; unit-test crossings 18/35/52/69/86/103/120/138). Vent tiles: vent_north [12,0], vent_east [23,8]; Heartwood [12,8]; root nodes [11,7],[12,7],[13,7],[11,8],[13,8],[11,9],[12,9],[13,9]. Golden map 24×16, NO natural blocked tiles (walls in fixtures are sealed by the test/patch). Starting sap wallet 120 (`data/fertility.json`), Bulb costs 40; wave rewards bank to the wallet (30/35/40/45/50/55/60 for waves 1–7). Leak drain per wave (leak-only): w1 12, w2 20, w3 36, w4 25, w5 38, w6 60, w7 44, w8 42. SapLevel hits 7 at the wave-4 park — the harness heals to 100 on Ready for wave ≥ 5 (DeterminismTests pattern), so no Defeat.
- **Evidence dir:** `PROGRESS/shared/M3-004-enemy-roster-behaviors/evidence/`. Naming: `TC-NN.log`, `TC-NN.probe.cs`, `TC-NN.state.json`, `TC-NN.before.png`, `TC-NN.after.png`.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | branch HEAD 6959785; no build needed | 1. `grep -c '"armor": 3' data/enemies.json` 2. `python3 -c` load `data/enemies.json`: assert ids {cinderling, husk, ash_moth, burrower, corruptor, spore_thief} present with hp/leak 20/2, 90/6, 25/3, 40/4, 50/3, 30/2; speeds 3.0/1.5/3.5/2.0/1.5/4.0; husk `armor` 3; corruptor `soil_poison` true; spore_thief `steals_slotted_organ` true; `sample_drops` = chance 0.25 / cap 6 / overflow 5 / run_start_rack ["thorn","lure"]; primary/secondary pairs per §6.1 (thorn/lash, spit/rootlock, hum/lure, rootlock/eye, spit/leech, lure/beacon). 3. `diff data/enemies.json src/Bloomfall.Game/res/data/enemies.json` and same for organs.json. 4. `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyStatsDataTests` | (1) count == 1. (2) all assertions hold; exit 0. (3) diffs empty. (4) `Passed! — Failed: 0`, 5+ tests passed | TC-01.log (all four outputs concatenated) |
| TC-02 | AC 2 | headless | as TC-01 | `dotnet test tests/Bloomfall.Sim.Tests --filter CombatTests` | `Failed: 0`; the run includes `DamagePipeline_ArmorReducesFlat` (armor 3 vs 12 → 9/hit; armor ≥ dmg → 0 dealt; clamp at 0) and the armor-0 identity pins (`DamagePipeline_AppliesExactlyTwelveDamage`, `_HpClampsAtZero`); 21/21 passed | TC-02.log |
| TC-03 | AC 3 | headless (xunit probe) | seed 1234, golden data (`data/`); probe file `M3004WaveProbe.cs` per below | Probe `Wave5_FlyingMothsCrossSealedCorridor`: `Run(seed: 1234, dataRoot: repo/data)`, seal cols 11–13 rows 0–7 (`grid.Blocked[x,y] = true`), `BeginWave()`, `Field.Recompute()`, `SapTricklePerSecond = 0`. Drive waves 1→4 leak-only (`Advance(TickClock.Dt)` loop; on `Phase == Tending` call `Ready()`); on Ready to wave 5 set `SapLevel = 100`. Record T0 = `WaveActiveSinceTick` at wave-5 arm. Asserts: at T0+18 `Enemies[0].Tile == [12,1]` and `Grid.Blocked[12,1]`; at T0+138 `SapLevel == 97` (first moth leaked, 100−3); at T0+450 zero `ash_moth` enemies remain (all 10 leaked); at T0+650 `Phase == Tending`, `Wave == 5`, `SapLevel == 62` (100−38), `LastRewardedWave == 5`. Run: `dotnet test tests/Bloomfall.Sim.Tests --filter M3004WaveProbe` | `Failed: 0` for the probe fact; every listed assert holds (a failed assert fails the test run with the exact expected/actual pair in output) | TC-03.log + TC-03.probe.cs (copy of the probe file) |
| TC-04 | AC 4 | headless (xunit probe) | seed 1234, golden data; same probe file | Probe `Wave7_BurrowerLatchesAndSurfaces`: drive waves 1→6 leak-only with auto-Ready + heal at wave ≥ 5 (SapLevel checkpoints: 7 at w4 park, 62 at w5 park, 40 at w6 park). At wave-7 arm (T0 = `WaveActiveSinceTick`): plant bare Bulb (no organs) at root node [13,8] via `PlantOrganism(new GameCommandPlantOrganism(new Vec2i(13,8), "bulb", Array.Empty<string>()))` — assert `outcome.Ok`. Asserts: at T0+301 `Enemies[0]` (burrower id 1, due 0 → spawn T0+1, 2.0 t/s → 30 ticks/tile, 10 tiles row 8 west) has `Tile == [13,8]` and `PassedFirstLine == true`; at T0+331 burrower 1 leaked (`SapLevel == 96`) and burrower 2 (spawn T0+31) is at [13,8] latched; at T0+850 `Phase == Tending`, `Wave == 7`, `SapLevel == 56` (100−44), `LastRewardedWave == 7` | `Failed: 0`; all asserts hold | TC-04.log + TC-04.probe.cs |
| TC-05 | AC 5 | headless (xunit probe) | seed 1234, golden data; same probe file | Probe `Wave8_ThiefStealFleeLeak`: drive waves 1→7 (auto-Ready + heal ≥ 5; SapLevel 56 at w7 park). At wave-8 arm plant Bulb ["lure"] at [12,7] and pin `Organisms[^1].GrowthStage = 2` (PlantBulb pattern; wallet 120+375−40 = 455 ≥ 40). T0 = arm tick. Asserts: at T0+106 thief id 1 `Tile == [12,7]`, `CarriedSample == "lure"`, `Fleeing == true`, `FleeFromTile == [12,7]`, and organism [12,7] `OrganSlots` empty; at T0+121 thief 1 `Tile == [13,7]` and `Fleeing == false` (flee cleared: distance 2 > steal distance 1); at T0+151 thieves 1+2 leaked (`SapLevel == 96`); at T0+211 all four thieves leaked (`SapLevel == 92`); at T0+850 `Phase == Tending`, `Wave == 8`, `LastRewardedWave == 8`, `SapLevel == 58` (100−42: thieves 8 + cinderlings 16 + husks 18), `Samples.Items == ["thorn","lure"]` (no kills — lure bulb doesn't fire), `FirstKilledTypes` empty (negative: leak loses carry, nothing reaches the rack) | `Failed: 0`; all asserts hold | TC-05.log + TC-05.probe.cs |
| TC-06 | AC 6 | headless (xunit probe) | seed 1234, golden data; same probe file | Three probe facts: **(a)** `Wave8_DropsKillDeterminism`: drive waves 1→8 leak-only (as TC-05) but plant Mature Bulb ["thorn"] at [13,8] (root node; thorn rng 4 Chebyshev covers row 8 x∈[9,17] and column 12 y∈[4,12]); cinderlings (20 HP, thorn 12→2 hits) die in the row-8 window, husks (90 HP armor 3 → 9/hit, ~4 hits land in the 200-tick window) leak. At wave-8 park (≤ T0+850): `FirstKilledTypes` contains "cinderling"; `Samples.Items` starts with ["thorn","lure","thorn"] (run-start rack + first-kill guarantee, acquisition order); all rack items ∈ {thorn, lure, lash}; `Samples.Items.Count ≤ 6`; `58 ≤ SapLevel ≤ 74` (cinderling kill count varies). Then build run B identically (seed 1234) and assert `JsonSerializer.Serialize(runB.Sim.State)` equals run A's byte-for-byte at park (AC 6 determinism + drops-stream discipline end-to-end). **(b)** `RackCapOverflow_DirectResolveDrops`: fresh `Run(seed: 1234, golden)`, `BeginWave()`, trickle 0; rack starts ["thorn","lure"]; call `sim.ResolveDrops(new Enemy { Id = i, TypeId = t })` for the 6 distinct MVP types (cinderling, husk, ash_moth, burrower, corruptor, spore_thief — stats come from the data loader): assert `Samples.Items.Count == 6`, `Compost.Amount == 10` (2 overflowed samples × 5), `FirstKilledTypes.Count == 6`. **(c)** `Wave8_CheckpointCarryRestore`: as (a) but capture at T0+106-equivalent with a carrying thief on the board (`RunCheckpoint.CaptureJson(run)`); restore; assert re-capture hash identical AND restored rack/`FirstKilledTypes`/thief `CarriedSample` equal the pre-capture values (19-prop envelope, schema v1) | `Failed: 0` for all three facts; every listed assert holds; (a)'s byte-identity assert prints both JSONs on failure | TC-06.log + TC-06.probe.cs |
| TC-07 | AC 7 | headless | seed-independent (unit pins) | `dotnet test tests/Bloomfall.Sim.Tests --filter CombatTests` (same run as TC-02 — record once) AND `grep -n '"hits_air": true' data/organs.json` | CombatTests `Failed: 0` (21/21) including `Targeting_AirEligibility_DataDriven` (hitsAir true → flying selectable, false → null, burrower never eligible, out-of-range → null), `HumKillsAshMoth_Integration` (hum kills marching ash_moth before leak; ground-only thorn never fires at it), `Targeting_IgnoresFlyingEnemy` (Thorn ground-only stays green). Grep: exactly 1 match, on the hum organ only | TC-07.log |
| TC-08 | AC 8 | headless | stale-assembly checklist done (SyncData + full build) | 1. `dotnet test tests/Bloomfall.Sim.Tests` 2. `dotnet test tests/Bloomfall.Game.Tests` 3. `dotnet test tests/Bloomfall.Tool.Tests` 4. `dotnet test tests/Bloomfall.Sim.Tests --filter CheckpointTests` | (1) `Failed: 0`, 262 passed. (2) `Failed: 0`, 34 passed. (3) `Failed: 0`, 57 passed. (4) `Failed: 0`, 11 passed (`Capture_ProducesVersionedEnvelope` 19-prop pin incl. `Samples`/`FirstKilledTypes`; `Samples_FirstKilledTypes_CarryState_SurviveSnapshotRestore`) | TC-08.log |
| TC-09 | AC 8 (manual headless wave-8) | headless (Godot) | stale-assembly checklist: SyncData → `dotnet build`; Boot patched per Environment contract (b)+(c), NO corridor seal; probe plants from (a) active | `cd src/Bloomfall.Game && timeout 180 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . > TC-09.log 2>&1` (exit 124 = expected timeout kill). Grep the log | All of: `Bloomfall boot — run seeded` present; `Bloomfall sim tick — tick=` lines present (sim actually ticks); `Bloomfall wave advance — wave 7 cleared, wave 8 active` present; `Bloomfall wave advance — wave 8 cleared, wave 9 active` present (wave 8 PARKS — unsealed map, all wave-8 enemies leak: drain 42, SapLevel 58 > 0); `Bloomfall QA — thief id=1 carrying lure` present; zero occurrences of `SCRIPT ERROR`, `Invalid set index`, `null instance`, `Cannot instantiate C# script` | TC-09.log |
| TC-10 | AC 8 (manual GUI flight/burrow watch) | gui (best-effort screenshots) | stale-assembly checklist: SyncData → `dotnet build`; Boot patched per Environment contract (a)+(b)+(c) PLUS the corridor seal lines uncommented (cols 11–13 rows 0–7 `Blocked = true` + `Field.Recompute()`); seed 1234 (Boot hardcode) | `cd src/Bloomfall.Game && timeout 150 /Applications/Godot_mono.app/Contents/MacOS/Godot . > TC-10.log 2>&1`. During the run (waves 1–7 take ~30–60 s at 6× speed): grab `screencapture -x TC-10.before.png` around wave 5 (ash moths) and `TC-10.after.png` around wave 7 (burrowers) — best-effort; if no display is available, record the reason in TC-10.log and rely on the log greps (headless equivalents: TC-03/TC-04). After kill, revert the patch: `git checkout -- src/Bloomfall.Game/Scenes/Boot.cs` | Log greps, all must hold: `Bloomfall QA — flying ash_moth id=` count ≥ 70 (10 moths × ~7 blocked tiles each, printed per tick while on a blocked tile); `Bloomfall QA — burrower id=` `surfaced at (13,8)` count ≥ 1 (all 5 wave-7 burrowers latch on the bare-Bulb organism tile); `Bloomfall QA — thief id=1 carrying lure` count == 1 (thief 1 steals the Mature ["lure"] bulb at [12,7]; thieves 2–4 find empty slots — negative); `Bloomfall wave advance — wave 6 cleared, wave 7 active` present; zero `SCRIPT ERROR`/exception patterns. KNOWN-GUI-ONLY artifact (do not fail the case): with the corridor sealed, the fleeing thief's `FleeFromTile` [12,7] is blocked → `FlowField.Unreachable`, so flee-clear (`distance > Unreachable`) never trips and wave 8 never parks — expect NO "wave 8 cleared" line in GUI; the park is proven headless by TC-09/TC-05 | TC-10.log + TC-10.before.png + TC-10.after.png (or reason-for-no-screenshot) |
| TC-11 | regression (blast radius: Sim.cs dispatch/death-sweep/DamagePipeline/Targeting/RunState + data) | headless | stale-assembly checklist done | 1. Godot headless smoke gate, 15 s: `cd src/Bloomfall.Game && timeout 15 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . > TC-11-smoke.log 2>&1` (unpatched Boot — exit 124 expected). 2. Grep TC-11-smoke.log | (1) exit code 124 (timeout kill of the still-running engine — expected, not a failure); (2) `Bloomfall boot — run seeded` present, `Bloomfall sim tick — tick=` present ≥ 1 line (view sync with the new serializable enemy fields — `Armor`/`PassedFirstLine`/`CarriedSample`/`Fleeing` — does not crash the renderer), `Bloomfall wave advance — wave 1 cleared, wave 2 active` present (wave-1 leak-only completion still works after the dispatch change), zero `SCRIPT ERROR`/`Invalid set index`/`null instance`/`Cannot instantiate C# script` | TC-11-smoke.log |

### Probe file skeleton (TC-03…TC-06 share one file)

`tests/Bloomfall.Sim.Tests/M3004WaveProbe.cs` (untracked; `using` set copied from `EnemyBehaviorTests.cs`/`DropTests.cs`/`DeterminismTests.cs`):

```csharp
public class M3004WaveProbe
{
    // RepoRoot()/GoldenDataDir/AdvanceTicks: copy verbatim from EnemyBehaviorTests.
    // Drive helper (DeterminismTests harness pattern):
    private static long DriveToWave(Bloomfall.Sim.Run run, int targetWave, int maxTicks)
    {
        for (int t = 1; t <= maxTicks; t++)
        {
            run.Sim.Advance(TickClock.Dt);
            if (run.Sim.State.Phase == RunPhase.Tending)
            {
                run.Sim.Ready();
                if (run.Sim.State.Wave >= 5) run.Sim.State.SapLevel = 100;
            }
            if (run.Sim.State.Wave == targetWave && run.Sim.State.Phase == RunPhase.Combat)
                return run.Sim.State.WaveActiveSinceTick; // T0
        }
        throw new InvalidOperationException($"wave {targetWave} not armed within {maxTicks} ticks");
    }
    // [Fact] Wave5_FlyingMothsCrossSealedCorridor / Wave7_BurrowerLatchesAndSurfaces /
    // Wave8_ThiefStealFleeLeak / Wave8_DropsKillDeterminism /
    // RackCapOverflow_DirectResolveDrops / Wave8_CheckpointCarryRestore — asserts per TC table.
}
```

Budget note: each wave probe drives ≤ 10 000 ticks of pure sim — sub-second per fact.

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC 1 roster data | TC-01 | data grep + loader test filter; SyncData parity checked |
| AC 2 husk armor | TC-02, TC-06a (husk leak arithmetic in wave 8: armor 3 → 9/thorn hit, husks survive the window and leak 6) | armor ≥ dmg → 0 clamp pinned in TC-02's filter run |
| AC 3 flying | TC-03 (wave-5 integration, sealed corridor), TC-10 (GUI watch) | unit pins (`Flying_BeelinesStraightAcrossBlockedTiles`, axis rule) live in the suite (TC-08) |
| AC 4 burrower | TC-04 (wave-7 latch/surface integration), TC-10 (GUI watch) | no-organism-keeps-tunneling unit pin in suite |
| AC 5 thief | TC-05 (wave-8 steal/flee/leak + negative: empty slots, leak-loses-carry), TC-06c (carry survives checkpoint), TC-10 (GUI carry line) | Mature-only/Juvenile-untouched unit pins in suite |
| AC 6 drops + rack | TC-06a (first-kill guarantee via real thorn kills, dual-run byte-identity), TC-06b (cap 6 → overflow 5 compost, direct ResolveDrops), TC-05 (negative: leak-only → rack untouched) | 25%-rate exact-draw-count + drops-stream-only pins live in DropTests (suite, TC-08); wave-8 re-verifies end-to-end |
| AC 7 anti-air | TC-07 | golden hum has no firing stats until M4 — no GUI-observable anti-air kill exists yet; integration pin is `HumKillsAshMoth_Integration` (suite) |
| AC 8 suite + pins + manual | TC-08 (suite counts + checkpoint 19-prop pin), TC-09 (headless wave-8 on the real Godot binary), TC-10 (GUI flight/burrow watch) | the story-plan's two deferred manual checks are TC-09 + TC-10 |
| regression | TC-11 (smoke gate: view sync + wave-1 loop), TC-08 (full suites) | files-changed blast radius (Sim.cs dispatch/death sweep, DamagePipeline, Targeting, RunState, data) is covered by the three suite runs + smoke gate |

Gaps / harness needs (BACKLOG-005): no `--qa-script` state dump means the GUI cases (TC-10) lean on the throwaway patch's GD.Print lines instead of a state dump — acceptable, the headless equivalents (TC-03/04/05/06/09) carry the tick-exact assertions. When BACKLOG-005 lands, TC-10's log greps can be replaced by `--qa-script` scripted assertions and `--qa-screenshot` captures.

## Out of scope

- Audio, performance/FPS, visual polish (sprite art, bezier curvature — view-level M4+).
- Golden hum firing mechanics (dmg/rate/rng/projectile_speed land M4) — anti-air is eligibility-only here (AC 7).
- Burrower-specific targeting (Eye/Rootlock, M4), Soloist boss behavior (M6-001), Siege Bellow roar (post-MVP, CONSISTENCY_AUDIT M9), Spit DoT / Eye crit / Leech conversion (M4/M2 leftovers).
- Dream framework (M3-005), bench/codex UI (M4-002/003) — wave 2/6/10 DreamEvents fire silently; not QA'd here.
- Live player interaction (click-to-plant gameplay loop, Tending-phase economy play) — the QA harness input story (BACKLOG-005) is pending; the throwaway patch substitutes sim-API planting.
- Wave 9–12 behavior (corruptor wave 10, boss wave 12) — out of this story's ACs; wave-8 park proven in TC-09, waves 9+ only appear in the suite's wave-11 checkpoint pin.