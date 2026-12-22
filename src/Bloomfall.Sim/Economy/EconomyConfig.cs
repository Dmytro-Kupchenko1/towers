using System.Text.Json;
using Bloomfall.Sim.Grid;

namespace Bloomfall.Sim.Economy;

/// <summary>
/// Economy config loaded from data/fertility.json (M1-001, GDD §7/§7.1 +
/// Appendix B starting state).
///
/// <c>sap_trickle_seconds</c> is read as the Sap-per-second RATE: the golden
/// value 0.125 means 0.125 Sap/s ≡ 1 Sap per 8 s (GDD §7). It is NOT
/// "seconds per Sap" — a re-authoring to 8 would silently yield 8 Sap/s, so
/// the loader fails loudly with <c>trickle_rate_out_of_range</c> if the rate
/// exceeds 1.0 Sap/s (impl-plan Risk #1 sanity guard).
///
/// <c>starting_sap</c> / <c>starting_fertility</c> are the Appendix B starting
/// state (line 413): 120 Sap, Fertility 0.2 as a 0–1 fraction matching the
/// fertility_bands scale. Missing keys fail fast (AC-10: the starting state
/// can never regress silently). Compost = 0 stays the wallet default — no key.
///
/// M2-001 extension (AC 6): <c>corpse_pile</c> / <c>maw</c> objects and the
/// <c>fertility_bands</c> array are now REQUIRED — missing keys fail fast with
/// the M0-001 contract (Risk #10), never default. All values come from data;
/// no C# numeric literals for the config values themselves.
/// </summary>
public sealed record EconomyConfig(
    double SapTricklePerSecond,
    int StartingSap,
    double StartingFertility,
    double RotBloomThreshold,
    CorpsePileConfig CorpsePile,
    MawConfig Maw,
    IReadOnlyList<FertilityBand> FertilityBands,
    FeedingConfig Feeding)
{
    /// <summary>
    /// Load and validate data/fertility.json. Missing file → raw
    /// FileNotFoundException from File.ReadAllText (matches the enemies.json /
    /// waves per-file behavior pinned in RunDataRootTests; only the map file is
    /// wrapped at file level). Malformed JSON or missing/invalid keys →
    /// MapLoadException with the M0-001 message contract.
    /// </summary>
    public static EconomyConfig Load(string path)
    {
        string text = File.ReadAllText(path);

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(text);
        }
        catch (JsonException e)
        {
            throw new MapLoadException(path, "$", "json_parse",
                $"{path}: [json_parse] $ — {e.Message}");
        }

        using (doc)
        {
            JsonElement root = doc.RootElement;

            double rate = ReadDouble(root, path, "sap_trickle_seconds", "sap_trickle_seconds_missing", "sap_trickle_seconds_invalid");
            if (rate > 1.0)
                throw new MapLoadException(path, "sap_trickle_seconds", "trickle_rate_out_of_range",
                    $"{path}: [trickle_rate_out_of_range] sap_trickle_seconds — {rate} Sap/s exceeds the 1.0 Sap/s sanity cap (key is read as a per-second rate; 0.125 ≡ 1 Sap per 8 s, GDD §7)");

            int startingSap = ReadInt(root, path, "starting_sap", "starting_sap_missing", "starting_sap_invalid");
            double startingFertility = ReadDouble(root, path, "starting_fertility", "starting_fertility_missing", "starting_fertility_invalid");

            // M2-003 Cycle 4 (GDD §7 line 142): rot bloom threshold — validated
            // after the starting-state keys so the M1-001 fail-fast pins
            // (starting_sap_missing / starting_fertility_missing) fire first.
            double rotBloomThreshold = ReadDouble(root, path, "rot_bloom_threshold", "rot_bloom_threshold_missing", "rot_bloom_threshold_invalid");

            CorpsePileConfig corpsePile = LoadCorpsePile(root, path);
            MawConfig maw = LoadMaw(root, path);
            IReadOnlyList<FertilityBand> bands = LoadFertilityBands(root, path);

            // M2-002 C8: `feeding` validates LAST so every existing fail-fast
            // pin (starting_sap_missing, corpse-pile/maw rules, empty bands)
            // fires first (impl-plan Risk: EconomyConfig load order).
            FeedingConfig feeding = LoadFeeding(root, path);

            return new EconomyConfig(rate, startingSap, startingFertility, rotBloomThreshold, corpsePile, maw, bands, feeding);
        }
    }

    /// <summary>feeding object (GDD §8 / M2-002 AC-8): required, every key
    /// fail-fast. Validated LAST (see Load). compost_per_growth_stage feeds
    /// one GrowthStage; overfeed_trigger_compost_per_tending_phase is the
    /// STRICT-GREATER latch threshold (C11, R-6).</summary>
    private static FeedingConfig LoadFeeding(JsonElement root, string path)
    {
        if (!root.TryGetProperty("feeding", out JsonElement obj) || obj.ValueKind != JsonValueKind.Object)
            throw new MapLoadException(path, "feeding", "feeding_missing",
                $"{path}: [feeding_missing] feeding — object is required (GDD §8, M2-002)");

        return new FeedingConfig(
            ReadDouble(obj, path, "compost_per_growth_stage", "feeding_key_missing", "feeding_key_invalid"),
            ReadDouble(obj, path, "overfeed_trigger_compost_per_tending_phase", "feeding_key_missing", "feeding_key_invalid"));
    }

    /// <summary>corpse_pile object (GDD §7.1 / M2-001): required, every key
    /// fail-fast. survives_season_turn_becomes_rot is loaded/exposed only —
    /// no season turns exist yet (WaveDirector lands M3-002, evaluator note 7).</summary>
    private static CorpsePileConfig LoadCorpsePile(JsonElement root, string path)
    {
        if (!root.TryGetProperty("corpse_pile", out JsonElement obj) || obj.ValueKind != JsonValueKind.Object)
            throw new MapLoadException(path, "corpse_pile", "corpse_pile_missing",
                $"{path}: [corpse_pile_missing] corpse_pile — object is required (GDD §7.1, M2-001)");

        return new CorpsePileConfig(
            ReadDouble(obj, path, "decay_seconds", "corpse_pile_key_missing", "corpse_pile_key_invalid"),
            ReadDouble(obj, path, "rot_threshold_seconds", "corpse_pile_key_missing", "corpse_pile_key_invalid"),
            ReadInt(obj, path, "decay_banks_compost", "corpse_pile_key_missing", "corpse_pile_key_invalid"),
            ReadDouble(obj, path, "decay_fertility_gain", "corpse_pile_key_missing", "corpse_pile_key_invalid"),
            ReadInt(obj, path, "sickle_banks_compost", "corpse_pile_key_missing", "corpse_pile_key_invalid"),
            ReadBool(obj, path, "sickle_fertility_prorated_by_age", "corpse_pile_key_missing", "corpse_pile_key_invalid"),
            ReadDouble(obj, path, "sickle_fertility_cap", "corpse_pile_key_missing", "corpse_pile_key_invalid"),
            ReadBool(obj, path, "survives_season_turn_becomes_rot", "corpse_pile_key_missing", "corpse_pile_key_invalid"));
    }

    /// <summary>maw object (GDD §7.1 / M2-001 AC 7): required, fail-fast.</summary>
    private static MawConfig LoadMaw(JsonElement root, string path)
    {
        if (!root.TryGetProperty("maw", out JsonElement obj) || obj.ValueKind != JsonValueKind.Object)
            throw new MapLoadException(path, "maw", "maw_missing",
                $"{path}: [maw_missing] maw — object is required (GDD §7.1, M2-001)");

        return new MawConfig(
            ReadInt(obj, path, "eat_radius_tiles", "maw_key_missing", "maw_key_invalid"),
            ReadDouble(obj, path, "eat_decay_rate_multiplier", "maw_key_missing", "maw_key_invalid"),
            ReadDouble(obj, path, "eat_fertility_gain", "maw_key_missing", "maw_key_invalid"));
    }

    /// <summary>
    /// fertility_bands array (GDD §7.1, AC 5/6): required and non-empty; every
    /// entry needs numeric min / max / growth_multiplier. Bands are consumed
    /// config-side (FertilityMeter.GrowthMultiplier takes them as a parameter) —
    /// never stored on RunState (evaluator note 5, serializability).
    /// </summary>
    private static IReadOnlyList<FertilityBand> LoadFertilityBands(JsonElement root, string path)
    {
        if (!root.TryGetProperty("fertility_bands", out JsonElement arr) || arr.ValueKind != JsonValueKind.Array)
            throw new MapLoadException(path, "fertility_bands", "fertility_bands_missing",
                $"{path}: [fertility_bands_missing] fertility_bands — array is required (GDD §7.1, M2-001)");

        var bands = new List<FertilityBand>();
        int index = 0;
        foreach (JsonElement entry in arr.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object
                || !entry.TryGetProperty("min", out JsonElement min) || min.ValueKind != JsonValueKind.Number
                || !entry.TryGetProperty("max", out JsonElement max) || max.ValueKind != JsonValueKind.Number
                || !entry.TryGetProperty("growth_multiplier", out JsonElement mult) || mult.ValueKind != JsonValueKind.Number
                || !min.TryGetDouble(out double minValue)
                || !max.TryGetDouble(out double maxValue)
                || !mult.TryGetDouble(out double multValue))
            {
                throw new MapLoadException(path, "fertility_bands", "fertility_bands_invalid",
                    $"{path}: [fertility_bands_invalid] fertility_bands[{index}] — entry requires numeric min, max, growth_multiplier");
            }
            bands.Add(new FertilityBand(minValue, maxValue, multValue));
            index++;
        }

        if (bands.Count == 0)
            throw new MapLoadException(path, "fertility_bands", "fertility_bands_invalid",
                $"{path}: [fertility_bands_invalid] fertility_bands — at least one band is required (GDD §7.1)");

        return bands;
    }

    private static double ReadDouble(JsonElement root, string path, string key, string missingRule, string invalidRule)
    {
        if (!root.TryGetProperty(key, out JsonElement value))
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — key is required (Appendix B / GDD §7)");
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out double result))
            throw new MapLoadException(path, key, invalidRule,
                $"{path}: [{invalidRule}] {key} — expected a number, got {value.ValueKind}");
        return result;
    }

    private static int ReadInt(JsonElement root, string path, string key, string missingRule, string invalidRule)
    {
        if (!root.TryGetProperty(key, out JsonElement value))
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — key is required (Appendix B / GDD §7)");
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int result))
            throw new MapLoadException(path, key, invalidRule,
                $"{path}: [{invalidRule}] {key} — expected an integer, got {value.ValueKind}");
        return result;
    }

    private static bool ReadBool(JsonElement root, string path, string key, string missingRule, string invalidRule)
    {
        if (!root.TryGetProperty(key, out JsonElement value))
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — key is required (GDD §7.1, M2-001)");
        if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
            throw new MapLoadException(path, key, invalidRule,
                $"{path}: [{invalidRule}] {key} — expected a boolean, got {value.ValueKind}");
        return value.GetBoolean();
    }
}

