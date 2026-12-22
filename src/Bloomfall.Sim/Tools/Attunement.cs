namespace Bloomfall.Sim.Tools;

/// <summary>
/// MVP hero attunement (M2-002, GDD §8, decision R-4): the hero's two attuned
/// tools get a cooldown multiplier (0.7) and an effect multiplier (1.5), both
/// from the data/tools.json attunement block + mvp_hero mapping — nothing is
/// hardcoded here. The attuned set is exactly the mvp_hero's
/// <c>attuned</c> list (sickle + prune shears for Maren).
///
/// Grove trim (≤ grove_trim_max = 0.2) and the combined −50% cooldown cap
/// (combined_cooldown_cap = 0.5) are carried for M7 meta-attunement trims and
/// NOT applied here (impl-plan Cycle 3): a single attunement use can never
/// stack past the cap, so the formula is noted, not computed.
/// </summary>
public sealed class Attunement
{
    public Attunement(
        IReadOnlySet<string> attunedToolIds,
        double cooldownMultiplier,
        double effectMultiplier,
        double groveTrimMax,
        double combinedCooldownCap)
    {
        AttunedToolIds = attunedToolIds;
        CooldownMultiplier = cooldownMultiplier;
        EffectMultiplier = effectMultiplier;
        GroveTrimMax = groveTrimMax;
        CombinedCooldownCap = combinedCooldownCap;
    }

    /// <summary>Tool ids attuned to the MVP hero (read from mvp_hero.attuned).</summary>
    public IReadOnlySet<string> AttunedToolIds { get; }

    /// <summary>Attuned cooldown multiplier (data: 0.7).</summary>
    public double CooldownMultiplier { get; }

    /// <summary>Attuned effect multiplier (data: 1.5).</summary>
    public double EffectMultiplier { get; }

    /// <summary>Grove trim cap (data: 0.2) — M7 meta trim, not applied here.</summary>
    public double GroveTrimMax { get; }

    /// <summary>Combined cooldown cap (data: 0.5) — M7 meta trim, not applied here.</summary>
    public double CombinedCooldownCap { get; }

    public bool IsAttuned(string toolId) => AttunedToolIds.Contains(toolId);

    /// <summary>Cooldown actually charged on use: base × 0.7 attuned, × 1.0 otherwise.</summary>
    public double CooldownFor(ToolDef tool) =>
        tool.CooldownSeconds * (IsAttuned(tool.Id) ? CooldownMultiplier : 1.0);

    /// <summary>Effect scale on use: 1.5 attuned, 1.0 otherwise (e.g. Sickle Compost 12 → 18, R-2).</summary>
    public double EffectFor(ToolDef tool) => IsAttuned(tool.Id) ? EffectMultiplier : 1.0;
}