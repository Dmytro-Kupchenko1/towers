using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// The trunk: flow-field goal and Sap Level owner (ARCHITECTURE §3.2).
/// Starting sap_level 100 per GDD Appendix B / CONSISTENCY_AUDIT ledger.
/// </summary>
public sealed record Heartwood(Vec2i Tile, int SapLevel);