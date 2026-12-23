# 2026-12 — M3-002-wave-director-twelve-waves: foreman-run pipeline + cancelled step 5

Story: M3-002-wave-director-twelve-waves (full lane, night-shift, PR #14).

Learnings:

1. **Full foreman takeover works end-to-end.** With the orchestrator stalling,
   the foreman ran steps 4→7 as sequential subagents from its own lineage
   (sdlc-evaluator → sdlc-implementer → sdlc-planner → sdlc-qa → sdlc-reviewer),
   all in the main worktree on the story branch. Serial, no conflicts, ~2h total.
2. **Cancelled runs leave resumable state.** The first step-5 run was cancelled
   mid-way after writing only red tests (WaveDataTests.cs, enemies.json). The
   resume prompt listed exact disk state; the fresh run finished 9 TDD cycles.
   Always inspect `git status` + story dir before re-dispatching.
3. **WaveDirector pins worth keeping:** wave-5 scripted completion tick 2677,
   wave-4 pressure E2E (289,2)→(2656,6), wave-12 Victory at tick 8522 with
   SapLevel 43/wallet 740, soft-lock guard +5/600 ticks capped at `sap_reward`,
   tick-4000 determinism pin wave 7/SapLevel 62/wallet 375 (see test-plan.md).
4. **Leak-only arithmetic:** pure leak drains 415 sap across waves 5–11; the
   sap-only gate tests must kill waves 1–11 enemies via inline EnemyStats
   (impl-plan-evaluation.md Cycle 6/4 note).
5. **Gap carried forward:** Boot has no Ready input and BACKLOG-005's QA harness
   hasn't landed, so a live 12-wave GUI playthrough isn't executable yet —
   scripted pins cover it for now.

systems: waves, economy, phase-machine, night-shift