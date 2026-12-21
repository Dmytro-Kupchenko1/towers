using System.Text;

namespace Bloomfall.StoryBoard;

/// <summary>
/// `storyboard report` core (AC 9, impl-plan Cycle 4): read-only STATUS report
/// consumed by the sdlc-status skill. Pure string output — no writes anywhere.
/// Carries the counts the verdict contract needs:
/// `STATUS — &lt;n&gt; stories (&lt;done&gt; done, &lt;blocked&gt; blocked, &lt;in flight&gt; in flight)`
/// and ends with `VERDICT: DONE — &lt;n&gt; stories (&lt;done&gt; done, &lt;blocked&gt; blocked)`.
/// </summary>
public static class ReportCommand
{
    /// <summary>Pipeline artifact order (sdlc-status skill step 3).</summary>
    private static readonly string[] ArtifactOrder =
    {
        "story.md", "story-plan.md", "story-evaluation.md",
        "impl-plan.md", "impl-plan-evaluation.md", "impl-report.md",
        "test-plan.md", "test-report.md", "review.md",
    };

    public static string Report(string repoRoot)
    {
        var records = BoardStore.Load(repoRoot);
        var byKey = records.ToDictionary(r => r.Key, StringComparer.Ordinal);
        var sb = new StringBuilder();

        int done = 0, blocked = 0;
        foreach (StoryRecord r in records)
        {
            if (r.State == "done") done++;
            if (IsBlocked(repoRoot, r)) blocked++;
        }
        int inFlight = records.Count - done - blocked;

        sb.Append($"STATUS — {records.Count} stories ({done} done, {blocked} blocked, {inFlight} in flight)\n\n");
        sb.Append("| key | state | last artifact | next step / resume action |\n");
        sb.Append("|-----|-------|---------------|---------------------------|\n");
        foreach (StoryRecord r in records.OrderBy(r => r.Key, StringComparer.Ordinal))
        {
            string last = LastArtifact(repoRoot, r);
            sb.Append('|').Append(' ').Append(r.Key).Append(" | ")
              .Append(r.State).Append(" | ").Append(last).Append(" | ")
              .Append(ResumeAction(repoRoot, r, last)).Append(" |\n");
        }

        // INDEX drift (sdlc-status step 4).
        var drift = DetectDrift(repoRoot, byKey);
        sb.Append('\n');
        if (drift.Count == 0)
            sb.Append("INDEX DRIFT: none\n");
        else
        {
            sb.Append("INDEX DRIFT:\n");
            foreach (string line in drift)
                sb.Append("- ").Append(line).Append('\n');
        }

        // Unsatisfied depends-on (sdlc-status step 5).
        var unsatisfied = new List<string>();
        foreach (StoryRecord r in records)
        foreach (string dep in r.DependsOn)
        {
            if (!byKey.TryGetValue(dep, out StoryRecord? d) || d.State != "done")
                unsatisfied.Add($"{r.Key} depends on {dep}" +
                    (d is null ? " (missing)" : $" (state '{d.State}', not done)"));
        }
        sb.Append('\n');
        if (unsatisfied.Count == 0)
            sb.Append("DEPENDENCIES: all satisfied\n");
        else
        {
            sb.Append("UNSATISFIED DEPENDENCIES:\n");
            foreach (string line in unsatisfied)
                sb.Append("- ").Append(line).Append('\n');
        }

        // Stale knowledge (risk 4 pinned formula): each `## ` section in
        // PROGRESS/knowledge/*.md (README.md excluded) lacking `verified-on:`.
        int stale = CountStaleKnowledge(repoRoot);
        sb.Append('\n');
        sb.Append($"STALE KNOWLEDGE: {stale}\n");

        // Verdict contract final line (sdlc-status skill).
        sb.Append('\n');
        sb.Append($"VERDICT: DONE — {records.Count} stories ({done} done, {blocked} blocked)\n");
        return sb.ToString();
    }

    /// <summary>ESCALATION.md present ⇒ blocked/escalated (sdlc-status step 3).</summary>
    private static bool IsBlocked(string repoRoot, StoryRecord r) =>
        r.State == "blocked" || File.Exists(Path.Combine(r.Dir, "ESCALATION.md"));

    /// <summary>Last existing pipeline artifact, in <see cref="ArtifactOrder"/>.</summary>
    private static string LastArtifact(string repoRoot, StoryRecord r)
    {
        string last = ArtifactOrder[0];
        foreach (string artifact in ArtifactOrder)
            if (File.Exists(Path.Combine(r.Dir, artifact)))
                last = artifact;
        return last;
    }

