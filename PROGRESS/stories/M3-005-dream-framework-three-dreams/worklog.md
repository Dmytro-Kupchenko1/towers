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
## 2026-12-23 23:56 — step 5 Cycle 1 RED (sdlc-test-implementer)

- done: cycle 1 red (assertion-red, tests/Bloomfall.Sim.Tests/DreamTests.cs).
- Provenance: subject PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-plan.md;
  subject-revision 7d2af0c + 732584e3. Branch sdlc/M3-005-dream-framework-three-dreams.
- Files: NEW tests/Bloomfall.Sim.Tests/DreamTests.cs (4 tests); ArchitectureTests.cs
  + shape-guard entry `["dreams/heartwood.json"] = ["dreams"]` (passes immediately —
  stub has the key; the content red lives in DreamTests).
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests"`
  → Failed: 4, Passed: 0. All runtime assertion-red (file compiles — RunModifiers/
  DreamScript resolved reflectively, so no compile-red needed):
  - Data_ThreeDreamsTwoOptions_AppendixB: Expected 3 dreams, Actual 0 (stub `"dreams": []`).
  - Data_EffectIdsResolveInRunModifiers: RunModifiers type null (does not exist yet).
  - RunModifiers_Defaults: RunModifiers type null (does not exist yet).
  - DreamScript_LoadFailsFast: DreamScript type null (does not exist yet).
- ArchitectureTests filter: Passed 5/5 (shape-guard edit green with stub).
- GREEN targets: populate data/dreams/heartwood.json (3 dreams, D6 ids/values);
  src/Bloomfall.Sim/Waves/RunModifiers.cs + DreamScript.cs (D8/D9 names pinned by the
  reflective tests — exact field/record names matter); RunState.Modifiers; Run.cs
  loads dreams LAST, wires sim.Dreams.
- next: cycle 1 green.

## 2026-12-24 00:30 — step 5 Cycle 1 GREEN (sdlc-code-implementer)

- done: cycle 1 green (DreamTests 4/4; full Sim.Tests 266/266; Game.Tests 34/34; build 0 errors).
- Files: data/dreams/heartwood.json populated (3 dreams per D6; option kind boon/curse
  per GDD line 183/544 — Dream C B is the curse; option texts unpinned by tests);
  src/Bloomfall.Sim/Waves/RunModifiers.cs (NEW — D8 members are STATIC auto-properties:
  DreamTests.GetMember resolves with a null instance in Data_EffectIdsResolveInRunModifiers;
  instance members throw TargetException there); DreamScript.cs (NEW — D9 records
  DreamDefinition/DreamOption/DreamEffect + Load fail-fast: dream_file_missing /
  json_parse / dream_field_missing / effects_missing / option_object rules);
  RunState.Modifiers additive; Sim.Dreams property (null on hand-built Sims);
  Run.cs loads dreams LAST (after tools) and wires sim.Dreams.
- Deviation: plan assumed partial roots never reach dreams — false: EconomyTests
  MakeTempDataRoot + ToolBeltTests copy everything through tools.json (no dreams/ dir).
  Run.cs now treats the catalog OPTIONAL at the wiring level (missing file →
  sim.Dreams stays null, same seam as Script/Director); DreamScript.Load keeps the
  fail-fast missing-file contract that DreamTests.DreamScript_LoadFailsFast pins.
  RunDataRootTests partial roots (stop before tools) unaffected.
- SyncData run (data/ changed → src/Bloomfall.Game/res/data synced).
- next: cycle 2.
