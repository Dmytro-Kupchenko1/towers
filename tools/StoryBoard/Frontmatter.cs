namespace Bloomfall.StoryBoard;

/// <summary>
/// Pure parser/serializer for story.md frontmatter: a `---`-fenced block of
/// `key: value` lines. No console, no filesystem, no Godot — text logic only
/// (knowledge m0-003 #2). Key order is preserved; values are kept verbatim so
/// parse → serialize → parse round-trips identically. `[a, b]` values are
/// additionally exposed as lists via <see cref="GetList"/>.
/// </summary>
public sealed class Frontmatter
{
    /// <summary>Keys present in live story.md frontmatter (parser is generic —
    /// any `key: value` line parses; this list documents the known set).</summary>
    public static readonly string[] KnownKeys =
    {
        "story-key", "state", "lane", "depends-on", "branch", "pr", "lane-rationale",
    };

    private readonly List<Entry> _entries = new();

    public record Entry(string Key, string Value);

    /// <summary>Parsed entries in source order.</summary>
    public IReadOnlyList<Entry> Entries => _entries;

    /// <summary>Lines inside the fence that had no `:` (skipped, but reported).</summary>
    public IReadOnlyList<string> MalformedLines => _malformed;

    private readonly List<string> _malformed = new();

    /// <summary>Value for <paramref name="key"/>, or null when absent (optional
    /// keys are absent, never an error).</summary>
    public string? Get(string key) =>
        _entries.FirstOrDefault(e => e.Key == key)?.Value;

    /// <summary>
    /// List view of a `[a, b]` value. `[]` → empty; missing key → empty;
    /// non-bracketed value → single trimmed item.
    /// </summary>
    public IReadOnlyList<string> GetList(string key)
    {
        string? raw = Get(key);
        if (raw is null)
            return Array.Empty<string>();
        if (raw.StartsWith('[') && raw.EndsWith(']'))
        {
            string inner = raw[1..^1].Trim();
            if (inner.Length == 0)
                return Array.Empty<string>();
            return inner.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
        }
        return new[] { raw };
    }

    /// <summary>
    /// Parse a document. Text that does not open with a `---` fence line yields
    /// an empty parse (no frontmatter). Lines between the fences are split on
    /// the FIRST `:`; key and value are trimmed. Lines without a colon are
    /// recorded in <see cref="MalformedLines"/> and skipped.
    /// </summary>
    public static Frontmatter Parse(string text)
    {
        var fm = new Frontmatter();
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != "---")
            return fm;

        int close = -1;
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "---")
            {
                close = i;
                break;
            }
        }
        if (close < 0)
            return fm; // unterminated fence → treat as no frontmatter

        for (int i = 1; i < close; i++)
        {
            string line = lines[i];
            if (line.Trim().Length == 0)
                continue;
            int colon = line.IndexOf(':');
            if (colon < 0)
            {
                fm._malformed.Add(line);
                continue;
            }
            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            if (key.Length == 0)
            {
                fm._malformed.Add(line);
                continue;
            }
            fm._entries.Add(new Entry(key, value));
        }
        return fm;
    }

    /// <summary>
    /// Serialize back to a `---`-fenced block (trailing newline included),
    /// preserving key order and values verbatim.
    /// </summary>
    public string Serialize()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("---\n");
        foreach (Entry e in _entries)
            sb.Append(e.Key).Append(": ").Append(e.Value).Append('\n');
        sb.Append("---\n");
        return sb.ToString();
    }

    /// <summary>
    /// Split a document into its frontmatter and body. A document without an
    /// opening `---` fence gets an empty frontmatter and the whole text as body.
    /// </summary>
    public static Frontmatter ParseAndSplitBody(string text, out string body)
    {
        string normalized = text.Replace("\r\n", "\n");
        string[] lines = normalized.Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != "---")
        {
            body = text;
            return Parse(text);
        }

        int close = -1;
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "---")
            {
                close = i;
                break;
            }
        }
        if (close < 0)
        {
            body = text;
            return Parse(text);
        }

        // Body = everything after the closing fence line (including its newline).
        int bodyStart = 0;
        for (int i = 0; i <= close; i++)
        {
            bodyStart += lines[i].Length + 1; // +1 for the consumed '\n'
        }
        body = bodyStart <= normalized.Length ? normalized[bodyStart..] : string.Empty;
        return Parse(normalized);
    }
}