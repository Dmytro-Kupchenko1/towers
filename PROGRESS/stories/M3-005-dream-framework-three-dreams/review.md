---
story-key: M3-005-dream-framework-three-dreams
step: 7
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-plan.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-report.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/test-report.md
subject-revision: 3f580b5 + 732584e3 + cfac4ac9 + e540cc2f
produced-at: 2026-12-24 01:59
---

# Review: M3-005-dream-framework-three-dreams

## Verdict: APPROVED

Full lane (step 6b manual QA ran: test-report.md verdict PASS, 11/11 TCs, no bugs).

## Findings

- **MAJOR (fixed in this step):** `PROGRESS/shared/M3-005-dream-framework-three-dreams/evidence/frames/` committed 69 full-screen PNGs (~9.4 MB each, 617 MB total) — ~30× the largest prior story evidence dir (M3-001, 21 MB). Fixed at step 7 (commit `a8e47b2`): trimmed to the 5 evidentiary frames — `s000` (boot), `s005`/`s026`/`s050` (the three modal captures, correlated against `frames/modal-times.log` wall-clock times: modal#1 338.47s → frame 5 @338.27s, modal#2 346.17s → frame 26 @346.10s, modal#3 355.78s → frame 50 @355.76s), `s068` (victory). The three TC-10 modal screenshots (`TC-10.modal.png`, `.modal-w6.png`, `.modal-w10.png`) — the primary AC 8 visual evidence — are unchanged. Frames dir now 45 MB.
- **MINOR (noted, not blocking):** `RunModifiers` members are process-wide statics (impl-report Deviation 2, forced by the fixed reflective tests). Statics leak across tests in-process; the DreamTests harness resets defaults before/after. Acceptable for M3-005; a future story making RunModifiers per-run instance state should revisit.
- **MINOR (noted, not blocking):** `CodexLog : CodexEntry` record inheritance (Deviation 3) is unusual but forced by the fixed test's reflection shape; documented in code so it isn't "cleaned up".
- **NIT:** `data/dreams/heartwood.json` and several new C# files lack trailing newlines (pre-existing repo pattern — `RunState.cs` already had none on main).

Clean against AGENTS.md hard boundaries:
- `Bloomfall.Sim` additions (RunModifiers, DreamScript, GameCommandDream, CodexLog, Sim.ChooseDream/ApplyDreamEffects, RunState fields) are zero-Godot, net8.0.
- No RNG in the dream path (AC 7 pinned: `DreamChoice_RngPositionsUnchanged` — main + five streams untouched); effects are pure arithmetic/table lookup, no transcendentals.
- Numbers live in `data/dreams/heartwood.json` (canonical `data/`, SyncData copy in `src/Bloomfall.Game/res/data/` — QA TC-01 confirmed the sync diff is empty).
- `RunState` additions (`Modifiers`, `PendingDreamId`, `DreamChoices`) fully serializable, additive; checkpoint stays schema v1 (D3, `Checkpoint_DreamStateRoundTrip` pins SchemaVersion == 1).
- Loader follows the M0-001 fail-fast convention (`MapLoadException`, `dream_file_missing`/`json_parse`/`dream_field_missing` rules).
- TDD evidence sound: 4 RED/GREEN cycles with per-cycle commits (fd780c8→13d1a49, 64427f3→87581be, 73ef13a→4de1b5e, 075f992→8c7c327); 22 DreamTests assert behavior (effect pins, rejections, determinism hash, checkpoint round-trip), not implementation details. Cycle-4's 3 green-at-RED tests were disclosed honestly (impl-report Deviation 4); the cycle's RED requirement was met by the two Codex tests.
- Scope: no creep — DreamModal is build-verify only (D12); future-system modifier consumers (Feral M5-001, Soloist M6-001, Spore Thief drops) correctly left as queryable-only seams (D4).
- `.tscn` eyeball (AC 4): `DreamModal.tscn` binding lines well-formed (`[ext_resource type="Script" path="res://Scenes/DreamModal.cs"]` + `script = ExtResource("1_dream")`); Boot.cs null-checks the `GD.Load` result with a code-construction fallback, so the hand uid cannot break boot (verified in headless smoke).

## Verification

Re-run fresh at step 7 (HEAD `a8e47b2`, worktree clean):

| Command | Result |
|---|---|
| `dotnet build BLOOMFALL.sln` | 0 errors, 15 warnings (pre-existing xUnit analyzer warnings) |
| `dotnet test tests/Bloomfall.Sim.Tests` | **Passed — 284/284** |
| `dotnet test tests/Bloomfall.Game.Tests` | **Passed — 34/34** |
| `dotnet test tests/Bloomfall.Tool.Tests` | **Passed — 57/57** |

Godot smoke gate (AC 8 — active, diff touches `src/Bloomfall.Game/**`): PASS per impl-report (SyncData → build → headless run; exit 143 pid-kill of the still-running engine, log clean of `SCRIPT ERROR`/`Invalid set index`/`null instance`/`Cannot instantiate C# script`, five `Bloomfall sim tick` lines + boot line) and re-confirmed by QA TC-08 (unpatched smoke) + TC-09 (patched 12-wave end-to-end drive, natural exit 0 on Victory).

CI: `gh pr checks` at dispatch time — `build-test`, `data-sync`, `godot-boot` all **pending** (run 51478148176); not blocking, awaiting CI.

## Manual QA

test-report.md verdict **PASS** (step 6b, HEAD `333d36e`): 11/11 TCs, evidence under `PROGRESS/shared/M3-005-dream-framework-three-dreams/evidence/` (TC-01…TC-11 logs; TC-06 probe + codex JSON; TC-09 boot patch + 181-line end-to-end log; TC-10 modal screenshots + frame logs). Spot-checked: every PASS case links an evidence file that exists on the branch. No `bugs/BUG-NN.md` — none found, none to disposition. Six recorded deviations (sleep budgets, display sleep, latch extension, log format, wave-line superset, probe copy) are all benign and documented in the report.

## Commit

- `a8e47b2` — chore(progress): M3-005 trim TC-10 frame evidence — keep boot/modal/victory frames only (step 7)
- Story work already committed on the branch by steps 5/6 (16 commits ahead of main `7d73de1`); no duplicate step-7 commit of story code was needed (worktree was clean at dispatch).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/17 (base `main`, head `sdlc/M3-005-dream-framework-three-dreams`; not merged — merge gate is the orchestrator/night-shift's job).

## Escalation

None — no BLOCKER/MAJOR outstanding (the one MAJOR was fixed in-scope at step 7).