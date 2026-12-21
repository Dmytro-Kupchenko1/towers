using System.Collections.Generic;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Game.View;

/// <summary>
/// Pooled enemy views keyed by <see cref="Entities.Enemy.Id"/>
/// (ARCHITECTURE §2/§7). Pure headless-testable core: no Godot node usage.
/// Sync is a read-only projection of <see cref="Run"/> — never writes
/// RunState/MapGrid/FlowField (ARCHITECTURE §9). Steady-state path allocates
/// nothing: dictionaries and the released-list scratch buffer are reused.
/// </summary>
public sealed class ViewSync
{
    private readonly Dictionary<int, EnemyView> _views = new();
    private readonly ViewPool<EnemyView> _pool;
    private readonly List<int> _removedIds = new();
    private readonly List<EnemyView> _released = new();

    // M1-004 Cycle 4: organism views keyed by tile (one organism per tile).
    private readonly Dictionary<Vec2i, OrganismView> _organisms = new();
    private readonly ViewPool<OrganismView> _organismPool;
    private readonly List<Vec2i> _removedTiles = new();
    private readonly List<OrganismView> _releasedOrganisms = new();

    // M1-004 Cycle 5: corpse pile views keyed by tile (one pile per tile).
    private readonly Dictionary<Vec2i, CorpsePileView> _corpsePiles = new();
    private readonly ViewPool<CorpsePileView> _corpsePilePool;
    private readonly List<Vec2i> _removedPileTiles = new();
    private readonly List<CorpsePileView> _releasedPiles = new();

    // M1-004 Cycle 6: projectile views keyed by Projectile.Id.
    private readonly Dictionary<int, ProjectileView> _projectiles = new();
    private readonly ViewPool<ProjectileView> _projectilePool;
    private readonly List<int> _removedProjectileIds = new();
    private readonly List<ProjectileView> _releasedProjectiles = new();

    public ViewSync()
    {
        _pool = new ViewPool<EnemyView>(() => new EnemyView());
        _organismPool = new ViewPool<OrganismView>(() => new OrganismView());
        _corpsePilePool = new ViewPool<CorpsePileView>(() => new CorpsePileView());
        _projectilePool = new ViewPool<ProjectileView>(() => new ProjectileView());
    }

    /// <summary>Active views, keyed by enemy id.</summary>
    public IReadOnlyDictionary<int, EnemyView> Views => _views;

    /// <summary>Views released by the most recent Sync (consumed by the node wrapper).</summary>
    public IReadOnlyList<EnemyView> Released => _released;

    /// <summary>Active organism views, keyed by tile (M1-004 Cycle 4).</summary>
    public IReadOnlyDictionary<Vec2i, OrganismView> Organisms => _organisms;

    /// <summary>Organism views released by the most recent Sync.</summary>
    public IReadOnlyList<OrganismView> ReleasedOrganisms => _releasedOrganisms;

    public int ActiveCount => _views.Count;

    /// <summary>Pool bookkeeping: total instances ever created / currently free.</summary>
    public int TotalCreated => _pool.TotalCreated;

    public int FreeCount => _pool.FreeCount;

    /// <summary>Organism pool bookkeeping (M1-004 Cycle 4 test surface).</summary>
    public int OrganismPoolTotalCreated() => _organismPool.TotalCreated;

    /// <summary>Organism views released by the most recent Sync (count).</summary>
    public int ReleasedOrganismCount => _releasedOrganisms.Count;

    /// <summary>Active corpse pile views, keyed by tile (M1-004 Cycle 5).</summary>
    public IReadOnlyDictionary<Vec2i, CorpsePileView> CorpsePiles => _corpsePiles;

    /// <summary>Corpse pile views released by the most recent Sync.</summary>
    public IReadOnlyList<CorpsePileView> ReleasedPiles => _releasedPiles;

    /// <summary>Corpse pile pool bookkeeping (M1-004 Cycle 5 test surface).</summary>
    public int CorpsePilePoolTotalCreated() => _corpsePilePool.TotalCreated;

    /// <summary>Corpse pile views released by the most recent Sync (count).</summary>
    public int ReleasedCorpsePileCount => _releasedPiles.Count;

    /// <summary>Active projectile views, keyed by Projectile.Id (M1-004 Cycle 6).</summary>
    public IReadOnlyDictionary<int, ProjectileView> Projectiles => _projectiles;

    /// <summary>Projectile views released by the most recent Sync.</summary>
    public IReadOnlyList<ProjectileView> ReleasedProjectiles => _releasedProjectiles;

    /// <summary>Projectile pool bookkeeping (M1-004 Cycle 6 test surface).</summary>
    public int ProjectilePoolTotalCreated() => _projectilePool.TotalCreated;

    /// <summary>Projectile views released by the most recent Sync (count).</summary>
    public int ReleasedProjectileCount => _releasedProjectiles.Count;

