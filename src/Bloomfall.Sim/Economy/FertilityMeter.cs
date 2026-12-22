namespace Bloomfall.Sim.Economy;

/// <summary>
/// Fertility meter (GDD §7.1, M1-001). Fraction scale 0.0–1.0 matching the
/// `fertility_bands` table in data/fertility.json; clamped at both ends
/// (AC-6: 0–100%). Drives growth multiplier and rot in later stories —
/// this story ships the meter only.
/// </summary>
public sealed class FertilityMeter
{
    public double Value { get; set; }

    /// <summary>Apply a delta, clamped to [0.0, 1.0]. Returns the clamped value.</summary>
    public double Add(double delta) => Value = Math.Clamp(Value + delta, 0.0, 1.0);

    /// <summary>
    /// Growth multiplier for the current Value (GDD §7.1, M2-001 AC 5):
    /// first-match-wins over the ordered <c>fertility_bands</c> table — the
    /// first band with <c>Value &lt; band.Max</c> (bands are [min, max)); if no
    /// band matches (Value = 1.0 exactly, or past the last max) the last band's
    /// multiplier applies (last band inclusive of 1.0). Pure table lookup; no
    /// transcendentals. Bands are passed in config-side (evaluator note 5) —
    /// never stored on RunState (serializability).
    /// </summary>
    public double GrowthMultiplier(IReadOnlyList<FertilityBand> bands)
    {
        if (bands.Count == 0)
            return 1.0;
        foreach (FertilityBand band in bands)
        {
            if (Value < band.Max)
                return band.GrowthMultiplier;
        }
        return bands[bands.Count - 1].GrowthMultiplier;
    }
}