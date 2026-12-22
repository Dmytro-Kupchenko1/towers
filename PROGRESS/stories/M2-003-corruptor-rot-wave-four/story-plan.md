---
story-key: M2-003-corruptor-rot-wave-four
step: 1
subject: story.md
subject-revision: 08a22ea + 1c5d96b3
produced-at: 2026-12-22 13:48
---

# Story Plan: M2-003-corruptor-rot-wave-four

## Restated story

As a player, I want the Corruptor to walk-poison tiles into pure rot and waves 2–4 to
run with pressure wave 4, so the fertility gamble has a threat and M2 exits: the core
tension loop exists (wave 4 playable).

Wave 1 (M1-004) already proves the loop: Cinderlings march from vent_north, die into
piles, decay into Compost + Fertility (M2-001), harvestable by Sickle (M2-002). This
story adds the other half of the gamble and the next three waves:

- **Corruptor** (GDD §10): HP 50, Slow, leak 3 — "Poisons soil tiles as it walks
  (rot without corpses: no Compost, no Fertility — pure hazard) — attacks your
  *economy*." ARCHITECTURE §3.4: "Corruptor poison creates [RotTiles] directly."
- **Rot bloom** (GDD §7 line 142, ARCHITECTURE §3.6): above 60% Fertility, "Rot
  blooms — toxic patches appear under corpses." This resolves M2-001's deferred
  ">60% auto-bloom" open question.
