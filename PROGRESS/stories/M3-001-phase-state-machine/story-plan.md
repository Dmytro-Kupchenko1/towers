---
story-key: M3-001-phase-state-machine
step: 1
subject: PROGRESS/stories/M3-001-phase-state-machine/story.md
subject-revision: f120bf1 + 1f037895
produced-at: 2026-12-22 17:07
---

# Story Plan: M3-001 — Phase state machine (Scouting → Combat → Tending)

## Restated story

As a player, I want the run to cycle **Scouting → Combat → Tending → Combat → …** with
the sim **frozen during Tending** (zero tick advancement, player-paced "Ready" resumes)
so the game has its distinctive rhythm (GDD §4, ARCHITECTURE §3.1).

Current state: `RunPhase` enum exists (Scouting/Combat/Tending/Victory/Defeat) with **no
transitions** — only Combat→Defeat at SapLevel ≤ 0 (Sim.cs step 6). Boot hard-kicks
`State.Phase = RunPhase.Combat; State.Wave = 1` in `_Ready` (M1-004 sanctioned deviation).
Wave completion currently auto-advances waves back-to-back inside `Sim.Step` (step 5b:
reward + `Wave++` + `WaveActiveSinceTick = Tick`, wave 4 terminal). Command phase gates
already exist for the five commands (Plant/Harvest/UseTool/Prune/Feed: Combat+Tending
only, `PhaseIllegal` in Scouting/Victory/Defeat). Sap trickle and tool cooldowns are
already strictly Combat-gated (Sim.cs steps 7/8). Corpse decay has **no** phase gate
(M2-001 left "Combat-only freeze is M3-001" as an explicit TODO). `Sim.ResetOverfeedCounter()`
exists as a seam but nothing calls it — M2-002 knowledge assigns the phase-reset wiring
to M3-001.

## Acceptance criteria

Numbered, each verifiable by `dotnet test tests/Bloomfall.Sim.Tests` unless marked
(manual/GUI). Traceability in brackets.

1. **Transition legality — Scouting → Combat.** `Sim` exposes a wave-start transition
   (e.g. `BeginWave()`) legal **only from Scouting**: sets `Phase = Combat`,
   `Wave = 1` (first wave), `WaveActiveSinceTick = Tick` (queues armed relative to the
   activation tick, M2-003 convention: due 0 releases the tick after activation). Calling
   it from any other phase is rejected (false/rejection, no state change). [ARCHITECTURE
   §3.1 phase loop; story draft AC 1]
2. **Transition legality — Combat → Tending at wave completion.** When the active wave
   completes (scripted wave: queues exhausted + no enemies remain + never rewarded — the
   existing step 5b gate; see AC 5 for sap-only waves), the sim grants the wave's
   `sap_reward` **exactly once** (existing `LastRewardedWave` one-shot gate) and sets
   `Phase = Tending` — it no longer auto-advances `Wave` inside the tick. [ARCHITECTURE
   §3.1 boundary rules; story draft AC 3]
