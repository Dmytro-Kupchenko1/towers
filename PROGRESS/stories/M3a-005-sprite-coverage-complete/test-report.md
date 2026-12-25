---
story-key: M3a-005-sprite-coverage-complete
step: 6
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/test-plan.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-report.md
subject-revision: c0e08ca + 8d501b41 + 0e5bbaac
produced-at: 2026-12-25 11:42
---

# Manual QA Report: M3a-005-sprite-coverage-complete

## Verdict: PASS

## Environment

- Branch: `sdlc/M3a-005-sprite-coverage-complete` @ `c0e08ca`, all step-5 churn
  UNCOMMITTED in the working tree (verified as-is; step 7 owns the commit). 71 dirty/
  untracked entries incl. 22 new sprite PNGs + 27 `.import` + 7 `.uid`.
- Godot: `/Applications/Godot_mono.app/Contents/MacOS/Godot` — 4.8.stable.mono
  (official 6b1d9928d). GUI run rendered via Metal (Apple M1 Max, Forward+).
- Stale-assembly checklist honored before every Godot run:
  `dotnet run --project tools/SyncData` (confirmed: "Synced data/ → …res/data") →
  `dotnet build BLOOMFALL.sln` (0 errors, 0 warnings) → `dotnet build src/Bloomfall.Game`
  (Debug, 0 errors) → fresh direct-binary launches (no editor in-memory state).
- Seeds: N/A — Sim untouched by this story; the `--sprite-qa` hook is fully
  deterministic (direct `State.Enemies` seeding, fixed vents (12,0)/(23,8), fixed tile
  (11,8), no RNG). Determinism gate for the story is `cut.py` byte-identity (TC-08).
- Harness: BACKLOG-005 (`--qa-script`/`--qa-screenshot`/state dump) NOT landed — all
  cases used current tooling explicitly (xunit filters, headless-boot log greps,
  direct-binary GUI launch + window-surface `screencapture`, throwaway PIL probes).
- Execution order followed: TC-01→02→03→04→05→08→09→07→10→06 (GUI last).

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 | headless | PASS | evidence/TC-01.log |
| TC-02 | AC 2 | headless | PASS | evidence/TC-02.log |
| TC-03 | AC 4 | headless | PASS | evidence/TC-03.log |
| TC-04 | AC 3 | headless | PASS | evidence/TC-04.log |
| TC-05 | AC 3 (boundary) | headless | PASS | evidence/TC-05.log + TC-05.summary.txt |
| TC-06 | AC 5 (GUI) | gui | PASS | evidence/TC-06.log + TC-06.early.png + TC-06.frame1.png + TC-06.window.png + crops |
| TC-07 | AC 5 (headless) + AC 6 | headless | PASS | evidence/TC-07.log |
| TC-08 | AC 6 (determinism) | headless | PASS | evidence/TC-08.sha1.txt + TC-08.sha1-run2.txt |
| TC-09 | AC 6 (suites ×2) | headless | PASS | evidence/TC-09.log |
| TC-10 | AC 2 (readability) | headless | PASS | evidence/TC-10.montage.png |

### Case details

- **TC-01 (AC 1):** `enemies/` = exactly 7 `.png` + 7 `.png.import`; the 5 new ids
  (ash_moth, burrower, corruptor, spore_thief, soloist) present; `git diff --exit-code`
  on cinderling/husk = 0 (byte-stable); `--filter EnemySprites` 2/2 pass (7-id set +
  siege_bellow absence; IHDR 96×96 on all 7).
- **TC-02 (AC 2):** `frames/` = 20 `.png` + 20 `.png.import`; all 5 frames × s0–s3
  listed; `--filter FrameSprites` 2/2 pass (data-driven walk + 20-count pin).
- **TC-03 (AC 4):** `--filter DataDrivenWalk` 1/1 pass; grep shows the pinned
  `{ "siege_bellow" }` exception with the D4 comment (never spawns in any of the 12
  waves, post-MVP per ARCH §8 M3b, no concept art in assets/).
