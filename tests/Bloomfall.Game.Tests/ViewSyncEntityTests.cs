using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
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

    [Fact]
    public void OrganismViews_KeyedByTile_FrameAndStagePassthrough()
    {
        // M1-004 Cycle 4: planted organisms get pooled views keyed by tile
        // (one organism per tile — planting replaces the tile's occupant).
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" })).Ok);
        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(13, 8), "bulb", new[] { "thorn" })).Ok);

        ViewSync sync = new();
        sync.Sync(run);

        Assert.Equal(2, sync.Organisms.Count);
        OrganismView left = sync.Organisms[new Vec2i(11, 8)];
        OrganismView right = sync.Organisms[new Vec2i(13, 8)];
        Assert.Equal("bulb_s0", left.SpriteKey);         // sprite stem: frame + _s{stage}
        Assert.Equal("bulb", left.FrameId);
        Assert.Equal(0, left.GrowthStage);               // Sprout (M1-002 static)
        Assert.Equal("bulb_s0", right.SpriteKey);
        Assert.Equal(0, right.GrowthStage);
    }

    [Fact]
    public void OrganismView_ReleasedOnRemoval_RecycledFromPool()
    {
        // M1-004 Cycle 4: removing the sim organism releases its view;
        // re-adding it reuses the pooled instance (TotalCreated unchanged).
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" })).Ok);

        ViewSync sync = new();
        sync.Sync(run);
        Assert.Equal(1, sync.Organisms.Count);
        Assert.Equal(1, sync.OrganismPoolTotalCreated());

        run.Sim.State.Organisms.Clear();
        sync.Sync(run);
        Assert.Equal(1, sync.ReleasedOrganismCount);
        Assert.Equal(0, sync.Organisms.Count);

        run.Sim.State.Organisms.Add(new Organism { Tile = new Vec2i(11, 8), FrameId = "bulb" });
        sync.Sync(run);
        Assert.Equal(1, sync.Organisms.Count);
        Assert.Equal(1, sync.OrganismPoolTotalCreated()); // reused, not re-created
    }

    [Fact]
    public void CorpsePileViews_MembersAndAgePassthrough_ReleasedOnRemoval()
    {
        // M1-004 Cycle 5: corpse piles get pooled views keyed by tile
        // (one pile per tile — merges happen sim-side). Members and age pass
        // through exactly (the node wrapper scales the pile by members).
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(12, 5), Members = 1, AgeSeconds = 2.5 });
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(12, 7), Members = 3, AgeSeconds = 1.0667 });

        ViewSync sync = new();
        sync.Sync(run);

        Assert.Equal(2, sync.CorpsePiles.Count);
        CorpsePileView solo = sync.CorpsePiles[new Vec2i(12, 5)];
        CorpsePileView merged = sync.CorpsePiles[new Vec2i(12, 7)];
        Assert.Equal(1, solo.Members);
        Assert.Equal(2.5, solo.AgeSeconds, 4);
        Assert.Equal(3, merged.Members);
        Assert.Equal(1.0667, merged.AgeSeconds, 4);

        // Removal releases the view; re-adding reuses the pooled instance.
        run.Sim.State.CorpsePiles.Clear();
        sync.Sync(run);
        Assert.Equal(0, sync.CorpsePiles.Count);
        Assert.Equal(2, sync.ReleasedCorpsePileCount);

        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(12, 5), Members = 2, AgeSeconds = 9.0 });
        sync.Sync(run);
        Assert.Equal(1, sync.CorpsePiles.Count);
        Assert.Equal(2, sync.CorpsePilePoolTotalCreated()); // one released, one reused
    }

    [Fact]
    public void ProjectileViews_PassthroughAndReleasedOnResolution()
    {
        // M1-004 Cycle 6: in-flight projectiles get pooled views keyed by
        // Projectile.Id with exact passthrough (id/origin/target/travelled/
        // speed); resolution releases the view back to the pool.
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        Assert.True(run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" })).Ok);

        ViewSync sync = new();

        // Thorn range 4, cinderling 3.0 t/s from [12,0]: first shot lands
        // around tick ~80 (wave-1 playthrough pins first kill at tick 100).
        int ticks = 0;
        while (run.Sim.State.Projectiles.Count == 0 && ticks < 200)
        {
            AdvanceTicks(run, 1);
            ticks++;
        }
        Assert.NotEmpty(run.Sim.State.Projectiles); // thorn fired within range window

        sync.Sync(run);
        Assert.Equal(1, sync.Projectiles.Count);
        Projectile p = run.Sim.State.Projectiles[0];
        ProjectileView view = sync.Projectiles[p.Id];
        Assert.Equal(p.Id, view.Id);
        Assert.Equal(p.OriginTile, view.OriginTile);
        Assert.Equal(p.TargetEnemyId, view.TargetEnemyId);
        Assert.Equal(p.Travelled, view.Travelled);
        Assert.Equal(p.Speed, view.Speed);

        // Advance until the projectile resolves (arrival or fizzle).
        while (run.Sim.State.Projectiles.Count > 0 && ticks < 400)
        {
            AdvanceTicks(run, 1);
            ticks++;
        }
        Assert.Empty(run.Sim.State.Projectiles);

        sync.Sync(run);
        Assert.Equal(0, sync.Projectiles.Count);
        Assert.Equal(1, sync.ReleasedProjectileCount);
        Assert.Equal(1, sync.ProjectilePoolTotalCreated());
    }
}