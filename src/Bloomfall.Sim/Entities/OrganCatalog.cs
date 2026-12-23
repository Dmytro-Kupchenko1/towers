using System.Text.Json;
using Bloomfall.Sim.Grid;

namespace Bloomfall.Sim.Entities;

/// <summary>
/// A base organ definition from data/organs.json (GDD §6, M1-002). Dmg/Rate
/// are optional per organ — only Thorn (12 DMG / 1.0 RATE) is GDD Appendix A
/// pinned; other organs gain stats as their systems land. M1-003 adds the
/// optional combat keys: Rng (targeting range in tiles) and ProjectileSpeed
/// (tiles/sec) — Thorn carries the flagged tuning defaults (4 / 10, GDD
/// unpinned; data/organs.json $comment). M3-004 Cycle 7 (AC 7) adds the
/// optional boolean HitsAir (`hits_air`, data-driven air targeting — hum is
/// the first carrier; absent/false → ground-only eligibility).
/// </summary>
public sealed record OrganDef(string Id, string Kind, int? Dmg, double? Rate,
    int? Rng = null, double? ProjectileSpeed = null, bool HitsAir = false);

/// <summary>
/// Organ catalog loaded from data/organs.json (M1-002, ARCHITECTURE §9 —
/// validate every data file at load time). Missing file → raw
/// FileNotFoundException; malformed JSON or missing required keys →
/// <see cref="MapLoadException"/> with the M0-001 message contract. `dmg`/
/// `rate`/`rng`/`projectile_speed` are optional and validated as numbers when
/// present (rate/projectile_speed may be fractional; rng must be an integer);
/// `hits_air` is an optional boolean (M3-004 Cycle 7, fail-fast
/// `organ_hits_air_invalid` when present and not true/false).
/// The default (empty) catalog backs the empty default Sim, so
/// planting with any organ id is rejected as unknown.
/// </summary>
public sealed class OrganCatalog
{
    private readonly Dictionary<string, OrganDef> _organs;

    public OrganCatalog() : this(new Dictionary<string, OrganDef>(StringComparer.Ordinal)) { }

    public OrganCatalog(Dictionary<string, OrganDef> organs) => _organs = organs;

    /// <summary>Organ by id, or null when unknown (empty default catalog → all unknown).</summary>
    public OrganDef? Find(string id) =>
        _organs.TryGetValue(id, out OrganDef? def) ? def : null;

    /// <summary>All loaded organs (id → def).</summary>
    public IReadOnlyDictionary<string, OrganDef> All => _organs;

    public static OrganCatalog Load(string path)
    {
        string text = File.ReadAllText(path); // raw FileNotFoundException on missing file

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
            if (!root.TryGetProperty("organs", out JsonElement organs)
                || organs.ValueKind != JsonValueKind.Array)
                throw new MapLoadException(path, "organs", "organs_key_missing",
                    $"{path}: [organs_key_missing] organs — required top-level array is missing");

            var organsById = new Dictionary<string, OrganDef>(StringComparer.Ordinal);
            int index = 0;
            foreach (JsonElement entry in organs.EnumerateArray())
            {
                index++;
                string id = ReadString(entry, path, "id", "organ_id_missing");
                string kind = ReadString(entry, path, "kind", "organ_kind_missing");
                int? dmg = ReadOptionalInt(entry, path, "dmg", "organ_dmg_invalid");
                double? rate = ReadOptionalDouble(entry, path, "rate", "organ_rate_invalid");
                int? rng = ReadOptionalInt(entry, path, "rng", "organ_rng_invalid");
                double? projectileSpeed = ReadOptionalDouble(entry, path, "projectile_speed",
                    "organ_projectile_speed_invalid");
                // M3-004 Cycle 7 (AC 7): data-driven air eligibility (hum carries
                // hits_air true; every other organ leaves it false/absent).
                bool hitsAir = ReadOptionalBool(entry, path, "hits_air", "organ_hits_air_invalid");

                if (!organsById.TryAdd(id, new OrganDef(id, kind, dmg, rate, rng, projectileSpeed, hitsAir)))
                    throw new MapLoadException(path, "id", "organ_id_duplicate",
                        $"{path}: [organ_id_duplicate] id — organ '{id}' appears more than once (entry #{index})");
            }

            return new OrganCatalog(organsById);
        }
    }

    private static string ReadString(JsonElement entry, string path, string key, string missingRule)
    {
        if (!entry.TryGetProperty(key, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — required string key is missing");
        return value.GetString()!;
    }

    private static int? ReadOptionalInt(JsonElement entry, string path, string key, string invalidRule)
    {
        if (!entry.TryGetProperty(key, out JsonElement value))
            return null; // optional
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int result))
            throw new MapLoadException(path, key, invalidRule,
                $"{path}: [{invalidRule}] {key} — expected an integer, got {value.ValueKind}");
        return result;
    }

    private static double? ReadOptionalDouble(JsonElement entry, string path, string key, string invalidRule)
    {
        if (!entry.TryGetProperty(key, out JsonElement value))
            return null; // optional
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out double result))
            throw new MapLoadException(path, key, invalidRule,
                $"{path}: [{invalidRule}] {key} — expected a number, got {value.ValueKind}");
        return result;
    }

    private static bool ReadOptionalBool(JsonElement entry, string path, string key, string invalidRule)
    {
        if (!entry.TryGetProperty(key, out JsonElement value))
            return false; // optional, absent → false
        if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
            throw new MapLoadException(path, key, invalidRule,
                $"{path}: [{invalidRule}] {key} — expected a boolean, got {value.ValueKind}");
        return value.GetBoolean();
    }
}