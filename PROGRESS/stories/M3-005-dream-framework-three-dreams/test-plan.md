---
story-key: M3-005-dream-framework-three-dreams
step: 6
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/story-plan.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-plan.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/impl-report.md
subject-revision: 334577b + fea8f1ad + 732584e3 + cfac4ac9
produced-at: 2026-12-24 01:05
---

# Manual Test Plan: M3-005-dream-framework-three-dreams

## Environment contract

- **Branch:** `sdlc/M3-005-dream-framework-three-dreams` (HEAD `a4f13f7`; step-5 code
  commit `8c7c327`). All cases run here, no commits by QA.
- **Stale-assembly checklist (every Godot case):** `dotnet run --project tools/SyncData`
  → `dotnet build BLOOMFALL.sln` → fresh Godot process (CLI run = fresh process; an
  editor run additionally needs Build → Reload Current Project). `data/dreams/heartwood.json`
  changed this story — SyncData is mandatory before any Godot run.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
  Headless: `cd src/Bloomfall.Game && .../Godot --headless .`. macOS has no `timeout` —
  wall-clock cap via `cmd & pid=$!; sleep N; kill $pid` (exit 143 = kill of a still-running
  engine, expected).
- **Seeds:** `1234` everywhere (Boot hardcodes seed 1234; probes use it too). Determinism
  cases compare seed 1234 vs seed 1234 (byte-identity is the criterion).
- **Harness status:** BACKLOG-005 (`--qa-script` / `--qa-screenshot` / state dump) is
  **not available**. Current tooling used instead (M3-004 precedent):
  1. **xunit test filters** — `dotnet test tests/Bloomfall.Sim.Tests --filter <name>`;
     the 22 `DreamTests` are the primary mechanical pins (run with `--filter
     FullyQualifiedName~DreamTests` for the whole class).
  2. **Throwaway xunit probe** — QA creates `tests/Bloomfall.Sim.Tests/M3005CodexProbe.cs`
     (UNTRACKED, delete after evidence capture), run with `dotnet test tests/Bloomfall.Sim.Tests
     --filter M3005CodexProbe`. Fixture patterns to copy from `DreamTests.cs`: the
     `DriveToVictoryWithChoice` loop (seed 1234, `dataRoot: <repo>/data`,
     `SapTricklePerSecond = 0`, `BeginWave()`, Advance-to-park, ungated `sim.Ready()`,
     `ArmSapLevel` on waves 5+ — `SapLevel = Wave == 12 ? 100 : WaveSapRewards[Wave] + 10`).
  3. **Godot headless log greps** — `Bloomfall boot — run seeded ...` (Boot.cs:86),
     `Bloomfall wave advance — wave N cleared, wave M active` (Boot.cs:112),
     `Bloomfall sim tick — tick=N` (every 60 ticks, Boot.cs:121), plus the throwaway
     Boot patch below for dream parks (Boot has no Ready input, so a bare headless run
     parks after wave 1 forever).
  4. **GUI run with the same throwaway Boot patch** (CLI Godot without `--headless`;
     QA cannot click — System Events clicks never reach Godot windows (M1-004 knowledge)
     — the patch auto-chooses dreams via the sim API; `screencapture -x` grabs the modal).
