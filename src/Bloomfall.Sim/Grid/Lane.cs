using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// An open enemy lane converging on the Heartwood ring. The id is a stable
/// referential key for later milestones (e.g. M3 wave tables).
/// </summary>
public sealed record Lane(string Id, IReadOnlyList<Vec2i> Path);