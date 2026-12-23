---
story-key: M3-002-wave-director-twelve-waves
step: 6
subject: PROGRESS/stories/M3-002-wave-director-twelve-waves/test-plan.md
subject-revision: 741e79d + f4b3aa3e
produced-at: 2026-12-23 11:45
---

# Manual QA Report: M3-002-wave-director-twelve-waves

## Verdict: PASS

## Environment

- Branch: `sdlc/M3-002-wave-director-twelve-waves`, base HEAD `741e79d`
  (step-5 changes uncommitted in working tree — step 7 owns commits; QA ran
  against the tree as-is).
- Godot: 4.8.stable.mono.official.6b1d9928d
  (`/Applications/Godot_mono.app/Contents/MacOS/Godot`).
- Stale-assembly checklist: `dotnet run --project tools/SyncData` ✓ (Synced
  data/ → res/data), `dotnet build BLOOMFALL.sln` ✓ 0 warnings / 0 errors,
  `dotnet build src/Bloomfall.Game` ✓ 0 errors.
- Seeds: xunit probes use harness-fixed seeds (M3-002 spawns are data-driven,
  determinism by construction); Godot runs (TC-15/TC-16) use Boot seed 1234.
- BACKLOG-005 QA harness not landed (`--qa-script`/`--qa-screenshot` absent):
  scripted RunState pins ride the shipped xunit facts, as the plan specifies.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC1 | headless | PASS (2/2) | evidence/TC-01.log |
| TC-02 | AC2 | headless | PASS (3/3) | evidence/TC-02.log |
| TC-03 | AC3 | headless | PASS (2/2) | evidence/TC-03.log |
| TC-04 | AC4 | headless | PASS (2/2) | evidence/TC-04.log |
| TC-05 | AC1, AC10 | headless | PASS (2/2) | evidence/TC-05.log |
| TC-06 | AC7 | headless | PASS (3/3) | evidence/TC-06.log |
| TC-07 | AC5 (scripted wave-5 gate rework) | headless | PASS (1/1) | evidence/TC-07.log |
| TC-08 | AC5 (wave-4 terminal retired) | headless | PASS (2/2) | evidence/TC-08.log |
| TC-09 | AC6 | headless | PASS (3/3) | evidence/TC-09.log |
| TC-10 | AC8 | headless | PASS (4/4) | evidence/TC-10.log |
| TC-11 | AC9 | headless | PASS (2/2) | evidence/TC-11.log |
| TC-12 | AC5 (M3-001 integration) | headless | PASS (4/4) | evidence/TC-12.log |
| TC-13 | AC5 (determinism) | headless | PASS (5/5) | evidence/TC-13.log |
| TC-14 | All (regression gate) | headless | PASS — Sim 226/226, Game 34/34, Tool 57/57 (exact baseline match), build 0/0 | evidence/TC-14.log |
| TC-15 | AC5/AC6 (headless smoke) | headless | PASS — seed 1234, exit 143 (SIGTERM), `Bloomfall boot — run seeded, phase=Combat`, sim ticks 60→300 (park at Tending ≈309 expected), 0 SCRIPT ERROR/NullInstance/unhandled | evidence/TC-15.log |
| TC-16 | AC1/AC5/AC7 (GUI) | gui | PASS — boot line + 5 sim-tick lines, 0 SCRIPT ERROR, exit 143; screenshot shows Heartwood grid with wave-1 enemy column marching on the east path | evidence/TC-16.png + evidence/TC-16.log |

Pass criteria verified per case: xunit summary counts match the plan exactly
(2/3/2/2/2/3/1/2/3/4/2/4/5); TC-14 counts equal the impl-report baseline
(226/34/57) — no drift.

## Bugs found

None.

## Deviations

- TC-16 ran the Godot binary directly (`Godot --path src/Bloomfall.Game`,
  fresh process → assemblies loaded from disk after the post-build rebuild,
  satisfying the stale-assembly gate's intent) rather than via a pre-reloaded
  editor; the screen capture shows the project grid running with the wave-1
  enemy column visible. No display/capture failures; screenshot captured at
  ~4 s into the run (mid wave-1 march).
- No temporary probe facts needed — every pin was already encoded in the
  shipped step-5 xunit facts.