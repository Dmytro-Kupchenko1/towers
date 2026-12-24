using System.Text.Json;
using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-002 Cycle 6 (impl-plan) / AC 7: Victory/Defeat overlay mapping —
/// read-only <see cref="RunPhase"/> projections. Pure phase→overlay mapping
/// (Q4 ruling: pinned purely + hand-built sim / direct phase set; the sim
/// transitions themselves are already tested — M3-002 AC 6 terminality,
/// Sim.cs:1156-1158; Sim step 6 Defeat, Sim.cs:1182-1183). Golden source:
/// data/waves/heartwood.json wave 12 (no sap_reward — backs the Victory pin),
/// read via the RepoRoot walk (same pattern as WavePreviewHudTests).
/// Godot overlay panels + the back action (ReloadCurrentScene, Q6) are Cycle 7
/// wiring — this file pins the pure core only (zero scene tree, M0-003).
/// </summary>
public class OverlayHudTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    private static string WavesPath => Path.Combine(GoldenDataDir, "waves", "heartwood.json");

    /// <summary>
    /// PhaseStateMachineTests.MakeRun pattern (PhaseStateMachineTests.cs:36):
    /// leak-only Combat run on the golden map — wave 1 armed, trickle zeroed
    /// so completions are wallet-isolated (M1-001 knowledge #2).
    /// </summary>
    private static Run MakeRun()
    {
        Run run = new(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        run.Sim.SapTricklePerSecond = 0; // isolate completions from trickle
        return run;
    }

    [Fact]
    public void Overlay_PhaseMapping()
    {
        // Pure phase→overlay mapping (Q4): the three non-terminal phases show
        // no overlay; the two terminal phases each map to their overlay.
        Assert.Equal(HudModel.OverlayKind.None, HudModel.OverlayFor(RunPhase.Scouting).Kind);
        Assert.Equal(HudModel.OverlayKind.None, HudModel.OverlayFor(RunPhase.Combat).Kind);
        Assert.Equal(HudModel.OverlayKind.None, HudModel.OverlayFor(RunPhase.Tending).Kind);
        Assert.Equal(HudModel.OverlayKind.Victory, HudModel.OverlayFor(RunPhase.Victory).Kind);
        Assert.Equal(HudModel.OverlayKind.Defeat, HudModel.OverlayFor(RunPhase.Defeat).Kind);

        // Terminal overlays carry title/body strings (GREEN supplies them;
        // the kind alone does not pin the panel content).
        HudModel.Overlay victory = HudModel.OverlayFor(RunPhase.Victory);
        Assert.False(string.IsNullOrWhiteSpace(victory.Title));
        Assert.False(string.IsNullOrWhiteSpace(victory.Body));
        HudModel.Overlay defeat = HudModel.OverlayFor(RunPhase.Defeat);
        Assert.False(string.IsNullOrWhiteSpace(defeat.Title));
        Assert.False(string.IsNullOrWhiteSpace(defeat.Body));
    }

    [Fact]
    public void Overlay_Defeat_DrainsSapLevel()
    {
        // Sim-driven: in Combat with SapLevel drained to 0, one tick's Sim
        // step 6 (Sim.cs:1182-1183, `SapLevel <= 0 → Phase = Defeat`) flips
        // the phase; the overlay then maps to Defeat. Evaluation note 4: with
        // MakeRun (Combat, Wave=1, trickle zeroed) this fires regardless of
        // wave-1 completion state — step 6 sits after the completion step.
        Run run = MakeRun();
        run.Sim.State.SapLevel = 0;
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase); // sanity: still Combat pre-tick

        run.Sim.Advance(TickClock.Dt); // one tick

        Assert.Equal(RunPhase.Defeat, run.Sim.State.Phase); // Sim step 6
        Assert.Equal(HudModel.OverlayKind.Defeat, HudModel.OverlayFor(run.Sim.State.Phase).Kind);
    }

    [Fact]
    public void Overlay_Victory_PhasePin()
    {
        // Q4 ruling: hand-built pin — RunState.Phase is settable
        // (RunState.cs:14, default Scouting). Wave-12 terminality itself is
        // already sim-tested (Sim.cs:1156-1158, M3-002 AC 6) — no full
        // 12-wave run needed; set the phase directly and project.
        Run run = new(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase); // default pin

        run.Sim.State.Phase = RunPhase.Victory;
        Assert.Equal(RunPhase.Victory, run.Sim.State.Phase);
        Assert.Equal(HudModel.OverlayKind.Victory, HudModel.OverlayFor(run.Sim.State.Phase).Kind);
    }

    [Fact]
    public void Overlay_Wave12_NoReward_Pin()
    {
        // Golden data read: heartwood.json wave 12 carries NO sap_reward —
        // Victory is a terminal phase, not a Tending park, which backs the
        // hand-built Victory pin (Sim.cs:1151-1158: the last scripted wave
        // lands Victory via the table-driven HasWave(wave + 1) terminality;
        // GrantWaveReward is a safe no-op for wave 12, absent from
        // WaveSapRewards).
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(WavesPath));
        JsonElement[] waves = doc.RootElement.GetProperty("waves").EnumerateArray().ToArray();
        Assert.Equal(12, waves.Length); // wave 12 is the last scripted wave (terminality)

        JsonElement wave12 = waves.Single(w => w.GetProperty("wave").GetInt32() == 12);
        Assert.False(wave12.TryGetProperty("sap_reward", out _)); // Victory, not Tending park

        // Contrast: waves 1–11 all carry sap_reward — wave 12 is the sole
        // exception (otherwise the missing-key pin would be a parsing bug).
        foreach (JsonElement wave in waves)
        {
            if (wave.GetProperty("wave").GetInt32() != 12)
                Assert.True(wave.TryGetProperty("sap_reward", out _),
                    $"wave {wave.GetProperty("wave").GetInt32()} missing sap_reward");
        }
    }
}