---
story-key: M2-002-sickle-feeding-growth
step: 6a
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: b0f5432 + 465baf0c + 1e058ac0 + 70b67071
produced-at: 2026-12-22T12:19:00Z
---

# Manual Test Plan: M2-002-sickle-feeding-growth

Manual QA for the seven-tool belt, Sickle harvest, feeding growth, fertility-band
fire multiplier, and over-feed flag. Sim-only story: unit tests are the primary QA
channel (M2-001 knowledge — exact `--filter` commands + counts are the evidence);
the headless Godot smoke gate is **required** because the story touches
`data/tools.json` (impl-report smoke gate).

## Environment contract

- **Branch:** `sdlc/M2-002-sickle-feeding-growth` off main @ `b0f5432`. The QA agent
  works on this branch **with the 25 uncommitted working-tree changes present**
  (impl-report "Files touched"). Do NOT stash, commit, or clean the tree — step 7
  owns the commit/PR. Sanity check before anything else: `git branch --show-current`
  → `sdlc/M2-002-sickle-feeding-growth` and `git status --short` shows the uncommitted
  Sim/test/data changes (e.g. `M src/Bloomfall.Sim/Core/Sim.cs`,
  `?? tests/Bloomfall.Sim.Tests/ToolBeltTests.cs`). A clean tree on this branch means
  the implementation is missing → BLOCKED, not re-run.
- **Stale-assembly checklist (mandatory before every run-type case, standing AC 3):**
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`;
     verify `src/Bloomfall.Game/res/data/tools.json` exists and matches `data/tools.json`)
  2. `dotnet build BLOOMFALL.sln`
  3. For any GUI run: restart/reload the Godot editor (Build → Reload Current Project)
     before running — a stale in-memory assembly is the #1 cause of false GUI verdicts.
  4. Run.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
  macOS has no `timeout` command — use kill-after-N-seconds (impl-report used 8 s → SIGTERM).
- **QA harness:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`, state dump) is NOT
  landed. Every case is executable with current tooling: `dotnet test --filter` probes
  of the pure sim core + headless smoke log greps. Scripted RunState assertions live
  inside the pinned tests (seed 1234); there is no standalone state-dump tool yet.
- **Seeds:** pinned tests construct `Run(seed: 1234, GoldenDataDir)`
  (`Determinism_SameSeedSameCommands`); the headless smoke uses Boot's default seed
  (no seed argument — the smoke gate checks boot/tick health, not determinism).
- **Expected counts are pinned from impl-report.md** (Sim 177/177, Game 37/37,
  Tool 57/57, per-class counts in the table below). Any divergence between the
  QA run and these pins is a bug signal — record it in test-report.md, do not
  re-pin silently.
- **Evidence naming:** `PROGRESS/shared/M2-002-sickle-feeding-growth/evidence/TC-NN.<suffix>`
  (`.log` for test/smoke output).

## Test cases

