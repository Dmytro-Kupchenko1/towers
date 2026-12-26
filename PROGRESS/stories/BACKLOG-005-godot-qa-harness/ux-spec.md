---
story-key: BACKLOG-005-godot-qa-harness
step: 1b
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/story.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/story-plan.md
subject-revision: ff62309 + b6bd3f5f + 3891ebb6
produced-at: 2026-12-26 15:01
---

# UX Spec: BACKLOG-005-godot-qa-harness

This story ships tooling, not player-facing UI. Its UX surface is threefold:
(1) the **script grammar** is the input surface QA authors touch — its ergonomics
are the readability budget here; (2) the **four §9 screenshot states** must be
reachable deterministically and must actually *show* their signature elements at
1152×648 under the pinned camera; (3) **evidence determinism** — step 6c critics
grade what the harness captures, so the capture contract (when, what phase, what
must be on screen) must be pinned, not improvised (VIS-001's `tc06_dump.tscn`
improvisation is the anti-pattern).

## Readability budget

No new world elements are added; the harness must not change palette, z-layers,
or camera (bible §1–§3 pins stand). What must survive the 39×25 px diamond
(bible §1: px/unit 0.61951 at the golden fit, ortho Size 1045.985 @ 1152×648)
is the **on-screen checklist per §9 state** — the harness's job is to make each
state actually display these, and step 6c grades them:

