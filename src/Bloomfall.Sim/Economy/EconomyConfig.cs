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
/// </summary>
public sealed record EconomyConfig(double SapTricklePerSecond, int StartingSap, double StartingFertility)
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

            return new EconomyConfig(rate, startingSap, startingFertility);
        }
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
}