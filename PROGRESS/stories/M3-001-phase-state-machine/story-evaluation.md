---
story-key: M3-001-phase-state-machine
step: 2
subject: story.md + story-plan.md
subject-revision: f120bf1 + 1f037895 + 4517d636
evaluated-at: 2026-12-22 17:13
---

# Story Evaluation: M3-001-phase-state-machine

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/draft ACs/constraints;
   story-plan.md adds restatement, 11 numbered ACs with traceability, scope in/out
   (with explicit "nobody double-builds" deferrals), touchpoints, dependencies,
   7 named risks, and a test strategy. Nothing material is missing.

2. **Testability — PASS.** Every AC 1–10 maps to a named xunit test in the suggested
   test strategy (`PhaseStateMachineTests.cs` + reworked `WaveScriptTests`/
   `EnemyMarchTests`/`DeterminismTests`); AC 11 is explicitly marked manual/GUI with
   the CI godot-boot tick-log preservation as its mechanical check.

3. **GDD alignment — PASS.** All numbers verified against source data: wave rewards
   30/35/40/45 + 54–90 and wave-4 composition (8 × cinderling + 3 × corruptor,
   vent_east, pressure) match `data/waves/heartwood.json`; over-feed >40 matches
   `data/fertility.json` `overfeed_trigger_compost_per_tending_phase`; trickle
   0.125/s matches `sap_trickle_seconds`. GDD §4 pacing rule (Ready pauses tending),
   Scouting preview (composition/vents/season), and "Win → the Grove persists" are
   honored. The GDD's 12-wave run arc vs. the current 11-wave table is handled
   data-driven (Ready → Victory only when the table has no next wave; M3-002 populates
   wave 12) — no contradiction, noted below.

4. **Architecture alignment — PASS.** Touchpoints respect ARCHITECTURE §2/§3:
   transitions/commands/preview live sim-side (Bloomfall.Sim stays net8.0, Godot-free);
   Boot stays a thin projector (kickoff rework + phase display only); numbers stay in
   `data/` (heartwood.json explicitly read-only); the new `GameCommandReady` follows the
   pinned command+outcome+rejection-enum pattern verified in `GameCommand.cs`. The
   §3.1 matrix is reproduced exactly (Plant/Feed/Prune/Tools/Field-graft: Combat+Tending;
   Ready: Tending only); Bench graft and Dream choice correctly deferred (no command
   exists yet — M4-002/M3-005 own them and must adopt the same gate, as the plan states).

5. **Scope — PASS.** One coherent system: four transitions + one command + Combat-only
   freeze + step-5b rework + over-feed wiring + read-only preview + Boot kickoff +
   test reworks. The largest slice is the WaveScriptTests/EnemyMarchTests rework, which
   is mechanical (risks 1–2 name the exact pins and the "update, not delete" rule).
   Mega-feature candidates (WaveDirector, snapshot/restore, dream framework, feral
   boundary resolutions) are all explicitly out with story names.

6. **Determinism — PASS.** AC 10 pins it: transitions are pure state changes, no new
   RNG, no transcendentals (§3.14); DeterminismTests extended with the same
   seed + command/transition sequence → identical state contract. No unseeded
   `System.Random` introduced; `RunState` stays serializable (no new non-serializable
   fields; `WaveActiveSinceTick`/`LastRewardedWave` already are).

## Notes for implementer

- **Code claims verified against the repo.** All "current state" assertions in the plan
  check out: the five command phase gates (`Sim.cs` step (1) of each command), strict
  Combat gates on sap trickle (step 7) and tool cooldowns (step 8), step 5b's
  reward→`Wave++`→`WaveActiveSinceTick = Tick` auto-advance with wave-4 terminality via
  `Script.HasWave`, `ResetOverfeedCounter()` existing-but-uncalled, `vents_by_wave`
  unparsed in `Run.cs`, `RunState.Phase` defaulting to Scouting, and Boot's hard-kick
  (`State.Phase = RunPhase.Combat; State.Wave = 1`).
- **Sap-only completion needs its own gate.** Step 5b's completion check requires
  `Script.TryGetActive(State.Wave)`, which is false for waves 5–11 — AC 5's "completes
  on the first Combat tick" must be a separate path keyed off `WaveSapRewards` (not the
  script), and must still honor the one-shot `LastRewardedWave` gate so +54…+90 can never
  re-grant. The plan says "granted once"; make the gate explicit in the test.
- **Over-feed reset timing (risk 5) is accepted as decided:** reset at Combat→Tending
  *entry*. Note the consequence: Compost fed during *Combat* also increments
  `CompostFedThisPhase` today, so entry-reset means Combat feeding never counts toward
  the Tending latch — which matches ">40 per tending phase" semantics. Pin this in the
  AC 8 test (feed in Combat before entering Tending → counter is zero on entry).
- **Victory at wave 11 is a data consequence, not a GDD deviation.** The table currently
  ends at 11; AC 3's "no next wave → Victory" is data-driven and will adapt when M3-002
  adds wave 12. Keep the Ready transition table-driven (no hardcoded `wave == 11`).
- **WaveActiveSinceTick on Ready:** Tending is frozen, so `Tick` does not move while the
  player tends; arming the next wave at the current tick preserves the M2-003 convention
  (due 0 releases the tick after activation). No special-casing needed.
- **Boot/CI:** AC 11's auto-BeginWave keeps the `Bloomfall sim tick` log line flowing
  (phase would otherwise be Scouting → frozen → no ticks → CI godot-boot fails). The
  wave-advance hint beat in `Boot._Process` watches `State.Wave` changes and survives the
  rework unchanged; the phase-in-HUD addition is additive.
- **Preview vents:** `vents_by_wave` covers only waves 1–4 (risk 7); waves 5–11 must
  render an empty vent list without failing, and the preview must be a pure read (no
  mutation, no RNG draw).
- **Test-name hygiene (M2-002 knowledge):** avoid spaces in new test names so
  `dotnet test --filter` works; pin measured values, not predicted ones.