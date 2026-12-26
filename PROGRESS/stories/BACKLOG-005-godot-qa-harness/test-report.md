---
story-key: BACKLOG-005-godot-qa-harness
step: 6
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/test-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-report.md
subject-revision: ff62309 + ff346cf7 + 5ef1f049
produced-at: 2026-12-26 21:05
---

# Manual QA Report: BACKLOG-005-godot-qa-harness (re-run, loop 2 of 2)

## Verdict: PASS

**Loop 2 (targeted, this dispatch):** step-5 revision loop 2 changed ONLY
`DreamModal._Ready` (stacked vertical 388×36 option buttons at y≈96/138, 6 px
gutter) + the `RevisionLayoutPinTests` pin extension. All targeted re-checks
hold — see the "Loop 2" section at the bottom. The loop-1 16/16 matrix below
stands (wave-combat/tending code paths unchanged; their dump pins re-verified
byte-identical anyway).

All 16 test cases PASS on the **revised build** (step-5 revision loop 1:
DreamModal centered layout, Hud label offsets + preview move, Boot.cs BUG-01
broad catch + `_Process` null guard, F1 extended to tick 258). The prior
6b run (16/16 PASS) executed on pre-revision code — every case below was
re-run fresh; all pins reproduce, and the three 6c defects are verifiably
fixed in the re-captured goldens. BUG-01 is **fixed-verified** (see Bugs).

**Evidence organization:** the prior-run evidence set (65 files) was archived
to `evidence/prior/` before re-running; all `TC-NN.*` and `golden-*.png`
files in `evidence/` root are the refreshed revised-build results.
`qa-run.sh` (watchdog), `rev-smoke.log`, and `rev-bug01-missing-script.log`
remain at root — step-5 revision artifacts, distinguishable by name.

## Environment

| Item | Value |
|---|---|
| Branch | `sdlc/BACKLOG-005-godot-qa-harness` (code uncommitted — step 7 owns the commit) |
| HEAD | `ff62309` (working tree carries all story + revision changes) |
| Godot | `/Applications/Godot_mono.app/Contents/MacOS/Godot` — 4.8.stable.mono.official.6b1d9928d |
| Stale-assembly checklist | `dotnet run --project tools/SyncData` (Synced data/ → res/data) → `dotnet build BLOOMFALL.sln` **0 warnings / 0 errors** → `dotnet build src/Bloomfall.Game` 0 errors. Headless runs: fresh process each, no editor involved. GUI runs (TC-12): editor-PID pre-flight clean before the legs (Aqua session, display available — no fallback needed). |
| Seeds | 1234 everywhere (pinned default) except TC-02.a's override run (seed 777) |
| Watchdog | `timeout` binary absent on this shell → `evidence/qa-run.sh` sleep-kill watchdog mirroring timeout semantics (marker touched before kill; exit 124 on watchdog kill per plan; natural exits pass through: exit 1 for parse errors) |
| Fixtures | F1–F4 + 4 error scripts written comment-free, mirroring the suite's pinned `QaFixtureTests` scripts verbatim (parser counts comment lines toward line numbers — see Deviations). **F1 re-derived from the revised `Fixture_WaveCombat`** (pin drift — see Deviations #7). |

## Results

