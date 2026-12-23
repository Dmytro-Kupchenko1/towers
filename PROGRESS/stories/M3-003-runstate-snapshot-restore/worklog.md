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

## 2026-12-23 16:32 — step 3 (draft TDD implementation plan)
- done: impl-plan.md written — 10 TDD cycles, 8/8 ACs mapped to named tests,
  provenance header per dispatch (subject-revision copied verbatim).
- Flags addressed: RunState = 17 properties (verified, AC 1 authoritative);
  Sim.DreamEvents pinned explicitly OUT of the v1 envelope (append-only, never
  read by sim rules — grep-verified; no dream wave can fire after wave 11);
  SpawnQueue = DERIVE not snapshot (ReleaseDue is purely
  DueTick ≤ Tick − WaveActiveSinceTick over the data-rebuilt script; pinned
  capture convention Tick ≥ WaveActiveSinceTick + 1 to avoid the due-0
  boundary off-by-one); named streams (Core/RngStreams.cs, five §3.14 streams +
  main Rng captured from day one, unused); state hash = SHA-256 over the
  canonical envelope JSON; restore = fresh Run (Risk 5).
- Corrections/findings: wave 11 IS scripted (M3-002 data scripts all 12 waves;
  4 vent groups) — evaluator's "wave 11 armed = queue idle" is FALSE; AC 5
  captures at wave-11 armed + 1 tick stepped, driven leak-only waves 1–4
  (park pins 309/738/1328/2068) + Ready chain 5–10 with SapLevel=100 heal
  (drain ≤ 66/wave verified vs data/enemies.json). M1-003 fixture EXISTS
  (CombatTests MakeDeterminismRun/PlantThornBulb/AdvanceUntilProjectile —
  Bulb+Thorn [12,7], wave-1 dues). Blocked never mutated at runtime (grep) →
  Risk 1 option (a) holds (bitmap + map id, verify on restore). Sim-owned
  transient state to capture: Tick, _nextEnemyId, _nextProjectileId,
  _trickleAccum, _guardDripThisWave ("survives checkpoints from M3-003"),
  projectile pool ids (id continuity observable — CombatTests pool-reuse pin).
  ARCHITECTURE §2 has no Sim-side Persistence/ → RunCheckpoint.cs next to
  Run.cs + Core/RngStreams.cs. TickClock needs SetTick seam; Sim gets one
  transient-rehydration method.
- next: step 4 (evaluate implementation plan)

## 2026-12-23 17:10 — step 4 (evaluate implementation plan)
- done: impl-plan-evaluation.md written — VERDICT: APPROVED (all 6 checklist
  items PASS; provenance header copied verbatim from dispatch:
  8e50fbf + 6ef27e7a).
- Verified against source/data: RunState = 17 props (counted); Rng SplitMix64
  constants; Sim private transient fields + guard-drip "survives checkpoints
  from M3-003" comment (Sim.cs 58–60); SpawnQueue ReleaseDue semantics +
  ctor-only _pending mutation; elapsed>=1 capture convention matches arm-time
  re-anchor (Run.cs 167, RunState.cs comment); data/waves/heartwood.json
  scripts all 12 waves, wave-11 composition matches the plan exactly (husk×10
  dues 0–270 N, cinderling×8 from 300 E, ash_moth×5 from 540 N, corruptor×2
  from 690 E); dream waves 2/6/10 only; Blocked never mutated at runtime;
  map id "heartwood"; Run(seed, dataRoot=null) + repo-root walk; CombatTests
  MakeDeterminismRun (line 563) / PlantThornBulb / AdvanceUntilProjectile /
  pool Id-1 pin (331/556); DeterminismTests DriveToPark + pins
  309/738/1328/2068 + heal-to-100-on-arm>=5 harness; ARCHITECTURE §2 has no
  Sim-side Persistence/ (Game-side only) → RunCheckpoint.cs next to Run.cs ok;
  §3.14 five stream names verbatim; §5 versioned JSON.
- Correction found (non-blocking): cycle 8's "leak drain ≤ 66/wave" for waves
  5–10 is wrong — wave 9 drains 72 (12×2+6×6+4×3; M3-002 header says 38–97).
  Drive still sound (heal-to-100-per-arm → binding constraint is < 100).
  Wave-11 drain 97 → SapLevel 3 > 0 confirmed; no park in the K=300 window
  (queues exhaust at elapsed 720).