- **Throwaway Boot patch (TC-09 headless / TC-10 GUI; uncommitted, revert with
  `git checkout -- src/Bloomfall.Game/Scenes/Boot.cs` after capture):**

  In `src/Bloomfall.Game/Scenes/Boot.cs`:

  (a) Add fields next to `_lastSeenWave`:

  ```csharp
  // M3-005 QA throwaway: dream auto-choice state machine
  private string _qaDreamPending = "";
  private int _qaDreamFrames = 0;
  private bool _qaVictoryLogged = false;
  ```

  (b) Replace `_run.Sim.Advance((float)delta);` in `_Process` (Boot.cs:103) with:

  ```csharp
  for (int i = 0; i < 6; i++) _run.Sim.Advance((float)delta); // M3-005 QA throwaway: 6x speed
  ```

  (c) After the wave-advance block in `_Process` (after the `_hud.ShowHint(...)` line):

  ```csharp
  // M3-005 QA throwaway: gated-Ready demo + two-frame modal latch + auto-choice + Victory quit
  if (_run.Sim.State.Phase == Bloomfall.Sim.Core.RunPhase.Tending)
  {
      string pending = _run.Sim.State.PendingDreamId;
      if (pending != "" && _qaDreamPending == "")
      {
          var gate = _run.Sim.ReadyCommand(new GameCommandReady());
          GD.Print($"Bloomfall QA — dream pending={pending} wave={_run.Sim.State.Wave} ReadyCommand gate={gate.Rejected} wallet={_run.Sim.State.Sap.Amount} fertility={_run.Sim.State.Fertility.Value:F3} saplevel={_run.Sim.State.SapLevel}");
          _qaDreamPending = pending;
          _qaDreamFrames = 0;
      }
      else if (_qaDreamPending != "")
      {
          _qaDreamFrames++;
          if (_qaDreamFrames == 1)
              GD.Print($"Bloomfall QA — dream modal visible={_dreamModal.Visible} text={_dreamModal.GetNode<Label>("DreamText").Text} options=[{_dreamModal.GetNode<Button>("OptionA").Text} | {_dreamModal.GetNode<Button>("OptionB").Text}]");
          if (_qaDreamFrames >= 2)
          {
              string optionId = _qaDreamPending == "backwards_voice" ? "B" : "A";
              int walletBefore = _run.Sim.State.Sap.Amount;
              int sapLevelBefore = _run.Sim.State.SapLevel;
              var outcome = _run.Sim.ChooseDream(new GameCommandChooseDream(_qaDreamPending, optionId));
              GD.Print($"Bloomfall QA — chose {_qaDreamPending}/{optionId} ok={outcome.Ok} rejected={outcome.Rejected} wallet_delta={_run.Sim.State.Sap.Amount - walletBefore} saplevel_delta={_run.Sim.State.SapLevel - sapLevelBefore} fertility={_run.Sim.State.Fertility.Value:F3} modifiers growth={Bloomfall.Sim.Waves.RunModifiers.GrowthStageBonus} fertility_shift={Bloomfall.Sim.Waves.RunModifiers.FertilityStartShift:F2} reveal={Bloomfall.Sim.Waves.RunModifiers.RevealWave7PlusCompositions} extra_samples={Bloomfall.Sim.Waves.RunModifiers.SporeThiefExtraSamples} saplevel_bonus={Bloomfall.Sim.Waves.RunModifiers.HeartwoodSapLevelBonus} enraged={Bloomfall.Sim.Waves.RunModifiers.EnragedSoloist} hp_frac={Bloomfall.Sim.Waves.RunModifiers.SoloistStartHpFraction} rewrites={Bloomfall.Sim.Waves.RunModifiers.SoloistRewriteCount} payout={Bloomfall.Sim.Waves.RunModifiers.SoloistSeedPayout} feralcap={Bloomfall.Sim.Waves.RunModifiers.FeralCap}");
              var ready = _run.Sim.ReadyCommand(new GameCommandReady());
              GD.Print($"Bloomfall QA — ReadyCommand after choice ok={ready.Ok} rejected={ready.Rejected} wave={_run.Sim.State.Wave}");
              if (ready.Ok && _run.Sim.State.Wave >= 5)
                  _run.Sim.State.SapLevel = _run.Sim.State.Wave == 12 ? 100 : _run.Sim.WaveSapRewards[_run.Sim.State.Wave] + 10;
              _qaDreamPending = "";
          }
      }
      else
      {
          var ready = _run.Sim.ReadyCommand(new GameCommandReady());
          GD.Print($"Bloomfall QA — auto-ready wave={_run.Sim.State.Wave} ok={ready.Ok} rejected={ready.Rejected}");
          if (ready.Ok && _run.Sim.State.Wave >= 5)
              _run.Sim.State.SapLevel = _run.Sim.State.Wave == 12 ? 100 : _run.Sim.WaveSapRewards[_run.Sim.State.Wave] + 10;
      }
  }
  if (_run.Sim.State.Phase == Bloomfall.Sim.Core.RunPhase.Victory && !_qaVictoryLogged)
  {
      _qaVictoryLogged = true;
      GD.Print($"Bloomfall QA — phase=Victory wave={_run.Sim.State.Wave} codex_entries={_run.Sim.Codex?.Entries.Count ?? -1} dream_choices={string.Join(",", _run.Sim.State.DreamChoices)}");
      GetTree().Quit();
  }
  ```

  (`GameCommandReady`/`GameCommandChooseDream`/`RunPhase` are in scope via Boot's
  `using Bloomfall.Sim.Core;`; `RunModifiers` is fully qualified; `Label`/`Button` via
  `using Godot`.)