- **Waves 2–4** (Appendix B): wave 2 "Two Throats" (split-spawn pairs, N+E, +35),
  wave 3 "Shells" (4 Husks + 6 Cinderlings, N, +40), wave 4 "The Tinkerer"
  *(pressure)* (3 Corruptors + 8 Cinderlings, E, +45, "Fertility crosses 60%: first
  Rot bloom"). A minimal sim-side wave script bridges until M3-002's WaveDirector.

## Acceptance criteria

1. **Enemy stats in `data/enemies.json`** (GDD §10): husk = `{ hp: 90, leak_damage: 6,
   speed_tiles_per_sec: 1.5, movement: "ground" }`; corruptor = `{ hp: 50,
   leak_damage: 3, speed_tiles_per_sec: 1.5, movement: "ground", soil_poison: true }`
   (existing keys kept). "Slow" has no GDD number — 1.5 tiles/sec (half cinderling's
   invented-tuned 3.0) is invented tuning, documented in a `$comment` in the data
   file per the M0-002 precedent. Test: `Run` loads both types with exact values
   (data-integrity: every wave enemy now has stats).
2. **Corruptor walk-poison:** each time a Corruptor enters a new tile, that tile
   becomes a Rot tile with `Source = "corruptor"` (idempotent when already rot);
   the poison itself grants no Compost and no Fertility (§10 "pure hazard").
   No timer constant — the tile-transition trigger needs none. Test: spawn a
   Corruptor headless, advance ticks, assert rot tiles appear on traversed tiles
   with the corruptor source and Compost wallet unchanged.
3. **`RotTile.Source`** (`"corpse" | "corruptor"`, serializable on RunState):
   Sickle harvest branches on source — corpse/bloom rot pays `sickle_banks_compost`
   (12) + 0 Fertility (unchanged M2-001/M2-002 behavior); corruptor rot is cleared
   for **0 Compost** (§10). Test: harvest outcomes + wallet deltas for both sources.
4. **Rot bloom rule** (resolves M2-001's deferred open question; GDD §7 line 142 /
   ARCHITECTURE §3.6 ">60%: Rot blooms under corpses"): new data key
   `rot_bloom_threshold: 0.6` in `data/fertility.json` (fail-fast load). While
   `Fertility.Value > threshold`, corpse piles convert to Rot tiles on the next
   `CorpseDecaySystem` tick — bypassing the 45 s decay and 90 s rot timers, paying
   no decay Compost and no Fertility (the payout lives in the safe band; riding
   high is the price). First crossing latches a one-shot flag
   (`FirstRotBloomFired`, serializable) for the wave-4 teach beat and tests.
   Test: fertility 0.65 + fresh pile + one step → rot tile (source corpse),
   Compost +0, latch set; fertility ≤ 0.6 → pile survives as a pile.
5. **`data/waves/heartwood.json` waves 2–4 pinned per Appendix B** (replacing the
   linear placeholder for these waves only; waves 5–11 stay TODO for M3-002):
   - wave 2: 10 cinderlings total — 6 singles from `vent_north` at dues
     0/30/60/90/120/150 (wave-1 pattern) + 2 split-spawn pairs at dues 180 and 210
     (each pair = one cinderling from `vent_north` and one from `vent_east`
     releasing on the same tick, "converging mid-map"); vents N+E; `sap_reward: 35`.
   - wave 3: 6 cinderlings from `vent_north` at dues 0/30/60/90/120/150 + 4 husks
     at dues 180/210/240/270; vent N; `sap_reward: 40`.
   - wave 4 *(pressure)*: 8 cinderlings from `vent_east` at dues
     0/30/.../210 + 3 corruptors at dues 240/270/300; vent E; `sap_reward: 45`;
     `pressure: true`.
   - `vents_by_wave` populated for waves 1–4. Wave 1 unchanged (regression guard).
6. **Minimal sim-side wave script** (`Bloomfall.Sim/Waves/WaveScript.cs`, new):
   ordered waves 1–4, each with per-vent `SpawnQueue`s (SpawnQueue stays
   single-vent, unchanged) + sap reward + pressure flag. In `Sim.Step`: release due
   entries from every queue of the active wave (spawn at each queue's vent tile);
   wave complete = all queues exhausted AND `State.Enemies` empty → one-shot
   `GrantWaveReward(wave)`, advance `State.Wave`, activate next wave; wave 4 is
   terminal for this story. `Sim.Spawns` (single queue) is superseded by the
   script's active queues; `Run` wires waves that carry compositions from the data
   file. Test: headless `Run(seed, dataRoot)` driven past all four waves with
   exact spawn ticks/types/vents per AC 5, rewards +30/+35/+40/+45 granted once
   each, `State.Wave` ends at 4.
7. **Wave 4 end-to-end (pressure wave):** 3 corruptors + 8 cinderlings spawn from
   vent_east at the pinned dues; leaks deduct leak damage from SapLevel (cinderling
   2, corruptor 3, §10); the wave completes with every enemy dead or leaked; +45
   Sap granted exactly once. Test: scripted combat (planted Bulb+Thorn kills),
   assert spawn set, leak math, reward one-shot.
8. **Fertility crosses 60% → bloom fires** (Appendix B wave-4 teach beat,
   emergent): with decay-pile banking, Fertility crosses 0.6 during waves 2–4 play
   and rot blooms via AC 4. The threshold mechanics are pinned by AC 4 tests; the
   empirical crossing wave is a QA observation, not a sim assertion (banking
   everything can cross 60% as early as wave 3 — see Risks). Test: unit — drive
   fertility past the threshold via decay grants, assert bloom conversion.
9. **Determinism:** same seed + same inputs → identical final state (spawn ticks,
   rot tiles + sources, wallets, SapLevel) across two runs of waves 1–4. No RNG in
   poison/bloom/script (pure arithmetic, list order — §3.14). Test: two-run state
   comparison.
10. **Boot/GUI progression (manual check):** Boot kickoff generalized — HUD shows
    `Wave: 1→2→3→4` honestly as the script advances; corruptor/husk sprites render
    (already registered, M1-004 knowledge #3/#6 — guarded load, no view changes
    needed). Check: `dotnet build BLOOMFALL.sln`, `dotnet test` both suites green,
    Godot headless smoke (no SCRIPT ERROR, waves progress), then GUI run with the
    stale-assembly checklist (SyncData → build → restart editor → run).

## Scope

**In:**
- `data/enemies.json`: husk + corruptor stats (AC 1).
- `data/waves/heartwood.json`: waves 2–4 compositions, vents, intervals, rewards
  35/40/45, pressure flag; `vents_by_wave` for 1–4 (AC 5).
- `data/fertility.json`: `rot_bloom_threshold: 0.6` (AC 4).
- `RotTile.Source` + sickle source branch (AC 3); corruptor walk-poison (AC 2);
  rot bloom pass in `CorpseDecaySystem` + first-crossing latch (AC 4).
- Sim-side minimal `WaveScript` (waves 1–4, per-vent queues, completion → reward →
  advance) + `Sim`/`Run` wiring; Boot kickoff generalization; `WaveRewardGate`
  generalized to per-wave schedules or retired in favor of the script (Game.Tests
  stay green either way) (AC 6, 10).

**Out:**
- Full `WaveDirector`, 12-wave table, inter-wave pacing, pressure-wave scaling,
  soft-lock guard — M3-002 (waves 5–11 data stays placeholder).
- Phase state machine (Scouting/Tending/Victory) — M3-001; waves run Combat-only
  exactly as today (Boot sets `Phase = Combat`).
- Husk armor reduction in `DamagePipeline` — M3-004 owns Husk armor/leak behaviors
  (M3-004 story attributes Corruptor behavior to this story); husk is a 90 HP
  sponge here. Ash Moth/Burrower/Spore Thief stats — M3-004.
- Spit seed-pool unlock (wave-3 scripted tutorial exception) — M4-002 bench/grafts.
- Dreams after wave 2 — M3-005 dream framework. Feral mutations, toxic-soil Feral
  outcome, nightmare guard — M5-001/M5-003. Heartwood regen — not scheduled.
- Sickle-clears-corruptor-rot-for-compost variants beyond AC 3; Maw behavior
  unchanged (eats all rot for 12 × 1.5 regardless of source — existing M2-001 AC).

## Touchpoints

- **data/**: `enemies.json` (husk/corruptor stats + tuning comment),
  `waves/heartwood.json` (waves 2–4 pinned), `fertility.json` (bloom threshold).
  Remember `tools/SyncData` before any Godot run.
- **src/Bloomfall.Sim/**:
  - `Entities/RotTile.cs` — `Source` field (serializable).
  - `Entities/Enemy.cs` — `EnemyStats` gains the soil-poison flag (optional,
    additive-trailing like `Movement`, M1-003 precedent); `Run` reads
    `soil_poison`.
  - `Waves/WaveScript.cs` — new: wave entries (per-vent queues, reward, pressure).
  - `Core/Sim.cs` — spawn block iterates the active wave's queues (supersedes
    `Sim.Spawns`); wave-completion → reward → advance; corruptor tile-transition
    poison in the movement block (step 3).
  - `Core/RunState.cs` — `FirstRotBloomFired` latch + wave-script position
    (serializable; mercy/replay contract).
  - `Economy/CorpseDecaySystem.cs` — bloom conversion pass (fertility > threshold →
    piles → rot, no payout) before/with the rot-conversion pass.
  - `Economy/EconomyConfig.cs` — `rot_bloom_threshold` required key, fail-fast
    (M0-001 contract; existing partial-root pins in RunDataRootTests must be
    checked).
  - `Run.cs` — wire waves 2–4 from the data file (the wave-1-only block becomes
    script-shaped); enemy-stats loader already picks up any type with hp/leak/speed.
  - `Waves/SpawnQueue.cs`, `Waves/WaveDirector.cs` — unchanged (stub stays for
    M3-002).
- **src/Bloomfall.Game/**: `Scenes/Boot.cs` (kickoff generalization, wave HUD),
  `WaveRewardGate.cs` (generalize or retire — M1-004 knowledge #5 said replace the
  derivation when the director lands; the script lands first here).
- **tests/**: `tests/Bloomfall.Sim.Tests` (new: wave script, corruptor poison, rot
  bloom, harvest source, data integrity, determinism); `tests/Bloomfall.Game.Tests`
  (`WaveRewardGateTests.cs` updated or retired with the gate).

## Dependencies & constraints

- **depends-on satisfied:** M2-001 (state `done`, PR #10 merged — git log
  `eba5be3`/`b0f5432`; no board-vs-git drift) and M0-002 (state `done`). M2-002
  (Sickle harvest, PR #11 merged) is also done — its sickle math is what AC 3
  branches on. Dependency ordering is the orchestrator's job; nothing unsatisfied.
- **GDD wins on drift:** the story draft's ">60% of map tiles rot" contradicts GDD
  §7 (the 60% is on the Fertility **meter**, band table 60–80% "Rot tiles bloom";
  ARCHITECTURE §3.6 agrees). Resolved as AC 4. The draft's "Corruptors appear wave
  3+" contradicts Appendix B (wave 3 = 4 Husks + 6 Cinderlings, no Corruptors;
  Corruptors debut wave 4 "The Tinkerer"). Resolved: Corruptors spawn in wave 4.
- **Numbers trace to docs:** HP/leak per GDD §10; rewards +35/+40/+45 per Appendix
  B; starting state (120 Sap, Fertility 20%) unchanged (Appendix B). The only
  invented numbers are the "Slow" speed (1.5 tiles/sec, husk + corruptor) and the
  wave spawn dues/interval pattern (wave-1's 30-tick interval extended) — both
  documented in data `$comment`s per the M0-002 precedent.
- **Determinism (§3.14, AGENTS.md):** no unseeded RNG anywhere in this story's
  systems; poison/bloom/script are pure arithmetic over list order. Same seed +
  inputs → identical state (AC 9). `RunState` stays fully serializable.
- **Boundaries:** Sim is net8.0, zero Godot API; numbers live in `data/`, never in
  C# constants (except the existing pinned `ToxicSoilSeconds = 10` code constant,
  untouched). Testable logic stays headless (Node2D lives in the Game shell).
- **M3-002 boundary:** the script is minimal — no season schedule, no dream
  triggers, no pacing between waves (next wave activates the tick the previous
  completes); M3-002 replaces it with the real director.

## Risks & open questions

1. **Wave-2 split-pair reading** (resolved, pinned): "6 Cinderlings + 2
   split-spawn pairs" = 10 cinderlings total (6 singles N + 2 pairs, one N and one
   E each, simultaneous). The alternative reading (pairs included in the 6) is
   recorded; the pinned schedule (AC 5) is what tests assert. If Appendix B
   intended 8 total, retune is a data-only change.
2. **Bloom may cross 60% before wave 4:** banking every decayed pile (+4%/pile)
   can push Fertility past 0.6 during wave 2–3 (wave 1's 6 kills alone reach
   20%+24% = 44%). The teach beat ("Fertility crosses 60%: first Rot bloom", wave
   4) is emergent, not scheduled — mechanics are pinned by threshold tests, the
   empirical crossing wave goes to QA observation. Acceptable: the beat fires
   whenever the crossing happens; harvesting moderates it exactly as intended.
3. **Corruptor rot trail is heavy:** at 1.5 tiles/sec over the ~11-tile east lane,
   each Corruptor lays ~11 corruptor-source rot tiles (3 Corruptors ≈ 33 tiles of a
   24×16 map). That is the intended "economy attack" pressure, but if QA finds it
   swamps the map, a poison-interval constant (e.g. poison every N ticks) is the
   tuning knob — data-only, documented, no code reshape.
4. **`WaveRewardGate` fate:** retiring it deletes Game-side wave logic the HUD
   currently uses for the +30 hint; generalizing keeps the gate shape M1-004
   pinned. Either way `WaveRewardGateTests` must stay green — pick one in the impl
   plan and pin it there.
5. **`Sim.Spawns` removal is a breaking API change** for any test constructing
   queues directly (WaveOneLoopTests and M0-002 pins). Keep wave 1's empirical
   pins (spawns [1,30,...,150], kills/leaks per M1-004 knowledge #8) green by
   feeding wave 1 through the same script shape.
6. **EconomyConfig fail-fast pins:** adding a required `rot_bloom_threshold` key
   can break partial-data-root tests (RunDataRootTests pins per-file exception
   order). Impl plan must check those pins before making the key required.
7. **Open (non-blocking):** should bloomed (fertility-driven) rot tiles pay the
   Sickle's 12 Compost? GDD §7.1 line 149 says rot tiles from piles are
   sickle-clearable for 12 — pinned yes (source corpse). Only corruptor-source rot
   pays 0. No further ambiguity.

## Suggested test strategy

- **tests/Bloomfall.Sim.Tests** (xunit, headless — primary; this story is
  sim+data):
  - `WaveScriptTests`: per-wave spawn ticks/types/vents for waves 1–4 (exact dues
    per AC 5), completion → one-shot reward (+30/+35/+40/+45), `State.Wave`
    progression, wave-4 terminality; wave-1 regression pins stay green.
  - `CorruptorPoisonTests`: tile-transition rot with source corruptor,
    idempotence on rot tiles, zero Compost/Fertility from poisoning.
  - `RotBloomTests`: threshold crossing (0.65 → bloom next tick, no payout, latch;
    ≤0.6 → pile survives), bypasses 45/90 s timers, source corpse.
  - `HarvestSourceTests`: sickle on corpse/bloom rot → 12 Compost + 0 Fertility;
    corruptor rot → cleared, 0 Compost.
  - `EnemyStatsDataTests` (data integrity): husk/corruptor exact stats from shipped
    data; every wave-2–4 enemy id exists with stats (ARCHITECTURE §6 integrity).
  - `DeterminismTests`: two runs, waves 1–4, identical state hash (spawn ticks,
    rot tiles + sources, wallets, SapLevel).
  - Naming: spaced test names break `--filter` (M2-002 knowledge) — use compact
    contiguous names.
- **tests/Bloomfall.Game.Tests**: `WaveRewardGateTests` updated or retired per
  Risk 4; Boot kickoff change covered by existing boot smoke if present.
- **Manual/headless (AC 10):** `dotnet build BLOOMFALL.sln`; both xunit suites;
  Godot headless smoke (`--headless`, kill after a few seconds, grep for SCRIPT
  ERROR); GUI run with the stale-assembly checklist (SyncData → build → restart
  editor → run) watching waves 1→4, corruptor rot trail, and the bloom beat.