- next: step 5 (implement, TDD) on branch sdlc/M3-003-runstate-snapshot-restore
## 2026-12-23 — step 5 (implement, TDD)
- done: cycle 1 green — Rng.GetState/SetState (RngTests.RngState_ExportImport_RoundTrips red→green).
- next: cycle 2
- done: cycle 2 green — Core/RngStreams.cs (five §3.14 streams, SplitMix64 chain) + Sim.Streams wiring; RngStreams tests red→green.
- next: cycle 3
- done: cycle 3 green — TickClock.SetTick (accumulator/Alpha reset); TickClock_SetTick_ResumesCounting red→green.
- next: cycle 4
- done: cycle 4 green — Sim.ApplyTransientState + transient getters (NextEnemyId/NextProjectileId/TrickleAccum/GuardDripThisWave/ProjectilePoolIds); SimTransientState_SetGet_RoundTrips red→green.
- next: cycle 5
- done: cycle 5 green — RunCheckpoint.cs (CheckpointEnvelope v1, Capture/CaptureJson/Restore/Hash SHA-256), Run.Seed/DataDir exposed; Capture_ProducesVersionedEnvelope + Hash_RoundTripEqual_SingleFieldMutationDifferent red→green.
- next: cycle 6
- done: cycle 6 green — RunCheckpoint.Restore full rehydration (fresh Run, wholesale RunState swap, transient rehydration, six RNG imports, grid bitmap verify, spawn-queue derive); Restore_MutatesEveryField_RestoresEveryField + Streams_NextDrawIdentical_AfterRestore red→green.
- next: cycle 7
- done: cycle 7 green — Serialize_Deserialize_Reserialize_ByteIdentical + BogusSchemaVersion_ThrowsLoudly (envelope is a JSON fixed point; schema gate names the version; restored run re-captures byte-identical).
- next: cycle 8
- done: cycle 8 green — Determinism_Wave11Checkpoint_RestoreBitIdentical (leak-only drive waves 1–10 with heal harness, capture at wave-11 armed+1, restore re-captures byte-identical, K=300 tick-by-tick hash equality, no in-window park); loop cap 12000 (waves 7–11 need > 5000 ticks).
- next: cycle 9
- done: cycle 9 green — MidCombatRestore_ProjectilesInFlight_DualRunIdentical (projectile in flight + marching enemies, capture/restore, capture-point field equality, 60-tick dual-run byte-identical RunState + hash).
- next: cycle 10
- done: cycle 10 green — Api_CallableWithoutInternals (reflection: full public M6-002 surface, end-to-end capture/hash/restore) + ArchitectureTests.CheckpointApi_HasNoGodotTypes (serialized graph resolves only to System.*/Bloomfall.Sim.*).
- next: full verification (build + 3 test projects + headless smoke), commit, impl-report.
- done: step 5 verification — build 0 errors; Sim 241 / Game 34 / Tool 57 tests pass; headless smoke clean (0 SCRIPT ERROR, sim ticking).
- done: commits 214f529 (steps 1–4 artifacts) + bb10b12633b8308756ec3b2d51bb22b56f623876 (implementation); impl-report.md written.
- next: step 6 (manual test plan + QA) on branch sdlc/M3-003-runstate-snapshot-restore.

## 2026-12-23 17:15 — step 6a (draft manual test plan)
- done: test-plan.md written — 13 cases (TC-01..TC-13), all headless:
  10 per-AC probes via `dotnet test --filter` (exact test names verified
  against CheckpointTests.cs / RngTests.cs / DeterminismTests.cs /
  ArchitectureTests.cs on disk), full Sim suite (241) + Game suite (34)
  regression, headless smoke with SCRIPT ERROR / sim-tick greps.
