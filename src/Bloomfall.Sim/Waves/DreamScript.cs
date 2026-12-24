using System.Text.Json;
using Bloomfall.Sim.Grid;

namespace Bloomfall.Sim.Waves;

/// <summary>One dream effect (M3-005 D9): a canonical effect id (D6) plus a
/// numeric value — flag effects carry <c>value: 1</c> (single numeric effect
/// shape). Applied in data order (D11) when the dream option is chosen.</summary>
public sealed record DreamEffect(string Type, double Value);

/// <summary>One dream option (M3-005 D9): option id (A/B), kind (boon/curse),
/// option text, and its effects.</summary>
public sealed record DreamOption(string Id, string Kind, string Text, List<DreamEffect> Effects);

/// <summary>One dream definition (M3-005 D9): the wave after which the dream
/// triggers (2/6/10 on Heartwood, GDD Dreams table), the dream id, the dream
/// text, and its two options.</summary>
public sealed record DreamDefinition(int AfterWave, string Id, string Text, List<DreamOption> Options);

/// <summary>
/// The dream catalog (M3-005 D9, ARCHITECTURE §2 Waves/ folder): loaded from
/// data/dreams/heartwood.json, wired by Run.cs as <c>sim.Dreams</c> (null on
/// hand-built test Sims, like <c>Script</c>/<c>Director</c>). Consumed at
/// dream-wave completion to set the pending dream (D10). Pure data: no RNG,
/// no transcendentals.
/// </summary>
public sealed class DreamScript
{
    private readonly List<DreamDefinition> _dreams;

    public DreamScript(IEnumerable<DreamDefinition> dreams)
    {
        _dreams = new List<DreamDefinition>(dreams);
    }

    /// <summary>All dream definitions in data order.</summary>
    public IReadOnlyList<DreamDefinition> Dreams => _dreams;

    /// <summary>Fetch the dream that triggers after the given wave (data
    /// order; first match wins).</summary>
    public bool TryGetAfterWave(int afterWave, out DreamDefinition definition)
    {
        foreach (DreamDefinition dream in _dreams)
        {
            if (dream.AfterWave == afterWave)
            {
                definition = dream;
                return true;
            }
        }
        definition = null!;
        return false;
    }

    /// <summary>
    /// Load and validate the dream script at <paramref name="path"/> — fail
    /// fast with <see cref="MapLoadException"/> per the M0-001 convention
    /// ("{FilePath}: [{RuleId}] {Field} — {detail}"). Missing file →
    /// <c>dream_file_missing</c>; malformed JSON → <c>json_parse</c> (the
    /// convention every data loader uses).
    /// </summary>
    public static DreamScript Load(string path)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(File.ReadAllText(path));
        }
        catch (FileNotFoundException)
        {
            throw new MapLoadException(path, "dreams", "dream_file_missing",
                $"{path}: [dream_file_missing] dreams — dream script file is missing.");
        }
        catch (DirectoryNotFoundException)
        {
            throw new MapLoadException(path, "dreams", "dream_file_missing",
                $"{path}: [dream_file_missing] dreams — dream script file is missing.");
        }
        catch (JsonException e)
        {
            throw new MapLoadException(path, "$", "json_parse",
                $"{path}: [json_parse] $ — file is not valid JSON: {e.Message}");
        }

        using (doc)
        {
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new MapLoadException(path, "$", "json_parse",
                    $"{path}: [json_parse] $ — dream script root must be a JSON object.");

            if (!root.TryGetProperty("dreams", out JsonElement dreamsEl)
                || dreamsEl.ValueKind != JsonValueKind.Array)
                throw new MapLoadException(path, "dreams", "dreams_missing",
                    $"{path}: [dreams_missing] dreams — required array of dream definitions.");

            var dreams = new List<DreamDefinition>();
            int dreamIndex = -1;
            foreach (JsonElement dreamEl in dreamsEl.EnumerateArray())
            {
                dreamIndex++;
                string fieldPrefix = $"dreams[{dreamIndex}]";
                if (dreamEl.ValueKind != JsonValueKind.Object)
                    throw new MapLoadException(path, fieldPrefix, "dream_object",
                        $"{path}: [dream_object] {fieldPrefix} — dream must be a JSON object.");

                string id = ReadString(dreamEl, "id", fieldPrefix, path);
                int afterWave = ReadInt(dreamEl, "after_wave", fieldPrefix, path);
                string text = ReadString(dreamEl, "text", fieldPrefix, path);

                if (!dreamEl.TryGetProperty("options", out JsonElement optionsEl)
                    || optionsEl.ValueKind != JsonValueKind.Array)
                    throw new MapLoadException(path, $"{fieldPrefix}.options", "options_missing",
                        $"{path}: [options_missing] {fieldPrefix}.options — required array of options.");

                var options = new List<DreamOption>();
                int optionIndex = -1;
                foreach (JsonElement optionEl in optionsEl.EnumerateArray())
                {
                    optionIndex++;
                    string optionField = $"{fieldPrefix}.options[{optionIndex}]";
                    if (optionEl.ValueKind != JsonValueKind.Object)
                        throw new MapLoadException(path, optionField, "option_object",
                            $"{path}: [option_object] {optionField} — option must be a JSON object.");

                    string optionId = ReadString(optionEl, "id", optionField, path);
                    string kind = ReadString(optionEl, "kind", optionField, path);
                    string optionText = ReadString(optionEl, "text", optionField, path);

                    if (!optionEl.TryGetProperty("effects", out JsonElement effectsEl)
                        || effectsEl.ValueKind != JsonValueKind.Array)
                        throw new MapLoadException(path, $"{optionField}.effects", "effects_missing",
                            $"{path}: [effects_missing] {optionField}.effects — required array of effects.");

                    var effects = new List<DreamEffect>();
                    int effectIndex = -1;
                    foreach (JsonElement effectEl in effectsEl.EnumerateArray())
                    {
                        effectIndex++;
                        string effectField = $"{optionField}.effects[{effectIndex}]";
                        string effectType = ReadString(effectEl, "type", effectField, path);
                        if (!effectEl.TryGetProperty("value", out JsonElement valueEl)
                            || valueEl.ValueKind != JsonValueKind.Number)
                            throw new MapLoadException(path, $"{effectField}.value", "effect_value",
                                $"{path}: [effect_value] {effectField}.value — effect '{effectType}' value must be a number.");
                        effects.Add(new DreamEffect(effectType, valueEl.GetDouble()));
                    }

                    options.Add(new DreamOption(optionId, kind, optionText, effects));
                }

                dreams.Add(new DreamDefinition(afterWave, id, text, options));
            }

            return new DreamScript(dreams);
        }
    }

    private static string ReadString(JsonElement parent, string key, string fieldPrefix, string path)
    {
        if (!parent.TryGetProperty(key, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            throw new MapLoadException(path, $"{fieldPrefix}.{key}", "dream_field_missing",
                $"{path}: [dream_field_missing] {fieldPrefix}.{key} — must be a string.");
        return value.GetString()!;
    }

    private static int ReadInt(JsonElement parent, string key, string fieldPrefix, string path)
    {
        if (!parent.TryGetProperty(key, out JsonElement value)
            || value.ValueKind != JsonValueKind.Number
            || !value.TryGetInt32(out int result))
            throw new MapLoadException(path, $"{fieldPrefix}.{key}", "dream_field_missing",
                $"{path}: [dream_field_missing] {fieldPrefix}.{key} — must be an integer.");
        return result;
    }
}