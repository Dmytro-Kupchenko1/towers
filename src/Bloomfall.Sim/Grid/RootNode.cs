using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// Fixed build platform for branch growth — one ring of 8 around the Heartwood
/// (GDD Appendix B, ARCHITECTURE §3.2). Positions live in data/maps/*.json.
/// </summary>
public readonly record struct RootNode(Vec2i Tile);