3. **Transition legality — Tending → Combat via Ready.** A new `GameCommandReady` command
   (following the M1-002/M2-001/M2-002 command+outcome-enum pattern, with a
   `PhaseIllegal` rejection) is legal **only in Tending**: advances to the next wave per
   the wave table (`data/waves/heartwood.json` — currently waves 1–11), sets
   `WaveActiveSinceTick = Tick` (queues armed), `Phase = Combat`. If the table has no
   next wave, Ready sets `Phase = Victory` (run arc complete; GDD §4 "Win → the Grove
   persists"). Ready in Scouting/Combat/Victory/Defeat rejects with `PhaseIllegal`.
   [ARCHITECTURE §3.1 matrix "Ready: Tending only"; GDD §4 pacing rule; story draft AC 1]
4. **Frozen Tending = zero tick advancement, sim-enforced.** `Advance`/`Step` no-ops
   unless `Phase == Combat` (Scouting, Tending, Victory, Defeat all frozen; Defeat's
   existing early return is subsumed). Test: enter Tending, call `Advance` repeatedly —
   `Tick` unchanged, Sap trickle silent, corpse decay/rot thresholds silent, tool
   cooldowns silent, status durations silent. [ARCHITECTURE §3.1 "zero tick advancement";
   §3.14; story draft AC 3]
5. **Sap-only waves complete immediately.** A wave present in the table but not in the
   `WaveScript` (currently waves 5–11, `data/waves/heartwood.json` sap-only placeholders)
   with no enemies on the field completes on the first Combat tick: its `sap_reward`
   (54/60/66/72/78/84/90) is granted once via the existing `WaveSapRewards` table and
   `Phase = Tending`. (Compositions land in M3-002; this keeps Ready-driven runs from
   stalling on empty waves.) [data/waves/heartwood.json; ARCHITECTURE §8 M3]
6. **Action matrix enforced per ARCHITECTURE §3.1.** For each existing command
   (PlantOrganism, HarvestCorpsePile, UseTool, PruneOrganism, FeedOrganism) and the new
   Ready: legal exactly where the matrix says — Plant/Feed/Prune/Tools/Field-graft(via
   UseTool graft_knife): Combat ✓ Tending ✓ Scouting ✗; Ready: Tending only. Every
   off-matrix phase returns the command's `PhaseIllegal` rejection with a clear detail
   message naming the phase. (Bench graft — Tending-only — and dream choice — Tending-only
   — have no command yet; M4-002/M3-005 own them and must adopt the same gate.)
   [ARCHITECTURE §3.1 matrix; story draft AC 2]
7. **Combat-only cooldowns freeze in Tending.** Tool cooldowns (and the M2-002 sickle/
   shears cooldowns) tick only during Combat — already gated in Sim.cs step 8; test pins
   it through a real transition: spend a cooldown in Combat, enter Tending, advance time,
   cooldown unchanged; resume Combat, countdown resumes from the frozen value.
   [ARCHITECTURE §3.1/§3.12; GDD C.9 resolution in CONSISTENCY_AUDIT]
8. **Over-feed counter reset wired at the Tending boundary.** Entering Tending (Combat →
   Tending transition) calls the existing `Sim.ResetOverfeedCounter()` seam:
   `CompostFedThisPhase = 0`, `OverfeedTriggered = false` — each Tending phase starts with
   a fresh >40-Compost latch (data: `data/fertility.json` over-feed threshold; M2-002
   C11/R-6). Test: feed > 40 Compost in one Tending phase → latch trips; the next Tending
   phase starts un-latched. [M2-002 knowledge "M3-001 owns phase-reset wiring";
   ARCHITECTURE §3.1]
9. **Scouting wave preview exposed, read-only.** The sim exposes a preview of the upcoming
   wave for the HUD: enemy composition counts, vent list, sap reward — sourced from
   `data/waves/heartwood.json` (wave 1: 6 × cinderling, vent_north, +30; wave 4: 8 ×
   cinderling + 3 × corruptor, vent_east, pressure, +45). Vents come from the table's
   `vents_by_wave` (Run.cs must parse it — currently unparsed) or the wave's spawn queues.
   Heartwood season = Eternal Summer, fixed (GDD §4 run arc; M3-002 notes it is inert
   here) — no season data invented. Preview mutates nothing. [ARCHITECTURE §3.1 "Scouting:
   wave preview (composition, vents, season effects) — read-only"; GDD §4 step 1;
   story draft AC 4]
10. **Determinism preserved.** Transitions are pure state changes — no new RNG, no
    transcendentals (§3.14). Same seed + same command/transition sequence → identical
    `Tick`/`Phase`/`Wave`/wallets/entity state (extend the existing DeterminismTests
    pattern). `RunState` stays fully serializable (no new non-serializable fields;
    snapshot/restore depth is M3-003). [ARCHITECTURE §3.14, §1; AGENTS.md determinism]
11. **Boot kickoff reworked (manual/GUI).** `Boot._Ready` no longer sets `Phase` directly:
    it starts the run in Scouting (run default), then calls the sim's wave-start transition
    so the headless boot job still sees the sim tick (CI godot-boot AC preserved); the
    Tending phase is exited only via the Ready command. HUD shows the current phase. The
    interactive scout gate (player-driven Scouting→Combat) is a tutorial beat owned by
    M6-002/M7-002 — auto-start here keeps CI and manual QA deterministic.
    [M1-004 knowledge Risk 3 pattern, superseded; story constraints note]

## Scope

**In:**
- Sim-owned phase transitions: Scouting→Combat (wave start), Combat→Tending (wave
  completion + one-shot reward), Tending→Combat (Ready), Tending→Victory (no next wave),
  Defeat unchanged (SapLevel ≤ 0).
- `GameCommandReady` + outcome enum (existing command pattern).
- Sim-enforced freeze: `Step`/`Advance` runs only in Combat.
- Step 5b rework: completion parks in Tending instead of auto-advancing; sap-only waves
  complete via the reward table.
- `ResetOverfeedCounter()` wiring at Combat→Tending.
- Wave preview (composition counts, vents, sap reward) from `data/waves/heartwood.json`;
  `vents_by_wave` parsing in Run.cs.
- Boot kickoff rework + phase in HUD; existing command gates kept as-is (they already
  match the matrix).
- Test reworks where M3-001 changes pinned behavior (WaveScriptTests back-to-back waves,
  EnemyMarchTests Scouting-phase march).

**Out (later stories, noted so nobody double-builds):**
- 12-wave table, pressure-wave scaling, dream triggers, soft-lock guard, `WaveDirector`
  implementation → **M3-002**.
- RunState snapshot/restore → **M3-003**. Dream framework/choice command → **M3-005**.
- Ferals resolve, contagion marking, At-Risk flags, mutation windows (wave-end boundary
  resolutions of ARCHITECTURE §3.1) → **M5-01/M5-02/M3b**; the phase transition hooks the
  slot, the systems fill it.
- Bench graft command → **M4-002**; Season-turn check → season story (Heartwood is Eternal
  Summer, inert).
- Interactive Scouting UI (player-driven wave start) → M6-002/M7-002 tutorial beats.

## Touchpoints

- `src/Bloomfall.Sim/Core/Sim.cs` — Combat-only gate at `Advance`/`Step` top; step 5b
  rework (completion → Tending, sap-only completion via `WaveSapRewards`); new
  `BeginWave()`/Ready transitions; `ResetOverfeedCounter()` call at Tending entry; preview
  accessor (or on `Run`).
- `src/Bloomfall.Sim/Core/GameCommand.cs` — `GameCommandReady` record struct +
  `ReadyRejection { None, PhaseIllegal }` + `ReadyOutcome` (existing pattern).
- `src/Bloomfall.Sim/Run.cs` — parse `vents_by_wave` (+ composition counts) for preview;
  keep `State.Wave = 1` default (Scouting previews wave 1).
- `src/Bloomfall.Sim/Waves/` — small preview record (e.g. `WavePreview`); `WaveScript`
  untouched (script semantics unchanged).
- `src/Bloomfall.Game/Scenes/Boot.cs` — kickoff rework (Scouting start → BeginWave),
  Ready wiring, phase display in `Hud`. View stays a thin projector (existing pattern).
- `tests/Bloomfall.Sim.Tests/` — new `PhaseStateMachineTests.cs` (transitions, freeze,
  matrix, reward boundary, over-feed reset, preview); rework `WaveScriptTests.cs`
  (drive Ready between waves — back-to-back pin retires), `EnemyMarchTests.cs` (set
  Combat phase; march asserts shift from Scouting), extend `DeterminismTests.cs`.
- `data/waves/heartwood.json` — **read-only** (no changes; M3-002 populates it).

## Dependencies & constraints

- **depends-on M2-002-sickle-feeding-growth: done** (PR #11 merged) — its cooldown
  Combat-gate and `ResetOverfeedCounter()` seam are the hooks this story wires. No risk.
- Determinism (AGENTS.md, ARCHITECTURE §3.14): seeded `Rng` only, named streams,
  `+ − × ÷ sqrt` + table lookups; transitions add no RNG.
- `Bloomfall.Sim` stays Godot-free (ARCHITECTURE §1); preview/commands live sim-side.
- `RunState` fully serializable (§1/§3) — M3-003 depends on it.
- Fixed 60 Hz `TickClock`; `WaveActiveSinceTick` relative-dues convention preserved
  (M2-003): a wave activated at tick T releases due 0 at T+1.
- Existing pinned step order (M1-003) and validation orders (first-failure rejection)
  unchanged — phase gate stays step (1) in every command.
- Numbers trace to `data/`: rewards 30/35/40/45/54…/90 (`data/waves/heartwood.json`),
  over-feed >40 (`data/fertility.json`), trickle 0.125/s (`data/fertility.json`).

## Risks & open questions

1. **WaveScriptTests back-to-back pin retires.** Waves 1–4 currently run back-to-back
   (M2-003 AC 6 pin); M3-001 parks each completion in Tending, so those tests must drive
   Ready. Tick math per wave is unchanged (relative dues), so march-duration pins survive
   — but the test harness changes. Implementer must update, not delete, the pins.
2. **EnemyMarchTests assumes marching in Scouting** (asserts `RunPhase.Scouting` mid-march;
   spawn/move/leak currently have no phase gate). With Combat-only stepping, that sim must
   set `Phase = Combat` — mechanical rework, behavior unchanged.
3. **Sap-only waves 5–11 auto-complete on the first Combat tick** (no script entry, no
   enemies): +54…+90 granted instantly on Ready. Correct for the placeholder table;
   M3-002 gives them compositions and this behavior changes again. Pinned in AC 5 so the
   evaluator sees it deliberately.
4. **Boot auto-starts Combat from Scouting** (AC 11) to keep the CI godot-boot job green;
   the player-driven scout gate is deferred to tutorial beats. If the evaluator wants
   Scouting visible in GUI, it is a one-frame beat — not a blocker.
5. **Over-feed reset timing is a night-shift decision:** reset at Combat→Tending *entry*
   (fresh latch per Tending phase), not exit. M2-002 docs pin the seam but not the timing;
   entry matches "per tending phase" semantics.
6. **§3.1 wave-end boundary resolutions** (mutation windows, Ferals resolve, season-turn,
   dream event) are stubs until M3-005/M5-01/M5-02 land — M3-001 delivers the transition
   + reward + over-feed reset only. Growth-stage "advancement at boundary" (§3.1) is
   satisfied as shipped by M2-002: commands apply immediately (§3.1 itself says so),
   boundary resolution reads that state; no change here.
7. **`vents_by_wave` only covers waves 1–4** in the current JSON; waves 5–11 have no vent
   data (empty preview vent list). M3-002 populates. Preview must not fail on missing
   vents.

## Suggested test strategy

- **`dotnet test tests/Bloomfall.Sim.Tests`** (xunit, headless — no Node2D/scene tree):
  - New `PhaseStateMachineTests.cs` (golden map via `Run(seed, data/)` like
    `WaveOneLoopTests.MakeWaveOneRun`):
    - AC 1/2/3: BeginWave from Scouting → Combat + wave 1 + queues armed; completion →
      Tending + reward once; Ready from Tending → next wave Combat; Ready at wave 11 →
      Victory; Ready/BeginWave off-phase → `PhaseIllegal`, no state change.
    - AC 4: Tending freeze — `Advance` ×N leaves `Tick`, Sap trickle, decay, cooldowns
      untouched; Scouting frozen likewise.
    - AC 5: sap-only wave 5 completes first Combat tick, +54 once, → Tending.
    - AC 6: matrix sweep — 5 existing commands + Ready × 3 phases, expected
      ok/`PhaseIllegal` per §3.1 table.
    - AC 7: cooldown frozen across a Tending excursion, resumes in Combat.
    - AC 8: feed > 40 in Tending trips latch; next Tending phase resets.
    - AC 9: preview wave 1 = 6 cinderling/vent_north/+30; wave 4 = 8 cinderling +
      3 corruptor/vent_east/pressure/+45; preview read-only.
    - AC 10: determinism — same seed + identical command/transition sequence → identical
      Tick/Phase/Wave/wallets/entities (extend DeterminismTests pattern).
  - Rework: `WaveScriptTests.cs` (Ready between waves; keep march-duration pins),
    `EnemyMarchTests.cs` (Combat phase; Defeat-at-zero-Sap test unchanged in spirit).
- **`dotnet build BLOOMFALL.sln`** after every cycle (Sim net8.0 + Game net10.0).
- **Manual/GUI (step 6b, not xunit):** headless boot run shows phase transitions and
  ticking sim (CI godot-boot preserved); GUI run: wave completes → Tending freeze visible
  → Ready button resumes; SyncData → build → editor reload checklist per AGENTS.md.