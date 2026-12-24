diff --git a/src/Bloomfall.Game/Scenes/Boot.cs b/src/Bloomfall.Game/Scenes/Boot.cs
index e672df5..0a52555 100644
--- a/src/Bloomfall.Game/Scenes/Boot.cs
+++ b/src/Bloomfall.Game/Scenes/Boot.cs
@@ -30,6 +30,10 @@ public partial class Boot : Node2D
     // the sim's WaveScript completion owns reward → wave-advance (Sim.cs step
     // 5b). Boot only watches State.Wave changes for the log/hint beat.
     private int _lastSeenWave = 1;
+    // M3-005 QA throwaway: dream auto-choice state machine
+    private string _qaDreamPending = "";
+    private int _qaDreamFrames = 0;
+    private bool _qaVictoryLogged = false;
 
     public override void _Ready()
     {
@@ -100,7 +104,7 @@ public partial class Boot : Node2D
             }
         }
 
-        _run.Sim.Advance((float)delta);
+        for (int i = 0; i < 6; i++) _run.Sim.Advance((float)delta); // M3-005 QA throwaway: 6x speed
 
         // M2-003 Cycle 9 (Risk 4 pin): wave completion + reward grant are owned
         // by the sim (WaveScript completion, Sim.cs step 5b). Boot watches
@@ -113,6 +117,51 @@ public partial class Boot : Node2D
             _hud.ShowHint($"Wave {clearedWave} cleared — Sap banked");
         }
 
+        // M3-005 QA throwaway: gated-Ready demo + two-frame modal latch + auto-choice + Victory quit
+        if (_run.Sim.State.Phase == Bloomfall.Sim.Core.RunPhase.Tending)
+        {
+            string pending = _run.Sim.State.PendingDreamId;
+            if (pending != "" && _qaDreamPending == "")
+            {
+                var gate = _run.Sim.ReadyCommand(new GameCommandReady());
+                GD.Print($"Bloomfall QA — dream pending={pending} wave={_run.Sim.State.Wave} ReadyCommand gate={gate.Rejected} wallet={_run.Sim.State.Sap.Amount} fertility={_run.Sim.State.Fertility.Value:F3} saplevel={_run.Sim.State.SapLevel}");
+                _qaDreamPending = pending;
+                _qaDreamFrames = 0;
+            }
+            else if (_qaDreamPending != "")
+            {
+                _qaDreamFrames++;
+                if (_qaDreamFrames == 1)
+                    GD.Print($"Bloomfall QA — dream modal visible={_dreamModal.Visible} text={_dreamModal.GetNode<Label>("DreamText").Text} options=[{_dreamModal.GetNode<Button>("OptionA").Text} | {_dreamModal.GetNode<Button>("OptionB").Text}]");
+                if (_qaDreamFrames >= 2)
+                {
+                    string optionId = _qaDreamPending == "backwards_voice" ? "B" : "A";
+                    int walletBefore = _run.Sim.State.Sap.Amount;
+                    int sapLevelBefore = _run.Sim.State.SapLevel;
+                    var outcome = _run.Sim.ChooseDream(new GameCommandChooseDream(_qaDreamPending, optionId));
+                    GD.Print($"Bloomfall QA — chose {_qaDreamPending}/{optionId} ok={outcome.Ok} rejected={outcome.Rejected} wallet_delta={_run.Sim.State.Sap.Amount - walletBefore} saplevel_delta={_run.Sim.State.SapLevel - sapLevelBefore} fertility={_run.Sim.State.Fertility.Value:F3} modifiers growth={Bloomfall.Sim.Waves.RunModifiers.GrowthStageBonus} fertility_shift={Bloomfall.Sim.Waves.RunModifiers.FertilityStartShift:F2} reveal={Bloomfall.Sim.Waves.RunModifiers.RevealWave7PlusCompositions} extra_samples={Bloomfall.Sim.Waves.RunModifiers.SporeThiefExtraSamples} saplevel_bonus={Bloomfall.Sim.Waves.RunModifiers.HeartwoodSapLevelBonus} enraged={Bloomfall.Sim.Waves.RunModifiers.EnragedSoloist} hp_frac={Bloomfall.Sim.Waves.RunModifiers.SoloistStartHpFraction} rewrites={Bloomfall.Sim.Waves.RunModifiers.SoloistRewriteCount} payout={Bloomfall.Sim.Waves.RunModifiers.SoloistSeedPayout} feralcap={Bloomfall.Sim.Waves.RunModifiers.FeralCap}");
+                    var ready = _run.Sim.ReadyCommand(new GameCommandReady());
+                    GD.Print($"Bloomfall QA — ReadyCommand after choice ok={ready.Ok} rejected={ready.Rejected} wave={_run.Sim.State.Wave}");
+                    if (ready.Ok && _run.Sim.State.Wave >= 5)
+                        _run.Sim.State.SapLevel = _run.Sim.State.Wave == 12 ? 100 : _run.Sim.WaveSapRewards[_run.Sim.State.Wave] + 10;
+                    _qaDreamPending = "";
+                }
+            }
+            else
+            {
+                var ready = _run.Sim.ReadyCommand(new GameCommandReady());
+                GD.Print($"Bloomfall QA — auto-ready wave={_run.Sim.State.Wave} ok={ready.Ok} rejected={ready.Rejected}");
+                if (ready.Ok && _run.Sim.State.Wave >= 5)
+                    _run.Sim.State.SapLevel = _run.Sim.State.Wave == 12 ? 100 : _run.Sim.WaveSapRewards[_run.Sim.State.Wave] + 10;
+            }
+        }
+        if (_run.Sim.State.Phase == Bloomfall.Sim.Core.RunPhase.Victory && !_qaVictoryLogged)
+        {
+            _qaVictoryLogged = true;
+            GD.Print($"Bloomfall QA — phase=Victory wave={_run.Sim.State.Wave} codex_entries={_run.Sim.Codex?.Entries.Count ?? -1} dream_choices={string.Join(",", _run.Sim.State.DreamChoices)}");
+            GetTree().Quit();
+        }
+
         // AC 6: one log line per 60-tick crossing (CI godot-boot greps for it).
         long tick = _run.Sim.Tick;
         if (tick / 60 > _lastLoggedTick / 60)
