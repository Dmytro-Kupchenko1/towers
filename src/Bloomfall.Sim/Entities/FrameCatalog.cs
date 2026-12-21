using System.Text.Json;
using Bloomfall.Sim.Grid;

namespace Bloomfall.Sim.Entities;

/// <summary>
/// A plantable frame definition from data/frames.json (GDD §6, M1-002).
/// Sockets = organ slot count; SapCost = Sap to plant (Bulb 40 is GDD
/// Appendix A-pinned; other costs are tuning defaults marked in the file).
/// </summary>
public sealed record FrameDef(string Id, int Sockets, int SapCost);

/// <summary>
/// Frame catalog loaded from data/frames.json (M1-002, ARCHITECTURE §9 —
/// validate every data file at load time). Missing file → raw
/// FileNotFoundException from File.ReadAllText (consistent with the
/// enemies/waves/fertility per-file behavior). Malformed JSON or missing /
/// invalid keys → <see cref="MapLoadException"/> with the M0-001 message
/// contract "{path}: [{rule_id}] {field} — {detail}". Duplicate ids fail fast
/// (no silent last-wins). The default (empty) catalog backs the empty default
/// Sim, so planting with any frame id is rejected as unknown.
/// </summary>
public sealed class FrameCatalog
{
    private readonly Dictionary<string, FrameDef> _frames;

    public FrameCatalog() : this(new Dictionary<string, FrameDef>(StringComparer.Ordinal)) { }

    public FrameCatalog(Dictionary<string, FrameDef> frames) => _frames = frames;

    /// <summary>Frame by id, or null when unknown (empty default catalog → all unknown).</summary>
    public FrameDef? Find(string id) =>
        _frames.TryGetValue(id, out FrameDef? def) ? def : null;

    /// <summary>All loaded frames (id → def).</summary>
    public IReadOnlyDictionary<string, FrameDef> All => _frames;

    public static FrameCatalog Load(string path)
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
            if (!root.TryGetProperty("frames", out JsonElement frames)
                || frames.ValueKind != JsonValueKind.Array)
                throw new MapLoadException(path, "frames", "frames_key_missing",
                    $"{path}: [frames_key_missing] frames — required top-level array is missing");

            var framesById = new Dictionary<string, FrameDef>(StringComparer.Ordinal);
            int index = 0;
            foreach (JsonElement entry in frames.EnumerateArray())
            {
                index++;
                string id = ReadString(entry, path, "id", "frame_id_missing");
                int sockets = ReadInt(entry, path, "sockets", "frame_sockets_missing");
                int sapCost = ReadInt(entry, path, "sap_cost", "frame_sap_cost_missing");

                if (!framesById.TryAdd(id, new FrameDef(id, sockets, sapCost)))
                    throw new MapLoadException(path, "id", "frame_id_duplicate",
                        $"{path}: [frame_id_duplicate] id — frame '{id}' appears more than once (entry #{index})");
            }

            return new FrameCatalog(framesById);
        }
    }

    private static string ReadString(JsonElement entry, string path, string key, string missingRule)
    {
        if (!entry.TryGetProperty(key, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — required string key is missing");
        return value.GetString()!;
    }

    private static int ReadInt(JsonElement entry, string path, string key, string missingRule)
    {
        if (!entry.TryGetProperty(key, out JsonElement value))
            throw new MapLoadException(path, key, missingRule,
                $"{path}: [{missingRule}] {key} — required integer key is missing");
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int result))
            throw new MapLoadException(path, key, missingRule + "_invalid",
                $"{path}: [{missingRule}_invalid] {key} — expected an integer, got {value.ValueKind}");
        return result;
    }
}