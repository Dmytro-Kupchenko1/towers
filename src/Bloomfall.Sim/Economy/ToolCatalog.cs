using System.Text.Json;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Tools;

namespace Bloomfall.Sim.Economy;

/// <summary>
/// Tool catalog loaded from data/tools.json (M2-002, GDD §9 — validate every
/// data file at load time, ARCHITECTURE §9). The seven canonical tools are
/// REQUIRED; missing file → raw FileNotFoundException (per-file contract);
/// malformed JSON or schema violations → <see cref="MapLoadException"/> with
/// the M0-001 message contract. <c>cooldown_seconds</c> is required per tool
/// (tool_cooldown_missing / tool_cooldown_invalid); the sickle additionally
/// requires <c>radius</c> (tool_radius_missing / tool_radius_invalid — D-3).
/// An id outside the seven canonical ids → tool_unknown; a canonical id
/// absent from the file → tool_missing. The attunement block + mvp_hero
/// mapping (R-4) are read by <c>Attunement</c> (C3), not here.
/// </summary>
public sealed class ToolCatalog
{
    /// <summary>The seven canonical GDD §9 tool ids, in file order.</summary>
    public static readonly string[] CanonicalIds =
    {
        "sickle", "prune_shears", "graft_knife", "lantern",
        "wheelbarrow", "rain_calling", "seed_cache",
    };

    private readonly List<ToolDef> _tools;

    public ToolCatalog() : this(new List<ToolDef>()) { }

    public ToolCatalog(List<ToolDef> tools) => _tools = tools;

    /// <summary>All loaded tools in file order.</summary>
    public IReadOnlyList<ToolDef> Tools => _tools;

    /// <summary>Tool by id, or null when unknown.</summary>
    public ToolDef? Find(string id)
    {
        foreach (ToolDef tool in _tools)
        {
            if (string.Equals(tool.Id, id, StringComparison.Ordinal))
                return tool;
        }
        return null;
    }

    public static ToolCatalog Load(string path)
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
            if (!root.TryGetProperty("tools", out JsonElement tools)
                || tools.ValueKind != JsonValueKind.Array)
                throw new MapLoadException(path, "tools", "tools_key_missing",
                    $"{path}: [tools_key_missing] tools — required top-level array is missing");

            var loaded = new List<ToolDef>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int index = 0;
            foreach (JsonElement entry in tools.EnumerateArray())
            {
                index++;
                string id = ReadString(entry, path, "id", "tool_id_missing");

                if (Array.IndexOf(CanonicalIds, id) < 0)
                    throw new MapLoadException(path, "id", "tool_unknown",
                        $"{path}: [tool_unknown] id — unknown tool id '{id}' (entry #{index})");
                if (!seen.Add(id))
                    throw new MapLoadException(path, "id", "tool_id_duplicate",
                        $"{path}: [tool_id_duplicate] id — tool '{id}' appears more than once (entry #{index})");

                if (!entry.TryGetProperty("cooldown_seconds", out JsonElement cooldown)
                    || cooldown.ValueKind != JsonValueKind.Number)
                    throw new MapLoadException(path, "cooldown_seconds", "tool_cooldown_missing",
                        $"{path}: [tool_cooldown_missing] cooldown_seconds — required number key is missing");
                if (!cooldown.TryGetDouble(out double cooldownSeconds))
                    throw new MapLoadException(path, "cooldown_seconds", "tool_cooldown_invalid",
                        $"{path}: [tool_cooldown_invalid] cooldown_seconds — expected a number, got {cooldown.ValueKind}");

                int? radius = null;
                if (id == "sickle")
                {
                    // D-3: the sickle is the only AoE tool with a radius today.
                    if (!entry.TryGetProperty("radius", out JsonElement radiusElement)
                        || radiusElement.ValueKind != JsonValueKind.Number)
                        throw new MapLoadException(path, "radius", "tool_radius_missing",
                            $"{path}: [tool_radius_missing] radius — required number key is missing for the sickle");
                    if (!radiusElement.TryGetInt32(out int radiusValue))
                        throw new MapLoadException(path, "radius", "tool_radius_invalid",
                            $"{path}: [tool_radius_invalid] radius — expected an integer, got {radiusElement.ValueKind}");
                    radius = radiusValue;
                }

                loaded.Add(new ToolDef(id, cooldownSeconds, radius));
            }

