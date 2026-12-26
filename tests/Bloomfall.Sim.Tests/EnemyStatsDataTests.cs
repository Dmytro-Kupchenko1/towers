using System.Text.Json;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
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
        // invented tuning pinned in the data $comment). M3-004 adds
        // armor 3 + §6.1 sample pair (spit / rootlock).
        Assert.True(stats.ContainsKey("husk"), "husk stats missing");
        Assert.Equal(new EnemyStats(90, 6, 1.5f, "ground", false, 3, false, "spit", "rootlock"),
            stats["husk"]);
        Assert.False(stats["husk"].SoilPoison);

        // Corruptor: 50 HP, 3 leak, 1.5 tiles/sec, walk-poison flag on.
        Assert.True(stats.ContainsKey("corruptor"), "corruptor stats missing");
        Assert.Equal(new EnemyStats(50, 3, 1.5f, "ground", true, 0, false, "spit", "leech"),
            stats["corruptor"]);
        Assert.True(stats["corruptor"].SoilPoison);

        // Cinderling: M1-005 re-tune — speed 3.0 → 5.0 t/s (the only stat
        // moved; hp/leak/movement/sample keys unchanged from M0-002 pins).
        Assert.Equal(new EnemyStats(20, 2, 5.0f, "ground", false, 0, false, "thorn", "lash"),
            stats["cinderling"]);
        Assert.False(stats["cinderling"].SoilPoison);
    }

    [Fact]
    public void Run_LoadsWave5To12EnemyStats()
    {
        // M3-002 C1 (AC 1): waves 5–12 spawn enemies that currently have no
        // stat rows in data/enemies.json — Run.cs silently skips stat-less
        // ids, so these four MUST carry full stats or the waves spawn nothing.
        Run run = new(seed: 1234);
        IReadOnlyDictionary<string, EnemyStats> stats = run.Sim.EnemyStats;

        // Ash moth: fast flyer (3.5 tiles/sec — fastest in the roster),
        // 25 HP / 3 leak. M3-004 adds §6.1 sample pair (hum / lure).
        Assert.True(stats.ContainsKey("ash_moth"), "ash_moth stats missing");
        Assert.Equal(new EnemyStats(25, 3, 3.5f, "flying", false, 0, false, "hum", "lure"),
            stats["ash_moth"]);
        Assert.False(stats["ash_moth"].SoilPoison);

        // Burrower: burrow movement, 40 HP / 4 leak / 2.0 tiles/sec.
        Assert.True(stats.ContainsKey("burrower"), "burrower stats missing");
        Assert.Equal(new EnemyStats(40, 4, 2.0f, "burrower", false, 0, false, "rootlock", "eye"),
            stats["burrower"]);
        Assert.False(stats["burrower"].SoilPoison);

        // Spore thief: fastest ground unit (4.0 tiles/sec), 30 HP / 2 leak,
        // organ-stealer flag on (M3-004).
        Assert.True(stats.ContainsKey("spore_thief"), "spore_thief stats missing");
        Assert.Equal(new EnemyStats(30, 2, 4.0f, "ground", false, 0, true, "lure", "beacon"),
            stats["spore_thief"]);
        Assert.False(stats["spore_thief"].SoilPoison);

        // Soloist: wave-12 boss — tankiest (300 HP), heaviest leak (25),
        // slowest (1.0 tiles/sec). M3a-004 Cycle 1 flips movement to "boss"
        // and pins the boss payout flags (IsBoss, death_compost 60,
        // corpse_members 3); full behaviors land M6.
        Assert.True(stats.ContainsKey("soloist"), "soloist stats missing");
        Assert.Equal(new EnemyStats(300, 25, 1.0f, "boss", false, 0, false, "", "", true, 60, 3), stats["soloist"]);
        Assert.False(stats["soloist"].SoilPoison);
    }

    [Fact]
    public void Run_LoadsAllSixMvpEnemies()
    {
        // M3-004 Cycle 1 (AC 1): the full GDD §10 roster loads with behavior
        // keys (husk armor, corruptor soil_poison, spore_thief steal flag),
        // §6.1 sample pairs, and the §6.1 sample_drops rules block wired to
        // Sim.SampleDropRules + the run-start rack on RunState.Samples.
        Run run = new(seed: 1234);
        IReadOnlyDictionary<string, EnemyStats> stats = run.Sim.EnemyStats;

        // §10 pins: hp / leak / speed / movement for all six MVP enemies
        // (cinderling speed re-tuned 3.0 → 5.0 by M1-005).
        Assert.Equal(new EnemyStats(20, 2, 5.0f, "ground", false, 0, false, "thorn", "lash"),
            stats["cinderling"]);
        Assert.Equal(new EnemyStats(90, 6, 1.5f, "ground", false, 3, false, "spit", "rootlock"),
            stats["husk"]);
        Assert.Equal(new EnemyStats(25, 3, 3.5f, "flying", false, 0, false, "hum", "lure"),
            stats["ash_moth"]);
        Assert.Equal(new EnemyStats(40, 4, 2.0f, "burrower", false, 0, false, "rootlock", "eye"),
            stats["burrower"]);
        Assert.Equal(new EnemyStats(50, 3, 1.5f, "ground", true, 0, false, "spit", "leech"),
            stats["corruptor"]);
        Assert.Equal(new EnemyStats(30, 2, 4.0f, "ground", false, 0, true, "lure", "beacon"),
            stats["spore_thief"]);

        // Behavior-key spot pins.
        Assert.Equal(3, stats["husk"].Armor); // M3-004 tuning pin (impl-plan decision 1)
        Assert.True(stats["corruptor"].SoilPoison);
        Assert.True(stats["spore_thief"].StealsSlottedOrgan);

        // Soloist: M3a-004 Cycle 1 pins movement "boss" + boss flags (IsBoss,
        // DeathCompost 60, CorpseMembers 3); still no sample pair in data →
        // defaults. Full behaviors land M6.
        Assert.Equal(new EnemyStats(300, 25, 1.0f, "boss", false, 0, false, "", "", true, 60, 3), stats["soloist"]);
        Assert.False(stats["soloist"].StealsSlottedOrgan);
        Assert.Equal("", stats["soloist"].PrimarySample);

        // §6.1 sample_drops block: 0.25 repeat chance, rack cap 6,
        // overflow → 5 compost, start rack thorn + lure on RunState.Samples.
        Assert.Equal(0.25, run.Sim.SampleDropRules.RepeatKillSecondaryChance);
        Assert.Equal(6, run.Sim.SampleDropRules.RackCap);
        Assert.Equal(5, run.Sim.SampleDropRules.OverflowCompost);
        Assert.Equal(new[] { "thorn", "lure" }, run.Sim.State.Samples.Items);
        Assert.Empty(run.Sim.State.FirstKilledTypes);
    }

    [Fact]
    public void Run_FailFastOnMalformedArmor()
    {
        // M3-004 Cycle 1: armor is validated fail-fast like the rest of the
        // loader — present-but-non-integer → MapLoadException enemy_armor_invalid.
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-enemy-stats-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        Directory.CreateDirectory(Path.Combine(root, "waves"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "waves", "heartwood.json"),
            Path.Combine(root, "waves", "heartwood.json"));
        File.WriteAllText(Path.Combine(root, "enemies.json"), """
            {
              "enemies": [
                { "id": "cinderling", "hp": 20, "leak_damage": 2, "speed_tiles_per_sec": 3.0, "movement": "ground", "armor": "three" }
              ],
              "sample_drops": { "repeat_kill_secondary_chance": 0.25, "rack_cap": 6, "overflow_converts_to_compost": 5, "run_start_rack": ["thorn"] }
            }
            """);
        try
        {
            MapLoadException e = Assert.Throws<MapLoadException>(() => new Run(seed: 1234, dataRoot: root));
            Assert.Equal("enemy_armor_invalid", e.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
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