| Case | AC | Mode | Result | Evidence (PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/) |
|------|----|------|--------|----------|
| TC-01 | AC1 | headless | PASS | TC-01a–d.script + TC-01a–d.log — (a) `qa-script error: line 3: frobnicate 3 — unknown verb; allowed verbs: seed, advance, place, feed, ready, dump-state`; (b) `line 1: place bulb 11 — 'place' expects 3 arg(s), got 2`; (c) `line 2: advance 12.5 — advance expects an integer tick count`; (d) `line 2: seed 1234 — seed must be the first action`. All exit **1** (`Quit(1)`), 0 `qa-script:` ok-lines after the error line. |
| TC-02 | AC2 | headless | PASS | TC-02.a/b.script + .state.json + .log — dump A `seed=777` (override precedes `new Run`), dump B `seed=1234` (default kept), both `schema_version=1`; `qa-script: line 1 seed ok` in run A only; exit 124 ×2 |
| TC-03 | AC1/AC6 | headless | PASS | TC-03.script + .state.json + .log — `tick=120` exactly (3 × `advance 40`, fixed-delta); lines 2/3/4 `advance ok`; `SCRIPT ERROR` ×0; exit 124 |
| TC-04 | AC4 | headless | PASS | TC-04.dump-check.log — the revised F1 dump (tick 258) parses; `schema_version=1`; envelope keys seed/tick/map/run_state/sim/rng present; rng sub-keys main/drops/wild-graft/rot-feed/nightmare-target/contagion present; run_state keys Phase/Wave/PendingDreamId/Fertility/Enemies/WaveActiveSinceTick present (Restore round-trip suite-proven via TC-14 `QaCheckpointTests.Dump_RoundTripsThroughRestore`) |
| TC-05 | AC5 | headless | PASS | TC-05.run1/run2.script + .state.json + .log — **revised F1** run twice as two fresh processes; `cmp` exits 0: **byte-identical** dump JSON (tick 258); `qa-script:` action lines identical (incl. line 4 feed rejection); exit 124 ×2 |
| TC-06 | AC3 | headless | PASS | TC-06.png + TC-06.log — valid PNG (`file`: `PNG image data, 64 x 64, 8-bit/color RGBA`; `sips`: 64×64 — Risk-1 dummy-driver blank fallback, plumbing proof per ux-spec split); `Bloomfall QA capture — path=… tick=258 phase=Combat _animTime=0,146` (plan's tick=60 pin stale — F1 drift, Deviations #7); `Bloomfall QA preflight` present; exit 124 |
| TC-07 | AC3 | headless | PASS | TC-07a/b.png + .log — (a) `--qa-screenshot --qa-ticks 30` → capture `tick=30`; (b) screenshot alone → capture `tick=0`; both valid 64×64 PNGs, exit 124. Three pinned capture modes only (mode 1 = script+capture proven by TC-06/TC-08; no fourth mode — source pin suite-proven via TC-14 `QaBootHookTests.QaScreenshot_SavePngAndCaptureModes`) |
| TC-08 | AC3 | headless | PASS | TC-08.script + .state.json + .png + .log — **revised F1** dump: `schema_version=1`, `seed=1234`, `tick=258`, `run_state.Phase=1` (Combat), `Wave=1`, `len(Enemies)=2 > 0` (cinderlings mid-lane, not the tick-60 spawn clump), `len(Organisms)=1` (thorn bulb placed), `len(Projectiles)=1 ≥ 1` (combat juice in flight), `tick 258 ≥ WaveActiveSinceTick 0 + 1`; log: lines 1–6 with `line 2 place ok`, `line 4 feed rejected: InsufficientCompost — need 10 Compost, wallet holds 0` (honest rejection), lines 3/5/6 ok; **no `DEVIATION:` line** (fertility at start); exit 124 |
| TC-09 | AC3 | headless | PASS | TC-09.script + .state.json + .log — dump: `Phase=2` (Tending), `tick=309 ≤ 4000` (Boot.cs:62 budget precedent), `Wave=1`, `PendingDreamId=""`; lines 2/3 ok; exit 124 |
| TC-10 | AC3 | headless | PASS | TC-10.script + .state.json + .log — dump: `Phase=2`, `Wave=2`, `PendingDreamId='ash_snow'` (≠ "" — dream wave parks the modal open), fertility 0.28 → `DEVIATION: … fertility 0.28` fires (data-driven hatch, consistent with prior run — Deviations #6); log: `line 2 place ok`, lines 3–6 advance/ready/advance/dump-state ok, no `place rejected`; exit 124 |
| TC-11 | AC3 | headless | PASS | TC-11.script + .state.json + .log — dump: `tick=718`, `Phase=2`, `Wave=2`, `PendingDreamId='ash_snow'`, `Fertility.Value=0.5599999999999999` (= 0.2 + 9 × 0.04 float repr, < 0.6 threshold — Risk-5 pinned outcome), 0 piles; log: 3× `place ok`, `line 8 ready rejected: DreamPending — dream 'ash_snow' is pending…`, **`DEVIATION: rot state unreachable within budget — fertility 0.56`** (invariant `0.###` format, not `0,56`); exit 124 |
| TC-12 | AC3 | gui | PASS | TC-12-{wave-combat,tending-hud,modal-open,high-fertility-rot}.png + per-state .log + TC-12.log — all four at **1152×648** (`sips` verified; ~110–128 KB real-pixel PNGs, not the 64×64 headless fallback). Capture pins: wave-combat `tick=258 phase=Combat _animTime=0,150` (**revised F1 — juice in frame**: bulb + cinderlings mid-lane, projectile pinned in dump); tending-hud `tick=309 phase=Tending`; modal-open `tick=738 phase=Tending` + same-run dump `PendingDreamId='ash_snow'`; rot `tick=718 phase=Tending` + `DEVIATION: … fertility 0.56`. Exit 124 ×4. GUI-run dumps reproduce the headless pins byte-for-byte (TC-08 GUI dump `cmp`-identical to the headless F1 run — Deviations #8). Revision fixes visibly rendered: DreamModal centered bark panel (no HUD collision, both option buttons present), preview panel clear of the soil-band seam (strikethrough artifact gone in all frames). |
| TC-13 | AC7 | headless + shell | PASS | TC-13a.log + TC-13b.log + TC-13.preflight-grep.log — (a) no editor: pgrep recipe → empty PID list, exit 0; (b) editor spawned (`Godot -e --path src/Bloomfall.Game`, PID 22820): recipe prints the PID + `Godot editor running — close the editor or use a clean shell`, non-zero semantics; post-kill re-run clean. In-engine half: `Bloomfall QA preflight — script=… screenshot=… ticks=…` present in TC-06/TC-07a/TC-07b/TC-08 logs (4 lines). See Deviations #2 for the project.godot side-effect. |
| TC-14 | AC6 | headless (shell) | PASS | TC-14.test-output.log — Game.Tests **205/205** (baseline 202 + 3 revision pins: `RevisionLayoutPinTests.DreamModal_Ready_ExplicitCenteredLayout` + `.Hud_LeftColumn_ExplicitSizesAndOffsets` + `QaBootHookTests.QaScriptMissingFile_CaughtAndQuits`, filter-verified 3/3), Sim.Tests **309/309**, Tool.Tests **58/58**; `git diff --stat -- src/Bloomfall.Sim` **empty**. QA class counts: QaScriptParserTests 6, QaRunnerTests 8, QaCheckpointTests 3, QaBootHookTests 5+1, QaFixtureTests 4, RevisionLayoutPinTests 2. |
| TC-15 | AC2/Risk-2 | headless | PASS | TC-15a.log + TC-15b.log — (a) plain boot: `Bloomfall boot — run seeded, phase=Combat` + 5× `Bloomfall sim tick`; canaries `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script` all ×0; exit 124 (default-seed 1234 path unchanged — `_Ready` reorder regression guard, still intact after the BUG-01 catch broadening). (b) `--sprite-qa`: `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` + plant line present (hooks not retired); canaries ×0; exit 124 |
| TC-16 | AC8 | shell (doc review) | PASS | TC-16.skill-grep.log — SKILL.md contains: `pgrep -fl "Godot"` recipe (line 43) + remedy line (46); harness as **Default execution mode** (line 65, `--qa-script`/`--qa-screenshot`); per-§9-state fixture recipes (6 state-name hits); `screencapture -x` + log-grep fallbacks retained (lines 101/128); stale-assembly checklist (SyncData pins); headless-plumbing vs GUI-golden split (lines 99/120-121); exit 0/124 semantics (line 93) |

## Bugs found

- **BUG-01 (MINOR) — FIXED-VERIFIED.** Original: `--qa-script` file-not-found →
  infinite `_Process` NRE flood, no quit (prior evidence: `prior/BUG-01-nre-flood.log`,
  `prior/TC-01-ioflood.log` — 4.7 MB log, exit 143). Fixed in revision loop 1
  (R1-4): Boot.cs `_Ready` catch broadened to `catch (Exception e)` — read errors
  log `qa-script error: cannot read <path>: <msg>` + `Quit(1)` — plus an
  `if (_run is null) return;` guard at the top of `_Process` (Quit(1) in `_Ready`
  does not stop the frame in flight).
  **Re-verification (this run):** `--qa-script /nonexistent/script.txt` headless →
  a single clean line `qa-script error: cannot read /nonexistent/script.txt: Could
  not find a part of the path '/nonexistent/script.txt'.` + **exit 1**, **zero
  NREs**, 4-line log (evidence `BUG-01-reverify.log`). Source pin
  `QaBootHookTests.QaScriptMissingFile_CaughtAndQuits` green (TC-14).
  Status: **fixed-verified** — no further action needed.

No new bugs. All 16 cases PASS.

## Golden evidence

GUI-mode captures (real renderer, display available — Aqua session, console
user `admin`; no `screencapture` fallback needed), all **1152×648** RGB PNGs,
re-captured on the revised build for step 6c:

| §9 state | File | Capture pin | Revision-relevant check |
|---|---|---|---|
| wave-combat | `golden-wave-combat.png` (= TC-12-wave-combat.png) | tick=258 phase=Combat _animTime=0,150 | **revised F1**: bulb placed, cinderlings mid-lane (dump: 2 enemies + 1 projectile in flight) — combat juice in frame, not the tick-60 spawn clump |
| tending-hud | `golden-tending-hud.png` (= TC-12-tending-hud.png) | tick=309 phase=Tending | preview panel (Wave/Sap/vent lines) clear of the soil-band seam — strikethrough artifact gone |
| modal-open | `golden-modal-open.png` (= TC-12-modal-open.png) | tick=738 phase=Tending; same-run dump PendingDreamId='ash_snow' | **DreamModal fix rendered**: centered bark panel (~420×180), dream text legible, both option buttons present, no collision with the "Sap: 16" HUD line |
| high-fertility-rot | `golden-high-fertility-rot.png` (= TC-12-high-fertility-rot.png) | tick=718 phase=Tending; DEVIATION fertility 0.56 | fertility meter shows 0,56 (band 2, ×1,5); preview panel clear of the seam; modal open (dream pending) |

All under `PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/`. Aesthetic
grading → step 6c (`sdlc-visual-critic`). One note for 6c: in the modal-open
and rot goldens the two option-button labels run together
("Plant something that hats…" + "Feed the roots what falls." — option A's text
overflows its 188-px button into option B's zone); the buttons themselves are
legible and positioned, so TC-12's mechanical criteria hold — the label
overflow is a legibility/polish grade for 6c, not a 6b failure.

## Deviations

1. **Comment-free fixtures**: the plan's F1–F4 blocks show `#` header comments,
   but the parser counts comment lines toward line numbers (QaScript.cs:58/60),
   while the plan's pinned log-line expectations (TC-08 `line 2 advance ok`,
   TC-11 `line 8 ready rejected`, TC-10 `line 2 place ok`) match the suite's
   comment-free `QaFixtureTests` scripts verbatim. Fixtures were written
   comment-free to mirror the suite; the §9 state labels live in this report
   and the TC-12.log summary instead.
2. **project.godot editor side-effect (TC-13b/TC-14)**: spawning the editor for
   TC-13b (`Godot -e --path src/Bloomfall.Game`, killed after ~6 s) rewrote
   `project.godot` on exit, again dropping the desktop
   `renderer/rendering_method="forward_plus"` key. The file was clean at session
   start (verified via git status) and carries no story changes, so it was
   restored (`git checkout --`); TC-14 ran on the restored file → 205/205.
   Same side-effect as the prior run — a Godot editor artifact of the AC-7
   pre-flight scenario itself, not an implementation defect.
3. **`_animTime` culture comma**: capture logs print `_animTime=0,146` /
   `0,150` / `0,000` (engine culture `F3`), not `0.146`. The plan pins only
   presence (`_animTime=`); cosmetic culture-print, unpinned by the plan.
4. **GUI vs headless `_animTime` jitter**: GUI wave-combat captured
   `_animTime=0,150` vs headless `0,146` — combat-juice jitter explicitly out
   of scope per the plan ("pixel-exact GUI determinism … scoped out");
   dump-state bytes are deterministic (TC-05 + GUI-run dump byte-identical).
5. **Watchdog exit codes**: plan expects exit 124 for watchdog-killed runs;
   the sleep-kill watchdog maps kills to 124 (marker-before-kill); natural
   exits pass through (TC-01's parse-error runs and the BUG-01 re-verification
   exit 1 as pinned).
6. **TC-10's DEVIATION 0.28**: F3's single bulb produces 2 latched decay piles
   (0.2 + 2 × 0.04 = 0.28); the data-driven Risk-5 hatch fires for any dump
   with start < fertility < 0.6. The plan's TC-10 criteria don't prohibit it
   (only TC-08 requires silence, where fertility stays at start — confirmed
   silent). Consistent headless ↔ GUI (both 0.28), same as the prior run.
7. **F1 pin drift (revision-driven)**: the plan's verbatim F1
   (`seed 1234 / advance 60 / dump-state` → tick 60, 3 enemies, capture
   `tick=60`) is **stale** — revision loop 1 (6c defect 2) extended
   `Fixture_WaveCombat` in `tests/Bloomfall.Game.Tests/QaScriptTests.cs` to
   `seed 1234 / place bulb 12 7 / advance 100 / feed 12 7 / advance 158 /
   dump-state` → **tick 258, phase Combat, wave 1, 2 cinderlings mid-lane
   (tiles 12,6 / 12,5), 1 thorn organism, 1 projectile in flight**, with the
   feed attempt honestly rejected `InsufficientCompost` (compost 0 in wave-1
   Combat; the corpse-pile decay latch needs 2700 aged ticks). F1 was
   re-derived from the built fixture and used for TC-05/TC-06/TC-08/TC-12;
   the affected plan pins (tick 60 → 258; enemies 3 → 2; capture line) are
   superseded by the suite's probe-pinned values. TC-08's mechanical criteria
   were re-evaluated against the revised pins (tick == 258, enemies == 2 > 0,
   organisms == 1, projectiles ≥ 1, capture convention intact).
8. **GUI-run dumps overwrite the headless dump files**: TC-12's GUI legs ran
   the same fixture scripts, whose `dump-state` paths point at the headless
   evidence files — the GUI runs overwrote TC-08/09/10/11.state.json with
   their own dumps. Verified consistent: the GUI TC-08 dump is `cmp`
   byte-identical to the headless F1 run (TC-05.run1.state.json), and the
   TC-09/10/11 GUI dumps reproduce the headless pins exactly (tick 309/738/718,
   same phases/wave/pending). Evidence remains coherent.

---

# Loop 2 (revision: modal buttons) — targeted re-run

subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/test-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-report.md
subject-revision: ff62309 + ff346cf7 + f70110d0

Scope: step-5 revision loop 2 changed ONLY `DreamModal._Ready` (the two option
buttons stacked vertically full-panel-width — OptionA (16,96,388×36), OptionB
(16,138,388×36), 6 px row gutter; dream text/bark backing/centered 420×180
panel unchanged) + the `RevisionLayoutPinTests.DreamModal_Ready_ExplicitCenteredLayout`
pin extension. Targeted re-run per the 6c loop-1 re-grade payload defect
(option labels clip mid-word and fuse: "Plant something that hatsFeed the
roots what falls."). The loop-1 16/16 matrix stands; wave-combat/tending code
paths are untouched (DreamModal hidden in both states — `PendingDreamId=""`).

## Environment (loop 2)

| Item | Value |
|---|---|
| Branch / HEAD | `sdlc/BACKLOG-005-godot-qa-harness` @ `ff62309` (uncommitted working tree — step 7 owns the commit) |
| Stale-assembly checklist | SyncData run ("Synced data/ → res/data") → `dotnet build BLOOMFALL.sln` **0 warnings / 0 errors** → `dotnet build src/Bloomfall.Game` 0 errors. Editor-PID pre-flight: **clean** (empty PID list) before all runs. |
| Suites | Sim.Tests **309/309**, Game.Tests **205/205**, Tool.Tests **58/58**; `RevisionLayoutPinTests` filter-run **2/2**; `git diff --stat -- src/Bloomfall.Sim` **empty** |
| Godot | 4.8.stable.mono.official.6b1d9928d; display available (Aqua session, console owner admin) — GUI legs needed no screencapture fallback |
| Seeds | 1234 (pinned default) |

## Targeted results

| Check | Result | Evidence (PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/) |
|---|---|---|
| TC-10 dump pins (modal-open fixture) | PASS | TC-10-loop2.log + TC-10-loop2.state.json — schema 1, seed 1234, **tick 738**, Phase=2 (Tending), Wave=2, `PendingDreamId='ash_snow'`, fertility 0.28 → `DEVIATION: … fertility 0.28` fires (carried, consistent); lines 1–6 all ok, no `place rejected`; capture `tick=738 phase=Tending`; exit 124. Headless PNG valid 64×64 (Risk-1 fallback; the dummy-driver `Parameter "t" is null` engine error is the known caught fallback path, same as loop-1). |
| TC-11 dump pins (high-fertility-rot fixture) | PASS | TC-11-loop2.log + TC-11-loop2.state.json — schema 1, **tick 718**, Phase=2, Wave=2, `PendingDreamId='ash_snow'`, `Fertility=0.5599999999999999` (< 0.6, Risk-5 pinned outcome), 0 piles; line 8 `ready rejected: DreamPending — dream 'ash_snow' is pending…`, **`DEVIATION: rot state unreachable within budget — fertility 0.56`** (invariant `0.###` format); capture `tick=718 phase=Tending`; exit 124. |
| BUG-01 regression spot-check | PASS (still fixed) | BUG-01-loop2-recheck.log — `--qa-script /nonexistent/script.txt` → single clean line `qa-script error: cannot read /nonexistent/script.txt: Could not find a part of the path '/nonexistent/script.txt'.` + **exit 1**, zero NREs (4-line log). |
| TC-12 modal-open golden re-capture (GUI) | PASS | TC-12-modal-open.png (re-captured) — **1152×648** RGB, 120 KB real pixels; capture pin `tick=738 phase=Tending`; same-run dump `PendingDreamId='ash_snow'` (GUI dump `cmp` byte-identical to the loop-2 headless dump); exit 124. Pixel forensics (PIL): dream text one legible line (x-extent 383–630, width 247 < 388 inner); **Option A band y 342–357, text x-extent 442–709 — fully inside its own 388 px button (x 382–770), centered, no mid-word clip**; **Option B band y 384–395, text x-extent 480–671**; the two rows separated by a dark bark gutter (y=369 brightness 83–95 vs button rows) — **no fusion** (loop-1's fused band spanned x 388–774 with 150 px of Option-A text past its old 188 px edge; loop-2's rows are distinct); panel x 366–786 vs HUD zone x<300 — **no HUD collision**. |
| TC-12 high-fertility-rot golden re-capture (GUI) | PASS | TC-12-high-fertility-rot.png (re-captured) — **1152×648** RGB, 128 KB; capture pin `tick=718 phase=Tending` + `DEVIATION: … fertility 0.56`; identical three-band button layout (Option A 442–709 / Option B 480–671, gutter y=369 brightness 83–92); exit 124. |
| wave-combat + tending-hud goldens | CARRIED (loop-1 versions kept) | Loop-2 changed only `DreamModal._Ready` (view-side); in both states the modal is hidden (`PendingDreamId=""`). Re-verified anyway since it was cheap: TC-08-loop2.log/.state.json — dump **byte-identical** to loop-1 (tick 258, Phase=1 Combat, Wave=1, 2 enemies mid-lane, 1 organism, `run_state.Projectiles` len 1, line 4 `feed rejected: InsufficientCompost`, capture `tick=258 phase=Combat`); TC-09-loop2.log/.state.json — **byte-identical** (tick 309, Phase=2 Tending, Wave=1, Pending ""). golden-wave-combat.png / golden-tending-hud.png unchanged. |

## Golden evidence (refreshed)

| §9 state | File | Status |
|---|---|---|
| modal-open | `golden-modal-open.png` (= TC-12-modal-open.png) | **RE-CAPTURED loop 2** — stacked-button layout rendered; two distinct, fully legible option rows |
| high-fertility-rot | `golden-high-fertility-rot.png` (= TC-12-high-fertility-rot.png) | **RE-CAPTURED loop 2** — same stacked-button layout; fertility meter 0,56 band 2 |
| wave-combat | `golden-wave-combat.png` | Carried from loop 1 (code path unchanged; dump pins re-verified byte-identical) |
| tending-hud | `golden-tending-hud.png` | Carried from loop 1 (code path unchanged; dump pins re-verified byte-identical) |

Loop-1 versions of the two modal goldens + their logs/scripts/dumps archived to
`evidence/prior-loop1/` (12 files). The loop-1 `evidence/prior/` archive (65
files) is untouched. Note for step 6c: the button-box fill (31,28,23) is still
near-identical to the bark backing — the 6c "barely separable button boxes"
polish note carries, but the payload defect (mid-word clip + label fusion, zero
gutter) is resolved: two distinct rows with a visible 6 px bark gutter.

## Loop-2 verdict: PASS — all targeted checks hold; overall story verdict remains PASS (16/16 loop-1 matrix + loop-2 targeted re-checks). No new bugs.