using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-005-sprite-coverage-complete Cycle 4 (AC 5, headless half): source-text
/// pins on src/Bloomfall.Game/Scenes/Boot.cs for the `--sprite-qa` hook
/// (SceneBindingTests pattern — plain text parse, no Godot instantiation).
/// The hook mirrors the `--scripted-loop` detection line, seeds the 7
/// wave-reachable enemy types directly into State.Enemies (sanctioned QA-probe
/// pattern), grants compost and feeds the planted bulb twice through
/// GameCommandFeedOrganism (10+10 = s2 at fertility.json's
/// compost_per_growth_stage), and logs the line step 6b greps:
/// "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2".
/// </summary>
public class SpriteQaHookTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string BootCs => File.ReadAllText(
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "Scenes", "Boot.cs"));

    /// <summary>The 7 wave-reachable enemy ids (D4: siege_bellow never spawns — pinned exception).</summary>
    private static readonly string[] WaveReachableIds =
    [
        "cinderling", "husk", "ash_moth", "burrower", "corruptor", "spore_thief", "soloist",
    ];

    /// <summary>AC 5: the hook is detected via OS.GetCmdlineUserArgs(), mirroring the --scripted-loop line.</summary>
    [Fact]
    public void SpriteQaHook_DetectedFromCmdlineUserArgs()
    {
        string boot = BootCs;
        Regex detect = new(@"OS\.GetCmdlineUserArgs\(\)\s*\.Contains\(\s*""--sprite-qa""\s*\)");
        Assert.True(detect.IsMatch(boot),
            "Boot.cs has no OS.GetCmdlineUserArgs().Contains(\"--sprite-qa\") detection " +
            "(mirror of the --scripted-loop line)");
    }

    /// <summary>AC 5: the hook seeds all 7 wave-reachable enemy types.</summary>
    [Fact]
    public void SpriteQaHook_SevensSevenEnemyTypes()
    {
        string boot = BootCs;
        foreach (string id in WaveReachableIds)
            Assert.Contains($"\"{id}\"", boot);
        Regex seed = new(@"State\.Enemies\.Add|new\s+Enemy\b");
        Assert.True(seed.IsMatch(boot),
            "Boot.cs has no enemy-seeding marker (State.Enemies.Add / new Enemy)");
    }

    /// <summary>AC 5: compost grant + two GameCommandFeedOrganism feeds (10+10 = s2) + the pinned log line.</summary>
    [Fact]
    public void SpriteQaHook_FeedsBulbToS2()
    {
        string boot = BootCs;
        Regex grant = new(@"Compost\.Grant\(");
        Assert.True(grant.IsMatch(boot),
            "Boot.cs has no Compost grant (State.Compost.Grant(…) / Compost.Grant(…)");
        int feedCalls = Regex.Matches(boot, "GameCommandFeedOrganism").Count;
        Assert.True(feedCalls >= 2,
            $"Boot.cs has {feedCalls} GameCommandFeedOrganism occurrence(s) — " +
            "the hook needs two feed calls (10+10 = s2)");
        Regex feedAmount = new(@"GameCommandFeedOrganism\([^)]*LoadCompostPerGrowthStage\(\s*_run\.DataDir");
        Assert.True(feedAmount.IsMatch(boot),
            "the hook's feed amount is not LoadCompostPerGrowthStage(_run.DataDir) " +
            "(fertility.json per-stage amount)");
        Regex logLine = new(@"Bloomfall sprite QA\s*[—–-]\s*seeded 7 enemy types, bulb fed to s2");
        Assert.True(logLine.IsMatch(boot),
            "Boot.cs is missing the pinned log line " +
            "\"Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2\"");
    }
}