All cases run from the repo root unless a `cd` is stated. "Green" means the dotnet
output line `Passed!  - Failed: 0, Passed: N, Skipped: 0, Total: N` with the pinned N
and exit code 0.

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC-1 | headless | Stale-assembly checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Belt_LoadsSevenTools_InOrder"` then same with `--filter "FullyQualifiedName~ToolBeltTests.ToolCatalog_MissingKeys_FailFast"` | Each run: `Passed!  - Failed: 0, Passed: 1, Total: 1`. Belt = exactly 7 slots in `data/tools.json` order (sickle, prune_shears, graft_knife, lantern, wheelbarrow, rain_calling, seed_cache), all cooldowns 0; loader fail-fast on missing/renamed tool id (`MapLoadException`, `{path}: [{rule_id}] ...` format) | TC-01.log |
| TC-02 | AC-2 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Cooldowns_TickOnlyInCombat"` | `Passed!  - Failed: 0, Passed: 1, Total: 1`. Combat steps decrement each tool cooldown by `TickClock.Dt`; Tending and Scouting steps leave timers frozen (zero advancement) | TC-02.log |
| TC-03 | AC-3 | headless | Checklist done; fresh build required so the `RenameSpacedTestMethods` IL target (deviation D1) fires | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Attunement_AppliesToSickleAndShears Only"` — verbatim spaced filter, trailing space included | `Passed!  - Failed: 0, Passed: 1, Total: 1` (NOT "No test matches" — if the IL rename didn't fire the filter matches 0 tests). Attuned set exactly {sickle, prune_shears} read from `mvp_hero`; attuned cooldown = base × 0.7 (sickle 7, shears 10.5), non-attuned ×1.0; multipliers read from data, not hardcoded | TC-03.log |
| TC-04 | AC-4 | headless | Checklist done; corpse piles staged fresh/aged/out-of-radius inside the pinned test | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Sickle_HarvestsPilesInRadius_Yields12"` then `--filter "FullyQualifiedName~ToolBeltTests.Sickle_AttunedYieldIs18"` | Each: `Passed!  - Failed: 0, Passed: 1, Total: 1`. In-radius piles cleared, +12 Compost each (attuned +18 = 12 × 1.5, decision R-2), Fertility += min(age/45 × 0.04, 0.04) per pile (unscaled); pile outside Chebyshev radius 2 untouched | TC-04.log |
| TC-05 | AC-5 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.Sickle_CooldownBlocksImmediateReuse"` | `Passed!  - Failed: 0, Passed: 1, Total: 1`. Second use before cooldown elapses → rejected `ToolOnCooldown`; gate survives a Tending flip (cooldown frozen); after 420 combat ticks (7.0 s attuned cooldown) sickle usable again | TC-05.log |
| TC-06 | AC-6 | headless | Checklist done; organism planted in the pinned test | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.PruneShears_StubOk_SpendsCooldown"` | `Passed!  - Failed: 0, Passed: 1, Total: 1`. ok with detail naming M5-001; prune_shears cooldown spent (15 × 0.7 = 10.5 attuned); Scouting → `PhaseIllegal`; empty tile → `NoOrganism`; no Compost refund | TC-06.log |
| TC-07 | AC-7 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.StubTools_LiveCommands"` | `Passed!  - Failed: 0, Passed: 1, Total: 1`. All five stubs (graft_knife, lantern, wheelbarrow, rain_calling, seed_cache) → ok + cooldown spent at base (30/90/20/45/30, none attuned); second immediate use → `ToolOnCooldown`; unknown id `"nope"` → `UnknownTool`; Scouting → `PhaseIllegal` | TC-07.log |
| TC-08 | AC-8 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Feed_AdvancesStage_Costs10PerStage"` then `--filter "FullyQualifiedName~FeedingTests.Feed_Rejections"` | Each: `Passed!  - Failed: 0, Passed: 1, Total: 1`. Stage advance = `min(floor(amount/10), stages left to cap)`; spend exactly 10 × stages from CompostWallet; `FedCompost` recorded. Rejection order pinned first-failure: `PhaseIllegal` (Scouting) → `NoOrganism` → `IsFeral` → `StageCapReached` → `InsufficientCompost`; feral+insufficient simultaneously → IsFeral wins; InsufficientCompost never partially spends | TC-08.log |
| TC-09 | AC-9 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Feed_AncientIsCap"` | `Passed!  - Failed: 0, Passed: 1, Total: 1`. Stage 3 (Ancient) + ample Compost → `StageCapReached`, no stage change, no spend; from stage 2, amount 50 → 1 stage advanced, spend exactly 10 (cap truncates, not the amount); uniform cap across frames (R-3) | TC-09.log |
| TC-10 | AC-10 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.BandMultiplier_ScalesThornDmgRate"` then `--filter "FullyQualifiedName~ToolBeltTests.BandMultiplier_Boundary_FirstMatchWins"` | Each: `Passed!  - Failed: 0, Passed: 1, Total: 1`. Fertility 0.25 (band ×1.25): effective Thorn DMG = 12 × 1.25 = 15; measured fire interval **49 ticks** (deviation D3 — measured convention value, not the plan's nominal 48). Boundary first-match-wins: 0.19 → ×1.0 → Dmg 12; 0.2 → ×1.25 → Dmg 15 | TC-10.log |
| TC-11 | AC-11 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~FeedingTests.Overfeed_LatchesAbove40_ResetsOnSeam"` | `Passed!  - Failed: 0, Passed: 1, Total: 1`. Counter 40 (4 × 10) → `OverfeedTriggered` false (strict `>`); one more feed → 50 → latch true, monotonic within the phase; `Sim.ResetOverfeedCounter()` clears counter AND latch (D-2); threshold 40 read from data, not hardcoded | TC-11.log |
| TC-12 | AC-12 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ToolBeltTests.RunState_RoundTrips_BeltAndOverfeed"` then `--filter "FullyQualifiedName~FeedingTests.Determinism_SameSeedSameCommands"` | Each: `Passed!  - Failed: 0, Passed: 1, Total: 1`. JSON round-trip preserves belt cooldowns, `CompostFedThisPhase`, `OverfeedTriggered` identically; two seed-1234 runs with the identical scripted sequence serialize byte-identical (no RNG drawn in this story) | TC-12.log |
| TC-13 | AC-13 | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests` ; `dotnet test tests/Bloomfall.Game.Tests` ; `dotnet test tests/Bloomfall.Tool.Tests` | Sim: `Passed!  - Failed: 0, Passed: 177, Total: 177`. Game: `Failed: 0, Passed: 37, Total: 37`. Tool: `Failed: 0, Passed: 57, Total: 57` (counts pinned from impl-report; divergence = bug signal) | TC-13.log |
| TC-14 | AC-13 regression (M2-001 harvest math) | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpseDecayTests"` | `Passed!  - Failed: 0, Passed: 21, Total: 21`. Sickle reuses `Sim.HarvestCorpsePile` per-pile math — no second harvest rule; decay/rot/merge contracts untouched | TC-14.log |
| TC-15 | AC-10 regression (C10 pin updates) | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CombatTests"` | `Passed!  - Failed: 0, Passed: 18, Total: 18`. Golden-data pins updated for ×1.25: Dmg 12 → 15, cinderling hp pins 20 → 5 after first hit | TC-15.log |
| TC-16 | AC-10 regression (D4 wave-1 rewrite) | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveOneLoopTests"` | `Passed!  - Failed: 0, Passed: 2, Total: 2`. Wave-1 playthrough rewritten for ×1.25: **5 kills / 1 leak** (was 4/2), E5 leaks at tick 279 (Sap −2), Sap Level 98, single corpse pile at [12,7] with 5 members; spawn ticks {1,30,60,90,120,150} unchanged | TC-16.log |
| TC-17 | AC-8 regression (EconomyConfig feeding exposure) | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~EconomyTests"` | `Passed!  - Failed: 0, Passed: 24, Total: 24`. `feeding` block (10/40) exposed and validated LAST; existing fail-fast pins (`starting_sap_missing`, corpse-pile rule ids, empty-bands) still fire first | TC-17.log |
| TC-18 | AC-13 regression (PlantingTests — temp-root helper changed in C1) | headless | Checklist done | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PlantingTests"` | `Failed: 0` and exit 0 (execution count not pinned in impl-report — record the actual `Total:` in the test report; it is included in the TC-13 177 total) | TC-18.log |
| TC-19 | AC-13 build gate | headless | Working tree as-is | `dotnet build BLOOMFALL.sln` | `Build succeeded. 0 Warning(s) 0 Error(s)` — 0 new warnings attributable to this story (pre-existing CS8600 nullable warnings in Sim.cs ~443/571 are untouched and not from this story) | TC-19.log |
| TC-20 | Headless Godot smoke (data/tools.json touched → required gate) | headless GUI engine | Stale-assembly checklist in full: (1) `dotnet run --project tools/SyncData`, verify `src/Bloomfall.Game/res/data/tools.json` synced; (2) `dotnet build src/Bloomfall.Game` → 0 errors; (3) no editor reload needed for `--headless` | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` — run 8 s then SIGTERM (macOS has no `timeout`; capture PID and `kill` after 8 s, redirecting output to a log) | Exit code 143 (SIGTERM); log contains ≥ 1 line matching `Bloomfall sim tick` (impl-report observed 7 lines at 8 s, tick values advancing); **zero** lines matching `SCRIPT ERROR` or `ERROR` | TC-20.log + TC-20.syncdata.log |

### Notes on the cases

- TC-03's spaced filter is the verbatim pinned name from impl-plan C3 (deviation D1:
  the trailing space is a literal in the compiled IL via Mono.Cecil rename; the source
  method name has no space). If `dotnet test` reports "No test matches", the
  `RenameSpacedTestMethods` MSBuild target did not fire — rebuild and retry once, then
  treat persistent failure as a bug.
- TC-10's 49-tick interval is the measured charged-cooldown convention value (D3):
  baseline ×1.0 measures 61 ticks, ×1.25 measures 49. Do not "correct" it to 48.
- TC-16's 5 kills / 1 leak is the new contract under the ×1.25 golden band (D4); any
  future fertility-band or thorn-DPS change must revisit it.
- All 13 ACs are sim-state observable (no "see X" ACs — the belt is sim-side state the
  future HUD reads; view work is M1-004+), so every case is headless. TC-20 is the
  only case that boots the Godot binary, and it is headless.

## Coverage map

| AC | Case(s) |
|----|---------|
| AC-1 Belt loads seven slots | TC-01 (happy + loader fail-fast negative) |
| AC-2 Cooldowns tick combat-only | TC-02 |
| AC-3 Maren attunement | TC-03 (verbatim spaced filter, D1) |
| AC-4 Sickle harvest yields | TC-04 (happy + out-of-radius negative + attuned 18 + age proration/cap) |
| AC-5 Sickle cooldown gating | TC-05 (ToolOnCooldown + Tending freeze + expiry reuse) |
| AC-6 Prune Shears stub | TC-06 (happy + Scouting/NoOrganism negatives) |
| AC-7 Five live stubs | TC-07 (happy + UnknownTool + PhaseIllegal negatives) |
| AC-8 Feeding cost/stage math | TC-08 (happy + all five rejections in pinned first-failure order) |
| AC-9 Stage cap | TC-09 (StageCapReached + cap truncation) |
| AC-10 Band multiplier on RATE/DMG | TC-10 (Dmg 15 / interval 49 + boundary first-match-wins) |
| AC-11 Over-feed flag | TC-11 (strict >40 + monotonic latch + reset seam) |
| AC-12 Serialization + determinism | TC-12 (round-trip + seed-1234 byte-identical double run) |
| AC-13 Tests green | TC-13 (suites), TC-14–TC-18 (regressions), TC-19 (build gate) |

All 13 ACs covered; no gaps. No AC needs the BACKLOG-005 harness — the pinned unit
tests plus headless smoke log greps are sufficient with current tooling. When the
harness lands, TC-04/TC-08/TC-11 could gain scripted RunState-dump evidence, but it
is not required for this story.

## Out of scope

- Audio, performance/FPS, frame-time (not part of any AC).
- Tool behaviors beyond the stubs: Graft Knife combos (M4), Lantern zone
  slow/reveal/Feral-block (M5-002), Wheelbarrow drag (M4/M7), Rain Calling hazard
  clear (M5/M7), Seed Cache banking (M4/M7).
- Feral organisms + Feral revert, Shears 50%/100% refunds (M2-003/M5-001); over-feed
  consumption → Feral mutation (M5-001).
- Passive growth progress × fertility multiplier and combat↔tending boundary growth
  resolution; `ResetOverfeedCounter` wiring into phase transitions (M3-001 — seam
  exists, tests drive it directly).
- Meta-Grove cooldown trims + −50% combined cap (M7; formula recorded, not applied).
- Maw pile-eating at 1.5× (M2-003); HUD tool-belt view (game view layer).
- Balance tuning: cooldown/radius values are R-1/D-3 tuning defaults pending the §15
  balance pass — QA verifies the data-driven wiring (values read from
  `data/tools.json`, never hardcoded), not the numbers themselves.
- GUI frame captures: no visual ACs exist in this story; TC-20 (headless boot/tick
  health) is the only Godot-engine case.