- Negative/boundary coverage: bogus schema_version (TC-03), Sap+1 hash
  inequality (TC-06), different-seed stream derivation (TC-05), elapsed-0
  capture convention noted in coverage map (pinned inside TC-07's test).
- All 8 ACs mapped; no GUI cases (no "see X" ACs — all outcomes sim-observable);
  BACKLOG-005 harness absent → cases use current tooling only, stated in env
  contract. macOS no-timeout smoke pattern per BACKLOG-004 knowledge.
- Env contract: branch sdlc/M3-003-runstate-snapshot-restore @ 9185076 (verified
  via git), SyncData → build → fresh-run checklist, seeds pinned in tests (1234).
- Provenance header copied verbatim from dispatch:
  9185076 + 563538bd + 6ef27e7a + 6cbc1304.
- next: step 6b (execute manual QA) on branch sdlc/M3-003-runstate-snapshot-restore.

## 2026-12-23 17:20 — step 6b (execute manual QA)
- Env contract verified: branch sdlc/M3-003-runstate-snapshot-restore @ 9185076;
  SyncData synced (no data/ diff); dotnet build BLOOMFALL.sln + src/Bloomfall.Game
  both exit 0 (0 errors, 12 pre-existing warnings); subject hashes match dispatch
  (test-plan cf3a04d7, impl-report 6cbc1304).
- done: TC-01 PASS (Restore_MutatesEveryField_RestoresEveryField, Passed: 1)
- done: TC-02 PASS (Serialize_Deserialize_Reserialize_ByteIdentical, Passed: 1)
- done: TC-03 PASS (BogusSchemaVersion_ThrowsLoudly, Passed: 1)
- done: TC-04 PASS (Streams_NextDrawIdentical_AfterRestore, Passed: 1)
- done: TC-05 PASS (filter ~Rng matched 7 not the planned 6 — drift investigated:
  substring filter also catches CombatTests.CombatPath_DrawsNoRng; all 6 planned
  RngTests tests ran+passed per detailed-verbosity log; deviation recorded)
- next: TC-06
- done: TC-06 PASS (Hash_RoundTripEqual_SingleFieldMutationDifferent, Passed: 1)
- done: TC-07 PASS (Determinism_Wave11Checkpoint_RestoreBitIdentical, Passed: 1, 139 ms)
- done: TC-08 PASS (MidCombatRestore_ProjectilesInFlight_DualRunIdentical, Passed: 1)
- done: TC-09 PASS (Api_CallableWithoutInternals, Passed: 1)
- done: TC-10 PASS (ArchitectureTests, Passed: 5 as planned)
- done: TC-11 PASS (full Sim suite, Passed: 241 = planned count exactly)
- done: TC-12 PASS (Game suite, Passed: 34 = planned count exactly)
- done: TC-13 PASS (headless smoke: exit=143 harness SIGTERM, 0 SCRIPT ERROR,
  "Bloomfall sim tick" ×5; Godot 4.8.stable.mono.official.6b1d9928d)
- done: step 6b complete — 13/13 PASS, 1 deviation (TC-05 filter over-match,
  investigated, no count waiver); test-report.md written.
- next: step 7 (review, commit, PR) on branch sdlc/M3-003-runstate-snapshot-restore.

## 2026-12-23 17:30 — step 7 (review, commit, PR)
- done: review.md written — VERDICT: APPROVED. Provenance header copied
  verbatim from dispatch (9185076 + 6ef27e7a + 6cbc1304 + 3aeb7a24; subject
  hashes re-verified at review time).
- Review: diff 8e50fbf..HEAD matches impl-plan pinned decisions 1–10;
  no BLOCKER/MAJOR; 3 NITs recorded (hardcoded heartwood.json map id,
  stale sap-only comments [plan out-of-scope], Debug.Assert no-op in Release
  [plan-conformant, tests pin the convention]). No scope creep; zero Godot
  refs in Sim; no data/ changes; RunState stays serializable.
- Verification re-run: build 0 errors; Sim 241 / Game 34 / Tool 57 tests pass
  (counts match impl-report + test-report exactly); precautionary headless
  smoke (background-kill per BACKLOG-004 — macOS has no timeout): exit 143,
  0 SCRIPT ERROR, sim tick ×5. No .tscn in diff; no GUI cases (no "see X" ACs).
- QA evidence: all 13 TC logs present, spot-checked TC-01/05/07/11/13 —
  consistent with test-report.md; no bugs; TC-05 deviation accepted.
- Commits: 18e4f7b (QA artifacts: test-plan.md, test-report.md, evidence/,
  worklog, StoryBoard-generated pipeline.json/story.md/INDEX.md) + this
  review/worklog commit. Pre-existing: 214f529, bb10b12, 9185076.
- PR: https://github.com/Dmytro-Kupchenko1/towers/pull/15 (base main).
  `gh pr checks` once: build-test / data-sync / godot-boot all pending.
- State: skill does not direct a state transition after PR creation; board
  rules reserve state changes for the orchestrator — awaiting-CI `in test`
  transition is the orchestrator's.
- next: none (step 7 complete).