- **Why the two-frame latch:** wave completion (and the `PendingDreamId` set, Sim.cs
  step 5b) happens inside `Sim.Advance` in Boot's `_Process`; `DreamModal._Process`
  (child node) runs after the parent's, so `Visible` is only true from the next frame.
  The patch prints modal state on frame 2 and chooses on frame 3 — the modal provably
  rendered with catalog text before the choice cleared pending.
- **Choice schedule in the patch:** wave 2 → `ash_snow/A` (immediate +20 Sap — wallet
  delta is the HUD reflection the story-plan manual note asks for), wave 6 →
  `backwards_voice/B` (`spore_thief_extra_samples=2`), wave 10 → `do_you_remember/A`
  (immediate +15 SapLevel). Fertility 0.2→0.3 / GrowthStageBonus 1 (the wave-2 B option)
  and FeralCap 4 / Enraged params (wave-10 B option) are pinned by the TC-04/TC-05
  xunit filters instead — the GUI run picks the options whose effects are observable
  as state deltas in the log.
- **Wave arithmetic (from `data/waves/heartwood.json`):** sap rewards waves 1–11 =
  30/35/40/45/50/55/60/65/70/80/90; wave 12 carries NO reward — completion goes to
  Victory. Dream flags on waves 2/6/10; wave 8 = spore_thief×4 (first thief wave, the
  `SporeThiefExtraSamples` consumer seam). Leak-only drain per wave: w1 12, w2 20, w3
  36, w4 25, w5 38, w6 60, w7 44, w8 42 (M3-004). SapLevel hits 7 at the wave-4 park —
  the patch arms `SapLevel = rewards[armed]+10` on Ready for waves 5+ (ArmSapLevel
  pattern; wave 12 → 100), so no Defeat. Boot runs keep the default sap trickle
  (Combat-only, frozen in Tending) — wallet criteria use the choice delta (+20 exact,
  `SapWallet.Amount` is int), never absolute wallet values.
- **Evidence dir:** `PROGRESS/shared/M3-005-dream-framework-three-dreams/evidence/`
  (created by step 6b). Naming: `TC-NN.log`, `TC-NN.probe.cs`, `TC-NN.codex.json`,
  `TC-09.boot-patch.cs`, `TC-10.modal.png`.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 (data) | headless | branch HEAD a4f13f7 | 1. `python3 -c` load `data/dreams/heartwood.json`: assert exactly 3 dreams; ids `ash_snow`/`backwards_voice`/`do_you_remember`; `after_wave` 2/6/10; texts verbatim GDD Appendix B ("I dreamt of ash falling like snow." / "I dreamt of a voice singing my name backwards." / "I dreamt I was afraid. Do you remember that?"); each has options A+B; kinds: all `boon` except `do_you_remember` B = `curse`; effects verbatim: A/A `sap_grant 20`; A/B `growth_stage_bonus 1` + `fertility_start_shift 0.10`; B/A `reveal_wave_7_plus 1`; B/B `spore_thief_extra_samples 2`; C/A `sap_level_bonus 15`; C/B `soloist_start_hp_fraction 0.4` + `soloist_rewrite_count 4` + `soloist_seed_payout 5` + `feral_cap 4`. 2. `diff data/dreams/heartwood.json src/Bloomfall.Game/res/data/dreams/heartwood.json`. 3. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.Data_ThreeDreamsTwoOptions_AppendixB"` 4. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.Data_EffectIdsResolveInRunModifiers"` 5. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.DreamScript_LoadFailsFast"` 6. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ArchitectureTests"` | (1) all assertions hold, exit 0. (2) diff empty. (3)–(5) `Passed! — Failed: 0`. (6) `Failed: 0` incl. the `dreams/heartwood.json` shape guard | TC-01.log (all six outputs concatenated) |
