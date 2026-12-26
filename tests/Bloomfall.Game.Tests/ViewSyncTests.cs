using System.Text.Json;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Godot;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 5 (impl-plan): pooled enemy views keyed by Enemy.Id driven by a real
/// golden-map Run. Tick pins updated by M1-005 (interval-240 retune + 5.0 t/s
/// cinderlings): spawns release at ticks 1/240/…/1200, first leak at 97
/// (spawn 1 + 8 tiles × 12 ticks/tile), all 6 leaked by 1296 (wave-1 completion).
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

        AdvanceTicks(run, 1); // tick 1: first spawn (due 0 → anchor+1)
        sync.Sync(run);
        Assert.Equal(1, sync.ActiveCount);

        AdvanceTicks(run, 96); // tick 97: first leak (spawn 1 + 8 tiles × 12 ticks/tile)
        sync.Sync(run);
        Assert.Equal(0, sync.ActiveCount);
        Assert.Equal(1, sync.TotalCreated);
        Assert.Equal(1, sync.FreeCount);

        AdvanceTicks(run, 143); // tick 240: second spawn (M1-005 interval 240)
        sync.Sync(run);
        Assert.Equal(1, sync.ActiveCount);
        Assert.Equal(1, sync.TotalCreated); // pool reuse: the leaked enemy's view is reacquired
        Assert.Equal(0, sync.FreeCount);

        AdvanceTicks(run, 96); // tick 336: second leak (spawn 240 + 96)
        sync.Sync(run);
        Assert.Equal(0, sync.ActiveCount);
        Assert.Equal(1, sync.TotalCreated);
        Assert.Equal(1, sync.FreeCount);

        AdvanceTicks(run, 960); // tick 1296: sixth leak (spawn 1200 + 96) — wave-1 completion
        sync.Sync(run);
        Assert.Equal(0, sync.ActiveCount);
        Assert.Equal(1, sync.TotalCreated); // interval 240 keeps one enemy on the lane at a
                                            // time → the single pooled view is reused for all 6
        Assert.Equal(1, sync.FreeCount);
    }

    [Fact]
    public void RenderPositions_MatchViewMath()
    {
        // At tick 30 (one Cinderling alive — M1-005 interval-240 retune leaves
        // a single enemy on the lane), every view position equals the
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
        Assert.Equal(1, sync.ActiveCount);
    }

    [Fact]
    public void RunStateSnapshot_ByteIdenticalAroundSyncs()
    {
        // AC 6: views are read-only projections. The sim legitimately changes
        // RunState between sync ticks (leaks drain Sap), so the proof is per
        // sync: serialize immediately before and immediately after each Sync
        // call at the pinned spawn/leak ticks (1, 97, 240, 336, 1296 — M1-005
        // re-pin) — the sync itself must never touch RunState.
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
        AdvanceTicks(run, 96);  SyncAndAssertUnchanged(); // tick 97: first leak
        AdvanceTicks(run, 143); SyncAndAssertUnchanged(); // tick 240: second spawn
        AdvanceTicks(run, 96);  SyncAndAssertUnchanged(); // tick 336: second leak
        AdvanceTicks(run, 960); SyncAndAssertUnchanged(); // tick 1296: sixth leak (completion)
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
        Assert.Equal(1, sync.TotalCreated); // M1-005: one cinderling on the lane at tick 30
        Assert.Equal(1, sync.ActiveCount);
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