/// <summary>
/// Corpse pile config (data/fertility.json `corpse_pile`, GDD §7.1 / M2-001):
/// decay at 45 s pays decay_banks_compost Compost + decay_fertility_gain
/// Fertility one-shot; rot conversion at rot_threshold_seconds; sickle harvest
/// pays sickle_banks_compost with age-prorated Fertility capped at
/// sickle_fertility_cap (sickle_fertility_prorated_by_age).
/// </summary>
public sealed record CorpsePileConfig(
    double DecaySeconds,
    double RotThresholdSeconds,
    int DecayBanksCompost,
    double DecayFertilityGain,
    int SickleBanksCompost,
    bool SickleFertilityProratedByAge,
    double SickleFertilityCap,
    bool SurvivesSeasonTurnBecomesRot)
{
    /// <summary>Default for the no-config empty Sim (mirrors
    /// SapTricklePerSecond = 0): every decay threshold is 0/disabled and the
    /// CorpseDecaySystem.Step no-ops on DecaySeconds ≤ 0.</summary>
    public static readonly CorpsePileConfig Empty = new(0, 0, 0, 0, 0, false, 0, false);
}

/// <summary>
/// Maw eating config (data/fertility.json `maw`, GDD §7.1 / M2-001 AC 7):
/// eats corpse piles and rot tiles within Chebyshev eat_radius_tiles, paying
/// decay_banks_compost × eat_decay_rate_multiplier Compost and
/// eat_fertility_gain Fertility per target.
/// </summary>
public sealed record MawConfig(int EatRadiusTiles, double EatDecayRateMultiplier, double EatFertilityGain)
{
    /// <summary>Default for the no-config empty Sim: radius 0, no payout.</summary>
    public static readonly MawConfig Empty = new(0, 0, 0);
}

/// <summary>
/// Feeding config (data/fertility.json `feeding`, GDD §8 / M2-002 AC-8):
/// CompostPerGrowthStage is the Compost cost of one GrowthStage;
/// OverfeedTriggerCompostPerTendingPhase is the STRICT-GREATER latch
/// threshold for Compost fed in one Tending phase (C11, R-6).
/// </summary>
public sealed record FeedingConfig(double CompostPerGrowthStage, double OverfeedTriggerCompostPerTendingPhase)
{
    /// <summary>Default for the no-config empty Sim: no cost, no latch.</summary>
    public static readonly FeedingConfig Empty = new(0, 0);
}

/// <summary>
/// One fertility band (data/fertility.json `fertility_bands`, GDD §7.1):
/// [Min, Max) with a growth multiplier; the last band is inclusive of 1.0
/// (AC 5 boundary pins). Bands are ordered; lookup is first-match-wins
/// (FertilityMeter.GrowthMultiplier).
/// </summary>
public sealed record FertilityBand(double Min, double Max, double GrowthMultiplier);