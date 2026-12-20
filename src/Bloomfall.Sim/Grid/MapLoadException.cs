namespace Bloomfall.Sim.Grid;

/// <summary>
/// Fail-fast map load error (ARCHITECTURE §9 — validate every data file at load
/// time). Carries the file path being loaded, the offending JSON field/key, and
/// a short named rule id. Message convention: "{FilePath}: [{RuleId}] {Field} — {detail}".
/// </summary>
public sealed class MapLoadException : Exception
{
    public string FilePath { get; }
    public string Field { get; }
    public string RuleId { get; }

    public MapLoadException(string filePath, string field, string ruleId, string message)
        : base(message)
    {
        FilePath = filePath;
        Field = field;
        RuleId = ruleId;
    }
}