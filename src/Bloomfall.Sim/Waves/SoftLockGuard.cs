namespace Bloomfall.Sim.Waves;

/// <summary>
/// Soft-lock prevention guard (M3-002 AC 8, GDD Appendix B: "no Sap and no
/// organisms, +5 Sap/10s"; 10 s = 600 ticks). Params load from
/// data/waves/heartwood.json `soft_lock_guard` (map-scoped; no C# constants):
/// when in Combat with an empty Sap wallet, zero planted organisms, and the
/// armed wave carrying a sap_reward, the guard drips <see cref="SapPerBurst"/>
/// Sap every <see cref="PeriodTicks"/> ticks, capped per wave at that wave's
/// sap_reward (ARCHITECTURE C.3 cap anchor; the story-plan notes the GDD §7.2
/// cite is wrong — §7 has only §7.1). Wave 12 (no sap_reward) is inert.
/// Integer tick arithmetic only, no RNG (§3.14).
/// </summary>
public sealed class SoftLockGuard
{
    /// <summary>Sap granted per burst (data `sap_per_burst` = 5).</summary>
    public int SapPerBurst { get; }

    /// <summary>Burst period in ticks (data `period_ticks` = 600 ≡ 10 s).</summary>
    public int PeriodTicks { get; }

    /// <summary>Cap mode (data `cap` = "wave_sap_reward" — cumulative drip
    /// halts at the armed wave's sap_reward).</summary>
    public string Cap { get; }

    public SoftLockGuard(int sapPerBurst, int periodTicks, string cap)
    {
        SapPerBurst = sapPerBurst;
        PeriodTicks = periodTicks;
        Cap = cap;
    }
}