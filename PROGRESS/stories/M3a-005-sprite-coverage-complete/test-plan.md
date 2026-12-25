---
story-key: M3a-005-sprite-coverage-complete
step: 6
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/story-plan.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-plan.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-report.md
subject-revision: c0e08ca + ed7dc537 + 9eeadd9d + 0e5bbaac
produced-at: 2026-12-25 11:20
---

# Manual Test Plan: M3a-005-sprite-coverage-complete

## Environment contract

- **Branch / tree state:** `sdlc/M3a-005-sprite-coverage-complete` @ `c0e08ca` with ALL
  step-5 churn **uncommitted** in the working tree (correct — step 7 owns the commit).
  QA verifies the working tree as-is (M3a-004 precedent). Do not commit, stash, or
  revert anything; `cut.py` re-runs (TC-08) and the throwaway PNG move (TC-05) are safe
  because the tree is uncommitted — restore exactly what each case moves.
- **Stale-assembly checklist (every GUI run; AGENTS.md AC 3):**
  1. `dotnet run --project tools/SyncData` (MUST run before any Godot GUI/headless run —
     impl-report open issue; step 5 didn't touch `data/` but 6b runs the GUI).
  2. `dotnet build BLOOMFALL.sln` (expect 0 errors, 0 warnings).
  3. Fresh run — direct binary launch loads the fresh Debug assembly (M3a-004 TC-13
     precedent). Never reuse a stale editor session.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
  - Headless boot: `cd src/Bloomfall.Game && <binary> --headless .` — background + kill
    after ~8 s; **exit 143 (SIGTERM) is the expected timeout-kill** (macOS has no
    `timeout` binary). Grep canaries: `SCRIPT ERROR`, `Invalid set index`, `null instance`,
    `Cannot instantiate C#` — all must be 0; `Bloomfall sim tick` must be present.
  - GUI boot: same without `--headless`; QA hook arg goes after `--`:
    `<binary> . -- --sprite-qa` (from `src/Bloomfall.Game`).
- **Harness availability:** BACKLOG-005 (`--qa-script` / `--qa-screenshot` / state dump)
  is **NOT landed** — every case below uses current tooling explicitly: `dotnet test`
  filters, headless-boot log greps, direct binary GUI launch + `screencapture`,
  throwaway `python3`/PIL probes (sanctioned M3-004/M3a-004 probe pattern). No RunState
  dump seam exists; QA-hook state is proven by pinned log lines + the ViewSync core
  contract test (TC-04) + the screenshot (TC-06).
- **Seeds:** N/A — Sim is untouched by this story and the `--sprite-qa` hook seeds are
  fully deterministic (direct `State.Enemies` seeding, fixed vents/tiles, no RNG).
  The determinism gate for this story is `cut.py` byte-identity (TC-08), not seeds.
- **GUI display traps (knowledge):** use `caffeinate -i` while the GUI runs (display
  sleeps mid-session — M3-005); capture 1–3 frames only and keep evidence minimal
  (M3-005 committed 617 MB of captures in TC-10 and had to trim). Screenshots via
  `screencapture` (M1-004; M3a-004 TC-13 used full-screen capture → window crop).
- **Evidence convention:** `PROGRESS/shared/M3a-005-sprite-coverage-complete/evidence/`
  with `TC-NN.log` / `TC-NN.<suffix>` files (M3a-004 pattern).
- **Reference art for reviewer checks:** step-5 montage verdict (impl-report §Montage):
  growth ladder reads glowing-eye bulb → leafy stalk → toothed maw → lotus bloom →
  spiked ember-node spire; Ashen roster desaturated gray-ash + ember-orange accents;
  organisms warm/saturated green-gold (GDD §12).

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | fresh build | 1. `ls src/Bloomfall.Game/res/sprites/enemies/`; 2. `git diff --exit-code -- .../enemies/cinderling.png .../enemies/husk.png`; 3. `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~EnemySprites"` | exactly 7 `.png` + 7 `.png.import` (5 new ids ash_moth/burrower/corruptor/spore_thief/soloist present); git diff exit 0 (cinderling/husk byte-stable); filter 2/2 pass (`EnemySprites_AllWaveReachable_ExistOnDisk` covers the 7-id set + siege_bellow absence, `EnemySprites_ArePadded96x96` covers IHDR 96×96 on all 7) | TC-01.log |
| TC-02 | AC 2 | headless | fresh build | 1. `ls src/Bloomfall.Game/res/sprites/frames/ \| grep -c '\.png$'` and same for `.png.import`; 2. `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~FrameSprites"` | frame PNG count = 20, `.import` count = 20; filter 2/2 pass (`FrameSprites_AllFramesAllStages_ExistOnDisk` walks all 5 frames × s0–s3, `FrameSprites_PinTwentyFramePngs` pins the count) | TC-02.log |
| TC-03 | AC 4 | headless | fresh build | 1. `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~DataDrivenWalk"`; 2. `grep -n "siege_bellow" tests/Bloomfall.Game.Tests/SpriteCoverageTests.cs` | filter 1/1 pass (canonical `data/enemies.json` 8 ids minus pinned exception + `data/frames.json` 5 × s0–s3 all resolve via SpriteRegistry to existing files); grep shows the `{ "siege_bellow" }` exception list with the D4 comment (never spawns in any of the 12 waves, post-MVP per ARCH §8 M3b) | TC-03.log |
| TC-04 | AC 3 | headless | fresh build | 1. `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~SpriteWiring"`; 2. `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~ViewSync"` | SpriteWiring 4/4 (`SpriteTextures_FrameFallbackToS0_WithWarn` pins stage>0 guard + `PathForFrame(id, 0)` retry + `GD.PrintWarn` + cache-under-requested-key rule; `OrganismViewNode_RepicksSpriteOnGrowthStageChange`; `SyncViews_AssignsGrowthStageEverySync`; `OrganismViewNode_PlaceholderQuadPreserved`); ViewSync 11/11 incl. `OrganismView_GrowthStageUpdatesOnFeed` (plant bulb → 2× FeedOrganism → `view.GrowthStage == 2` — the mechanical state proof behind AC 5's growth-stage change) | TC-04.log |
| TC-05 | AC 3 (negative/boundary) | headless | fresh build; TC-01/TC-02 done | 1. `mv src/Bloomfall.Game/res/sprites/frames/bulb_s2.png{,.bak}` and `mv .../bulb_s2.png.import{,.bak}`; 2. headless boot WITH flag: `cd src/Bloomfall.Game && <binary> --headless . -- --sprite-qa` (bg + kill ~8 s); 3. grep the log; 4. `mv` both `.bak` back; 5. re-verify `ls .../frames/ \| grep -c '\.png$'` = 20 | log contains verbatim `sprite fallback: bulb s2 missing → s0` (the D5 fallback firing at runtime — the QA hook feeds the bulb to s2, so the s2 miss is forced); canaries still 0; after restore: 20 PNGs on disk again. If the warn does not fire (stale `.godot/imported` cache), delete the matching `bulb_s2` entries under `src/Bloomfall.Game/.godot/imported/` (gitignored, throwaway) and re-run once | TC-05.log |
| TC-06 | AC 5 (GUI centerpiece) | gui | full stale-assembly checklist (SyncData → build → fresh); `caffeinate -i` running | 1. GUI boot: `cd src/Bloomfall.Game && <binary> . -- --sprite-qa > evidence/TC-06.log 2>&1 &`; 2. wait ~5 s (sprites render; enemies march from vents at 0.5 t/s, LeakDamage 0 so no defeat in the window); 3. `screencapture -x evidence/TC-06.window.png` (1–3 frames max); 4. kill the binary; 5. `grep` the log; 6. verify the PNG decodes (`sips -g pixelWidth evidence/TC-06.window.png`) | log gates: pinned line verbatim `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` AND `Bloomfall sprite QA — plant (11,8) ok=True`; 0 `SCRIPT ERROR`; `evidence/TC-06.window.png` exists and is a valid PNG. Reviewer checklist (the "see X" residue of AC 5 — compare against step-5 montage + `res/sprites/frames/bulb_s2.png`): (a) 7 distinct enemy sprites visible — cinderling, husk, ash_moth (winged), burrower (fangs), corruptor (hooded), spore_thief (spore accent), soloist (tall scythe warrior, D8 sheet-governs); (b) the planted bulb at root-ring (11,8) renders as real art visibly more developed than `bulb_s0.png` and matching `bulb_s2.png` (s0→s2 change visible); (c) no magenta/missing-texture placeholder quad anywhere. Best-effort: no display → record the reason; the headless equivalent is TC-07 | TC-06.log + TC-06.window.png |
| TC-07 | AC 5 (headless half) + AC 6 (boot gate) | headless | SyncData + build done | 1. Plain boot: `cd src/Bloomfall.Game && <binary> --headless .` (bg + kill ~8 s, exit 143 expected); 2. Flagged boot: same + `-- --sprite-qa`; 3. grep both logs | both boots: exit 143 (expected timeout-kill); 0 `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C#`; `Bloomfall sim tick` present (ticks 60–300). Flagged boot additionally: pinned line `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` verbatim + `Bloomfall sprite QA — plant (11,8) ok=True` | TC-07.log (two runs concatenated with separators) |
| TC-08 | AC 6 (determinism) | headless | fresh build; tree uncommitted (safe to re-run) | 1. `python3 tools/sprite_cut/cut.py > evidence/TC-08.sha1.txt`; 2. run again → `evidence/TC-08.sha1-run2.txt`; 3. `diff` the two; 4. `git diff --exit-code -- src/Bloomfall.Game/res/sprites/frames/bulb_s0.png src/Bloomfall.Game/res/sprites/frames/stalk_s0.png src/Bloomfall.Game/res/sprites/frames/maw_s0.png src/Bloomfall.Game/res/sprites/enemies/cinderling.png src/Bloomfall.Game/res/sprites/enemies/husk.png` | both runs print 54 lines (27 cut + 27 sha256) and `diff` is clean (byte-identical); git diff exit 0 — the 5 committed PNGs remain byte-stable across re-cuts | TC-08.sha1.txt + TC-08.sha1-run2.txt |
| TC-09 | AC 6 (suites ×N flake guard) | headless | fresh build | 1. `dotnet test tests/Bloomfall.Sim.Tests`; 2. `dotnet test tests/Bloomfall.Game.Tests` (run TWICE — flake guard; M3a-004 knowledge: RunModifiers statics race history); 3. `dotnet test tests/Bloomfall.Tool.Tests` | Sim 308/308 pass; Game 120/120 pass on BOTH runs (baseline 107 + 13 new: SpriteCoverage 5, SpriteWiring 4, SpriteQaHook 3, ViewSync +1); Tool 57/57 pass. Raw counts recorded (no probes committed by this story, so raw = probe-excluded) | TC-09.log |
| TC-10 | AC 2 (readability gate) | headless | fresh build | 1. Throwaway PIL montage (sanctioned probe pattern): `python3 -c` script composes the bulb growth ladder `res/sprites/frames/bulb_s0..s3.png` (and optionally the full 5-frame × s0–s3 grid) into one PNG at 96 px cell size → `evidence/TC-10.montage.png`; 2. verify exit 0 + file exists + `sips -g pixelWidth/Height` | script exits 0; montage file exists with the pinned cell count (4 cells bulb ladder, or 20 cells full grid). Reviewer checklist (perceptual residue of story Risk 1, cross-referenced to the step-5 montage verdict which already passed): bulb s0→s3 stages visibly distinct and readable at 64 px tile scale; GDD §12 palette (warm saturated organisms); known accepted bleed: maw_s3/bloom_s3 root interlace (M7) | TC-10.montage.png |

### Execution order

TC-01 → TC-02 → TC-03 → TC-04 → TC-05 (restore immediately) → TC-08 → TC-09 →
TC-07 → SyncData + build → TC-06 (GUI last, needs the full checklist). TC-10 anytime
after TC-02. All headless cases are re-runnable (deterministic); the GUI case is
best-effort per environment contract.

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC 1 enemy sprite coverage (5 new, 96×96, cinderling/husk unchanged) | TC-01, TC-08 (byte-stability), TC-09 (suite) | IHDR 96×96 pin lives in `EnemySprites_ArePadded96x96` (TC-01 filter) |
| AC 2 frame coverage (5 frames × s0–s3 = 20) | TC-02, TC-10 (readability montage) | |
| AC 3 stage-swap wiring + s0 fallback + warn + no placeholder | TC-04 (source pins + core contract), TC-05 (runtime fallback firing — boundary: missing stage sheet) | Runtime fallback is unobservable in a normal run (all 20 sheets exist — impl-plan Risk 7); TC-05 forces it via the throwaway move. Cache-poisoning rule is source-pinned in TC-04 |
| AC 4 data-integrity test | TC-03 | siege_bellow exception pinned with D4 comment |
| AC 5 visual smoke (`--sprite-qa` GUI) | TC-06 (GUI centerpiece), TC-07 (headless hook equivalent), TC-04 (`OrganismView_GrowthStageUpdatesOnFeed` = mechanical state proof of the s0→s2 change) | Residual human-judgment part: "7 distinct sprites + bulb visibly s2" is the AC's explicit "see X" wording; mechanical gates (pinned log lines, valid screenshot, plant ok=True) are pinned, and the reviewer checklist enumerates exactly what to look for against step-5 montage reference. BACKLOG-005 screenshot/state-dump harness would remove the residual if landed later |
| AC 6 green gates (build, suites, boot, cut determinism) | TC-09 (build + suites ×2), TC-07 (boot canaries), TC-08 (cut.py byte-identity) | |
| Regression blast radius | TC-09 (full suites incl. existing SpriteRegistryTests/ViewSyncTests/scene-binding pins), TC-01/TC-08 (5 committed PNGs byte-stable), TC-04 (placeholder-quad guard, M0-03 bug-1) | EnemyView.cs whitespace churn was reverted in cycle 2 — not in the diff, nothing to verify |

Not covered manually (deliberate):

- **`.import`/`.uid` commit hygiene** — 27 `.import` files verified on disk (TC-01/TC-02);
  the 7 untracked `.uid` files are a step-7 commit concern (impl-report open issue),
  not a QA gate.
- **Soloist phase-variant swaps** — out of story scope (M6-001); only the base phase
  (left third of the sheet) was cut.
- **D8 soloist N2-vs-sheet divergence** — sheet-governs approved at step 2; knowledge
  follow-up is M6-001's job, not a QA case.

## Out of scope

- Audio, performance, FPS, memory (no gates in this story; M7 juice).
- Sim behavior beyond the QA-hook seams: growth/feeding/compost economy is unchanged
  (Sim untouched, empty diff vs c0e08ca) — Sim 308/308 in TC-09 is the regression guard.
- Enemy march/leak/defeat dynamics under the QA hook (LeakDamage 0 by design; the hook
  exists only to pose sprites for the screenshot).
- Art quality beyond the readable-silhouette bar (GDD §12 perfectionism is M7; the
  maw_s3/bloom_s3 root interlace is accepted per plan).
- `--scripted-loop` hook behavior (pre-existing, untouched by this diff).
- Corpse-pile/projectile/organ-graft/feral sprites (M3a-007/M4/M5/M7).