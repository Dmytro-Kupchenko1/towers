---
story-key: M3-002-wave-director-twelve-waves
step: 1
subject: story.md + story-evaluation.md
subject-revision: f23e258 + f45a7639 + 4ff72d48
produced-at: 2026-12-22T23:12:52Z
---

# Story Plan: M3-002-wave-director-twelve-waves

## Restated story

As a developer, I want `WaveDirector` driven by a fully populated
`data/waves/heartwood.json` — 12 waves with per-wave enemy composition and
counts, vent assignments, pressure flags on waves 4/8/10, dream triggers after
waves 2/6/10, the exact GDD Appendix B reward curve (+30 → +90), and the
soft-lock guard (+5 Sap/10s) — with Heartwood fixed at Eternal Summer, so the
full run structure exists: a deterministic 12-wave sequence driven through the
M3-001 phase machine, ending in Victory at the Soloist.

## Acceptance criteria

Each AC is verifiable by `dotnet test tests/Bloomfall.Sim.Tests` (or an
explicit manual check noted).

1. **Table populated — 12 waves.** `data/waves/heartwood.json` carries 12
   waves. Waves 1–4 stay exactly as pinned (M0-002 wave-1 shape; M2-003
   waves 2–4). Waves 5–12 gain full `vent_groups` compositions per Appendix B:
   - W5 *Wings*: 10 ash_moth + 4 cinderling, vents N+E, sap 50
   - W6 *Dream of Silence*: 8 husk + 6 cinderling, vent N, sap 55, dream trigger
   - W7 *Undergrowth*: 5 burrower + 6 cinderling + 2 husk, vent E, sap 60
   - W8 *The Thief* (pressure): 4 spore_thief + 8 cinderling + 3 husk, N+E, sap 65
   - W9 *Chorus Builds*: 12 cinderling + 6 husk + 4 ash_moth, N+E, sap 70
   - W10 *The Choir Warms Up* (pressure): 6 corruptor + 5 burrower + 8 ash_moth, N+E, sap 80
   - W11 *Breath Before*: 10 husk + 8 cinderling + 5 ash_moth + 2 corruptor, N+E, sap 90
   - W12 *The Soloist: First Gardener*: 1 soloist + 2 escort squads of 8
     cinderlings each, N+E, **no `sap_reward`** (Appendix B: "win = Seeds ×3" —
     the Seeds payout lands with M6-001; `GrantWaveReward` is a safe no-op for
     a wave without a reward entry).
   `vents_by_wave` is completed for waves 5–12. Test: table loads; per-wave
   enemy-id→count maps equal the table above.

2. **Exact reward curve.** `sap_reward` = 30/35/40/45/50/55/60/65/70/80/90 for
   waves 1–11 (Appendix B / §7.1). This **replaces the linear placeholder**
   54/60/66/72/78/84/90 currently in the JSON — note wave 8 = 65 (not 72),
   wave 10 = 80 (not 84). Wave 12 has no `sap_reward`. Test: assert the exact
   11-value curve from the loaded table.

