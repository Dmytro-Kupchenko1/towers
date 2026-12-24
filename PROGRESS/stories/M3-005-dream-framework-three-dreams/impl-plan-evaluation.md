---
story-key: M3-005-dream-framework-three-dreams
step: 4
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-plan.md
subject-revision: 7d73de1 + 732584e3
evaluated-at: 2026-12-23 23:55
---

# Implementation Plan Evaluation: M3-005-dream-framework-three-dreams

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 9 ACs map to named tests in the criterion→test map:
   AC 1 → `Data_ThreeDreamsTwoOptions_AppendixB` (Cycle 1); AC 2 →
   `PendingWiring_Waves2610_InOrder` + `NoPending_OnNonDreamWaves` (Cycle 2);
   AC 3 → `ChooseDream_PhaseGating_ScoutingCombat`,
   `ChooseDream_RejectsUnknownDreamOption`, `ChooseDream_RejectsSecondChoice`,
   `Ready_BlockedWhilePending_UnblockedAfterChoice` (Cycle 2); AC 4 → six
   per-option pins (Cycle 3); AC 5 → `FeralCap_Default3_Enraged4` (Cycle 3);
   AC 6 → `Codex_EntriesRecordedPerChoice`, `Codex_SaveStubFileShape`,
   `Checkpoint_DreamStateRoundTrip` (Cycle 4); AC 7 →
   `DreamChoice_IdenticalStateHash` + `DreamChoice_RngPositionsUnchanged`
   (Cycle 4); AC 8 → mechanical build + headless boot at the Cycle 4 finish
   gate (correct: the AC itself is build-verify only); AC 9 →
   `Data_EffectIdsResolveInRunModifiers` + ArchitectureTests shape guard
   (Cycle 1). GDD Appendix B (lines 449–457) verified verbatim against AC 1
   values; §10 line 544 (Feral cap 4) and ARCHITECTURE §3.11 line 195 (5 Seeds)
   match the plan's pins.

2. **TDD ordering — PASS.** Every cycle states failing tests before the minimal
   implementation and ends with a verify step (filtered red→green, then full
   suite). Cycle dependencies are sound (1: data/catalog/modifiers → 2:
   pending + command → 3: effect pins → 4: determinism/codex/checkpoint/modal).
   Suite-stays-green between cycles is verified, not just asserted: all
   multi-wave harnesses call `sim.Ready()` directly (WaveDirectorTests.cs:73/167/206/234,
   DeterminismTests:66/71/174/175/252, EconomyTests:49/574, SoftLockGuardTests:47/144,
   WaveScriptTests:63/475, WaveOneLoopTests:65/99, SeasonScheduleTests:64,
   PhaseStateMachineTests helper line 63), and the only `ReadyCommand` call sites
   are WaveDirectorTests:248 (post-Victory — phase gate fires first) and
   PhaseStateMachineTests:442/504/518/527/536 (Scouting/Combat/Victory rejects;
   the two Tending accepts park at wave 1 or a fresh Run — no dream pending).
   No existing test calls ReadyCommand at a wave-2/6/10 park, so D1's gate is
   regression-safe as claimed.

3. **Realism — PASS.** Referenced existing files/lines all verified: Sim.cs:994–995
   (`DreamEvents.Add` in step 5b), Sim.cs:307/322 (ReadyCommand seam + "phase gate
   lives on ReadyCommand" precedent), GameCommandReady.cs (record-struct + rejection-enum
   + outcome-struct pattern), RunCheckpoint.cs:216 (strict schema gate), :226 (wholesale
   `sim.State = envelope.RunState`), :177 (Capture embeds State wholesale), :90–91 (doc
   comment anticipates M3-005), :147–154 (Combat capture Debug.Assert), data/fertility.json
   (starting_sap 120, starting_fertility 0.2), data/waves/heartwood.json:43–46 (spore_thief
   only on wave 8; `dream: true` on 2/6/10), data/dreams/heartwood.json (`"dreams": []`
   stub), WaveDirectorTests.cs:38–79/193–212 (harness pattern), Boot.tscn (scene shape),
   RunState.cs (19 settable properties — the 19→22 growth claim checks out). New files
   (RunModifiers.cs, DreamScript.cs, GameCommandDream.cs, Grafting/CodexLog.cs — folder
   genuinely new, DreamModal.tscn/.cs, DreamTests.cs) are clearly marked new. Verify
   commands are exactly `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests`
   plus documented `--filter` variants.

