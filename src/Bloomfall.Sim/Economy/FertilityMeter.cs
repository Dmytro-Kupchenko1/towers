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
}