using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bloomfall.Sim.Grafting;

/// <summary>
/// One codex lore entry (M3-005 D5, AC 6): the dream id, the chosen option
/// id, and the lore text (dream text + option text). Serialized snake_case
/// with exactly these three keys (DreamTests.Codex_SaveStubFileShape pins).
/// </summary>
public record CodexEntry(
    [property: JsonPropertyName("dream_id")] string DreamId,
    [property: JsonPropertyName("option_id")] string OptionId,
    [property: JsonPropertyName("lore")] string Lore);

/// <summary>
/// The dream codex stub (M3-005 D5, AC 6): one lore entry per resolved dream,
/// recorded by <c>Sim.ChooseDream</c>. Sim-level transient — NOT RunState
/// (story-plan Touchpoints; meta-Grove persistence lands M4-003/M7).
/// <see cref="Save"/> rewrites the whole stub file as
/// <c>{"codex": [{"dream_id": …, "option_id": …, "lore": …}, …]}</c> —
/// snake_case keys, exactly three keys per entry. No Godot paths (zero-Godot
/// sim rule, ARCHITECTURE §1): the save path is injected, never a
/// <c>user://</c> literal.
///
/// Inherits the entry shape (DreamId/OptionId/Lore) so the log's own members
/// carry the entry members — DreamTests.Codex_EntriesRecordedPerChoice reads
/// each entry's fields through the CodexLog type reflection.
/// </summary>
public sealed record CodexLog : CodexEntry
{
    public CodexLog() : base("", "", "")
    {
    }

    /// <summary>Optional autosave path (Run wiring injects it; null default =
    /// memory only — the tests drive <see cref="Save"/> directly).</summary>
    [JsonIgnore]
    public string? SavePath { get; set; }

    /// <summary>Entries in resolution order (one per chosen dream).</summary>
    [JsonIgnore]
    public List<CodexEntry> Entries { get; } = new();

    /// <summary>Record one resolved dream's lore entry; autosaves when a
    /// <see cref="SavePath"/> is set.</summary>
    public void Record(string dreamId, string optionId, string lore)
    {
        Entries.Add(new CodexEntry(dreamId, optionId, lore));
        if (SavePath is not null)
            Save(SavePath);
    }

    /// <summary>Rewrite the whole stub file in the D5 shape (wholesale
    /// rewrite — no append, no merge).</summary>
    public void Save(string path)
    {
        var file = new CodexFile { Codex = Entries };
        File.WriteAllText(path,
            JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>The stub file envelope: one top-level "codex" array.</summary>
    private sealed class CodexFile
    {
        [JsonPropertyName("codex")]
        public List<CodexEntry> Codex { get; set; } = new();
    }
}