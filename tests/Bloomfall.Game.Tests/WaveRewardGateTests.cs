using System.IO;
using Bloomfall.Game;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M1-004 Cycle 9 (AC 2 / D3): the Boot-side one-shot wave reward gate.
/// SpawnQueue exposes no pending query (verified), so Boot derives
/// lastDueTick = (count−1) × spawn_interval_ticks from data/waves/heartwood.json
/// and tracks everSpawned by observing State.Enemies becoming non-empty.
/// </summary>
public class WaveRewardGateTests
{
    // Wave 1 pins (M0-002): 6 × cinderling, interval 30 → last release tick 150.
    private const long LastDueTick = 150;

    [Fact]
    public void False_BeforeFirstSpawn()
    {
        Assert.False(WaveRewardGate.IsComplete(enemyCount: 0, tick: 0, LastDueTick, everSpawned: false));
    }

    [Fact]
    public void False_MidWave_EnemyAlive()
    {
        Assert.False(WaveRewardGate.IsComplete(enemyCount: 3, tick: 100, LastDueTick, everSpawned: true));
    }

    [Fact]
    public void False_LaneEmptyButSpawnsPending()
    {
        // Enemies all dead/leaked before the last release tick → wave not done.
        Assert.False(WaveRewardGate.IsComplete(enemyCount: 0, tick: 120, LastDueTick, everSpawned: true));
    }

    [Fact]
    public void True_AfterLastRelease_AndLaneEmpty()
    {
        Assert.True(WaveRewardGate.IsComplete(enemyCount: 0, tick: 309, LastDueTick, everSpawned: true));
    }

    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    [Fact]
    public void ParseWave1Schedule_FromShippedHeartwoodJson()
    {
        // D3: Boot derives the gate inputs from data/waves/heartwood.json
        // (SpawnQueue exposes no pending query). Wave 1 pins: 6 × cinderling,
        // interval 30 → last release due tick (6−1) × 30 = 150.
        WaveRewardGate.Wave1Schedule schedule = WaveRewardGate.ParseWave1Schedule(
            Path.Combine(RepoRoot(), "data", "waves", "heartwood.json"));
        Assert.Equal(6, schedule.Count);
        Assert.Equal(30, schedule.IntervalTicks);
        Assert.Equal(150, schedule.LastDueTick);
    }
}