| TC-02 | AC 2 (trigger → pending, order 2→6→10) | headless | as TC-01 | 1. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.PendingWiring_Waves2610_InOrder"` 2. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.NoPending_OnNonDreamWaves"` 3. regression: `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDirectorTests.DreamEvents_OnlyAfterWaves2610"` | (1) `Failed: 0` — wave-2 park `PendingDreamId == "ash_snow"`, wave-6 `"backwards_voice"`, wave-10 `"do_you_remember"`, each choice clears pending, `DreamEvents` still exactly `[2,6,10]`. (2) `Failed: 0` — wave-1 park pending `""`. (3) `Failed: 0` (M3-002 co-existence pin) | TC-02.log |
| TC-03 | AC 3 (command + phase gating + rejections) | headless | as TC-01 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.ChooseDream_PhaseGating_ScoutingCombat"`, same for `ChooseDream_RejectsUnknownDreamOption`, `ChooseDream_RejectsSecondChoice`, `Ready_BlockedWhilePending_UnblockedAfterChoice` (four filter runs) | Each `Passed! — Failed: 0`: Scouting/Combat → `PhaseIllegal`; unknown dream id → `UnknownDream`; unknown option id → `UnknownOption`; no pending → `NoPendingDream`; second choice → `AlreadyChosen` with exactly one `DreamChoices` entry; `ReadyCommand` at the wave-2 park → `DreamPending` (phase stays Tending, Wave unchanged), accepted after choice (Combat, Wave+1) | TC-03.log |
| TC-04 | AC 4 (all six option effect pins via RunModifiers) | headless | as TC-01 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests"` (whole class — the six effect pins run together with statics reset per test) | `Failed: 0`, 22 passed. Pins: wallet 120→140 (`DreamA_OptionA_Sap20`); `GrowthStageBonus == 1` + Fertility 0.2→0.3 + `FertilityStartShift == 0.10` (`DreamA_OptionB_Growth1_Fertility10`); `RevealWave7PlusCompositions == true` (`DreamB_OptionA_RevealWave7Plus`); `SporeThiefExtraSamples == 2` (`DreamB_OptionB_ExtraSamples2`); SapLevel +15 + `HeartwoodSapLevelBonus == 15` (`DreamC_OptionA_SapLevel15`); `EnragedSoloist == true`, `SoloistStartHpFraction == 0.4`, `SoloistRewriteCount == 4`, `SoloistSeedPayout == 5`, `FeralCap == 4` (`DreamC_OptionB_EnragedParams`) | TC-04.log |
| TC-05 | AC 5 (feral cap queryable: default 3 → 4 after Dream C B) | headless | as TC-01 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.FeralCap_Default3_Enraged4"` | `Failed: 0` — fresh run reads `Modifiers.FeralCap == 3` (D4 default); after Dream C Option B reads 4. Queryable-only (Feral consumer is M5-001) | TC-05.log |
| TC-06 | AC 6 (Codex stub + checkpoint persistence) | headless (xunit + probe) | seed 1234, golden data; probe file `M3005CodexProbe.cs` per below | 1. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.Codex_EntriesRecordedPerChoice"` 2. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.Codex_SaveStubFileShape"` 3. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.Checkpoint_DreamStateRoundTrip"` 4. Run the probe: `dotnet test tests/Bloomfall.Sim.Tests --filter M3005CodexProbe` (writes the stub to the evidence dir), then `cat PROGRESS/shared/M3-005-dream-framework-three-dreams/evidence/TC-06.codex.json` and `grep -c '"dream_id"'` on it 5. delete the probe file | (1)–(3) `Failed: 0` — 3 entries (dream_id/option_id, lore contains dream text + option text); stub file parses as `{"codex":[{dream_id,option_id,lore} ×3]}` snake_case, exactly 3 keys/entry; checkpoint capture/restore at the wave-2 Tending park preserves `PendingDreamId` + `DreamChoices`, `schema_version == 1` (D3). (4) probe `Failed: 0`; the cat output shows the three dream_ids `ash_snow`, `backwards_voice`, `do_you_remember` in order with option_ids `B`,`A`,`A` | TC-06.log + TC-06.probe.cs + TC-06.codex.json |
| TC-07 | AC 7 (determinism: no RNG, identical state hash) | headless | as TC-01 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DreamTests.DreamChoice_IdenticalStateHash"` and `--filter "FullyQualifiedName~DreamTests.DreamChoice_RngPositionsUnchanged"` | Both `Failed: 0` — two seed-1234 runs with the identical command sequence (wave-2 option B, victory) produce identical `RunCheckpoint.CaptureJson` hashes (64-hex), and an option-A run hashes differently (non-trivial coverage); main Rng + all five named streams' `GetState()` unchanged across `ChooseDream` | TC-07.log |
| TC-08 | AC 8 (build-verify) + regression (full suites + unpatched smoke) | headless | stale-assembly checklist done (SyncData → `dotnet build`) | 1. `dotnet build BLOOMFALL.sln` 2. `dotnet test tests/Bloomfall.Sim.Tests` 3. `dotnet test tests/Bloomfall.Game.Tests` 4. `dotnet test tests/Bloomfall.Tool.Tests` 5. Unpatched headless smoke: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . > TC-08.smoke.log 2>&1 & pid=$!; sleep 15; kill $pid` | (1) 0 errors. (2) `Failed: 0`, **284** passed. (3) `Failed: 0`, **34** passed. (4) `Failed: 0`, **57** passed. (5) exit 143 (kill of the still-running engine — expected); `Bloomfall boot — run seeded` present; `Bloomfall sim tick — tick=` ≥ 1 line; zero `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script` | TC-08.log + TC-08.smoke.log |
| TC-09 | AC 8 (manual: DreamModal renders + effects on the real binary) + AC 2/3/6 end-to-end | headless (Godot, patched) | stale-assembly checklist done; Boot patched per Environment contract (a)+(b)+(c); seed 1234 (Boot hardcode); budget 360 s | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . > TC-09.log 2>&1 & pid=$!; sleep 360; kill $pid`. Grep TC-09.log | All of: `Bloomfall QA — dream pending=ash_snow wave=2 ReadyCommand gate=DreamPending` (D1 gate on the real binary); `Bloomfall QA — dream modal visible=True text=I dreamt of ash falling like snow.` (modal rendered with GDD text); `Bloomfall QA — chose ash_snow/A ok=True rejected=None wallet_delta=20` (immediate sap_grant); `Bloomfall QA — ReadyCommand after choice ok=True rejected=None wave=3`; same trio for `backwards_voice` (modal text "I dreamt of a voice singing my name backwards.", `chose backwards_voice/B`, `extra_samples=2` in the modifiers line) and `do_you_remember` (text "I dreamt I was afraid. Do you remember that?", `chose do_you_remember/A`, `saplevel_delta=15`); `Bloomfall QA — phase=Victory wave=12 codex_entries=3 dream_choices=A,B,A`; `Bloomfall wave advance — wave 2 cleared, wave 3 active` … `wave 11 cleared, wave 12 active` (10 lines); zero `SCRIPT ERROR`/`Invalid set index`/`null instance`/`Cannot instantiate C# script`. Exit: natural 0 (`GetTree().Quit()` on Victory) preferred; 143 from the 360 s kill acceptable only if the Victory line is present | TC-09.log + TC-09.boot-patch.cs (copy of the patched Boot.cs or `git diff` of it) |
| TC-10 | AC 8 (GUI, best-effort screenshot) | gui (best-effort) | stale-assembly checklist done; Boot patched per Environment contract (a)+(b)+(c); seed 1234 | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot . > TC-10.log 2>&1 &`. While the run is early (waves 1–2 take ~30–60 s at 6× — watch TC-10.log for the `dream pending=ash_snow` line), grab `screencapture -x PROGRESS/shared/M3-005-dream-framework-three-dreams/evidence/TC-10.modal.png`. If no display is available, record the reason in TC-10.log and rely on TC-09. After the run ends, revert the patch: `git checkout -- src/Bloomfall.Game/Scenes/Boot.cs` | Screenshot shows the modal with the dream text + two option buttons (best-effort — M1-004: live screenshots work, clicks don't reach Godot; the patch auto-chooses). Log greps (same as TC-09's dream trio + Victory line) must hold regardless | TC-10.log + TC-10.modal.png (or reason-for-no-screenshot) |
| TC-11 | regression (blast radius: Sim.cs step-5b/ChooseDream/ReadyCommand gate, RunState +3 props, Run.cs wiring, CodexLog, data) | headless | stale-assembly checklist done | 1. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CheckpointTests"` (M3-003 envelope) 2. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDirectorTests"` (M3-002) 3. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachineTests"` (M3-001) 4. `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DeterminismTests"` (M3-002/M3-003 determinism pins) | Each `Passed! — Failed: 0`. The ReadyCommand DreamPending gate is additive (internal `Ready()` ungated — every multi-wave harness bypasses it by design, impl-plan D1/Risk 1); RunState growth 19→22 props is additive (no count pin); checkpoint stays schema v1 | TC-11.log |

