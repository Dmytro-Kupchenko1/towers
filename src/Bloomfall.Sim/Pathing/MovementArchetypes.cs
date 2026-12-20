using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Sim.Pathing;

/// <summary>
/// Per-type movement behavior (ARCHITECTURE §3.3). Returns the absolute next
/// tile; the Sim movement loop accumulates progress and calls this whenever a
/// tile boundary is crossed.
/// </summary>
public interface IMovementArchetype
{
    Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal);
}

/// <summary>
/// Ground march (GDD §10 default): follows the flow-field gradient; sealed or
/// unreachable tiles beeline to the Heartwood (axis rule: larger |delta| first,
/// X wins ties). Integer math only — no sqrt, no transcendentals.
/// </summary>
public sealed class GroundMovement : IMovementArchetype
{
    public Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal)
        => field.NextStep(enemy.Tile, goal);
}

/// <summary>Flying ignores the flow field (over lanes/walls). M3-004.</summary>
public sealed class FlyingMovement : IMovementArchetype
{
    public Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal)
        => throw new NotSupportedException("Flying movement lands in M3-004.");
}

/// <summary>Burrower moves through blocked tiles. M3-004.</summary>
public sealed class BurrowerMovement : IMovementArchetype
{
    public Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal)
        => throw new NotSupportedException("Burrower movement lands in M3-004.");
}

/// <summary>Boss movement (siege bellow / soloist). M6-001.</summary>
public sealed class BossMovement : IMovementArchetype
{
    public Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal)
        => throw new NotSupportedException("Boss movement lands in M6-001.");
}