3. **Pressure flags on 4/8/10.** Waves 4, 8, 10 carry `pressure: true`
   (CONSISTENCY_AUDIT M1: wave 11 "Breath Before" is the unflagged pre-boss
   assault; GDD v1.3 changelog confirms the same resolution — "Pressure-wave
   flag moved to wave 10 (§11↔Appendix B)"). Wave 4 already carries the flag;
   add it to 8 and 10.
   `WaveDefinition.Pressure` exposes it and `Sim.PreviewNextWave` reports it.
   There is no numeric "pressure scaling" in the GDD — the pressure identity
   *is* the economy-targeting composition (§11); the flag is metadata for
   preview/HUD, not a multiplier. Test: flagged set == {4, 8, 10}.

4. **Dream triggers after waves 2/6/10 — event emission only.** Waves 2, 6,
   and 10 carry a dream trigger in data (pin: per-wave `"dream": true`);
   `WaveDefinition` carries the flag; on completion of a dream wave Sim emits
   exactly one `DreamEvent(AfterWave = n)` (new `Waves/DreamEvent.cs` per
   ARCHITECTURE §2). No modal, no `RunModifiers` application, no dream
   content — that is M3-005. Test: driving waves 2, 6, 10 to completion emits
   one event each with the right `AfterWave`; no other wave emits.

5. **Real WaveDirector — deterministic 12-wave sequence.**
   `src/Bloomfall.Sim/Waves/WaveDirector.cs` (currently a stub holding
   `CurrentWave`) becomes the real director: it owns the loaded 12-wave
   script and arms waves through the M3-001 phase machine (Combat → wave
   completion parks Tending → `ReadyCommand` arms Wave+1). All 12 Heartwood
   waves are now scripted (composition-driven completion), so the sap-only
   `SapLevel >= sap_reward` gate in `Sim.Step` (5b) is inert on Heartwood but
   keeps its shape for future maps. Determinism: two `Run`s with the same seed
   produce identical tick-by-tick spawn logs (enemy id, vent, release tick)
   across waves 1–12. Spawns are data-driven (no RNG draws in M3-002), so the
   schedule is deterministic by construction; `WaveDirector` accepts the run's
   `Rng` for future use (named-stream split per §3.14 lands with the
   stochastic systems, M3-004+). Test: dual-run spawn-log equality; wave
   completion → Tending park → Ready advance holds for all 12 waves.

6. **Wave 12 ends the run in Victory.** Completing wave 12 (all queues
   exhausted + no enemies remain) sets `Phase = Victory` directly — no Tending
   park, no wave 13 (`Script.HasWave(13)` is false). `Ready`/`ReadyCommand`
   already reject Victory (M3-001 phase gate). The Seeds ×3 win payout is
   deferred to M6-001 (no Seeds wallet exists yet). Test: drive wave 12 to
   completion → `Phase == Victory`.

7. **Enemy stats for the new roster types.** `data/enemies.json` gains minimal
   `hp`/`leak_damage`/`speed_tiles_per_sec` for ash_moth, burrower,
   spore_thief, and soloist — without stats, `Run.cs` skips the type and
   `Sim.Step` silently drops its spawns (runtime-safe skip), which would make
   waves 5–12 spawn nothing. Pin the **exact GDD §10 numbers** (verified
   against the §10 table; the step-2 evaluator's cited values match the GDD):
   - ash_moth {hp 25, leak 3, speed 3.5, flying} — §10: 25 HP, 3 leak,
     "Fast"; speed 3.5 is invented tuning (§10 gives speed qualitatively only;
     precedent: JSON pins cinderling 3.0 for "Fast").
   - burrower {hp 40, leak 4, speed 2.0, burrower} — §10: 40 HP, 4 leak,
     "Medium"; speed 2.0 is invented tuning.
   - spore_thief {hp 30, leak 2, speed 4.0, ground} — §10: 30 HP, 2 leak,
     "Very fast"; speed 4.0 is invented tuning.
   - soloist {hp 300, leak 25, speed 1.0, ground} — §10: 300 HP, 25 leak,
     "Slow" (hp 300 also pinned by Appendix B); speed 1.0 is invented tuning.
   Speeds stay flagged as invented tuning in `$comment` per the
   M0-002/M2-003 precedent (mirrors how cinderling/husk/corruptor rows pin
   exact §10 hp/leak with qualitative-speed-derived numbers); M3-004 owns full
   roster stats and may retune without code changes. Test (data integrity):
   every enemy id in the wave table resolves in `EnemyStats` after Run wiring,
   and the four new rows carry the exact §10 hp/leak values above.

8. **Soft-lock guard: +5 Sap/10s, capped at the wave's sap_reward.** Per GDD
   Appendix B / ARCHITECTURE §3.6 (canonical wording, wins over the story
   draft's "no killable enemies" variant): mid-wave (Combat phase), if the
   player has **no Sap** (wallet == 0) **and no organisms**, the Heartwood
   drips +5 Sap per 600 ticks (10s at 60 Hz) until either condition resolves.
   **Cap (evaluator R1):** total guard drip for the current wave stops once it
   reaches that wave's `sap_reward` — citation note: the evaluator cites
   §7.2, but §7 has only §7.1; the canonical cap wording lives in Appendix
   C.3 ("capped at the wave's Sap reward", Leacher rule), and the guard itself
   (Appendix B) carries no explicit cap — C.3's wave-income cap is the closest
   anchor, and the cap also keeps the guard from out-earning the wave payout.
   Wave 12 has no `sap_reward` → guard inert there. Parameters are data, not
   C# constants: pin `soft_lock_guard: { sap_per_burst: 5, period_ticks: 600,
   cap: "wave_sap_reward" }` in `data/waves/heartwood.json` (map-scoped — GDD
   ties the drip to the Heartwood), loaded by `Run` and stepped by `Sim`
   during Combat only. Test: with trickle disabled (`Sim.SapTricklePerSecond`
   is settable) and wallet/organisms forced to 0/none, +5 lands every 600
   ticks; drip stops once the wave's cumulative drip reaches its `sap_reward`;
   guard is inert when organisms exist, when wallet > 0, on wave 12, or
   outside Combat.

9. **Season schedule: Heartwood = Eternal Summer, fixed.** New
   `src/Bloomfall.Sim/Waves/SeasonSchedule.cs` (ARCHITECTURE §2 layout)
   resolves the map's season bias: Heartwood reads `data/maps/heartwood.json`
   `"seasons": "fixed"` → Eternal Summer, no season turns at the wave 4/8
   boundaries (audit M10 turns are map-dependent; Heartwood is the tutorial
   exception, GDD §11), no season modifiers or hazards. The schedule structure
   supports other maps' biases (§11 table) but is inert here. Test: schedule
   resolves to EternalSummer/fixed; no turn fires at wave 4 or 8 completion.

10. **Load + referential validation.** The existing fail-fast loader contract
    holds for the populated table: unknown vent id → `vent_id_unknown`;
    missing keys fail loudly; every wave enemy id exists in `data/enemies.json`;
    every vent id exists in `data/maps/heartwood.json`. Test: extend
    `WaveDataTests` with the integrity assertions (ARCHITECTURE §6 "Data
    integrity" row).

## Scope

**In:**

- `data/waves/heartwood.json`: waves 5–12 compositions/vents/pressure/dream
  triggers; reward-curve fix (waves 5–11); `vents_by_wave` completion;
  `soft_lock_guard` parameters.
- `data/enemies.json`: minimal stat rows for ash_moth, burrower, spore_thief,
  soloist.
- `src/Bloomfall.Sim/Waves/`: `WaveDirector.cs` (stub → director),
  `WaveScript.cs` (`WaveDefinition` gains the dream-trigger flag; 12 scripted
  waves), `DreamEvent.cs` (new), `SeasonSchedule.cs` (new, minimal);
  `SpawnQueue.cs`/`WavePreview.cs` unchanged in shape (vent grouping already
  supported; sap-only waves 5–11 stop being empty-vent previews once scripted).
- `src/Bloomfall.Sim/Core/Sim.cs`: wave-completion step (5b) gains wave-12 →
  Victory and dream-event emission; soft-lock guard step; sap-only gate kept
  but inert on Heartwood.
- `src/Bloomfall.Sim/Run.cs`: wiring for the 12-wave script, guard params,
  season schedule.
- `tests/Bloomfall.Sim.Tests`: extend `WaveDataTests`/`WaveScriptTests`; new
  director/guard/season tests.

**Out:**

- Dream content, two-option modals, `RunModifiers` application (M3-005);
  `data/dreams/heartwood.json` stays empty.
- Soloist boss mechanics: organ-copy at 100/60/20% HP, escort waves re-wired
  to HP thresholds, branch-ignoring walk, corpse-pile → 60 Compost + 3 Seeds,
  Seeds ×3 win payout (M6-001).
- Enemy behaviors and drops: burrower tunneling past the first line, spore
  thief organ steal, ash-moth air targeting rules (M3-004).
- RunState snapshot/restore + wave-11 mercy checkpoint (M3-003/M6).
- Season turns/modifiers for other maps; The Crown's schedule loop.
- Tending-phase timer: Appendix B's "30s tending" stays player-paced Ready per
  M3-001 (see Risks 6).
- Godot view work beyond keeping `Boot.cs`/HUD previews compiling and running.

## Touchpoints

- `data/waves/heartwood.json` — populate 5–12, fix rewards, add guard params,
  complete `vents_by_wave`.
- `data/enemies.json` — four stat rows (AC 7).
- `src/Bloomfall.Sim/Waves/WaveDirector.cs`, `WaveScript.cs`, `DreamEvent.cs`
  (new), `SeasonSchedule.cs` (new).
- `src/Bloomfall.Sim/Core/Sim.cs` — step (5b) wave completion, guard step,
  dream emission; `Core/RunState.cs` only if dream state must be tracked
  (prefer a transient Sim-level sink for M3-002).
- `src/Bloomfall.Sim/Run.cs` — wave-script loop (already builds
  `WaveDefinition`s from the JSON; waves 5–12 now enter it automatically),
  guard/season loading.
- `src/Bloomfall.Game/Scenes/Boot.cs` — verify the wave-1 kickoff and HUD
  preview still work (no Boot changes expected; M2-003 retired the
  WaveRewardGate derivation).
- `tests/Bloomfall.Sim.Tests/`: `WaveDataTests.cs`, `WaveScriptTests.cs`,
  `WaveOneLoopTests.cs`, `PhaseStateMachineTests.cs` (regression), new
  `WaveDirectorTests`/`SoftLockGuardTests`/`SeasonScheduleTests`.

## Dependencies & constraints

- **depends-on M3-001-phase-state-machine**: frontmatter lists it; it is
  `state: done` on main (PR #13 merged; HEAD `f23e258` is the M3-001-done
  bookkeeping commit). Build on its seams: wave completion parks Tending,
  `ReadyCommand(GameCommandReady)` arms Wave+1 (Tending-only), Scouting kickoff
  owns wave 1, TickClock epsilon 1e-6 pins (knowledge entry).
- **GDD Appendix B** is the source for compositions, rewards, dream schedule,
  boss shape, and the soft-lock guard; **§7.1** rewards +30→+90; **§11** 12
  waves/run, pressure 4/8/10, wave 12 Soloist, Heartwood Eternal Summer fixed;
  **§10** roster: exact hp/leak for all eight types (cinderling 20/2, husk
  90/6, corruptor 50/3 already match the JSON; ash_moth 25/3, burrower 40/4,
  spore_thief 30/2, soloist 300/25 land with AC 7); speeds are qualitative in
  §10, pinned numerically in JSON per precedent.
- **CONSISTENCY_AUDIT**: M1 (pressure = 4/8/10, wave 11 unflagged), M3 (wave-2
  split-pair reading — current JSON shape is correct, keep), M10 (turns at 4/8
  are map-dependent; Heartwood fixed → none).
- **ARCHITECTURE §3.10** (WaveDirector/SeasonSchedule/DreamEvent/mercy
  snapshot), **§3.14** (determinism contract, named streams), **§2** (Waves/
  layout), **§8 M3** milestone ("full 12-wave Heartwood run loop"), **§6**
  (test suite rows: Data integrity, Determinism, Run flow).
- **Hard boundaries**: `Bloomfall.Sim` stays zero-Godot; all game numbers live
  in `data/` JSON (compositions, rewards, guard params, enemy stats) — never
  C# literals; `RunState` stays fully serializable (any new director state is
  either serializable or transient).
- **Spawn conventions (pinned)**: dues are 0-indexed relative to
  `WaveActiveSinceTick`, due-0 releases on tick 1 (M0-002); group dues =
  `start_due + i × spawn_interval_ticks` with interval 30; subsequent groups
  stagger at previous group's last due + interval (matches waves 3/4 pattern);
  wave 2's overlapping split-pair dues (180/210 both vents) stay as pinned.
- M1-004's `WaveRewardGate` is retired (M2-003 Cycle 9) — no derivation to
  replace; the knowledge note about M3-002 replacing it is stale.

## Risks & open questions

1. **Dispatch/working-tree drift**: `story.md` frontmatter was reset
   `state: todo → new` in the working tree after dispatch (working-tree hash
   `c99501b2` vs dispatch `0a7ac4cf` = committed revision; body identical).
   The plan is written against the dispatch revision; the orchestrator owns
   the `state` key and `PROGRESS/INDEX.md`.
2. **Vent assignment for N+E waves 5–12 is invented**: the GDD gives vents per
   wave but not per enemy type. Pin convention: enemy types in Appendix B
   table order; for N+E waves assign alternately N→E→N→E; group stagger follows
   the pinned convention. Concretely: W5 ash_moth→N, cinderling→E; W8
   spore_thief→N, cinderling→E, husk→N; W9 cinderling→N, husk→E, ash_moth→N;
   W10 corruptor→N, burrower→E, ash_moth→N; W11 husk→N, cinderling→E,
   ash_moth→N, corruptor→E; W12 soloist→N (due 0), both cinderling squads→E
   (squad 1 start_due 300 as an invented boss-entrance anchor, squad 2 follows
   the stagger convention). Flag as invented tuning in the JSON `$comment`
   (M0-002/M2-003 precedent).
3. **Wave-12 escort pacing**: GDD spawns the two escort squads at boss HP
   60%/20% — an M6-001 mechanic. M3-002 pins schedule-driven escorts (soloist
   due 0; squads on the stagger convention); M6-001 re-wires them to HP
   thresholds. Do not implement HP-triggered spawns here.
4. **Soloist is a plain enemy until M6**: it spawns with hp 300, leak 25,
   speed 1.0 (exact §10 values) and no copy mechanic, no branch-ignoring, no
   knockback immunity. Wave-12 completion tests must be able to clear it — pin
   the test approach: inline `EnemyStats` in the test (tests set stats inline
   per the Sim contract), not shipped-data manipulation.
5. **Soft-lock guard vs trickle**: the combat trickle (+1 Sap/8s,
   `EconomyConfig` from `data/fertility.json`) means the wallet is rarely 0 in
   live play — the guard is a safety net, exactly as GDD words it. Tests
   disable trickle and force wallet/organism state directly. The evaluator's
   cap question (R1) is now resolved in AC 8: cumulative wave drip stops at the
   wave's `sap_reward` (Appendix C.3 anchor; §7.2 citation discrepancy noted
   there). Remaining out-of-scope note: the Leacher's own drain interaction
   stays M5 territory.
6. **Appendix B "30s tending" vs M3-001 player-paced Ready**: unresolved in
   the audit; M3-001 (done, on main) wins — Tending parks until Ready. If the
   GDD later wants a timer, it is a separate story.
7. **Wave 12 must not double-park**: the scripted-completion branch currently
   parks Tending for every wave; wave 12 needs the Victory branch *before* the
   generic park, and `LastRewardedWave`/overfeed-reset semantics must stay
   coherent (wave 12 has no reward). Pin: wave 12 completion → Victory, no
   Tending park.
8. **Sap-only gate becomes dead code on Heartwood**: waves 5–11 turn scripted;
   keep the gate shape (future maps may use sap-only waves — M1-004 knowledge
   note), but Heartwood tests must assert waves 5–11 now complete via queue
   exhaustion + enemy clear, not the SapLevel gate.
9. **`spore_thief`/`soloist` stat gaps**: `enemies.json` rows lack
   hp/leak/speed until AC 7 lands; `siege_bellow` is unused by the Heartwood
   table (post-MVP roster) — no action, no test expected.

## Suggested test strategy

- **Project**: `tests/Bloomfall.Sim.Tests` (xunit, no Godot; Node2D/scene-tree
  code crashes headless xunit — keep everything sim-side).
- **Extend `WaveDataTests`**: 12 waves load; per-wave enemy-id→count maps equal
  the AC-1 table; exact reward curve 30/35/40/45/50/55/60/65/70/80/90 with no
  wave-12 reward; pressure flags == {4, 8, 10}; dream triggers == {2, 6, 10};
  `vents_by_wave` complete for 1–12; referential integrity (every wave enemy
  id in `enemies.json`, every vent id in the map); the four new enemy rows
  carry exact §10 hp/leak (ash_moth 25/3, burrower 40/4, spore_thief 30/2,
  soloist 300/25).
- **New `WaveDirectorTests`**: two same-seed Runs → identical spawn logs
  (enemy id, vent, release tick) across waves 1–12; wave completion parks
  Tending and `ReadyCommand` arms the next wave for all 12 waves (phase-machine
  regression through the M3-001 seams); wave 12 completion → `Phase.Victory`;
  dream events emitted exactly after waves 2/6/10 and nowhere else.
- **New `SoftLockGuardTests`**: +5 Sap per 600 ticks when Combat + wallet 0 +
  no organisms; cumulative drip stops at the wave's `sap_reward` (AC 8 cap);
  inert with organisms present, wallet > 0, on wave 12 (no reward), or
  non-Combat phase; guard params load from `data/waves/heartwood.json` (no C#
  constants).
- **New `SeasonScheduleTests`**: Heartwood resolves to Eternal Summer fixed;
  no season turn fires at wave 4/8 completion.
- **Regression**: `WaveOneLoopTests`, `WaveScriptTests`,
  `PhaseStateMachineTests`, `EnemyMarchTests`, `DeterminismTests` stay green;
  run `dotnet build BLOOMFALL.sln` + `dotnet test tests/Bloomfall.Sim.Tests`.
- **Manual (optional, GUI)**: `SyncData` → `dotnet build` → restart/reload the
  Godot editor (stale-assembly checklist, AGENTS.md) → headless smoke
  (`--headless`, kill after a few seconds per the BACKLOG-004 no-`timeout`
  workaround) confirming the run boots and wave transitions execute without
  crashes.