| §9 state | Must be on screen at capture | Assertable proxy |
|---|---|---|
| **wave-combat** | ≥1 enemy sprite on a lane (96 px cell on a 39×25 px diamond — sprite silhouette must beat the lane-vs-base contrast floor, Δ ≥ 8/255 any channel, `GridContrastTests`); HUD belt + fertility meter visible; combat juice present (projectile tracer / hit flash, bible §5) | dump-state: `tick` inside wave-1 combat, phase == Combat |
| **tending-hud** | World idle motion **frozen** (`_animTime` stops outside Combat, bible §5); HUD fully visible; zero combat sprites | dump-state: phase == Tending; log line pins phase at capture |
| **high-fertility-rot** | ≥1 tile showing band-3+ soil tint (#3e6b1f band 3 / #1e7a3c band 4, α = 0.5, bible §3) and a rot decal (z +3 `RotLift`, bible §2) | dump-state: tile fertility ≥ `rot_bloom_threshold` 0.6 (`data/fertility.json`) |
| **modal-open** | `DreamModal` visible (shown while `PendingDreamId != ""`, `Scenes/DreamModal.cs`); bark-panel kit, option buttons legible at 1152×648 (bible §6: no zero-size nested Controls) | dump-state: `PendingDreamId != ""` (schema v1 embeds it, `RunCheckpoint.cs` M3-005 D3) |

Contrast/separation pins the fixtures must honor: lane #574229 vs base #21291F
(bible §3 table) is the existing floor; the fertility tints are re-tint-on-band-change
cached (bible §3) — a band-3/4 tile must be told apart from base soil by hue, not
just brightness (α = 0.5 unshaded quad).

**Reachability mechanics for the two hard states** (cite the sim, don't guess):

- *tending-hud*: wave-1 clear parks Tending (`ScriptedStep` precedent, Boot.cs:
  4000-tick budget; `GameCommandReady` restarts waves). Fixture: `seed` →
  `advance` until phase == Tending, generous budget, assert phase in the log.
- *modal-open*: dreams fire on waves **2/6/10** (`data/waves/heartwood.json`
  `"dream": true`; GDD Dreams table). Fixture: advance through wave-2 clear →
  PendingDreamId set → DreamModal shows during the Tending park. Do **not**
  `choose-dream` in the modal-open fixture (the modal must be open at capture).
- *high-fertility-rot*: starting fertility 0.2 (`data/fertility.json`); rot
  blooms at ≥ 0.6. Fertility rises via corpse-pile decay (+0.04 `decay_fertility_gain`
  per decay, 45 s decay / 90 s rot thresholds = 2700 / 5400 ticks at 60 Hz) and
  Maw eating. Fixture: kill enemies (combat does this), let piles decay across
  waves 1–3 with generous `advance` budgets (≥ 8000 ticks), assert band ≥ 3 in
  the dump. If a fixture proves the state unreachable headless within budget,
  record it as a **deviation in the QA log, not a silent pass** (plan Risk 5).

## Input affordances — the `--qa-script` grammar

The script file is the QA author's UI. Ergonomics pins:

- **Grammar** (one action per line; `#` comments and blank lines skipped):
  - `seed <int>` — must be the **first** action if present (plan AC 2); default
    seed 1234 otherwise (Boot.cs:82-83 pin).
  - `advance <ticks>` — fixed-delta `Sim.Advance(TickClock.Dt)`, exactly like
    `ScriptedStep` (no frame/wall-clock dependence).
  - `place <frame-id> <x> <y>` — frame id validated against `frames.json`
    **array order** (never `FrameCatalog.All`, M3a-001 knowledge); organ list
    defaults to `["thorn"]` (plan AC 1 / Risk 4).
  - `feed <x> <y>` — via the InputMapper seam → `GameCommandFeedOrganism`,
    amount = `FeedAmountPerStage` = 10 (`data/fertility.json`
    `compost_per_growth_stage`; InputMapper.cs:26-27). Needed to grow organisms
    for the rot/fertility fixtures.
  - `ready` — `GameCommandReady`, starts the next wave from Tending (mirrors
    `ScriptedStep`'s Tending→Ready behavior, Boot.cs:544-549). Required to walk
    past wave 1 toward the dream wave.
  - `dump-state <path>` — `RunCheckpoint.CaptureJson(run)` (plan AC 4).
  - (Optional, not required by ACs: `choose-dream <dream-id> <option-id>` via
    `GameCommandChooseDream` — pin only if step 3 finds a fixture needs it.)
- **Error messages**: unknown/malformed line → `qa-script error: line N: <bad
  line>` plus the allowed-action list; exit non-zero. Every error names the line
  number — QA authors debug scripts by line, and the test pins this (AC 6).
- **Per-action log line**: `qa-script: line N <action> ok` (or rejection detail
  for failed sim commands, mirroring Boot.cs:595's hint pattern) — the audit
  trail that lets step 6b correlate a PNG with the script that produced it.
- **Screenshot is a flag, not an action** (`--qa-screenshot <path>`): capture
  after the script's final action; with no script, after `--qa-ticks <n>`; no
  flags → first processed frame (plan AC 3 / Risk 6 — no fourth mode).

## Motion & freeze envelope

- **Tending freeze is a capture-relevant pin**: `_animTime` advances only while
  `RunPhase == Combat` (Boot.cs:491; bible §5). A *tending-hud* screenshot taken
  mid-script therefore shows a frozen world by construction — the harness needs
  no extra freeze logic, but the capture log line **must record `phase`** so the
  6c critic knows which freeze rule applies.
- **wave-combat capture jitter is accepted, bounded**: in GUI mode `_animTime`
  advances with real delta, so two runs of the same script capture slightly
  different juice phases. Pin: capture happens after the final scripted action +
  one processed frame; the log line records `tick`, `phase`, and `_animTime`.
  Determinism for 6c grading is on the **dump-state bytes** (AC 5), not on
  pixel-exact juice frames — the critic grades against the bible §5 envelopes
  (stage pop 0.25 s overshoot→settle; death morph shrink/fade), not frame-exact
  equality.
- **Headless vs GUI pixels** (plan Risk 1): headless `--qa-screenshot` proves
  plumbing (valid PNG file, exit code); golden 1152×648 pixels are GUI-mode.
  The skill update (AC 8) must state this split explicitly.
- No new tweens are introduced by this story; existing motion pins stand.

## Art-direction pins

- No art changes. The harness must not alter palette (§3 ground albedos,
  fertility tints), z-layer order (§2), Heartwood Eternal-amber environment
  (Boot.cs VIS-003 pins), or the ortho camera (§1: pitch 50°/yaw 10°, Size
  1045.985 @ 1152×648). A QA capture that shows cool-gray fog wash or default
  Godot chrome is a **regression the harness exposes**, not something to fix in
  the harness (bible §9 aesthetic grading stays with 6c).
- Screenshot destination convention: `PROGRESS/shared/<story-key>/evidence/TC-NN.*`
  (story.md Context; plan AC 8 golden PNGs at 1152×648).
- Asset sources: none new. `res/sprites/{enemies,frames}/*.png` 96×96 cells
  (bible §7) are what the wave-combat capture must show.

## 3C & cognitive load

- **Controls**: the QA author's controls are the script grammar + CLI flags.
  The feedback loop is script line → per-action log line → dump-state JSON /
  PNG evidence. Load flag: the grammar must stay ≤ 6 verbs (seed/advance/place/
  feed/ready/dump-state) — any verb beyond that is a fixture-only convenience,
  not a core action.
- **Camera**: fixed golden fit; the harness adds no camera movement, pan, or
  zoom (viewport-native capture only). What the camera doesn't show: nothing
  off-grid — the ortho full-grid fit means the whole map is in frame at
  1152×648, so §9 state elements are never off-screen by camera framing.
- **Failure legibility**: a rejected sim command (e.g. `place` on an occupied
  tile, `feed` with no organism — `InputMapper`'s Feed `NoOrganism` gate) must
  print the rejection detail on its log line, not fail silently; diegetic
  rejection cues (Sap flash + shake, bible §6) are out of scope for the harness
  but the *headless log* is the QA author's rejection cue.
- **Pre-flight legibility** (AC 7): the editor-PID check must print the offending
  PID(s) and a one-line remedy ("close the editor or use a clean shell") — the
  VIS-001 pain point was fighting an opaque editor rewrite, not the PID itself.

## Testable hooks

**Pure-core / headless pins (step 3 TDD cycles, `tests/Bloomfall.Game.Tests`):**

1. Grammar: `#` comments + blank lines skipped; each of the 6 verbs parses with
   exact arg arity; `seed` non-first → error with line number; unknown verb →
   error with line number + bad line + allowed list; non-zero exit contract.
2. `advance` tick exactness against a real `Run(seed)` (fixed-delta, AC 6).
3. `feed` amount == 10 (`fertility.json` pin, not hardcoded literal drift).
4. `dump-state` JSON: parses, `schema_version: 1`, round-trips via
   `RunCheckpoint.Restore`; `PendingDreamId`/phase present for the modal/tending
   fixtures.
5. Byte-identical determinism over two runs (AC 5).
6. Fixture scripts per §9 state assert phase/band/dream in the log:
   wave-combat (phase == Combat), tending-hud (phase == Tending ≤ 4000 ticks),
   modal-open (PendingDreamId != "" by wave-2 clear), high-fertility-rot
   (fertility ≥ 0.6 — deviation-logged if unreachable, plan Risk 5).
7. Source-text pins (SpriteQaHookTests pattern): `--qa-script`/`--qa-screenshot`
   detected via `OS.GetCmdlineUserArgs()`; `RunCheckpoint.CaptureJson` used for
   dumps; `Bloomfall QA preflight` log line present; `_Ready` reorder keeps
   default seed 1234 and existing data-root resolution (plan Risk 2 regression).

**Step 6c visual grades (GUI-mode golden PNGs, 1152×648):**

- Per-state on-screen checklist (Readability budget table): enemy legibility on
  lane at the 39×25 px diamond; HUD belt + fertility meter visible in
  tending-hud; band-3/4 tint + rot decal hue-distinct from base soil in
  high-fertility-rot; DreamModal bark-panel legibility in modal-open.
- Frozen-world check for tending-hud (no breathing/pop motion — static capture
  against a phase log line).
- Warm-amber Heartwood environment present (no cool-gray fog regression).
- Headless PNG = plumbing proof only (valid file, exit code); pixels graded GUI.