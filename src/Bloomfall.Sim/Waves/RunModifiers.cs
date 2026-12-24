namespace Bloomfall.Sim.Waves;

/// <summary>
/// Serializable run-modifier catalog (M3-005 D8): dream-choice effects plus
/// queryable future-system parameters (D4). Exposed via <c>RunState.Modifiers</c>
/// (additive checkpoint-v1 property, D3); consumers read
/// <c>State.Modifiers.*</c> — no hardcoded branches (ARCHITECTURE §3.10).
/// Members are static (process-wide queryable catalog — the DreamTests
/// reflector resolves them with a null instance): <c>State.Modifiers</c> is
/// the handle, the values are the run's modifier state written by
/// <c>Sim.ChooseDream</c> (D11). Defaults: FeralCap 3, SoloistRewriteCount 3,
/// SoloistSeedPayout 3 (standard Soloist, GDD line 444); everything else
/// zero/false.
/// </summary>
public sealed class RunModifiers
{
    /// <summary>Fertility baseline shift from dream effects (D2: Dream A Option
    /// B applies +0.10 immediately and queryably). Default 0.</summary>
    public static double FertilityStartShift { get; set; }

    /// <summary>Organism growth stage bonus (Dream A Option B: +1). Default 0.</summary>
    public static int GrowthStageBonus { get; set; }

    /// <summary>Reveal all Wave 7+ compositions (Dream B Option A). Default
    /// false.</summary>
    public static bool RevealWave7PlusCompositions { get; set; }

    /// <summary>Extra Organ Samples on the first Spore Thief wave (Dream B
    /// Option B: +2; consumer M3-004 drop rules, D4). Default 0.</summary>
    public static int SporeThiefExtraSamples { get; set; }

    /// <summary>Heartwood Sap Level bonus (Dream C Option A: +15). Default 0.</summary>
    public static int HeartwoodSapLevelBonus { get; set; }

    /// <summary>Enraged Soloist starting HP fraction (Dream C Option B: 0.4;
    /// consumer M6-001, D4). Default 0.</summary>
    public static double SoloistStartHpFraction { get; set; }

    /// <summary>Soloist organ rewrites (standard 3, GDD line 444; Dream C
    /// Option B: 4). Default 3.</summary>
    public static int SoloistRewriteCount { get; set; } = 3;

    /// <summary>Soloist Seeds dropped on victory (standard 3; Dream C Option
    /// B: 5). Default 3.</summary>
    public static int SoloistSeedPayout { get; set; } = 3;

    /// <summary>Feral mutation cap (standard 3; Dream C Option B: 4; consumer
    /// M5-001, D4). Default 3.</summary>
    public static int FeralCap { get; set; } = 3;

    /// <summary>Enraged Soloist flag — set when any soloist effect applies
    /// (D11); M6-001 queries the flag + params. Default false.</summary>
    public static bool EnragedSoloist { get; set; }
}