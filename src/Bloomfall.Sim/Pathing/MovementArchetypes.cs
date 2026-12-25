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

/// <summary>
/// Flying ignores the flow field AND Blocked entirely (over lanes/walls/rows):
/// straight-line axis rule toward the goal — larger |delta| first, X wins ties
/// (same math as the GroundMovement beeline fallback), delta-zero returns the
/// current tile. Integer math only; bezier curvature is a view-level concern
/// (M3-004 impl-plan pinned decision 6, divergence from ARCHITECTURE §3.3).
/// </summary>
public sealed class FlyingMovement : IMovementArchetype
{
    public Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal)
    {
        Vec2i delta = goal - enemy.Tile;
        if (delta == Vec2i.Zero)
            return enemy.Tile;
        if (Math.Abs(delta.X) >= Math.Abs(delta.Y))
            return enemy.Tile + new Vec2i(delta.X >= 0 ? 1 : -1, 0);
        return enemy.Tile + new Vec2i(0, delta.Y >= 0 ? 1 : -1);
    }
}

/// <summary>
/// Burrower (M3-004 Cycle 4, GDD §10): tunnels through Blocked tiles ignoring
/// the flow field while <see cref="Enemy.PassedFirstLine"/> is false (beeline
/// axis rule toward the goal — same math as <see cref="FlyingMovement"/>);
/// once it has entered the first organism line, it surfaces and follows the
/// normal ground flow-field gradient. Integer math only.
/// </summary>
public sealed class BurrowerMovement : IMovementArchetype
{
    public Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal)
    {
        if (enemy.PassedFirstLine)
            return field.NextStep(enemy.Tile, goal);

        // Tunneling: beeline axis rule, ignoring Blocked entirely.
        Vec2i delta = goal - enemy.Tile;
        if (delta == Vec2i.Zero)
            return enemy.Tile;
        if (Math.Abs(delta.X) >= Math.Abs(delta.Y))
            return enemy.Tile + new Vec2i(delta.X >= 0 ? 1 : -1, 0);
        return enemy.Tile + new Vec2i(0, delta.Y >= 0 ? 1 : -1);
    }
}

/// <summary>
/// Boss movement (M3a-004 soloist; siege bellow follows): straight-line
/// beeline toward the Heartwood using the <see cref="FlyingMovement"/> math
/// verbatim — larger |delta| axis first, X wins ties, delta-zero returns the
/// current tile. Ignores the flow field AND Blocked entirely (ARCHITECTURE
/// §3.3 "ignores branches entirely"; Appendix B arena rule — a boss marches
/// through whatever stands between it and the Heartwood). Bosses are
/// ground-walkers for targeting (M3a-004 Cycle 1, Targeting). Integer math
/// only.
/// </summary>
public sealed class BossMovement : IMovementArchetype
{
    public Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal)
    {
        Vec2i delta = goal - enemy.Tile;
        if (delta == Vec2i.Zero)
            return enemy.Tile;
        if (Math.Abs(delta.X) >= Math.Abs(delta.Y))
            return enemy.Tile + new Vec2i(delta.X >= 0 ? 1 : -1, 0);
        return enemy.Tile + new Vec2i(0, delta.Y >= 0 ? 1 : -1);
    }
}