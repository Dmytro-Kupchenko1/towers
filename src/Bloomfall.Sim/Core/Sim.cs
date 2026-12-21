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

    /// <summary>
    /// Sap trickle rate in Sap per second, from data/fertility.json
    /// `sap_trickle_seconds` (M1-001: 0.125 Sap/s ≡ 1 Sap per 8 s, GDD §7).
    /// 0 → no trickle (empty default Sim). Run wires it; tests set it inline.
    /// </summary>
    public double SapTricklePerSecond { get; set; }

    /// <summary>
    /// Wave number → Sap reward, from data/waves/heartwood.json `sap_reward`
    /// (M1-001: wave 1 = +30 … wave 11 = +90, GDD Appendix B). Run wires it.
    /// </summary>
    public IReadOnlyDictionary<int, int> WaveSapRewards { get; set; } =
        new Dictionary<int, int>();

    /// <summary>
    /// Frame catalog from data/frames.json (M1-002, GDD §6). Run wires it;
    /// empty default → every frame id is unknown (planting rejects).
    /// </summary>
    public FrameCatalog Frames { get; set; } = new();

    /// <summary>
    /// Organ catalog from data/organs.json (M1-002, GDD §6). Run wires it;
    /// empty default → every organ id is unknown (planting rejects).
    /// </summary>
    public OrganCatalog Organs { get; set; } = new();

    private int _nextEnemyId;
    private double _trickleAccum;

    public RunPhase Phase => State.Phase;
    public long Tick => _clock.Tick;
    public float Alpha => _clock.Alpha;

    /// <summary>
    /// Grant the Sap reward for a wave (M1-001 AC-5): adds the table-driven
    /// `sap_reward` from data/waves/heartwood.json into the Sap wallet.
    /// Unknown wave → no-op (full 12-wave director lands in M3-002). Never
    /// touches SapLevel (§7 naming rule, AC-7).
    /// </summary>
    public void GrantWaveReward(int wave)
    {
        if (WaveSapRewards.TryGetValue(wave, out int reward))
            State.Sap.Grant(reward);
    }

    /// <summary>
    /// Plant an organism on a Root Node (M1-002, GDD §6). Applies immediately
    /// to <see cref="State"/> (ARCHITECTURE §3.1) — no queue, no deferred
    /// tick. Validation order is pinned for a deterministic first-failure
    /// reason: phase → frame → organs → root node → occupancy → sockets →
    /// sap cost. The sap sufficiency check precedes spending because
    /// <c>SapWallet.Spend</c> clamps at 0 — an unchecked spend would
    /// partially drain (AC 6 no-partial-spend). No RNG drawn anywhere in
    /// this path (§3.14).
    /// </summary>
    public PlantOutcome PlantOrganism(GameCommandPlantOrganism cmd)
    {
        // (1) Phase gate: Combat/Tending only (Scouting/Victory/Defeat reject).
        if (State.Phase != RunPhase.Combat && State.Phase != RunPhase.Tending)
            return new PlantOutcome(false, PlantRejection.PhaseIllegal,
                $"planting is illegal in phase '{State.Phase}' (Combat or Tending only)");

        // (2) Frame must exist in the catalog.
        FrameDef? frame = Frames.Find(cmd.FrameId);
        if (frame is null)
            return new PlantOutcome(false, PlantRejection.UnknownFrame,
                $"unknown frame id '{cmd.FrameId}' (data/frames.json)");

        // (3) Every organ id must exist in the catalog.
        foreach (string organId in cmd.OrganIds)
        {
            if (Organs.Find(organId) is null)
                return new PlantOutcome(false, PlantRejection.UnknownOrgan,
                    $"unknown organ id '{organId}' (data/organs.json)");
        }

        // (4) Tile must be a Root Node (list-scan; 8 nodes in the golden map,
        // plan Risk 8 — no occupancy dictionary).
        bool isRootNode = false;
        foreach (RootNode node in Grid.RootNodes)
        {
            if (node.Tile == cmd.Node)
            {
                isRootNode = true;
                break;
            }
        }
        if (!isRootNode)
            return new PlantOutcome(false, PlantRejection.NotRootNode,
                $"tile ({cmd.Node.X}, {cmd.Node.Y}) is not a Root Node");

        // (5) No existing organism on the tile (list-scan).
        foreach (Organism existing in State.Organisms)
        {
            if (existing.Tile == cmd.Node)
                return new PlantOutcome(false, PlantRejection.Occupied,
                    $"tile ({cmd.Node.X}, {cmd.Node.Y}) already has an organism");
        }

        // (6) Socket cap: organ count ≤ frame sockets (per-frame data, not a
        // Bulb constant — plan Cycle 5).
        if (cmd.OrganIds.Length > frame.Sockets)
            return new PlantOutcome(false, PlantRejection.TooManyOrgans,
                $"frame '{cmd.FrameId}' has {frame.Sockets} sockets, got {cmd.OrganIds.Length} organs");

        // (7) Sap sufficiency — checked BEFORE spending (no partial spend).
        if (State.Sap.Amount < frame.SapCost)
            return new PlantOutcome(false, PlantRejection.InsufficientSap,
                $"need {frame.SapCost} Sap, wallet has {State.Sap.Amount}");

        State.Sap.Spend(frame.SapCost);
        State.Organisms.Add(new Organism
        {
            FrameId = cmd.FrameId,
            OrganSlots = cmd.OrganIds.ToArray(),
            Tile = cmd.Node,
            GrowthStage = 0,
            FedCompost = 0,
            IsFeral = false,
        });
        return new PlantOutcome(true, PlantRejection.None, null);
    }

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

        // (6) Sap trickle (M1-001, §3.1/§7): combat-only, data-driven rate
        // (data/fertility.json `sap_trickle_seconds` = Sap per second; 0.125 ≡
        // 1 Sap per 8 s, GDD §7). Fractional double accumulator emits integer
        // Sap when it crosses 1.0 — pure arithmetic (+ × ÷), no RNG (§3.14).
        // Strict Combat gate (never "not Tending"; decision 2). Sits after the
        // heartwood-null early return: trickle is drawn from the Heartwood.
        if (State.Phase == RunPhase.Combat && SapTricklePerSecond > 0)
        {
            _trickleAccum += SapTricklePerSecond * TickClock.Dt;
            while (_trickleAccum >= 1.0)
            {
                _trickleAccum -= 1.0;
                State.Sap.Grant(1);
            }
        }

        // TODO (§3.1): corpse decay timers, combat, tool cooldowns.
        // Systems get wired in via Run.cs.
    }
}