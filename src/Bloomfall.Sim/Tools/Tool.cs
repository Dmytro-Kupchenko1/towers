namespace Bloomfall.Sim.Tools;

/// <summary>
/// A tool definition from data/tools.json (GDD §9, M2-002). Every Gardener
/// carries all seven tools (no unlocks); <c>CooldownSeconds</c> is the
/// per-tool belt cooldown base in seconds (R-1: C.9-anchored tuning defaults
/// — §15 balance pass retunes the JSON, never the code). <c>Radius</c> is the
/// Chebyshev tile radius for AoE tools — only the Sickle carries one today
/// (D-3 tuning default, flagged for the §15 balance pass); null elsewhere.
/// Pure data record; behavior lives in <c>Sim.UseTool</c>.
/// </summary>
public sealed record ToolDef(string Id, double CooldownSeconds, int? Radius = null);