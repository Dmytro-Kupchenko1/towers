namespace Bloomfall.StoryBoard;

/// <summary>
/// One story on the board: parsed from `PROGRESS/stories/&lt;key&gt;/story.md`
/// (frontmatter + H1 title). Pure data — no console, no Godot.
/// </summary>
public sealed record StoryRecord(
    string Key,
    string Title,
    string State,
    string Lane,
    IReadOnlyList<string> DependsOn,
    string? Branch,
    string? Pr,
    string Dir);

/// <summary>
/// Loads every story under `&lt;repoRoot&gt;/PROGRESS/stories/*/story.md`.
/// The story key comes from frontmatter `story-key` (falling back to the
/// directory name); the title from the `# User Story: …` H1, falling back to
/// the key's slug words.
/// </summary>
public static class BoardStore
{
    public static IReadOnlyList<StoryRecord> Load(string repoRoot)
    {
        string storiesDir = Path.Combine(repoRoot, "PROGRESS", "stories");
        var records = new List<StoryRecord>();
        if (!Directory.Exists(storiesDir))
            return records;

        foreach (string dir in Directory.GetDirectories(storiesDir))
        {
            string storyPath = Path.Combine(dir, "story.md");
            if (!File.Exists(storyPath))
                continue;

            string text = File.ReadAllText(storyPath);
            Frontmatter fm = Frontmatter.ParseAndSplitBody(text, out string body);
            string dirName = Path.GetFileName(dir);
            string key = fm.Get("story-key") ?? dirName;

            records.Add(new StoryRecord(
                Key: key,
                Title: ExtractTitle(body, key),
                State: fm.Get("state") ?? string.Empty,
                Lane: fm.Get("lane") ?? string.Empty,
                DependsOn: fm.GetList("depends-on"),
                Branch: NullIfBlank(fm.Get("branch")),
                Pr: NullIfBlank(fm.Get("pr")),
                Dir: dir));
        }
        return records;
    }

    /// <summary>Title = text after `User Story:` in the first `# User Story:`
    /// heading; slug fallback (key segments after milestone-NNN, capitalized)
    /// when no such heading exists.</summary>
    public static string ExtractTitle(string body, string key)
    {
        foreach (string line in body.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.StartsWith("# ") && trimmed.Contains("User Story:"))
            {
                int idx = trimmed.IndexOf("User Story:") + "User Story:".Length;
                string title = trimmed[idx..].Trim();
                if (title.Length > 0)
                    return title;
            }
        }
        string[] parts = key.Split('-');
        var slug = parts.Length > 2 ? parts[2..] : parts;
        string words = string.Join(" ", slug);
        return words.Length > 0 ? char.ToUpperInvariant(words[0]) + words[1..] : key;
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}