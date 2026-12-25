using System.Text.Json;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Godot;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 5 (impl-plan): pooled enemy views keyed by Enemy.Id driven by a real
/// golden-map Run. Tick pins from M0-002 knowledge note 1: spawns release at
/// ticks 1/30/…/150, first leak at 160, all 6 leaked by 309.
/// </summary>
public class ViewSyncTests
{
    private const float TolerancePx = 0.01f;

    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Float-exact tick driving (impl-plan pinned convention).</summary>
    private static void AdvanceTicks(Run run, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            run.Sim.Advance(TickClock.Dt);
    }

    [Fact]
    public void ViewCount_MatchesEnemyCount_AtPinnedTicks()
    {
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave(); // M3-001: Scouting freezes the sim — the kickoff arms wave 1
        ViewSync sync = new();

        AdvanceTicks(run, 1); // tick 1: first spawn
        sync.Sync(run);
        Assert.Equal(1, sync.ActiveCount);

        AdvanceTicks(run, 29); // tick 30: second spawn
        sync.Sync(run);
        Assert.Equal(2, sync.ActiveCount);

        AdvanceTicks(run, 120); // tick 150: sixth spawn
        sync.Sync(run);
        Assert.Equal(6, sync.ActiveCount);
        Assert.Equal(6, sync.TotalCreated);

        AdvanceTicks(run, 10); // tick 160: first leak (M0-002 pin)
        sync.Sync(run);
        Assert.Equal(5, sync.ActiveCount);
        Assert.Equal(6, sync.TotalCreated); // pool reuse observable: no new view
        Assert.Equal(1, sync.FreeCount);

        AdvanceTicks(run, 149); // tick 309: last leak
        sync.Sync(run);
        Assert.Equal(0, sync.ActiveCount);
        Assert.Equal(6, sync.TotalCreated);
        Assert.Equal(6, sync.FreeCount);
    }

    [Fact]
    public void RenderPositions_MatchViewMath()
    {
        // At tick 30 (two Cinderlings alive), every view position equals the
        // pinned formula computed from live sim state (Alpha is exactly 0
        // after integer-tick advances — evaluator note).
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave(); // M3-001: Scouting freezes the sim — the kickoff arms wave 1
        ViewSync sync = new();
        AdvanceTicks(run, 30);
        sync.Sync(run);

        Vec2i goal = run.Sim.Grid.Heartwood!.Tile;
        foreach (var enemy in run.Sim.State.Enemies)
        {
            Vector2 expected = ViewMath.EnemyRenderPosition(
                enemy.Tile, run.Sim.Field.NextStep(enemy.Tile, goal),
                enemy.Progress, enemy.SpeedTilesPerSec, run.Sim.Alpha);
            EnemyView view = sync.Views[enemy.Id];
            Assert.True(Math.Abs(expected.X - view.RenderPosition.X) <= TolerancePx &&
                        Math.Abs(expected.Y - view.RenderPosition.Y) <= TolerancePx,
                $"enemy {enemy.Id}: expected ({expected.X}, {expected.Y}) px, " +
                $"got ({view.RenderPosition.X}, {view.RenderPosition.Y}) px");
        }
        Assert.Equal(2, sync.ActiveCount);
    }

    [Fact]
    public void RunStateSnapshot_ByteIdenticalAroundSyncs()
    {
        // AC 6: views are read-only projections. The sim legitimately changes
        // RunState between sync ticks (leaks drain Sap), so the proof is per
        // sync: serialize immediately before and immediately after each Sync
        // call at the pinned spawn/leak ticks (1, 30, 150, 160, 309) — the
        // sync itself must never touch RunState.
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave(); // M3-001: Scouting freezes the sim — the kickoff arms wave 1
        ViewSync sync = new();

        void SyncAndAssertUnchanged()
        {
            string before = JsonSerializer.Serialize(run.Sim.State);
            sync.Sync(run);
            string after = JsonSerializer.Serialize(run.Sim.State);
            Assert.Equal(before, after);
        }

        AdvanceTicks(run, 1);   SyncAndAssertUnchanged(); // tick 1: first spawn
        AdvanceTicks(run, 29);  SyncAndAssertUnchanged(); // tick 30: second spawn
        AdvanceTicks(run, 120); SyncAndAssertUnchanged(); // tick 150: sixth spawn
        AdvanceTicks(run, 10);  SyncAndAssertUnchanged(); // tick 160: first leak
        AdvanceTicks(run, 149); SyncAndAssertUnchanged(); // tick 309: last leak
    }

    [Fact]
    public void RepeatedSyncSameTick_NoGrowth()
    {
        // Per-frame allocation discipline (ARCHITECTURE §7): syncing twice at
        // the same state creates nothing new.
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave(); // M3-001: Scouting freezes the sim — the kickoff arms wave 1
        ViewSync sync = new();
        AdvanceTicks(run, 30);
        sync.Sync(run);
        sync.Sync(run);
        Assert.Equal(2, sync.TotalCreated);
        Assert.Equal(2, sync.ActiveCount);
        Assert.Equal(0, sync.FreeCount);
    }

    [Fact]
    public void OrganismView_GrowthStageUpdatesOnFeed()
    {
        // M3a-005 Cycle 3 (AC 3 part 2): pins the contract the
        // OrganismViewNode wrapper re-pick depends on — the pure core
        // propagates GrowthStage on EVERY Sync (ViewSync.cs organism loop),
        // so a fed organism's view carries the new stage before the wrapper
        // sees it. Passes today (core already propagates); it goes red only
        // if the core contract breaks.
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave(); // Combat phase: planting/feeding are legal

        Vec2i tile = run.Sim.Grid.RootNodes[0].Tile; // golden-map root node
        PlantOutcome planted = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(tile, "bulb", new[] { "thorn" }));
        Assert.True(planted.Ok, $"plant failed: {planted.Rejected} — {planted.Detail}");

        // fertility.json compost_per_growth_stage = 10: two feeds of 10
        // advance 0 → 2 (cap 3). 20 compost spent; CompostFedThisPhase = 20
        // stays under the 40 over-feed latch.
        run.Sim.State.Compost.Grant(20);
        FeedOutcome feed1 = run.Sim.FeedOrganism(new GameCommandFeedOrganism(tile, 10));
        Assert.True(feed1.Ok, $"feed 1 failed: {feed1.Rejected} — {feed1.Detail}");
        FeedOutcome feed2 = run.Sim.FeedOrganism(new GameCommandFeedOrganism(tile, 10));
        Assert.True(feed2.Ok, $"feed 2 failed: {feed2.Rejected} — {feed2.Detail}");

        ViewSync sync = new();
        sync.Sync(run);
        Assert.Equal(2, sync.Organisms[tile].GrowthStage);
    }
}