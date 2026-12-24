---
story-key: M3a-002-hud-fertility-soil
step: 7
subject: PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md + PROGRESS/stories/M3a-002-hud-fertility-soil/impl-report.md + PROGRESS/stories/M3a-002-hud-fertility-soil/test-report.md
subject-revision: b38f8b2 + 5a76719a + 531ead51 + 202f7794
produced-at: 2026-12-24 14:47
---

# Review: M3a-002-hud-fertility-soil

## Verdict: APPROVED

## Findings

**No BLOCKER / MAJOR.** All 10 ACs shipped; the approved 7-cycle TDD plan was
executed with observed RED → GREEN per cycle (worklog); BUG-01 fixed and
formally closed by QA.

- **AC checklist (all SHIPPED, verified in code + tests + QA):**
  1. Economy HUD + giant fertility meter w/ data band markers — `HudModel.Wallets`
     (Sap/Compost/Sap Level distinct labels, M1-001), meter 360×28 top-center,
     `BandMarkers` driven by `run.Sim.FertilityBands` (never hardcoded); BUG-01
     sizing fix + pure seam `HudModel.MeterMarkerXs` (BandMarkerTests 2/2).
  2. Wave + phase labels — `HudLabels.Format` 4-tuple intact, honest passthrough;
     HudLabelTests 5/5 still pass.
  3. Wave preview Scouting/Tending — `HudModel.PreviewFor` (Q3: null in
     Combat/Victory/Defeat); heartwood.json wave-1/2 pins tested (4/4).
  4. 7-slot belt — data/tools.json order, names from JSON `name` (ToolDef has no
     Name), cooldowns from `RunState.ToolCooldowns` (frozen-in-Tending honest),
     selection highlight from `InputMapper.SelectedToolId` (4/4).
  5. Band→soil tint — `HudModel.SoilTintFor` mirrors `FertilityMeter.GrowthMultiplier`
     first-match-wins + last-band fallthrough (sweep test proves tint/sim agreement);
     9 boundary pins; 5 distinct hues (Q5 tuning constants); `SoilTintView` redraws
     only on band change (cached).
  6. Rot decals — `RotDecalLayout.Projection` (pure, deduped) + `RotTileView`
     drawer; sim-driven aged-corpse-pile test (threshold 90 s from data).
  7. Victory/Defeat overlays — `HudModel.OverlayFor` pure phase mapping; Godot
     panels + one Back → `ReloadCurrentScene()` (Q6); SapLevel-drain Defeat and
     wave-12-no-reward pins tested (4/4).
  8. Value-change caching — `HudSnapshot` + `NeedsUpdate` explicit field diff
     (belt/rot element-wise, preview null-safe); QA TC-09: 1 Apply over 300 parked
     Tending frames.
  9. Pure headless core — `HudModel`/`RotDecalLayout` zero Godot types; all 25 new
     facts run without a scene tree.
  10. No regressions — build 0 err; 81/284/57; SyncData; headless boot clean;
     scripted-loop "wave 2 active" (re-run fresh at this review, post-strip).
- **BUG-01 (MAJOR): FIXED + closed.** Hud ctor sizes `_meterMarkers` to
  `(MeterWidth, MeterHeight)`; tick geometry extracted to pure seam; QA re-ran
  TC-02 independently (4 white ticks, columns 467/539/611/683 = ±1 px floor
  rasterization of pins 468/540/612/684). `bugs/BUG-01.md` marked FIXED; no open bugs.
- **Zero sim changes, zero data changes:** `git status src/Bloomfall.Sim data/
  tools/` clean — view-only story confirmed. `HudLabels.Format` 4-tuple untouched
  throughout (step-2 gotcha honored).
- **QA hooks decision — STRIPPED (as test-plan + QA report recommend).** All
  throwaway `--qa-*` hooks removed from Boot.cs (`--qa-fertility/--qa-rot/
  --qa-phase/--qa-tending/--qa-apply-count/--qa-screenshot` + counters) and Hud.cs
  (`--qa-hud-dump/--qa-back` + `QaApplyCount`/`_qaBackButton`/`_qaBackFired`);
  unused `using System.Linq` dropped from Hud.cs. Kept: pure seam
  `HudModel.MeterMarkerXs`, `BandMarkerTests`, all feature code, all 8 test files.
  Re-verified post-strip: build 0 err; Game.Tests 81/81, Sim.Tests 284/284,
  Tool.Tests 57/57; SyncData; headless boot (exit 143 expected, boot + 5 sim-tick
  lines, 0 canaries); scripted-loop gate (planted ok=True, Ready ok=True,
  **"wave 2 active"** CI contract line, 0 canaries). QA evidence was captured
  with the hooks in place (test-plan §"Throwaway QA hooks" — evidence preserved
  under PROGRESS/shared/M3a-002-hud-fertility-soil/evidence/).
