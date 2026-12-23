# Worklog — M3-003-runstate-snapshot-restore

## 2026-12-23 14:20 — step 1 (plan story)
- done: story-plan.md + brief.md written. Context gathered economically:
  story.md, GDD Appendix B line 463 (mercy; note: story.md's "§15" ref is
  actually Appendix B — GDD §15 is MVP Scope), GDD §7/§7.1 (economy carried
  unchanged), ARCHITECTURE §3.10/§3.14/§5/§6/§8. CONSISTENCY_AUDIT has no
  RunState/mercy entries (grep-verified). Knowledge filtered by
  RunState/Rng/determinism/serialization tags (6 entries cited in brief).
- Key findings: `RunState` (Core/RunState.cs, 16 fields) is already a
  System.Text.Json-ready POCO aggregate; `Rng` (Core/Rng.cs) has private
  `_s0.._s3` with NO state export/import and NO named streams yet (§3.14's
  five streams are a seam, unused until M3-004+); no state-hash function
  exists (DeterminismTests compares fields); MapGrid is get-only/loader-built
  (snapshot via Blocked bitmap + map id, pending runtime-mutation check);
  Sim-owned transient state (Tick, SpawnQueue position) must join the
  snapshot or be derived — open question for step 3. ARCHITECTURE §5 already
  fixes the format: versioned JSON snapshot (story's "pick JSON or binary"
  resolves to JSON).
- Dependency check: M3-002-wave-director-twelve-waves is `state: done` —
  ordering satisfied.
- next: step 2 (evaluate story plan)
- gotchas: mid-combat restore (AC 6) requires SpawnQueue/Director position
  handling — step 3 must pin derive-vs-snapshot; named streams must be
  introduced now even though unused, so positions are captured from day one.

## 2026-12-23 14:50 — step 2 (evaluate story)
- done: story-evaluation.md written — VERDICT: APPROVED.
- Verified against source/docs: GDD Appendix B line 463 (mercy) confirmed;
  GDD §15 is MVP Scope (plan's correction stands); ARCHITECTURE §3.10/§3.14/§5/§6/§8
  all match the plan's quotes; RunState is a 17-property POCO (plan's "16 fields"
  label off by one — AC 1 enumeration is complete/authoritative); Rng has private
  _s0.._s3, no export/import, no named streams (Risk 3 stands); Sim.Tick already
  public; MapGrid get-only with bool[,] Blocked (Risk 1 option (a) precondition);
  M3-002 dependency state: done; CONSISTENCY_AUDIT grep-clean.
- All 11 draft ACs from story.md map to the plan's 8 ACs — none dropped.
- Flags for step 3: Sim.DreamEvents is Sim-owned transient state unlisted in
  Risk 2 (Sim.cs comment ties dream persistence to M3-003) — pin in/out;
  verify M1-003 Thorn-vs-Cinderling fixture exists for AC 6; confirm wave-11
  armed = queue idle baseline for AC 5.
- next: step 3 (draft TDD implementation plan)