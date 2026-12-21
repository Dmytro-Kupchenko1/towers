using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M1-004 Cycle 3: entity-view sync pins beyond the M0-002 enemy-view core —
/// sprite keys from the enemy table id (D1 billboard sprites, ARCHITECTURE §10
/// Q2), driven by a real golden-map Run (same helpers as ViewSyncTests).
/// </summary>
public class ViewSyncEntityTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    private static void AdvanceTicks(Run run, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            run.Sim.Advance(TickClock.Dt);
    }

    [Fact]
    public void SpriteKey_FromEnemyTypeId_OnAcquire()
    {
        // Golden Run starts in Scouting, but Sim.Step spawns regardless of
        // phase (only Defeat stops stepping) — tick 1 yields the first
        // cinderling without any phase write.
        Run run = new(1234, GoldenDataDir);
        ViewSync sync = new();

        AdvanceTicks(run, 1);
        sync.Sync(run);

        Assert.Equal(1, sync.ActiveCount);
        Assert.Equal("cinderling", sync.Views[1].SpriteKey); // data/enemies.json id
    }
}