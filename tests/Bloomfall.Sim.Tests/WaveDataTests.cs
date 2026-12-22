using System.Text.Json;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-003 Cycle 5 (AC 5): the wave table in data/waves/heartwood.json carries
/// the pinned waves 2–4 shapes (story-plan AC 5 / Risk 1 split-pair pin:
/// wave 2 = 10 cinderlings = 6 vent_north singles at dues 0–150 + 2 pairs
/// released same-tick from vent_east at dues 180/210). Waves 2–4 use the new
/// `vent_groups` key shape; wave 1 keeps the legacy single-`vent` shape
/// (M0-002 regression guard); waves 5–11 stay sap-only placeholders.
/// </summary>
public class WaveDataTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    private static JsonDocument GoldenWaves() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenDataDir, "waves", "heartwood.json")));

    private static JsonElement Wave(JsonDocument doc, int n) =>
        doc.RootElement.GetProperty("waves").EnumerateArray()
            .First(w => w.GetProperty("wave").GetInt32() == n);

    /// <summary>Dues derived from a vent group: start_due + i × interval per
    /// composition entry (wave-1's 0-indexed convention extended, impl-plan
    /// Cycle 5). All groups here carry a single composition entry.</summary>
    private static int[] Dues(JsonElement group)
    {
        int start = group.GetProperty("start_due").GetInt32();
        int interval = group.GetProperty("spawn_interval_ticks").GetInt32();
        int count = group.GetProperty("composition").EnumerateArray()
            .Sum(c => c.GetProperty("count").GetInt32());
        return Enumerable.Range(0, count).Select(i => start + i * interval).ToArray();
    }

    private static void AssertGroup(JsonElement group, string vent, int startDue, int interval,
        string enemy, int count, params int[] expectedDues)
    {
        Assert.Equal(vent, group.GetProperty("vent").GetString());
        Assert.Equal(startDue, group.GetProperty("start_due").GetInt32());
        Assert.Equal(interval, group.GetProperty("spawn_interval_ticks").GetInt32());
        JsonElement comp = Assert.Single(group.GetProperty("composition").EnumerateArray());
        Assert.Equal(enemy, comp.GetProperty("enemy").GetString());
        Assert.Equal(count, comp.GetProperty("count").GetInt32());
        Assert.Equal(expectedDues, Dues(group));
    }

    [Fact]
    public void Run_LoadsWaves2To4_FromData()
    {
        using JsonDocument doc = GoldenWaves();

        // Wave 1 unchanged (regression guard, M0-002: 6 × cinderling from
        // vent_north every 30 ticks, +30 Sap).
        JsonElement wave1 = Wave(doc, 1);
        Assert.Equal(30, wave1.GetProperty("sap_reward").GetInt32());
        Assert.Equal("vent_north", wave1.GetProperty("vent").GetString());
        Assert.Equal(30, wave1.GetProperty("spawn_interval_ticks").GetInt32());
        JsonElement comp1 = Assert.Single(wave1.GetProperty("composition").EnumerateArray());
        Assert.Equal("cinderling", comp1.GetProperty("enemy").GetString());
        Assert.Equal(6, comp1.GetProperty("count").GetInt32());

        // Wave 2: 10 cinderlings — 8 vent_north at dues 0/30/…/210 (the 6
        // singles + 2 pair-members) + 2 vent_east at dues 180/210 (the pairs
        // release same-tick, story-plan Risk 1 pin); sap_reward 35.
        JsonElement wave2 = Wave(doc, 2);
        Assert.Equal(35, wave2.GetProperty("sap_reward").GetInt32());
        JsonElement[] groups2 = wave2.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, groups2.Length);
        AssertGroup(groups2[0], "vent_north", 0, 30, "cinderling", 8, 0, 30, 60, 90, 120, 150, 180, 210);
        AssertGroup(groups2[1], "vent_east", 180, 30, "cinderling", 2, 180, 210);

        // Wave 3: 6 vent_north cinderlings dues 0/30/…/150 + 4 vent_north husks
        // dues 180/210/240/270; sap_reward 40.
        JsonElement wave3 = Wave(doc, 3);
        Assert.Equal(40, wave3.GetProperty("sap_reward").GetInt32());
        JsonElement[] groups3 = wave3.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, groups3.Length);
        AssertGroup(groups3[0], "vent_north", 0, 30, "cinderling", 6, 0, 30, 60, 90, 120, 150);
        AssertGroup(groups3[1], "vent_north", 180, 30, "husk", 4, 180, 210, 240, 270);

        // Wave 4: 8 vent_east cinderlings dues 0/30/…/210 + 3 vent_east
        // corruptors dues 240/270/300; pressure: true; sap_reward 45.
        JsonElement wave4 = Wave(doc, 4);
        Assert.Equal(45, wave4.GetProperty("sap_reward").GetInt32());
        Assert.True(wave4.GetProperty("pressure").GetBoolean());
        JsonElement[] groups4 = wave4.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, groups4.Length);
        AssertGroup(groups4[0], "vent_east", 0, 30, "cinderling", 8, 0, 30, 60, 90, 120, 150, 180, 210);
        AssertGroup(groups4[1], "vent_east", 240, 30, "corruptor", 3, 240, 270, 300);

        // Waves 5–11 stay sap-only placeholders (linear 30→90, no composition).
        for (int w = 5; w <= 11; w++)
        {
            JsonElement wave = Wave(doc, w);
            Assert.False(wave.TryGetProperty("vent_groups", out _));
            Assert.False(wave.TryGetProperty("vent", out _));
            Assert.False(wave.TryGetProperty("composition", out _));
            Assert.Equal(30 + (w - 1) * 6, wave.GetProperty("sap_reward").GetInt32());
        }

        // vents_by_wave populated for waves 1–4 (1: N; 2: N+E; 3: N; 4: E).
        JsonElement vents = doc.RootElement.GetProperty("vents_by_wave");
        Assert.Equal(new[] { "vent_north" }, vents.GetProperty("1").EnumerateArray().Select(v => v.GetString()!).ToArray());
        Assert.Equal(new[] { "vent_north", "vent_east" }, vents.GetProperty("2").EnumerateArray().Select(v => v.GetString()!).ToArray());
        Assert.Equal(new[] { "vent_north" }, vents.GetProperty("3").EnumerateArray().Select(v => v.GetString()!).ToArray());
        Assert.Equal(new[] { "vent_east" }, vents.GetProperty("4").EnumerateArray().Select(v => v.GetString()!).ToArray());

        // $comment documents the invented dues/interval pattern (wave-1's
        // 30-tick interval extended) and the split-pair reading (Risk 1 pin).
        string comment = doc.RootElement.GetProperty("$comment").GetString()!;
        Assert.Contains("pair", comment, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("30", comment);
    }
}