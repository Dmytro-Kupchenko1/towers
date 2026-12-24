using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// One view per in-flight projectile (M1-004 Cycle 6, ARCHITECTURE §3.4/§3.5).
/// Pure data: pooled and reused by <see cref="ViewSync"/>, keyed by
/// <see cref="Entities.Projectile.Id"/> (ids persist across sim-side pool
/// reuse). Node attachment is done by the node wrapper; headless tests keep
/// it null.
/// </summary>
public sealed class ProjectileView
{
    /// <summary>Sim projectile instance id this view is bound to.</summary>
    public int Id;

    /// <summary>Firing organism's tile (origin for travel/arrival math).</summary>
    public Vec2i OriginTile;

    /// <summary>Target enemy id (view is released when the projectile resolves).</summary>
    public int TargetEnemyId;

    /// <summary>Distance travelled toward the target (tiles, passthrough).</summary>
    public double Travelled;

    /// <summary>Flight speed in tiles/sec (passthrough).</summary>
    public double Speed;

    /// <summary>Scene-tree node, created once on first sync; null headless.</summary>
    public Node3D? Node;
}
