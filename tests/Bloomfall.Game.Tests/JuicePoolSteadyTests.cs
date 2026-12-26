using System.Text.RegularExpressions;
using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-004-juice-pass Cycle 4 (AC 3 + AC 7): the death→pile morph rides the
/// EXISTING enemy ViewPool — morph ghosts are wrapper-side (ViewSyncNode's
/// `_morphGhosts` list, bounded/pooled/transient) and never touch any
/// ViewPool. Headless Run pattern (ViewSyncEntityTests): spawn enemy → sync →
/// kill/remove → sync (ghost release path) → respawn;
/// ViewSync.TotalCreated stays flat across cycles (pool reuse). The
/// kill-vs-leak distinction is driven through the pure core's CorpsePiles
/// surface: deaths form CorpsePiles (Sim.cs:1420–1423), leaks are consumed
/// WITHOUT a pile (Sim.cs:1108–1117) — the wrapper consults
/// _viewSync.CorpsePiles for the released enemy's last tile at release time.
///
/// RED at cycle-4 start: ViewSyncNode.cs declares no `_morphGhosts` field.
/// The pool-flatness half passes trivially pre-implementation (the pool has
/// been steady since M1-004) and is kept as the AC 7 regression guard: any
/// ghost leak into the pool (double-release, per-ghost creation, pool
/// churn) bumps TotalCreated and breaks it.
/// </summary>
public class JuicePoolSteadyTests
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

    /// <summary>AC 7 (+ AC 3 wrapper-side ghost claim): spawn → sync →
    /// kill/remove → sync (ghost) → respawn cycles keep TotalCreated flat at
    /// the one pooled enemy view, the SAME instance is reused (pool reuse,
    /// not re-created), and the wrapper-side `_morphGhosts` ghost list exists
    /// on ViewSyncNode (source pin — the cycle pack's bounded, pooled,
    /// transient list; ghosts never touch any ViewPool).</summary>
    [Fact]
    public void MorphCycle_TotalCreatedStaysFlat()
    {
        // Fresh golden-map run; wave 1 arms so tick 1 yields the first
        // cinderling (ViewSyncEntityTests pattern, same seed).
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave();
        ViewSync sync = new();

        // Spawn: sync acquires the one pooled enemy view.
        AdvanceTicks(run, 1);
        sync.Sync(run);
        Assert.Equal(1, sync.ActiveCount);
        Assert.Equal(1, sync.TotalCreated); // the one pooled view, created once
        Assert.Equal(0, sync.FreeCount);

        Enemy spawned = run.Sim.State.Enemies[0];
        EnemyView first = sync.Views[spawned.Id];

        // Kill cycle (death path): the enemy leaves state AND a corpse pile
        // forms at its tile (Sim.cs:1420–1423) — the wrapper's ghost morph
        // finds the pile via sync.CorpsePiles at the released enemy's last
        // tile and grows it in.
        run.Sim.State.Enemies.Clear();
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = spawned.Tile, Members = 1, AgeSeconds = 0d });
        sync.Sync(run);
        Assert.Equal(0, sync.ActiveCount);
        Assert.Single(sync.Released);
        Assert.Equal(1, sync.TotalCreated); // released to the pool, not destroyed
        Assert.Equal(1, sync.FreeCount);
        Assert.True(sync.CorpsePiles.ContainsKey(spawned.Tile)); // kill → pile grow-in

        // Respawn cycle: the same enemy returns — the pool hands back the
        // SAME view instance (TotalCreated flat; ghosts never re-create
        // pool entries).
        run.Sim.State.CorpsePiles.Clear();
        run.Sim.State.Enemies.Add(spawned);
        sync.Sync(run);
        Assert.Equal(1, sync.ActiveCount);
        Assert.Equal(1, sync.TotalCreated);
        Assert.Equal(0, sync.FreeCount);
        Assert.Same(first, sync.Views[spawned.Id]); // pool reuse, not re-created

        // Leak cycle (leak fallback): the enemy is consumed WITHOUT a pile
        // (Sim.cs:1108–1117) — no pile at the released tile, so the ghost
        // falls back to a plain fade.
        run.Sim.State.Enemies.Clear();
        sync.Sync(run);
        Assert.Single(sync.Released);
        Assert.Equal(1, sync.TotalCreated);
        Assert.False(sync.CorpsePiles.ContainsKey(spawned.Tile)); // no pile → plain fade

        // Three more kill/respawn cycles — TotalCreated stays flat at 1.
        // Any ghost leak into the pool (double-release, per-ghost creation,
        // pool churn) bumps TotalCreated and breaks this pin (AC 7).
        for (int cycle = 0; cycle < 3; cycle++)
        {
            run.Sim.State.Enemies.Clear();
            run.Sim.State.CorpsePiles.Add(new CorpsePile
            {
                Tile = spawned.Tile,
                Members = cycle + 2,
                AgeSeconds = 0d,
            });
            sync.Sync(run);
            Assert.Equal(1, sync.TotalCreated);

            run.Sim.State.CorpsePiles.Clear();
            run.Sim.State.Enemies.Add(spawned);
            sync.Sync(run);
            Assert.Equal(1, sync.ActiveCount);
            Assert.Equal(1, sync.TotalCreated);
            Assert.Same(first, sync.Views[spawned.Id]); // reused every cycle
        }

        Assert.Equal(1, sync.TotalCreated); // flat across the whole morph cycle

        // Wrapper-side ghost list exists (ViewSyncNode source pin): the ghost
        // morph is wrapper-side, so the pool flatness above is only meaningful
        // alongside it — ghosts never touch any ViewPool. RED today: no
        // `_morphGhosts` declared (cycle-4 start).
        string viewSyncNode = File.ReadAllText(
            Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "ViewSyncNode.cs"));
        Assert.Matches(new Regex(@"private\s+(?:readonly\s+)?List<[^>]+>\s+_morphGhosts\b"), viewSyncNode);
    }
}