    /// <summary>
    /// Concrete resume action for every story (sdlc-status: "For every story
    /// not done, state the concrete resume action").
    /// </summary>
    private static string ResumeAction(string repoRoot, StoryRecord r, string lastArtifact)
    {
        if (File.Exists(Path.Combine(r.Dir, "ESCALATION.md")))
            return $"{r.Key}: state '{r.State}', ESCALATION.md present → blocked; human escalation review required";
        if (r.State == "done")
            return $"{r.Key}: done — no action";

        bool approved = IsApproved(Path.Combine(r.Dir, lastArtifact));
        string step = lastArtifact switch
        {
            "story.md" => "step 1 (`sdlc-plan-story`)",
            "story-plan.md" => "step 2 (`sdlc-evaluate-story`)",
            "story-evaluation.md" => approved
                ? "step 3 (`sdlc-plan-implementation`)"
                : "step 1 revision (`sdlc-plan-story` — evaluation said REVISE)",
            "impl-plan.md" => "step 4 (`sdlc-evaluate-plan`)",
            "impl-plan-evaluation.md" => approved
                ? "step 5 (`sdlc-implement`)"
                : "step 3 revision (`sdlc-plan-implementation` — evaluation said REVISE)",
            "impl-report.md" => "step 6a (`sdlc-test-plan`)",
            "test-plan.md" => "step 6b (`sdlc-manual-test`)",
            "test-report.md" => "step 7 (`sdlc-review`)",
            "review.md" => "step 7 (`sdlc-review` — review artifact present, state not done)",
            _ => "step 1 (`sdlc-plan-story`)",
        };
        return $"{r.Key}: state '{r.State}', last artifact {lastArtifact}" +
            (lastArtifact is "story-evaluation.md" or "impl-plan-evaluation.md"
                ? $" ({(approved ? "APPROVED" : "not approved")})"
                : string.Empty) +
            $" → dispatch {step}";
    }

    private static bool IsApproved(string path)
    {
        if (!File.Exists(path)) return false;
        try { return File.ReadAllText(path).Contains("APPROVED", StringComparison.Ordinal); }
        catch (IOException) { return false; }
    }

    /// <summary>
    /// Compare parsed INDEX.md rows against frontmatter (sdlc-status step 4):
    /// stories missing from INDEX, or state mismatches.
    /// </summary>
    private static List<string> DetectDrift(string repoRoot, Dictionary<string, StoryRecord> byKey)
    {
        var drift = new List<string>();
        string indexPath = Path.Combine(repoRoot, "PROGRESS", "INDEX.md");
        var indexStates = new Dictionary<string, string>(StringComparer.Ordinal);
        if (File.Exists(indexPath))
        {
            foreach (string line in File.ReadAllLines(indexPath))
            {
                string t = line.Trim();
                if (!t.StartsWith('|') || t.StartsWith("| Story key") || t.StartsWith("|---") || t.StartsWith("|--"))
                    continue;
                string[] cells = t.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length >= 3)
                    indexStates[cells[0]] = cells[2];
            }
        }
        foreach (StoryRecord r in byKey.Values.OrderBy(r => r.Key, StringComparer.Ordinal))
        {
            if (!indexStates.TryGetValue(r.Key, out string? indexState))
                drift.Add($"{r.Key}: missing from INDEX");
            else if (indexState != r.State)
                drift.Add($"{r.Key}: state mismatch (INDEX '{indexState}', frontmatter '{r.State}')");
        }
        foreach (string key in indexStates.Keys.Where(k => !byKey.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal))
            drift.Add($"{key}: in INDEX but no story.md");
        return drift;
    }

    /// <summary>
    /// Stale-knowledge count (impl-plan risk 4, pinned formula): knowledge
    /// entry blocks = `## ` sections in `PROGRESS/knowledge/*.md` (README.md
    /// excluded); a block is stale when it lacks `verified-on:`.
    /// </summary>
    private static int CountStaleKnowledge(string repoRoot)
    {
        string knowledgeDir = Path.Combine(repoRoot, "PROGRESS", "knowledge");
        if (!Directory.Exists(knowledgeDir))
            return 0;

        int stale = 0;
        foreach (string file in Directory.GetFiles(knowledgeDir, "*.md"))
        {
            if (Path.GetFileName(file).Equals("README.md", StringComparison.OrdinalIgnoreCase))
                continue;
            string[] lines = File.ReadAllText(file).Replace("\r\n", "\n").Split('\n');
            var section = new List<string>();
            foreach (string line in lines)
            {
                if (line.StartsWith("## "))
                {
                    stale += FlushSection(section);
                    section.Clear();
                    section.Add(line);
                }
                else if (section.Count > 0)
                    section.Add(line);
            }
            stale += FlushSection(section);
        }
        return stale;
    }

    private static int FlushSection(List<string> section)
    {
        if (section.Count == 0) return 0;
        return section.Any(l => l.Contains("verified-on:", StringComparison.Ordinal)) ? 0 : 1;
    }
}