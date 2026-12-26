using System.Text.Json;
using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Waves;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-002 Cycle 2 (impl-plan) / AC 3: wave preview formatting — the HUD
/// shows the next wave (number, sap reward, pressure flag, per-vent
/// composition from <see cref="Sim.PreviewNextWave"/>) when legal: Scouting
/// + Tending per the Q3 ruling; Combat hides it (safer default). Golden
/// source: data/waves/heartwood.json waves 1/2/4, read via the RepoRoot
/// walk (not hardcoded — same pattern as HudLabelTests/EnemyMarchTests).
/// </summary>
public class WavePreviewHudTests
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

    [Fact]
    public void Preview_Scouting_Wave1()
    {
        // Fresh run is Scouting (frozen); PreviewNextWave (Sim.cs:486-488)
        // previews the armed wave 1 — the Run ctor sets Wave = 1, and the
        // Scouting branch previews State.Wave (not Wave + 1).
        Run run = new(1234, GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);
        Assert.Equal(1, run.Sim.State.Wave);

        WavePreview preview = run.Sim.PreviewNextWave();
        Assert.Equal(1, preview.WaveNumber);

        // Golden read: heartwood.json wave 1 — sap_reward 30, single vent
        // vent_north, 6 cinderlings (M0-002 pin; EnemyMarchTests shape).
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(WavesPath));
        JsonElement wave1 = doc.RootElement.GetProperty("waves").EnumerateArray()
            .First(w => w.GetProperty("wave").GetInt32() == 1);
        int sapReward = wave1.GetProperty("sap_reward").GetInt32();
        string vent = wave1.GetProperty("vent").GetString()!;
        JsonElement composition = wave1.GetProperty("composition");
        Assert.Equal(1, composition.GetArrayLength());
        string enemy = composition[0].GetProperty("enemy").GetString()!;
        int count = composition[0].GetProperty("count").GetInt32();
        Assert.Equal("cinderling", enemy);
        Assert.Equal(6, count);
        Assert.Equal(30, sapReward);
        Assert.Equal("vent_north", vent);

        // The sim preview agrees with the golden data.
        Assert.Equal(sapReward, preview.SapReward);
        Assert.False(preview.Pressure);
        VentPreview ventPreview = Assert.Single(preview.Vents);
        Assert.Equal(vent, ventPreview.VentId);
        (string EnemyId, int Count) entry = Assert.Single(ventPreview.Composition);
        Assert.Equal(enemy, entry.EnemyId);
        Assert.Equal(count, entry.Count);

        // Formatted preview (HudModel.PreviewFor — Q3: Scouting displays).
        string? text = HudModel.PreviewFor(RunPhase.Scouting, preview);
        Assert.NotNull(text);
        Assert.Contains("Wave: 1", text);
        Assert.Contains("Sap: +30", text);
        Assert.Contains("vent_north: 6 cinderling", text);
    }

    [Fact]
    public void Preview_Tending_Wave2()
    {
        // Drive wave 1 to its Tending park (tick 1296 — the leak-only completion
        // after the M1-005 interval-240 retune; the
        // HudLabelTests.Hud_PhaseLabelUpdatesOnTransition pattern). During
        // Tending State.Wave is still 1 and wave 2 arms only on Ready(), so
        // PreviewNextWave previews wave 2 (Sim.cs:488: Tending → Wave + 1);
        // wave 2's queues are fully pending pre-arm (verified: wave queues
        // release only while their wave is active).
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave(); // Boot kickoff: Scouting → Combat
        long park = 0;
        while (run.Sim.State.Phase != RunPhase.Tending)
        {
            run.Sim.Advance(TickClock.Dt);
            park = run.Sim.Tick;
        }
        Assert.Equal(1296, park);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(1, run.Sim.State.Wave); // wave 2 arms on Ready(), not park

        WavePreview preview = run.Sim.PreviewNextWave();

        // Golden read: heartwood.json wave 2 — reward 35, 8 cinderlings
        // vent_north + 2 vent_east (M2-003 split-pair pin).
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(WavesPath));
        JsonElement wave2 = doc.RootElement.GetProperty("waves").EnumerateArray()
            .First(w => w.GetProperty("wave").GetInt32() == 2);
        Assert.Equal(35, wave2.GetProperty("sap_reward").GetInt32());
        JsonElement groups = wave2.GetProperty("vent_groups");
        Assert.Equal(2, groups.GetArrayLength());
        Assert.Equal("vent_north", groups[0].GetProperty("vent").GetString());
        Assert.Equal("cinderling", groups[0].GetProperty("composition")[0].GetProperty("enemy").GetString());
        Assert.Equal(8, groups[0].GetProperty("composition")[0].GetProperty("count").GetInt32());
        Assert.Equal("vent_east", groups[1].GetProperty("vent").GetString());
        Assert.Equal("cinderling", groups[1].GetProperty("composition")[0].GetProperty("enemy").GetString());
        Assert.Equal(2, groups[1].GetProperty("composition")[0].GetProperty("count").GetInt32());

        Assert.Equal(2, preview.WaveNumber);
        Assert.Equal(35, preview.SapReward);
        Assert.False(preview.Pressure);
        Assert.Equal(2, preview.Vents.Count);
        Assert.Equal("vent_north", preview.Vents[0].VentId); // queue order = group order
        (string EnemyId, int Count) north = Assert.Single(preview.Vents[0].Composition);
        Assert.Equal("cinderling", north.EnemyId);
        Assert.Equal(8, north.Count);
        Assert.Equal("vent_east", preview.Vents[1].VentId);
        (string EnemyId, int Count) east = Assert.Single(preview.Vents[1].Composition);
        Assert.Equal("cinderling", east.EnemyId);
        Assert.Equal(2, east.Count);

        // Formatted preview (Q3: Tending displays).
        string? text = HudModel.PreviewFor(RunPhase.Tending, preview);
        Assert.NotNull(text);
        Assert.Contains("Wave: 2", text);
        Assert.Contains("Sap: +35", text);
        Assert.Contains("vent_north: 8 cinderling", text);
        Assert.Contains("vent_east: 2 cinderling", text);
    }

    [Fact]
    public void Preview_PressureFlag_Formats()
    {
        // Hand-built wave-4 record. Data pin: heartwood.json wave 4 carries
        // `pressure: true`, sap_reward 45, vent_east 8 cinderling + 3
        // corruptor (M2-003 pin). The formatted preview must render the
        // pressure flag.
        WavePreview wave4 = new(4, 45, true, new[]
        {
            new VentPreview("vent_east", new[] { ("cinderling", 8), ("corruptor", 3) }),
        });

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(WavesPath));
        JsonElement wave4Data = doc.RootElement.GetProperty("waves").EnumerateArray()
            .First(w => w.GetProperty("wave").GetInt32() == 4);
        Assert.True(wave4Data.GetProperty("pressure").GetBoolean());
        Assert.Equal(45, wave4Data.GetProperty("sap_reward").GetInt32());

        string? text = HudModel.PreviewFor(RunPhase.Scouting, wave4);
        Assert.NotNull(text);
        Assert.Contains("Wave: 4", text);
        Assert.Contains("PRESSURE", text); // pressure flag renders
        Assert.Contains("Sap: +45", text);
        Assert.Contains("vent_east: 8 cinderling, 3 corruptor", text);
    }

    [Fact]
    public void Preview_HiddenInCombat()
    {
        // Q3 ruling: the preview displays in Scouting + Tending only; Combat
        // hides it (safer default). Victory/Defeat hide likewise.
        Run run = new(1234, GoldenDataDir);
        WavePreview preview = run.Sim.PreviewNextWave(); // wave 1, Scouting

        Assert.NotNull(HudModel.PreviewFor(RunPhase.Scouting, preview));
        Assert.NotNull(HudModel.PreviewFor(RunPhase.Tending, preview));
        Assert.Null(HudModel.PreviewFor(RunPhase.Combat, preview));
        Assert.Null(HudModel.PreviewFor(RunPhase.Victory, preview));
        Assert.Null(HudModel.PreviewFor(RunPhase.Defeat, preview));
    }
}