- **MINOR:** `src/Bloomfall.Game/Ui/Hud.cs` lacks a trailing newline (pre-existing
  file style carried through the rebuild) — cosmetic, left as-is.
- **NIT (accepted, documented):** Scouting-phase preview panel is only visible in
  pure tests and post-wave-1 Tending because Boot calls `BeginWave` in `_Ready`
  (impl-report note; Q3 ruling). RotTileView sprites are placeholder tinted quads
  (production sprites M7-002). 15 pre-existing CS8600 warnings in Sim.cs (unmodified
  on branch; incremental build reports 0).

## Verification

Fresh runs at this review (post-strip):

- `dotnet build BLOOMFALL.sln` — **Build succeeded, 0 Warning(s), 0 Error(s)** (incremental;
  full rebuild's 15 warnings are pre-existing Sim.cs CS8600, unmodified on branch).
- `dotnet test tests/Bloomfall.Game.Tests` — **Passed! Failed: 0, Passed: 81, Total: 81**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed! Failed: 0, Passed: 284, Total: 284**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **Passed! Failed: 0, Passed: 57, Total: 57**.
- `dotnet run --project tools/SyncData` — synced (stale-assembly checklist).
- Godot smoke gate (active — diff touches src/Bloomfall.Game/**):
  - Headless boot (background-kill 6 s): exit 143 (expected SIGTERM); "Bloomfall
    boot — run seeded, phase=Combat" + 5 "Bloomfall sim tick" lines; 0 canaries
    (SCRIPT ERROR / Invalid set index / null instance / Cannot instantiate C# script). **PASS**.
  - M3a-001 scripted-loop (15 s cap): exit 143; "planted (11,8) ok=True",
    "Ready issued (ok=True)", **"Bloomfall scripted loop — wave 2 active"** (CI
    contract line); 0 canaries. **PASS**.
- GUI frame capture (best-effort): QA's step-6b GUI evidence (TC-02/06/07/08
  re-run pngs + pixel scans) stands as the visible-outcome proof; the throwaway
  `--qa-screenshot` hook that produced it was stripped for the production commit
  per the test-plan. Headless smoke gate above is the hard requirement — met.
- `.tscn` diff: none (scene is code-built; no editor scenes touched).
- CI: checked best-effort after PR creation (see below).

## Manual QA

- `test-report.md` verdict: **PASS — 11/11** (re-run after BUG-01 fix; subject-revision
  `b38f8b2 + 0c4e0ae8 + 531ead51`). Every PASS case has linked evidence under
  `PROGRESS/shared/M3a-002-hud-fertility-soil/evidence/` (TC-01…TC-11 + `*.rerun.*`
  re-run set + BUG-01-fix.TC-02.*; spot-checked the dir listing — all present).
- **BUG-01 disposition: FIXED and closed** (see Findings; QA TC-02 re-run
  independently confirmed the pixel criterion). No open bugs, no deferrals.

## Commit

- SHA: `ed93213` — `feat(M3a-002-hud-fertility-soil): complete HUD + fertility soil rendering — the readable game face`
  (107 files: src/Bloomfall.Game ×6, tests/Bloomfall.Game.Tests ×8, all story
  artifacts + PROGRESS/shared evidence, PROGRESS/INDEX.md + story.md frontmatter).
  Review.md/worklog finalization follows as a docs commit (M3a-001 pattern).

## PR

- URL: https://github.com/Dmytro-Kupchenko1/towers/pull/19 (base `main`, head
  `sdlc/M3a-002-hud-fertility-soil`). Not merged — human/night-shift merges on
  green CI.
- CI (best-effort, `gh pr checks` at 2026-12-24 ~14:50): `build-test`,
  `data-sync`, `godot-boot` all **pending** — not blocking; the `in test` state
  covers awaiting CI/human verification.

## Escalation

None — no BLOCKER/MAJOR outstanding.