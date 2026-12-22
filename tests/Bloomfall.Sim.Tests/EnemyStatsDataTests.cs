using System.Text.Json;
using Bloomfall.Sim.Entities;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-003 Cycle 1 (impl-plan): husk + corruptor gain full stats in
/// data/enemies.json so waves 2–4 can spawn them. Corruptor carries the
/// `soil_poison` flag (walk-poison, GDD §10); husk is plain ground.
/// Cinderling stats stay pinned at the M0-002 values.
/// </summary>
public class EnemyStatsDataTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    [Fact]
    public void Run_LoadsHuskCorruptorStats()
    {
        Run run = new(seed: 1234);
        IReadOnlyDictionary<string, EnemyStats> stats = run.Sim.EnemyStats;

        // Husk: slow tanky ground brute (90 HP, 6 leak, 1.5 tiles/sec —
        // invented tuning pinned in the data $comment).
        Assert.True(stats.ContainsKey("husk"), "husk stats missing");
        Assert.Equal(new EnemyStats(90, 6, 1.5f, "ground"), stats["husk"]);
        Assert.False(stats["husk"].SoilPoison);

        // Corruptor: 50 HP, 3 leak, 1.5 tiles/sec, walk-poison flag on.
        Assert.True(stats.ContainsKey("corruptor"), "corruptor stats missing");
        Assert.Equal(new EnemyStats(50, 3, 1.5f, "ground", true), stats["corruptor"]);
        Assert.True(stats["corruptor"].SoilPoison);

        // Cinderling unchanged from M0-002 pins.
        Assert.Equal(new EnemyStats(20, 2, 3.0f, "ground"), stats["cinderling"]);
        Assert.False(stats["cinderling"].SoilPoison);
    }

    [Fact]
    public void Run_WaveEnemyIdsHaveStats()
    {
        // Data integrity: every enemy id used in any wave composition has
        // loaded stats (no wave can spawn a stats-less enemy).
        Run run = new(seed: 1234);
        string wavesPath = Path.Combine(GoldenDataDir, "waves", "heartwood.json");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(wavesPath));
        foreach (JsonElement wave in doc.RootElement.GetProperty("waves").EnumerateArray())
        {
            if (!wave.TryGetProperty("composition", out JsonElement comps))
                continue;
            int waveNumber = wave.GetProperty("wave").GetInt32();
            foreach (JsonElement comp in comps.EnumerateArray())
            {
                string enemyId = comp.GetProperty("enemy").GetString()!;
                Assert.True(run.Sim.EnemyStats.ContainsKey(enemyId),
                    $"wave {waveNumber}: enemy '{enemyId}' has no loaded stats");
            }
        }
    }
}