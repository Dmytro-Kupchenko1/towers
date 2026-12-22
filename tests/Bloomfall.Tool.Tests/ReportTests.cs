using Bloomfall.StoryBoard;
using Xunit;

namespace Bloomfall.Tool.Tests;

/// <summary>
/// `storyboard report` contract (impl-plan Cycle 4, AC 9): STATUS summary with
/// the counts the sdlc-status verdict consumes; pipeline position + resume
/// action per story; INDEX drift; unsatisfied deps; stale-knowledge count
/// (entries lacking `verified-on`); read-only.
/// </summary>
public class ReportTests : IDisposable
{
    private readonly string _root;

    public ReportTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "storyboard-report-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "PROGRESS", "stories"));
        Directory.CreateDirectory(Path.Combine(_root, "PROGRESS", "knowledge"));
        File.WriteAllText(Path.Combine(_root, "BLOOMFALL.sln"), "");
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private void WriteStory(string key, string state, string dependsOn = "[]", params string[] artifacts)
    {
        string dir = Path.Combine(_root, "PROGRESS", "stories", key);
        Directory.CreateDirectory(dir);
        var fm = $"story-key: {key}\nstate: {state}\ndepends-on: {dependsOn}\n";
        File.WriteAllText(Path.Combine(dir, "story.md"), $"---\n{fm}---\n\n# User Story: {key} fixture\n");
        foreach (string artifact in artifacts)
            if (artifact != "story.md") // story.md already written with frontmatter
                File.WriteAllText(Path.Combine(dir, artifact), $"# {artifact}\ncontent\n");
    }

    private static string Snapshot(string root) =>
        string.Join("\n", Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .OrderBy(f => f)
            .Select(f => Path.GetRelativePath(root, f) + ":" + File.ReadAllText(f)));

    [Fact]
    public void Report_StatusLine_CarriesTheVerdictCounts()
    {
        WriteStory("M7-001-a", "done", "[]", "story.md", "story-plan.md", "story-evaluation.md",
            "impl-plan.md", "impl-plan-evaluation.md", "impl-report.md", "review.md");
        WriteStory("M7-002-b", "in progress", "[]", "story.md", "story-plan.md", "story-evaluation.md",
            "impl-plan.md", "impl-plan-evaluation.md");
        WriteStory("M7-003-c", "blocked", "[]", "story.md");
        WriteStory("M7-004-d", "todo", "[]", "story.md");

        string report = ReportCommand.Report(_root);
        Assert.Contains("STATUS — 4 stories (1 done, 1 blocked, 2 in flight)", report);
    }

    [Fact]
    public void Report_EscalationFile_MarksStoryBlocked()
    {
        WriteStory("M7-005-e", "in progress", "[]", "story.md");
        File.WriteAllText(Path.Combine(_root, "PROGRESS", "stories", "M7-005-e", "ESCALATION.md"), "# escalated\n");
        string report = ReportCommand.Report(_root);
        Assert.Contains("STATUS — 1 stories (0 done, 1 blocked, 0 in flight)", report);
    }

    [Fact]
    public void Report_PositionAndResume_ForImplementedStory()
    {
        WriteStory("M7-002-b", "in progress", "[]", "story.md", "story-plan.md", "story-evaluation.md",
            "impl-plan.md", "impl-plan-evaluation.md");
        File.WriteAllText(Path.Combine(_root, "PROGRESS", "stories", "M7-002-b", "impl-plan-evaluation.md"),
            "# impl-plan-evaluation.md\nVERDICT: APPROVED\n");
        string report = ReportCommand.Report(_root);
        Assert.Contains("M7-002-b", report);
        Assert.Contains("impl-plan-evaluation.md", report);
        Assert.Contains("dispatch step 5", report);
    }

    [Fact]
    public void Report_PositionAndResume_ForFreshStory()
    {
        WriteStory("M7-006-f", "todo", "[]", "story.md");
        string report = ReportCommand.Report(_root);
        Assert.Contains("dispatch step 1", report);
    }

    [Fact]
    public void Report_PositionAndResume_ForManualQaStage()
    {
        // impl-report.md done → next is step 6a (test plan).
        WriteStory("M7-013-m", "in progress", "[]", "story.md", "story-plan.md", "story-evaluation.md",
            "impl-plan.md", "impl-plan-evaluation.md", "impl-report.md");
        Assert.Contains("dispatch step 6a", ReportCommand.Report(_root));

        // test-plan.md done → next is step 6b (manual test execution).
        WriteStory("M7-014-n", "in progress", "[]", "story.md", "story-plan.md", "story-evaluation.md",
            "impl-plan.md", "impl-plan-evaluation.md", "impl-report.md", "test-plan.md");
        Assert.Contains("dispatch step 6b", ReportCommand.Report(_root));

        // test-report.md done → next is step 7 (review/commit/PR).
        WriteStory("M7-015-o", "in progress", "[]", "story.md", "story-plan.md", "story-evaluation.md",
            "impl-plan.md", "impl-plan-evaluation.md", "impl-report.md", "test-plan.md", "test-report.md");
        Assert.Contains("dispatch step 7", ReportCommand.Report(_root));
    }

    [Fact]
    public void Report_DetectsIndexDrift()
    {
        WriteStory("M7-007-g", "in progress", "[]", "story.md");
        WriteStory("M7-008-h", "done", "[]", "story.md");
        // Hand-written INDEX: h missing entirely, g's state stale.
        File.WriteAllText(Path.Combine(_root, "PROGRESS", "INDEX.md"),
            "# Story Index\n\n| Story key | Title | State | Depends on | Branch | PR |\n" +
            "|-----------|-------|-------|------------|--------|----|\n" +
            "| M7-007-g | M7-007-g fixture | todo | — | — | — |\n");

        string report = ReportCommand.Report(_root);
        Assert.Contains("M7-008-h", report); // missing from INDEX
        Assert.Contains("M7-007-g", report); // state mismatch
        Assert.Contains("drift", report, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Report_UnsatisfiedDeps_Listed()
    {
        WriteStory("M7-009-i", "todo", dependsOn: "[M7-010-j]", "[]", "story.md");
        WriteStory("M7-010-j", "in progress", "[]", "story.md");
        string report = ReportCommand.Report(_root);
        Assert.Contains("M7-009-i", report);
        Assert.Contains("M7-010-j", report);
        Assert.Contains("dep", report, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Report_StaleKnowledge_CountsEntriesWithoutVerifiedOn()
    {
        WriteStory("M7-011-k", "todo", "[]", "story.md");
        File.WriteAllText(Path.Combine(_root, "PROGRESS", "knowledge", "2026-12-x.md"),
            "## 2026-12-01 — M7-011-k — fresh thing\nverified-on: 2026-12-01\n\nSome text.\n\n" +
            "## 2026-12-02 — M7-011-k — stale thing\n\nNo verified-on here.\n");
        File.WriteAllText(Path.Combine(_root, "PROGRESS", "knowledge", "README.md"),
            "## not an entry\nverified-on: 2026-12-01\n"); // README excluded

        string report = ReportCommand.Report(_root);
        Assert.Contains("STALE KNOWLEDGE: 1", report);
    }

    [Fact]
    public void Report_IsReadOnly()
    {
        WriteStory("M7-012-l", "in progress", "[]", "story.md", "impl-plan.md");
        string before = Snapshot(_root);
        ReportCommand.Report(_root);
        Assert.Equal(before, Snapshot(_root));
    }
}