- **TC-04 (AC 3):** `--filter SpriteWiring` 4/4 (exact names confirmed:
  `SpriteTextures_FrameFallbackToS0_WithWarn`, `OrganismViewNode_RepicksSpriteOnGrowthStageChange`,
  `SyncViews_AssignsGrowthStageEverySync`, `OrganismViewNode_PlaceholderQuadPreserved`);
  `--filter ViewSync` 11/11 incl. exact-name `OrganismView_GrowthStageUpdatesOnFeed`
  1/1 (plant bulb → 2× FeedOrganism → `GrowthStage == 2` — the mechanical state proof
  behind AC 5's s0→s2 change).
- **TC-05 (AC 3 boundary):** `bulb_s2.png`(+`.import`) moved aside (`.bak`); flagged
  headless boot (`-- --sprite-qa`) exit 143 (expected timeout-kill); log line verbatim
  `WARNING: sprite fallback: bulb s2 missing → s0` — the D5 fallback fires at runtime;
  canaries 0; sim ticks present. Restored via mv-back (files are untracked-new);
  frames dir = 20 png + 20 import again.
- **TC-06 (AC 5, GUI centerpiece):** stale-assembly checklist done; GUI booted fresh
  with `-- --sprite-qa`. Mechanical gates: pinned lines verbatim
  `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` AND
  `Bloomfall sprite QA — plant (11,8) ok=True`; 0 `SCRIPT ERROR` / `Invalid set index` /
  `null instance` / `Cannot instantiate C#`; valid PNG 1288×848 (window-surface capture).
  Reviewer checklist (perceptual residual, documented):
  - (a) 8 sprite renders visible in the early frame (t≈2.5 s, Phase Combat): the 7
    seeded enemies across the two lanes + the planted bulb. Distinct silhouettes
    resolved: ash_moth (symmetric wings + antennae, ember-dusted), burrower (spiked
    quadruped with claws, ×3 in the north stack), husk (hunched armored beast),
    serpent-jawed spore_thief/corruptor, cinderling (glowing-eye bulb). Soloist and
    corruptor sit in the vent stack and are not individually resolvable at the
    644×424 window scale (M3a-004 TC-13's window was smaller and passed review); the
    sprites render — the limit is evidence resolution, not game behavior.
  - (b) The planted bulb at root-ring (11,8) renders as real art: round bulb with two
    glowing eyes + roots at s2 scale — clearly more developed than `bulb_s0.png` (small
    closed bud) and consistent with `bulb_s2.png` (see TC-10 montage, bulb column).
  - (c) No magenta/missing-texture placeholder anywhere: pixel scan of both frames
    found zero blue/magenta pixels; the placeholder quads are orange/green per
    ViewSyncNode colors, none observed.
- **TC-07 (AC 5 headless + AC 6 boot gate):** plain boot exit 143 (expected
  timeout-kill), flagged boot exit 143; canaries 0 in BOTH; `Bloomfall sim tick`
  present (ticks 60–300+); flagged boot pinned lines verbatim (both).
- **TC-08 (AC 6 determinism):** `cut.py` run twice → 54 lines each (27 cut + 27 sha256),
  `diff` clean (byte-identical); `git diff --exit-code` on the 5 committed PNGs
  (bulb_s0/stalk_s0/maw_s0/cinderling/husk) = 0 — byte-stable across re-cuts.
- **TC-09 (AC 6 suites):** Sim 308/308; Game 120/120 on BOTH runs (flake guard —
  RunModifiers statics history); Tool 57/57. Baselines match the environment contract.
- **TC-10 (AC 2 readability):** throwaway PIL probe (sanctioned pattern) composed the
  full 5-frame × s0–s3 grid (20 cells @ 96 px → 480×384; all 20 sources asserted 96×96
  in-script); exit 0; `sips` confirms 480×384. Reviewer eyeball: bulb s0→s3 visibly
  distinct (glowing-eye bud → mature bulb → ancient gnarled bulb); growth ladder reads
  clean at tile scale; GDD §12 warm saturated green-gold palette; maw_s3/bloom_s3 root
  interlace present as accepted (M7).

## Bugs found

None.

## Deviations

1. **TC-06 capture method (planned `screencapture -x` full-screen → window-surface
   `-l<id>`):** the session screen was locked. First full-screen capture was black
   (display asleep — `displaysleep 2`; `caffeinate -i` prevents idle sleep but not an
   already-slept/locked display); second showed the macOS login screen. Fix: launched
   the GUI, enumerated windows via `CGWindowListCopyWindowInfo` (JXA,
   `ObjC.castRefToObject` for the CFArray elements), found `Godot | Bloomfall (DEBUG)`,
   and captured the window's backing surface with `screencapture -l<id> -x` — which
   works while locked and yields a cleaner 1288×848 window-only frame than the
   full-screen precedent. This is an improvement over the plan's method, recorded here.
2. **Movie-maker fallback tried and dropped:** `--write-movie` headless run crashed on
   the dummy renderer (`ERROR: Parameter "t" is null` at `texture_2d_get`, signal 11 at
   shutdown) — engine-level dummy-renderer issue, not a story defect; window-surface
   capture made it unnecessary.
3. **TC-10 ran before TC-06** (plan explicitly allows "TC-10 anytime after TC-02").
4. **TC-06 perceptual residual** documented under the case: 5 of 7 enemy types
   individually resolved at window scale; soloist/corruptor present in the vent stack
   but not individually distinguishable. Mechanical gates (the pinned criteria) all
   pass; the residual is evidence-resolution limitation, consistent with the M3a-004
   TC-13 precedent.
5. Two GUI runs were needed for TC-06 (first run's late capture at t≈21 s showed the
   converged root-ring pile; second run captured early t≈2.5 s + late t≈10.5 s). Both
   runs' log gates were green; the early frame is the reviewer evidence.

## Notes for step 7 (not QA gates)

- Commit the 7 untracked `.uid` files alongside the sprites/imports (impl-report open
  issue).
- M6-001: record the soloist N2-vs-sheet (D8) knowledge entry.
- M7: maw_s3/bloom_s3 root interlace cleanup.