### Probe file skeleton (TC-06)

`tests/Bloomfall.Sim.Tests/M3005CodexProbe.cs` (untracked; delete after capture):

```csharp
public class M3005CodexProbe
{
    // Copy from DreamTests.cs: RepoRoot(), AdvanceUntilPark, ArmSapLevel patterns.
    [Fact]
    public void Codex_SaveToEvidencePath()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: Path.Combine(RepoRoot(), "data"));
        var sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();
        AdvanceUntilPark(sim); sim.Ready();               // wave-1 park
        int guard = 0;
        while (sim.State.Phase != RunPhase.Victory && guard++ < 20000)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Phase == RunPhase.Tending)
            {
                if (sim.State.PendingDreamId != "")
                {
                    string option = sim.State.Wave == 2 ? "B" : "A"; // B/A/A — matches Codex_EntriesRecordedPerChoice
                    Assert.True(sim.ChooseDream(new GameCommandChooseDream(sim.State.PendingDreamId, option)).Ok);
                }
                sim.Ready();
                if (sim.State.Wave >= 5)
                    sim.State.SapLevel = sim.State.Wave == 12 ? 100 : sim.WaveSapRewards[sim.State.Wave] + 10;
            }
        }
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        Assert.Equal(3, sim.Codex!.Entries.Count);
        string dir = Path.Combine(RepoRoot(), "PROGRESS", "shared",
            "M3-005-dream-framework-three-dreams", "evidence");
        Directory.CreateDirectory(dir);
        sim.Codex.Save(Path.Combine(dir, "TC-06.codex.json"));
        Assert.True(File.Exists(Path.Combine(dir, "TC-06.codex.json")));
    }
}
```

