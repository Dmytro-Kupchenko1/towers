using System.Text;
using System.Text.RegularExpressions;

namespace Bloomfall.StoryBoard;

/// <summary>
/// `storyboard set` core (AC 8): validate first, then rewrite the story's
/// frontmatter in memory and write story.md + regenerate PROGRESS/INDEX.md in
/// the same invocation (single-writer rule — the serial orchestrator is the
/// only caller). Any validation failure exits before any write.
/// </summary>
public static class SetCommand
{
    /// <summary>The state vocabulary (PROGRESS/README.md + sdlc-status skill).</summary>
    public static readonly string[] ValidStates =
    {
        "todo", "new", "in progress", "code review", "in test", "done", "blocked",
    };

    private static readonly Regex KeyRegex =
        new(@"^(M[0-7][a-z]?|BACKLOG|VIS)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.Compiled);

    /// <summary>Returns the process exit code (0 = success).</summary>
    public static int Set(string repoRoot, string key, string state, string? branch, string? pr)
    {
        if (!KeyRegex.IsMatch(key))
        {
            Console.Error.WriteLine($"error: invalid story key '{key}' (expected <milestone>-<NNN>-<slug>, see PROGRESS/README.md)");
            return 1;
        }
        if (!ValidStates.Contains(state))
        {
            Console.Error.WriteLine($"error: invalid state '{state}' (expected one of: {string.Join(" | ", ValidStates)})");
            return 1;
        }

        string storyPath = Path.Combine(repoRoot, "PROGRESS", "stories", key, "story.md");
        if (!File.Exists(storyPath))
        {
            Console.Error.WriteLine($"error: no story.md for '{key}' at {storyPath}");
            return 1;
        }

        string text = File.ReadAllText(storyPath);
        string normalized = text.Replace("\r\n", "\n");
        string[] lines = normalized.Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != "---")
        {
            Console.Error.WriteLine($"error: {storyPath} has no frontmatter fence");
            return 1;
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
            Console.Error.WriteLine($"error: {storyPath} has an unterminated frontmatter fence");
            return 1;
        }

        // Rebuild the frontmatter: replace state, add/update branch/pr, keep
        // every other line (order + verbatim text, including malformed ones).
        var fmLines = new List<string>();
        bool hasBranch = false, hasPr = false;
        for (int i = 1; i < close; i++)
        {
            string line = lines[i];
            int colon = line.IndexOf(':');
            if (line.Trim().Length == 0 || colon < 0)
            {
                fmLines.Add(line);
                continue;
            }
            string k = line[..colon].Trim();
            if (k == "state")
                fmLines.Add($"state: {state}");
            else if (k == "branch" && branch is not null)
            {
                fmLines.Add($"branch: {branch}");
                hasBranch = true;
            }
            else if (k == "pr" && pr is not null)
            {
                fmLines.Add($"pr: {pr}");
                hasPr = true;
            }
            else
                fmLines.Add(line);
        }
        if (branch is not null && !hasBranch)
            fmLines.Add($"branch: {branch}");
        if (pr is not null && !hasPr)
            fmLines.Add($"pr: {pr}");

        var sb = new StringBuilder();
        sb.Append("---\n");
        foreach (string line in fmLines)
            sb.Append(line).Append('\n');
        sb.Append("---\n");
        // Body = everything after the closing fence line, byte-for-byte.
        int bodyStart = 0;
        for (int i = 0; i <= close; i++)
            bodyStart += lines[i].Length + 1;
        sb.Append(bodyStart <= normalized.Length ? normalized[bodyStart..] : string.Empty);

        File.WriteAllText(storyPath, sb.ToString());

        // Single writer: regenerate INDEX.md from frontmatter in the same call.
        var records = BoardStore.Load(repoRoot);
        File.WriteAllText(Path.Combine(repoRoot, "PROGRESS", "INDEX.md"), IndexGenerator.Generate(records));
        return 0;
    }
}