# Worklog — M3-005-dream-framework-three-dreams

## 2026-12-23 23:19 — step 1 (sdlc-planner)

- done: story-plan.md + brief.md written.
- Position: fresh run — no prior worklog/brief existed; read story.md (working-tree
  version, state: new; dispatch hash 1004fc7f = committed HEAD version, only diff is
  the state field).
- next: step 2 (evaluate story plan).
- gotchas: pending-dream vs. Ready behavior is an open question (story-plan Risk 1 —
  pin: block Ready until resolved); "Fertility starts +10%" mid-run interpretation is
  Risk 2 (step 3 must pin mechanics); adding dream state to RunState touches the
  M3-003 checkpoint envelope (Risk 4 — verify schema-version behavior first).

## 2026-12-23 23:35 — step 3 (sdlc-planner)

- done: impl-plan.md written (4 cycles → step-5 split mode). Step 2 ran separately
  (story-evaluation.md APPROVED, evaluated-at 23:45); resumed at step 3 per dispatch.
- Position: read brief.md + story.md + story-plan.md + story-evaluation.md; grounded
  against Sim.cs (DreamEvents emission :994, ReadyCommand :322, step 5b), RunState.cs
  (19 props), RunCheckpoint.cs (v1 strict gate :216, wholesale RunState embed :226,
  M3-005 doc-comment anticipation :90), Run.cs load order, GameCommand/GameCommandReady
  patterns, WaveDirectorTests harness (direct sim.Ready() — bypasses the new gate),
  PhaseStateMachineTests.ReadySeam (wave-1 park only — unaffected), data/waves
  (dream flags 2/6/10, spore_thief wave 8), data/fertility.json (starting 0.2).
- Pinned decisions: D1 Ready blocked via ReadyCommand DreamPending (Ready() ungated);
  D2 fertility +0.10 immediate (0.2→0.3) + FertilityStartShift modifier; D3 keep
  checkpoint v1 (verified); D4 future-system params queryable-only (defaults cap 3 /
  rewrites 3 / payout 3); D5 CodexLog stub shape {"codex":[{dream_id,option_id,lore}]};
  D6 dream ids ash_snow/backwards_voice/do_you_remember + 10 effect ids; D7 validation
  order; D8 RunState.Modifiers; D9 DreamScript.cs catalog, loads last; D10 pending
  state fields + consumption at DreamEvents emission; D11 immediate vs modifier-only;
  D12 DreamModal build-verify.
- next: step 4 (evaluate implementation plan).
- gotchas: dreams JSON loads LAST in Run.cs (after tools) to keep partial-root pins;
  checkpoint round-trip test captures at a Tending park (avoids the Combat capture
  assert); tscn uid fallback if headless boot complains; RunState grows 19 → 22 props
  (additive, no count pin).