Budget note: the probe drives 12 waves of pure sim (≤ 20 000 ticks/wave) — seconds.
The patched Godot run (TC-09) drives the same 12 waves at 6× real-time — ≤ 360 s.

## Coverage map

| AC | Cases | Notes |
|----|-------|-------|
| AC 1 data populated (3 dreams × 2 options, exact Appendix B) | TC-01 | python data assertions + SyncData parity + loader/effect-id/shape-guard test filters |
| AC 2 trigger consumption, order 2→6→10 | TC-02 (xunit pins), TC-09 (real-binary: three pending→choice cycles in order, gate=DreamPending on the first ReadyCommand at each park) | M3-002 `DreamEvents` co-existence pin in TC-02 step 3 |
| AC 3 ChooseDream legality (Tending-only, rejections) | TC-03 (all four rejection pins), TC-09 (gate=DreamPending + ok=True on the real binary) | PhaseIllegal for Scouting/Combat is xunit-only (the patched Boot parks only in Tending) |
| AC 4 effects via RunModifiers, queryable | TC-04 (six option pins + defaults), TC-09 (wallet_delta=20, saplevel_delta=15, extra_samples=2 as state deltas on the real binary) | Fertility 0.2→0.3 / GrowthStageBonus 1 are the wave-2 B option — pinned in TC-04, not exercised by the GUI run's A/B/A schedule (see Environment contract) |
| AC 5 feral cap 4 after Dream C B (queryable + pinned) | TC-05, TC-09 (modifiers line prints feralcap — stays 3 under the A/B/A schedule; the =4 pin is TC-05) | Feral consumer is M5-001 — AC is queryable-only per story-plan |
| AC 6 Codex stub + survives snapshot/restore | TC-06 (entry pins + file shape + checkpoint round-trip + on-disk stub evidence), TC-09 (`codex_entries=3` + `dream_choices=A,B,A` at Victory on the real binary) | CodexLog is a transient stub (D5) — persistence of *choices* rides RunState/checkpoint v1 (D3); `user://saves/grove.json` is M7 |
| AC 7 determinism (no RNG, identical hash) | TC-07 | Dual-run byte-identity + RNG-stream pins; M3-002/M3-003 determinism pins re-run in TC-11 step 4 |
| AC 8 DreamModal build-verify | TC-08 (build + full suites + unpatched smoke), TC-09 (modal visible=True with GDD text on the real binary via the two-frame latch), TC-10 (GUI screenshot, best-effort) | AC 8 is build-verify only per story-plan; the modal interaction is exercised mechanically through the patch's sim-API choices — real mouse clicks on the modal buttons are BACKLOG-005 territory |
| AC 9 test surface (wiring, 6 pins, feral cap, schema/referential, gating, checkpoint) | TC-01…TC-07 filters collectively = the 22 `DreamTests` (TC-04 runs the whole class) | ArchitectureTests shape guard in TC-01 |
| regression | TC-08 (full suites + smoke), TC-11 (CheckpointTests / WaveDirectorTests / PhaseStateMachineTests / DeterminismTests) | Blast radius from impl-report files-changed: Sim.cs, RunState.cs (+3 props), Run.cs, GameCommandReady.cs (+DreamPending), CodexLog.cs, DreamModal.cs/.tscn, Boot.cs, data |

