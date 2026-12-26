using System.Text.Json;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-002 Cycle 2 (AC 1/2): the wave table in data/waves/heartwood.json now
/// carries all 12 Heartwood waves. Waves 1–4 keep their M2-003 pinned shapes
/// (wave 2 split-pair Risk-1 pin: 8 vent_north singles + 2 vent_east pairs at
/// dues 180/210); waves 5–12 are scripted compositions (GDD Appendix B) with
/// the tuned reward curve 30/35/40/45/50/55/60/65/70/80/90 (wave 5→11 re-tuned
/// from the old linear 30+(w−1)×6 ladder), pressure flags on waves 4/8/10 and
/// dream triggers on waves 2/6/10 (GDD Dreams table). Wave 12 (soloist boss)
/// carries no sap_reward — wave-12 completion goes to Victory, not Tending.
/// Vent convention (invented tuning, $comment): N+E waves alternate N→E,
/// interval 30 everywhere, dues = start_due + i × 30 (0-indexed); multi-type
/// waves use separate vent_groups with chained start_due because the loader
/// restarts dues per composition entry within a group.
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

    /// <summary>Dues derived from a vent group: per composition entry, dues are
    /// start_due + i × interval (0-indexed, the wave-1 convention). Groups may
    /// carry multiple composition entries (waves 5–12 chain them via separate
    /// groups, but the loader restarts dues per entry, so this helper walks
    /// entries in order and concatenates their dues).</summary>
    private static int[] Dues(JsonElement group)
    {
        int start = group.GetProperty("start_due").GetInt32();
        int interval = group.GetProperty("spawn_interval_ticks").GetInt32();
        var dues = new List<int>();
        foreach (JsonElement comp in group.GetProperty("composition").EnumerateArray())
        {
            int count = comp.GetProperty("count").GetInt32();
            for (int i = 0; i < count; i++)
                dues.Add(start + i * interval);
        }
        return dues.ToArray();
    }

    private static void AssertGroup(JsonElement group, string vent, int startDue, int interval,
        (string Enemy, int Count) entry, params int[] expectedDues)
    {
        Assert.Equal(vent, group.GetProperty("vent").GetString());
        Assert.Equal(startDue, group.GetProperty("start_due").GetInt32());
        Assert.Equal(interval, group.GetProperty("spawn_interval_ticks").GetInt32());
        JsonElement[] comps = group.GetProperty("composition").EnumerateArray().ToArray();
        Assert.Single(comps); // every wave 2–12 group carries exactly one enemy type
        Assert.Equal(entry.Enemy, comps[0].GetProperty("enemy").GetString());
        Assert.Equal(entry.Count, comps[0].GetProperty("count").GetInt32());
        Assert.Equal(expectedDues, Dues(group));
    }

    [Fact]
    public void Run_LoadsWaves2To4_FromData()
    {
        using JsonDocument doc = GoldenWaves();

        // Wave 1 (M0-002 shape, M1-005 pacing retune: 6 × cinderling from
        // vent_north every 240 ticks, +30 Sap — interval 30 → 240 makes the
        // re-tuned 5.0 t/s march killable by the root-ring thorn belt).
        JsonElement wave1 = Wave(doc, 1);
        Assert.Equal(30, wave1.GetProperty("sap_reward").GetInt32());
        Assert.Equal("vent_north", wave1.GetProperty("vent").GetString());
        Assert.Equal(240, wave1.GetProperty("spawn_interval_ticks").GetInt32());
        JsonElement comp1 = Assert.Single(wave1.GetProperty("composition").EnumerateArray());
        Assert.Equal("cinderling", comp1.GetProperty("enemy").GetString());
        Assert.Equal(6, comp1.GetProperty("count").GetInt32());

        // Wave 2 (M1-005 retune): 10 cinderlings — 8 vent_north at dues
        // 0/60/…/420 (interval 30 → 60, the 3-leak budget at 5.0 t/s) +
        // 2 vent_east at dues 180/210 (unchanged); sap_reward 35; dream.
        JsonElement wave2 = Wave(doc, 2);
        Assert.Equal(35, wave2.GetProperty("sap_reward").GetInt32());
        Assert.True(wave2.GetProperty("dream").GetBoolean());
        JsonElement[] groups2 = wave2.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, groups2.Length);
        AssertGroup(groups2[0], "vent_north", 0, 60, ("cinderling", 8), 0, 60, 120, 180, 240, 300, 360, 420);
        AssertGroup(groups2[1], "vent_east", 180, 30, ("cinderling", 2), 180, 210);

        // Wave 3: 6 vent_north cinderlings dues 0/30/…/150 + 4 vent_north husks
        // dues 180/210/240/270; sap_reward 40.
        JsonElement wave3 = Wave(doc, 3);
        Assert.Equal(40, wave3.GetProperty("sap_reward").GetInt32());
        JsonElement[] groups3 = wave3.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, groups3.Length);
        AssertGroup(groups3[0], "vent_north", 0, 30, ("cinderling", 6), 0, 30, 60, 90, 120, 150);
        AssertGroup(groups3[1], "vent_north", 180, 30, ("husk", 4), 180, 210, 240, 270);

        // Wave 4: 8 vent_east cinderlings dues 0/30/…/210 + 3 vent_east
        // corruptors dues 240/270/300; pressure: true; sap_reward 45.
        JsonElement wave4 = Wave(doc, 4);
        Assert.Equal(45, wave4.GetProperty("sap_reward").GetInt32());
        Assert.True(wave4.GetProperty("pressure").GetBoolean());
        JsonElement[] groups4 = wave4.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, groups4.Length);
        AssertGroup(groups4[0], "vent_east", 0, 30, ("cinderling", 8), 0, 30, 60, 90, 120, 150, 180, 210);
        AssertGroup(groups4[1], "vent_east", 240, 30, ("corruptor", 3), 240, 270, 300);

        // $comment documents the invented dues/interval pattern (wave-1's
        // 30-tick interval extended) and the split-pair reading (Risk 1 pin).
        string comment = doc.RootElement.GetProperty("$comment").GetString()!;
        Assert.Contains("pair", comment, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("30", comment);
    }

    [Fact]
    public void Run_LoadsWaves5To12_FromData()
    {
        using JsonDocument doc = GoldenWaves();

        // Wave 5: 10 ash_moth vent_north dues 0–270 + 4 cinderling vent_east
        // dues 300–390; sap_reward 50.
        JsonElement wave5 = Wave(doc, 5);
        Assert.Equal(50, wave5.GetProperty("sap_reward").GetInt32());
        JsonElement[] g5 = wave5.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, g5.Length);
        AssertGroup(g5[0], "vent_north", 0, 30, ("ash_moth", 10), 0, 30, 60, 90, 120, 150, 180, 210, 240, 270);
        AssertGroup(g5[1], "vent_east", 300, 30, ("cinderling", 4), 300, 330, 360, 390);

        // Wave 6: 8 husk vent_north dues 0–210 + 6 cinderling vent_north
        // dues 240–390; sap_reward 55; dream.
        JsonElement wave6 = Wave(doc, 6);
        Assert.Equal(55, wave6.GetProperty("sap_reward").GetInt32());
        Assert.True(wave6.GetProperty("dream").GetBoolean());
        JsonElement[] g6 = wave6.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(2, g6.Length);
        AssertGroup(g6[0], "vent_north", 0, 30, ("husk", 8), 0, 30, 60, 90, 120, 150, 180, 210);
        AssertGroup(g6[1], "vent_north", 240, 30, ("cinderling", 6), 240, 270, 300, 330, 360, 390);

        // Wave 7: 5 burrower vent_east dues 0–120 + 6 cinderling vent_east
        // dues 150–300 + 2 husk vent_east dues 330/360; sap_reward 60.
        JsonElement wave7 = Wave(doc, 7);
        Assert.Equal(60, wave7.GetProperty("sap_reward").GetInt32());
        JsonElement[] g7 = wave7.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(3, g7.Length);
        AssertGroup(g7[0], "vent_east", 0, 30, ("burrower", 5), 0, 30, 60, 90, 120);
        AssertGroup(g7[1], "vent_east", 150, 30, ("cinderling", 6), 150, 180, 210, 240, 270, 300);
        AssertGroup(g7[2], "vent_east", 330, 30, ("husk", 2), 330, 360);

        // Wave 8: 4 spore_thief vent_north dues 0–90 + 8 cinderling vent_east
        // dues 120–330 + 3 husk vent_north dues 360/390/420; sap_reward 65;
        // pressure.
        JsonElement wave8 = Wave(doc, 8);
        Assert.Equal(65, wave8.GetProperty("sap_reward").GetInt32());
        Assert.True(wave8.GetProperty("pressure").GetBoolean());
        JsonElement[] g8 = wave8.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(3, g8.Length);
        AssertGroup(g8[0], "vent_north", 0, 30, ("spore_thief", 4), 0, 30, 60, 90);
        AssertGroup(g8[1], "vent_east", 120, 30, ("cinderling", 8), 120, 150, 180, 210, 240, 270, 300, 330);
        AssertGroup(g8[2], "vent_north", 360, 30, ("husk", 3), 360, 390, 420);

        // Wave 9: 12 cinderling vent_north dues 0–330 + 6 husk vent_east
        // dues 360–510 + 4 ash_moth vent_north dues 540–630; sap_reward 70.
        JsonElement wave9 = Wave(doc, 9);
        Assert.Equal(70, wave9.GetProperty("sap_reward").GetInt32());
        JsonElement[] g9 = wave9.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(3, g9.Length);
        AssertGroup(g9[0], "vent_north", 0, 30, ("cinderling", 12), 0, 30, 60, 90, 120, 150, 180, 210, 240, 270, 300, 330);
        AssertGroup(g9[1], "vent_east", 360, 30, ("husk", 6), 360, 390, 420, 450, 480, 510);
        AssertGroup(g9[2], "vent_north", 540, 30, ("ash_moth", 4), 540, 570, 600, 630);

        // Wave 10: 6 corruptor vent_north dues 0–150 + 5 burrower vent_east
        // dues 180–300 + 8 ash_moth vent_north dues 330–540; sap_reward 80;
        // pressure; dream.
        JsonElement wave10 = Wave(doc, 10);
        Assert.Equal(80, wave10.GetProperty("sap_reward").GetInt32());
        Assert.True(wave10.GetProperty("pressure").GetBoolean());
        Assert.True(wave10.GetProperty("dream").GetBoolean());
        JsonElement[] g10 = wave10.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(3, g10.Length);
        AssertGroup(g10[0], "vent_north", 0, 30, ("corruptor", 6), 0, 30, 60, 90, 120, 150);
        AssertGroup(g10[1], "vent_east", 180, 30, ("burrower", 5), 180, 210, 240, 270, 300);
        AssertGroup(g10[2], "vent_north", 330, 30, ("ash_moth", 8), 330, 360, 390, 420, 450, 480, 510, 540);

        // Wave 11: 10 husk vent_north dues 0–270 + 8 cinderling vent_east
        // dues 300–510 + 5 ash_moth vent_north dues 540–660 + 2 corruptor
        // vent_east dues 690/720; sap_reward 90.
        JsonElement wave11 = Wave(doc, 11);
        Assert.Equal(90, wave11.GetProperty("sap_reward").GetInt32());
        JsonElement[] g11 = wave11.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(4, g11.Length);
        AssertGroup(g11[0], "vent_north", 0, 30, ("husk", 10), 0, 30, 60, 90, 120, 150, 180, 210, 240, 270);
        AssertGroup(g11[1], "vent_east", 300, 30, ("cinderling", 8), 300, 330, 360, 390, 420, 450, 480, 510);
        AssertGroup(g11[2], "vent_north", 540, 30, ("ash_moth", 5), 540, 570, 600, 630, 660);
        AssertGroup(g11[3], "vent_east", 690, 30, ("corruptor", 2), 690, 720);

        // Wave 12 (boss): 1 soloist vent_north due 0 + 8 cinderling vent_east
        // dues 300–510 + 8 cinderling vent_east dues 540–750 (boss-entrance
        // anchor: squad 1 at 300, squad 2 at 540). No sap_reward — wave-12
        // completion goes to Victory (C6), not a Tending park + reward.
        JsonElement wave12 = Wave(doc, 12);
        Assert.False(wave12.TryGetProperty("sap_reward", out _));
        JsonElement[] g12 = wave12.GetProperty("vent_groups").EnumerateArray().ToArray();
        Assert.Equal(3, g12.Length);
        AssertGroup(g12[0], "vent_north", 0, 30, ("soloist", 1), 0);
        AssertGroup(g12[1], "vent_east", 300, 30, ("cinderling", 8), 300, 330, 360, 390, 420, 450, 480, 510);
        AssertGroup(g12[2], "vent_east", 540, 30, ("cinderling", 8), 540, 570, 600, 630, 660, 690, 720, 750);
    }

    [Fact]
    public void RewardCurve_ExactAppendixB()
    {
        using JsonDocument doc = GoldenWaves();

        // GDD Appendix B tuned curve: waves 1–4 unchanged, waves 5–11 re-tuned
        // down from the old linear 30+(w−1)×6 ladder (54/60/66/72/78/84/90 →
        // 50/55/60/65/70/80/90), wave 12 absent (Victory, no reward).
        int[] expected = { 30, 35, 40, 45, 50, 55, 60, 65, 70, 80, 90 };
        for (int w = 1; w <= 11; w++)
        {
            JsonElement wave = Wave(doc, w);
            Assert.True(wave.TryGetProperty("sap_reward", out JsonElement reward),
                $"wave {w} missing sap_reward");
            Assert.Equal(expected[w - 1], reward.GetInt32());
        }
        Assert.False(Wave(doc, 12).TryGetProperty("sap_reward", out _));
    }

    [Fact]
    public void PressureFlags_Waves4810()
    {
        using JsonDocument doc = GoldenWaves();
        var pressured = new HashSet<int>();
        foreach (JsonElement wave in doc.RootElement.GetProperty("waves").EnumerateArray())
        {
            if (wave.TryGetProperty("pressure", out JsonElement p) && p.GetBoolean())
                pressured.Add(wave.GetProperty("wave").GetInt32());
        }
        Assert.Equal(new[] { 4, 8, 10 }, pressured.OrderBy(w => w).ToArray());
    }

    [Fact]
    public void DreamTriggers_Waves2610()
    {
        using JsonDocument doc = GoldenWaves();
        var dreamers = new HashSet<int>();
        foreach (JsonElement wave in doc.RootElement.GetProperty("waves").EnumerateArray())
        {
            if (wave.TryGetProperty("dream", out JsonElement d) && d.GetBoolean())
                dreamers.Add(wave.GetProperty("wave").GetInt32());
        }
        Assert.Equal(new[] { 2, 6, 10 }, dreamers.OrderBy(w => w).ToArray());
    }

    [Fact]
    public void ReferentialIntegrity_WaveTable()
    {
        using JsonDocument doc = GoldenWaves();
        using JsonDocument enemies = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(GoldenDataDir, "enemies.json")));
        using JsonDocument map = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(GoldenDataDir, "maps", "heartwood.json")));

        // Enemy stat rows keyed by id, with the full stat triple (the
        // "silently skipped spawn" trap: Run.cs drops entries lacking any of
        // hp/leak_damage/speed_tiles_per_sec).
        var enemyStats = new HashSet<string>();
        foreach (JsonElement e in enemies.RootElement.GetProperty("enemies").EnumerateArray())
        {
            if (e.TryGetProperty("hp", out _) && e.TryGetProperty("leak_damage", out _)
                && e.TryGetProperty("speed_tiles_per_sec", out _))
                enemyStats.Add(e.GetProperty("id").GetString()!);
        }

        var ventIds = new HashSet<string>();
        foreach (JsonElement v in map.RootElement.GetProperty("vents").EnumerateArray())
            ventIds.Add(v.GetProperty("id").GetString()!);

        int waveCount = 0;
        foreach (JsonElement wave in doc.RootElement.GetProperty("waves").EnumerateArray())
        {
            waveCount++;
            int waveNumber = wave.GetProperty("wave").GetInt32();

            // Collect every enemy id + vent id this wave uses.
            var enemyIds = new List<string>();
            var waveVents = new List<string>();
            if (wave.TryGetProperty("composition", out JsonElement legacyComps))
            {
                foreach (JsonElement c in legacyComps.EnumerateArray())
                    enemyIds.Add(c.GetProperty("enemy").GetString()!);
                waveVents.Add(wave.GetProperty("vent").GetString()!);
            }
            if (wave.TryGetProperty("vent_groups", out JsonElement groups))
            {
                foreach (JsonElement g in groups.EnumerateArray())
                {
                    waveVents.Add(g.GetProperty("vent").GetString()!);
                    foreach (JsonElement c in g.GetProperty("composition").EnumerateArray())
                        enemyIds.Add(c.GetProperty("enemy").GetString()!);
                }
            }

            foreach (string enemyId in enemyIds)
                Assert.True(enemyStats.Contains(enemyId),
                    $"wave {waveNumber}: enemy '{enemyId}' has no stat row in data/enemies.json");
            foreach (string ventId in waveVents)
                Assert.True(ventIds.Contains(ventId),
                    $"wave {waveNumber}: vent '{ventId}' missing from data/maps/heartwood.json");

            // vents_by_wave agrees with the wave's vent groups (set equality).
            JsonElement ventsByWave = doc.RootElement.GetProperty("vents_by_wave");
            Assert.True(ventsByWave.TryGetProperty(waveNumber.ToString(), out JsonElement listed),
                $"vents_by_wave missing wave {waveNumber}");
            var expected = new HashSet<string>(waveVents);
            foreach (JsonElement v in listed.EnumerateArray())
                Assert.True(expected.Remove(v.GetString()!),
                    $"wave {waveNumber}: vents_by_wave lists unknown vent '{v.GetString()}'");
            Assert.Empty(expected); // every wave vent is listed
        }
        Assert.Equal(12, waveCount); // AC 1: the full Heartwood table
    }

    [Fact]
    public void VentsByWave_CoversWaves1To12()
    {
        using JsonDocument doc = GoldenWaves();
        JsonElement vents = doc.RootElement.GetProperty("vents_by_wave");

        // Expected vent lists per wave (from vent_groups / legacy vent):
        // 1: N; 2: N+E; 3: N; 4: E; 5: N+E; 6: N; 7: E; 8: N+E; 9: N+E;
        // 10: N+E; 11: N+E; 12: N+E.
        string[][] expected =
        {
            new[] { "vent_north" },
            new[] { "vent_north", "vent_east" },
            new[] { "vent_north" },
            new[] { "vent_east" },
            new[] { "vent_north", "vent_east" },
            new[] { "vent_north" },
            new[] { "vent_east" },
            new[] { "vent_north", "vent_east" },
            new[] { "vent_north", "vent_east" },
            new[] { "vent_north", "vent_east" },
            new[] { "vent_north", "vent_east" },
            new[] { "vent_north", "vent_east" },
        };
        for (int w = 1; w <= 12; w++)
        {
            string[] actual = vents.GetProperty(w.ToString()).EnumerateArray()
                .Select(v => v.GetString()!).ToArray();
            Assert.Equal(expected[w - 1], actual);
        }
    }
}