    /// <summary>
    /// Sync views to the current sim state: release views whose enemies are
    /// gone (leak rule consumed them), acquire pooled views for new enemies,
    /// and set each view's interpolated render position via the same
    /// read-only <see cref="Pathing.FlowField.NextStep"/> query the sim
    /// movement uses.
    /// </summary>
    public void Sync(Run run)
    {
        List<Enemy> enemies = run.Sim.State.Enemies;
        Vec2i goal = run.Sim.Grid.Heartwood!.Tile; // M0 golden map always has a Heartwood

        // (1) Release views for enemies no longer in RunState.Enemies.
        _removedIds.Clear();
        foreach (KeyValuePair<int, EnemyView> pair in _views)
        {
            bool alive = false;
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Id == pair.Key)
                {
                    alive = true;
                    break;
                }
            }
            if (!alive)
                _removedIds.Add(pair.Key);
        }
        _released.Clear();
        foreach (int id in _removedIds)
        {
            EnemyView view = _views[id];
            _views.Remove(id);
            _released.Add(view);
            _pool.Release(view);
        }

        // (2) Acquire for new enemies and update positions (read-only sim reads).
        foreach (Enemy enemy in enemies)
        {
            EnemyView view;
            if (!_views.TryGetValue(enemy.Id, out view!))
            {
                view = _pool.Acquire();
                view.Id = enemy.Id;
                view.SpriteKey = enemy.TypeId;
                _views[enemy.Id] = view;
            }
            view.RenderPosition = ViewMath.EnemyRenderPosition(
                enemy.Tile, run.Sim.Field.NextStep(enemy.Tile, goal),
                enemy.Progress, enemy.SpeedTilesPerSec, run.Sim.Alpha);
        }

        // (3) M1-004 Cycle 4: organism views keyed by tile. Release views whose
        // tile no longer holds an organism (replant/erase), acquire pooled
        // views for new tiles, pass through frame id + growth stage.
        List<Organism> organisms = run.Sim.State.Organisms;
        _removedTiles.Clear();
        foreach (KeyValuePair<Vec2i, OrganismView> pair in _organisms)
        {
            bool alive = false;
            foreach (Organism organism in organisms)
                if (organism.Tile == pair.Key)
                {
                    alive = true;
                    break;
                }
            if (!alive)
                _removedTiles.Add(pair.Key);
        }
        _releasedOrganisms.Clear();
        foreach (Vec2i tile in _removedTiles)
        {
            OrganismView view = _organisms[tile];
            _organisms.Remove(tile);
            _releasedOrganisms.Add(view);
            _organismPool.Release(view);
        }
        foreach (Organism organism in organisms)
        {
            OrganismView view;
            if (!_organisms.TryGetValue(organism.Tile, out view!))
            {
                view = _organismPool.Acquire();
                view.Tile = organism.Tile;
                _organisms[organism.Tile] = view;
            }
            view.FrameId = organism.FrameId;
            view.GrowthStage = organism.GrowthStage;
            view.SpriteKey = $"{organism.FrameId}_s{organism.GrowthStage}";
        }

        // (4) M1-004 Cycle 5: corpse pile views keyed by tile. Release views
        // whose tile no longer holds a pile, acquire pooled views for new
        // tiles, pass members/age through exactly.
        List<CorpsePile> piles = run.Sim.State.CorpsePiles;
        _removedPileTiles.Clear();
        foreach (KeyValuePair<Vec2i, CorpsePileView> pair in _corpsePiles)
        {
            bool alive = false;
            foreach (CorpsePile pile in piles)
                if (pile.Tile == pair.Key)
                {
                    alive = true;
                    break;
                }
            if (!alive)
                _removedPileTiles.Add(pair.Key);
        }
        _releasedPiles.Clear();
        foreach (Vec2i tile in _removedPileTiles)
        {
            CorpsePileView view = _corpsePiles[tile];
            _corpsePiles.Remove(tile);
            _releasedPiles.Add(view);
            _corpsePilePool.Release(view);
        }
        foreach (CorpsePile pile in piles)
        {
            CorpsePileView view;
            if (!_corpsePiles.TryGetValue(pile.Tile, out view!))
            {
                view = _corpsePilePool.Acquire();
                view.Tile = pile.Tile;
                _corpsePiles[pile.Tile] = view;
            }
            view.Members = pile.Members;
            view.AgeSeconds = pile.AgeSeconds;
        }

        // (5) M1-004 Cycle 6: projectile views keyed by Projectile.Id. Release
        // views for resolved projectiles, acquire pooled views for in-flight
        // ones, pass travel/speed through exactly.
        List<Projectile> projectiles = run.Sim.State.Projectiles;
        _removedProjectileIds.Clear();
        foreach (KeyValuePair<int, ProjectileView> pair in _projectiles)
        {
            bool alive = false;
            foreach (Projectile projectile in projectiles)
                if (projectile.Id == pair.Key)
                {
                    alive = true;
                    break;
                }
            if (!alive)
                _removedProjectileIds.Add(pair.Key);
        }
        _releasedProjectiles.Clear();
        foreach (int id in _removedProjectileIds)
        {
            ProjectileView view = _projectiles[id];
            _projectiles.Remove(id);
            _releasedProjectiles.Add(view);
            _projectilePool.Release(view);
        }
        foreach (Projectile projectile in projectiles)
        {
            ProjectileView view;
            if (!_projectiles.TryGetValue(projectile.Id, out view!))
            {
                view = _projectilePool.Acquire();
                view.Id = projectile.Id;
                view.OriginTile = projectile.OriginTile;
                view.TargetEnemyId = projectile.TargetEnemyId;
                _projectiles[projectile.Id] = view;
            }
            view.Travelled = projectile.Travelled;
            view.Speed = projectile.Speed;
        }
    }
}