            foreach (string canonical in CanonicalIds)
            {
                if (!seen.Contains(canonical))
                    throw new MapLoadException(path, "id", "tool_missing",
                        $"{path}: [tool_missing] id — required tool '{canonical}' is missing from data/tools.json");
            }

            // Attunement block (GDD §8: −30% cooldown, +50% effect for attuned
            // tools; grove trim + combined cap carried for M7, not applied).
            if (!root.TryGetProperty("attunement", out JsonElement attunement)
                || attunement.ValueKind != JsonValueKind.Object)
                throw new MapLoadException(path, "attunement", "tool_attunement_missing",
                    $"{path}: [tool_attunement_missing] attunement — required object key is missing");
            double cooldownMultiplier = ReadDouble(attunement, path, "attuned_cooldown_multiplier", "tool_attunement_missing");
            double effectMultiplier = ReadDouble(attunement, path, "attuned_effect_multiplier", "tool_attunement_missing");
            double groveTrimMax = ReadDouble(attunement, path, "grove_trim_max", "tool_attunement_missing");
            double combinedCooldownCap = ReadDouble(attunement, path, "combined_cooldown_cap", "tool_attunement_missing");

            // MVP hero mapping (R-4): GDD §8's prose table has no data home, so
            // mvp_hero encodes it. Unknown hero id → fail fast (tool_hero_unknown);
            // only Maren ships in the vertical slice (§15) until M4 adds heroes.
            if (!root.TryGetProperty("mvp_hero", out JsonElement hero)
                || hero.ValueKind != JsonValueKind.Object)
                throw new MapLoadException(path, "mvp_hero", "tool_hero_missing",
                    $"{path}: [tool_hero_missing] mvp_hero — required object key is missing");
            string heroId = ReadString(hero, path, "id", "tool_hero_missing");
            if (Array.IndexOf(KnownHeroIds, heroId) < 0)
                throw new MapLoadException(path, "mvp_hero", "tool_hero_unknown",
                    $"{path}: [tool_hero_unknown] mvp_hero.id — unknown hero id '{heroId}'");
            if (!hero.TryGetProperty("attuned", out JsonElement attuned)
                || attuned.ValueKind != JsonValueKind.Array)
                throw new MapLoadException(path, "mvp_hero", "tool_attuned_missing",
                    $"{path}: [tool_attuned_missing] mvp_hero.attuned — required array key is missing");
            var attunedIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (JsonElement entry in attuned.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.String)
                    throw new MapLoadException(path, "mvp_hero", "tool_attuned_invalid",
                        $"{path}: [tool_attuned_invalid] mvp_hero.attuned — expected string entries");
                string toolId = entry.GetString()!;
                if (Array.IndexOf(CanonicalIds, toolId) < 0)
                    throw new MapLoadException(path, "mvp_hero", "tool_unknown",
                        $"{path}: [tool_unknown] mvp_hero.attuned — unknown tool id '{toolId}'");
                attunedIds.Add(toolId);
            }

            var catalog = new ToolCatalog(loaded);
            catalog.Attunement = new Attunement(attunedIds, cooldownMultiplier, effectMultiplier,
                groveTrimMax, combinedCooldownCap);
            return catalog;
        }
    }

    /// <summary>Hero ids the loader knows (R-4: fail fast on anything else).
    /// Only Maren ships in the vertical slice (§15); M4 adds the rest.</summary>
    public static readonly string[] KnownHeroIds = { "maren" };

    /// <summary>MVP hero attunement (C3). Null on the default empty catalog.</summary>
    public Attunement? Attunement { get; private set; }

    private static double ReadDouble(JsonElement element, string path, string key, string missingRule)
    {
        if (!element.TryGetProperty(key, out JsonElement value) || value.ValueKind != JsonValueKind.Number)
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — required number key is missing");
        if (!value.TryGetDouble(out double result))
            throw new MapLoadException(path, key, missingRule + "_invalid",
                $"{path}: [{missingRule}_invalid] {key} — expected a number, got {value.ValueKind}");
        return result;
    }

    private static string ReadString(JsonElement entry, string path, string key, string missingRule)
    {
        if (!entry.TryGetProperty(key, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — required string key is missing");
        return value.GetString()!;
    }
}