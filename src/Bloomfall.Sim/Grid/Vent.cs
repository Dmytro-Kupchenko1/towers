using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// Enemy spawn edge. MVP Heartwood has exactly two vents: North + East
/// (GDD Appendix B). Ids are pinned for M3 wave referential stability.
/// </summary>
public enum VentSide
{
    North,
    East,
}

/// <summary>Spawn point on a map edge, with the side it belongs to.</summary>
public sealed record Vent(string Id, VentSide Side, Vec2i Tile);