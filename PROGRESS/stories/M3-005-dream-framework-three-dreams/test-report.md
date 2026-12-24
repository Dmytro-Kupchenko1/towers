---
story-key: M3-005-dream-framework-three-dreams
step: 6
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/test-plan.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-report.md
subject-revision: a4f13f7 + 0d1896ec + cfac4ac9
produced-at: 2026-12-24 01:52
---

# Manual QA Report: M3-005-dream-framework-three-dreams

## Verdict: PASS

All 11 test cases PASS. No bugs found.

## Environment

- Branch: `sdlc/M3-005-dream-framework-three-dreams`, HEAD `333d36e`
- Godot: 4.8.stable.mono.official.6b1d9928d (`/Applications/Godot_mono.app/Contents/MacOS/Godot`)
- Seeds: 1234 everywhere (Boot hardcode; xunit/probe seed 1234)
- Stale-assembly checklist: `dotnet run --project tools/SyncData` confirmed (data/ → res/data diff empty), `dotnet build BLOOMFALL.sln` 0 errors before every Godot run
- macOS pid-kill pattern (no `timeout`); exit 143 = expected kill of a still-running engine

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 (data: 3 dreams, ids/waves 2/6/10, GDD texts, 10 effects) | headless | PASS | evidence/TC-01.log |
| TC-02 | AC 2 (trigger → pending, order 2→6→10) | headless | PASS | evidence/TC-02.log |
| TC-03 | AC 3 (ChooseDream command + phase gating + rejections + Ready gate) | headless | PASS | evidence/TC-03.log |
| TC-04 | AC 4 (all six option effect pins via RunModifiers) | headless | PASS | evidence/TC-04.log |
| TC-05 | AC 5 (FeralCap default 3 → 4 after Dream C B) | headless | PASS | evidence/TC-05.log |
| TC-06 | AC 6 (Codex stub + checkpoint persistence) | headless (xunit + probe) | PASS | evidence/TC-06.log, evidence/TC-06.probe.cs, evidence/TC-06.codex.json |
| TC-07 | AC 7 (determinism: identical state hash, RNG positions unchanged) | headless | PASS | evidence/TC-07.log |
| TC-08 | AC 8 (build-verify: full suites + unpatched smoke) | headless | PASS | evidence/TC-08.log, evidence/TC-08.smoke.log |
| TC-09 | AC 8/2/3/6 end-to-end (DreamModal renders + effects on the real binary) | headless (Godot, patched Boot) | PASS | evidence/TC-09.log, evidence/TC-09.boot-patch.cs |
| TC-10 | AC 8 (GUI screenshot, best-effort) | gui | PASS | evidence/TC-10.log, evidence/TC-10.modal.png, evidence/TC-10.modal-w6.png, evidence/TC-10.modal-w10.png, evidence/frames/ |
| TC-11 | regression (Checkpoint/WaveDirector/PhaseStateMachine/Determinism) | headless | PASS | evidence/TC-11.log |

### Key observations

- **TC-09/TC-10 end-to-end (patched Boot, seed 1234):** gated-Ready demo (`ReadyCommand gate=DreamPending` at each dream park), two-frame modal latch (`dream modal visible=True` with verbatim GDD Appendix B texts for all three dreams), auto-choices ash_snow/A (`wallet_delta=20`), backwards_voice/B (`extra_samples=2`), do_you_remember/A (`saplevel_delta=15`), `ReadyCommand after choice ok=True` each time, `phase=Victory wave=12 codex_entries=3 dream_choices=[ash_snow, A],[backwards_voice, B],[do_you_remember, A]`, all wave-advance lines 1→2 … 11→12, zero `SCRIPT ERROR`/`Invalid set index`/`null instance`/`Cannot instantiate C# script`. Both runs exited naturally with code 0 (`GetTree().Quit()` on Victory).
- **TC-10 screenshots:** the Godot window ("Bloomfall (DEBUG)", 740,446pt 576×356pt) was captured live; `TC-10.modal.png` is the window crop at the ash_snow modal (dream text band + option-button row visible), `TC-10.modal-w6.png` / `TC-10.modal-w10.png` the backwards_voice and do_you_remember modals. Modal windows were correlated via `frames/modal-times.log` (watcher-recorded wall-clock times of the `dream modal visible=True` log lines) against `frames/capture-times.log`. Real mouse clicks on the buttons remain BACKLOG-005 territory (M1-004 knowledge); the patch's sim-API `ChooseDream` calls are the identical code path the buttons invoke.
- **TC-08 regression:** Sim.Tests 284/284, Game.Tests 34/34, Tool.Tests 57/57, all `Failed: 0`; unpatched headless smoke exit 143 (expected kill) with boot + tick lines and zero error greps.
- **TC-11 regression:** CheckpointTests 11/11, WaveDirectorTests 4/4, PhaseStateMachineTests 11/11, DeterminismTests 4/4 — all `Passed! Failed: 0`.

## Bugs found

None.

## Deviations

1. **TC-09 sleep budget:** plan specified `sleep 360` then kill; the run was slept 200 s and the process exited naturally with code 0 on Victory — the plan's preferred outcome ("natural 0 preferred; 143 acceptable only if the Victory line is present"). All mechanical greps held.
2. **TC-10 display sleep:** the display slept mid-session — the first capture loop produced pure-black frames, and the ffmpeg avfoundation "Capture screen 0" device vanished after sleep. Woke it with `caffeinate -u -t 3` and held it awake with `caffeinate -d` for the evidence run; used a `screencapture` polling loop (~0.4 s/capture, 69 captures) instead of ffmpeg recording. All TC-10 log greps (dream trio + Victory) held regardless, and the screenshots were captured.
3. **TC-10 latch extension:** the throwaway patch's modal latch was extended from the plan's 2 frames to 90 frames (~1.5 s/dream at 60 fps) so the modal is catchable on screen captures; log greps unaffected. The plan's own one-shot `screencapture`-on-log-line step could not catch a 2-frame (~33 ms) modal window.
4. **TC-09/TC-10 dream_choices format:** the log prints `[ash_snow, A],[backwards_voice, B],[do_you_remember, A]` (Dictionary KeyValuePair ToString) rather than the plan's literal `A,B,A`; the chosen-option sequence is A, B, A as required — semantically satisfied.
5. **TC-09 wave-advance lines:** 11 lines observed (wave 1 cleared → wave 12 active), a superset of the plan's 10 lines (waves 2→3 … 11→12); every planned line is present.
6. **TC-06 probe:** deleted from the test tree after capture as planned; a copy is kept as `evidence/TC-06.probe.cs`.