Gaps / harness needs (BACKLOG-005): no `--qa-script` state dump means TC-09/TC-10 lean
on the throwaway patch's `GD.Print` lines instead of a state dump; no real mouse clicks
on the DreamModal buttons (System Events clicks never reach Godot windows — M1-004
knowledge), so button-press → `Sim.ChooseDream` is proven via the patch's identical
sim-API call path. When BACKLOG-005 lands, TC-09's log greps can become `--qa-script`
assertions and TC-10's screenshots `--qa-screenshot`.

## Out of scope

- Audio, performance/FPS, modal animation/polish (view-level M4+; D12 is build-verify).
- Real Codex UI / meta-Grove persistence `user://saves/grove.json` (M4-003/M7) — the
  stub file shape is the whole of AC 6.
- Feral mutation system consuming `FeralCap` (M5-001); Soloist Enraged params consumed
  in the boss fight (M6-001); `SporeThiefExtraSamples` consumed by wave-8 drop rules —
  all queryable/pinned only (D4); wave 8 runs leak-only in the patched drive (no kills,
  no rack draws).
- Other maps' dream scripts (Heartwood only); dream RNG streams (no RNG in dreams).
- Wave-12 boss behavior itself (soloist fight mechanics are M6-001) — wave 12 is driven
  leak-only to Victory here.
- Live player interaction (mouse clicks on modal buttons, click-to-plant during Tending)
  — BACKLOG-005 pending; the throwaway patch substitutes sim-API choices.