namespace Bloomfall.Sim.Waves;

/// <summary>
/// Season schedule resolver (M3-002 AC 9, ARCHITECTURE §3.10 / GDD §11): the
/// map's `seasons` bias from data/maps/heartwood.json. Heartwood is
/// `"seasons": "fixed"` → Eternal Summer with no scheduled turns; other maps
/// may carry their own biases later. Query-only for M3-002 (Run exposes it via
/// <c>Sim.Seasons</c>; no RunState field — season state lands with the
/// season-turn systems).
/// </summary>
public sealed class SeasonSchedule
{
    /// <summary>The map's `seasons` data value ("fixed" on Heartwood).</summary>
    public string Bias { get; }

    public SeasonSchedule(string bias)
    {
        Bias = bias;
    }

    /// <summary>True when the schedule is fixed (no season turns ever).</summary>
    public bool IsFixed => Bias == "fixed";

    /// <summary>True when any season turn is scheduled (false on Heartwood).</summary>
    public bool HasTurns => false;

    /// <summary>The current season name. Fixed schedules resolve to Eternal
    /// Summer (GDD §11 Heartwood pin).</summary>
    public string CurrentSeason => IsFixed ? "Eternal Summer" : Bias;
}