using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Pathing;
using Bloomfall.Sim.Waves;

namespace Bloomfall.Sim.Core;

/// <summary>
/// Simulation core. Fixed 60 Hz tick, seeded RNG, zero Godot dependencies
/// (ARCHITECTURE §1, §3). The Godot project is a thin renderer/input shell.
/// </summary>
public sealed class Sim
{
    private readonly TickClock _clock = new();
    private readonly Rng _rng;

    public RunState State { get; }
    public MapGrid Grid { get; }

    /// <summary>BFS flow field from the Heartwood (ARCHITECTURE §3.3). Empty default map → no Heartwood, field stays sentinel.</summary>
    public FlowField Field { get; }

    /// <summary>Wave 1 spawn schedule (M0-002). Null on the empty default map → no spawns.</summary>
    public SpawnQueue? Spawns { get; set; }

    /// <summary>Per-enemy-type stats (`data/enemies.json`); Run wires it, tests set it inline.</summary>
    public IReadOnlyDictionary<string, EnemyStats> EnemyStats { get; set; } =
        new Dictionary<string, EnemyStats>();

    private int _nextEnemyId;

    public RunPhase Phase => State.Phase;
    public long Tick => _clock.Tick;
    public float Alpha => _clock.Alpha;

    public Sim(int seed, MapGrid? grid = null)
    {
        _rng = new Rng(seed);
        Grid = grid ?? new MapGrid();
        State = new RunState();
        if (Grid.Heartwood is not null)
        {
            State.SapLevel = Grid.Heartwood.SapLevel;
            Field = new FlowField(Grid);
            Field.Recompute();
        }
        else
        {
            Field = new FlowField(Grid);
        }
    }

    /// <summary>
    /// Advance real time. Steps the sim in fixed ticks; the view interpolates
    /// with <see cref="Alpha"/>. During Tending the caller simply does not call
    /// this (zero tick advancement — ARCHITECTURE §3.1).
    /// </summary>
    public void Advance(float deltaSeconds)
    {
        int steps = _clock.Consume(deltaSeconds);
        for (int i = 0; i < steps; i++)
            Step();
    }

    private void Step()
    {
        // Pinned step order (impl-plan): defeat check → spawn → move → leak → defeat.
        if (State.Phase == RunPhase.Defeat)
            return;

        // Empty default map (no Heartwood): everything no-ops, keeping the
        // baseline SimTests green.
        Heartwood? heartwood = Grid.Heartwood;
        if (heartwood is null)
            return;

        // (2) Spawn due queue entries at the vent tile, Progress = 0.
        if (Spawns is not null)
        {
            foreach (SpawnEntry entry in Spawns.ReleaseDue(Tick))
            {
                if (!EnemyStats.TryGetValue(entry.EnemyId, out EnemyStats stats))
                    continue; // unknown type: Run wiring fails fast; runtime-safe skip
                State.Enemies.Add(new Enemy
                {
                    Id = ++_nextEnemyId,
                    TypeId = entry.EnemyId,
                    Hp = stats.Hp,
                    LeakDamage = stats.LeakDamage,
                    SpeedTilesPerSec = stats.SpeedTilesPerSec,
                    Tile = Spawns.VentTile,
                    Progress = 0f,
                });
            }
        }

        // (3) Movement: progress accumulates per tick; cross whole tiles toward
        // the Heartwood via the movement archetype (ground → gradient/beeline).
        var movement = new GroundMovement();
        foreach (Enemy enemy in State.Enemies)
        {
            enemy.Progress += enemy.SpeedTilesPerSec * TickClock.Dt;
            while (enemy.Progress >= 1.0f)
            {
                enemy.Progress -= 1.0f;
                enemy.Tile = movement.NextTile(enemy, Field, heartwood.Tile);
            }
        }

        // (4) Leak resolution: enemies on the Heartwood tile deal LeakDamage
        // (clamped at 0) and are consumed.
        for (int i = State.Enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = State.Enemies[i];
            if (enemy.Tile == heartwood.Tile)
            {
                State.SapLevel = Math.Max(0, State.SapLevel - enemy.LeakDamage);
                State.Enemies.RemoveAt(i);
            }
        }

        // (5) Defeat transition.
        if (State.SapLevel <= 0)
            State.Phase = RunPhase.Defeat;

        // TODO (§3.1): sap trickle (1/8s), corpse decay timers, combat,
        // tool cooldowns. Systems get wired in via Run.cs.
    }
}