4. **Boundaries — PASS.** Bloomfall.Sim.csproj is net8.0 with zero Godot references
   (verified); all dream numbers live in `data/dreams/heartwood.json` (canonical data/),
   C# holds only the pinned switch (D11) and defaults (D4). Dreams load LAST in Run.cs
   after tools — matches the existing load-order convention (Run.cs:292–297) and keeps
   RunDataRootTests/EconomyTests partial-root pins intact (Risk 2). ArchitectureTests
   auto-scans all Sim sources for unseeded-RNG/transcendentals, so the new files are
   covered by existing guards; the plan adds the `dreams/heartwood.json` shape-guard
   entry per the established pattern (ArchitectureTests.cs:76–86).

5. **Determinism — PASS.** No RNG in dreams (D11 effects are arithmetic/table lookups;
   `DreamChoice_RngPositionsUnchanged` pins main Rng + all five named streams —
   RunCheckpoint.cs:160–164 confirms the five stream names). RunState stays serializable:
   RunModifiers is a primitive-field class, `Dictionary<string, string>` follows the
   ToolCooldowns System.Text.Json precedent (RunState.cs:118–119); additive fields ride
   the v1 envelope wholesale (Capture :177 / Restore :226), and CheckpointTests pin
   round-trip equality + hash format, not literal hash values (CheckpointTests.cs:405),
   so D3's keep-v1 decision is correct — no version bump, no existing test breakage.
   D2's immediate +0.10 fertility shift is behaviorally identical to a baseline shift
   for all current rules (FertilityMeter.Add clamps [0,1] — verified; bands/thresholds
   are comparisons on the current value), with the queryable `FertilityStartShift`
   modifier set alongside and 0.2→0.3 pinned.

6. **Size — PASS.** Four coherent cycles on one branch (`sdlc/M3-005-dream-framework-three-dreams`),
   committable as one PR; 4 cycles → step-5 split mode per the sdlc-implement contract.

## Notes (non-blocking)

- **D1 verification detail:** PhaseStateMachineTests also parks at wave 2/6/10 in the
  PreviewNextWave tests (lines 630–687), but via the direct `Ready(run)` helper (line 63)
  — unaffected by the DreamPending gate either way. The plan's narrower claim (ReadySeam_*
  parks wave 1 only) is accurate; the broader direct-Ready fact holds.
- **Command file placement:** story-plan AC 3 says `GameCommand.cs`; the plan puts
  `GameCommandChooseDream` in a new `GameCommandDream.cs` following the GameCommandReady.cs
  one-command-per-file precedent (M3-001). GameCommand.cs itself holds the five legacy
  commands, so both precedents exist; the plan's choice matches the most recent addition
  and step-2 note 7's pattern requirement. Acceptable.
- **AC 6 persistence reading:** Codex entries are Sim-transient + file stub while
  `RunState.DreamChoices` carries checkpoint persistence — consistent with ARCHITECTURE §5
  (RunState includes dream choices) and endorsed by step-2 note 5; `Checkpoint_DreamStateRoundTrip`
  pins the RunState side.
- **Cycle 3 leak-arithmetic safety:** choosing Dream A Option B (fertility 0.2→0.3) does not
  perturb any existing pin — no band/threshold crosses (rot bloom > 0.6, nightmare > 0.8),
  leak-only harnesses plant nothing, and no harness chooses. The M3-002 determinism pin
  (tick-4000 wave 7/SapLevel 62/wallet 375) is unaffected since no choice is made in those runs.
- **tscn uid (Risk 3):** Boot.tscn carries a `uid://`; the plan's fallback (strip ext_resource
  attachment, move wiring into Boot.cs code) is sound for build-verify-only AC 8.

VERDICT: APPROVED — PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-plan-evaluation.md