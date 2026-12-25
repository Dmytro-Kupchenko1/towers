using Bloomfall.StoryBoard;
using Xunit;

namespace Bloomfall.Tool.Tests;

/// <summary>
/// `storyboard set` contract (impl-plan Cycle 3, AC 8): state replacement
/// preserves everything else byte-for-byte; branch/pr add/update; state
/// vocabulary + key regex + file-shape validation with NO writes on failure;
/// INDEX regenerated in the same invocation (single writer).
/// </summary>
public class StorySetTests : IDisposable
{
    private readonly string _root;

    public StorySetTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "storyboard-set-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "PROGRESS", "stories", "M7-001-test-story"));
        File.WriteAllText(Path.Combine(_root, "BLOOMFALL.sln"), "");
        File.WriteAllText(Path.Combine(_root, "PROGRESS", "stories", "M7-001-test-story", "story.md"),
            "---\n" +
            "story-key: M7-001-test-story\n" +
            "state: todo\n" +
            "lane: full\n" +
            "depends-on: []\n" +
            "---\n" +
            "\n# User Story: Test story\n\nBody text stays put.\n");
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private string StoryPath => Path.Combine(_root, "PROGRESS", "stories", "M7-001-test-story", "story.md");
    private string IndexPath => Path.Combine(_root, "PROGRESS", "INDEX.md");

    [Fact]
    public void Set_State_ReplacesStateLineAndPreservesEverythingElse()
    {
        int exit = SetCommand.Set(_root, "M7-001-test-story", "in progress", branch: null, pr: null);
        Assert.Equal(0, exit);

        string content = File.ReadAllText(StoryPath);
        Assert.Contains("state: in progress", content);
        Assert.Contains("story-key: M7-001-test-story", content);
        Assert.Contains("lane: full", content);
        Assert.Contains("depends-on: []", content);
        Assert.Contains("# User Story: Test story", content);
        Assert.Contains("Body text stays put.", content);
        Assert.DoesNotContain("state: todo", content);
    }

    [Fact]
    public void Set_BranchAndPr_AddWhenAbsent()
    {
        int exit = SetCommand.Set(_root, "M7-001-test-story", "todo",
            branch: "sdlc/M7-001-test-story", pr: "https://example.test/pr/1");
        Assert.Equal(0, exit);
        string content = File.ReadAllText(StoryPath);
        Assert.Contains("branch: sdlc/M7-001-test-story", content);
        Assert.Contains("pr: https://example.test/pr/1", content);
    }

    [Fact]
    public void Set_BranchAndPr_UpdateWhenPresent_NoDuplicates()
    {
        SetCommand.Set(_root, "M7-001-test-story", "todo", branch: "old-branch", pr: "old-pr");
        int exit = SetCommand.Set(_root, "M7-001-test-story", "todo", branch: "new-branch", pr: "new-pr");
        Assert.Equal(0, exit);
        string content = File.ReadAllText(StoryPath);
        Assert.Contains("branch: new-branch", content);
        Assert.Contains("pr: new-pr", content);
        Assert.DoesNotContain("old-branch", content);
        Assert.DoesNotContain("old-pr", content);
        Assert.Equal(1, content.Split('\n').Count(l => l.StartsWith("branch:")));
        Assert.Equal(1, content.Split('\n').Count(l => l.StartsWith("pr:")));
    }

    [Theory]
    [InlineData("bogus")]
    [InlineData("In Progress")]
    [InlineData("shipped")]
    [InlineData("")]
    public void Set_InvalidState_FailsWithoutWrites(string state)
    {
        string before = File.ReadAllText(StoryPath);
        int exit = SetCommand.Set(_root, "M7-001-test-story", state, branch: null, pr: null);
        Assert.NotEqual(0, exit);
        Assert.Equal(before, File.ReadAllText(StoryPath));
        Assert.False(File.Exists(IndexPath));
    }

    [Theory]
    [InlineData("todo")]
    [InlineData("new")]
    [InlineData("in progress")]
    [InlineData("code review")]
    [InlineData("in test")]
    [InlineData("done")]
    [InlineData("blocked")]
    public void Set_ValidStates_Accepted(string state)
    {
        Assert.Equal(0, SetCommand.Set(_root, "M7-001-test-story", state, branch: null, pr: null));
    }

    [Theory]
    [InlineData("m9-001-bad-case")]     // milestone must be uppercase M0-M7 or BACKLOG
    [InlineData("M99-001-x")]           // milestone out of range
    [InlineData("M1-1-x")]              // NNN must be 3 digits
    [InlineData("M1-001-Bad")]          // slug must be lowercase
    public void Set_InvalidKey_FailsWithoutWrites(string key)
    {
        string before = File.ReadAllText(StoryPath);
        int exit = SetCommand.Set(_root, key, "todo", branch: null, pr: null);
        Assert.NotEqual(0, exit);
        Assert.Equal(before, File.ReadAllText(StoryPath));
        Assert.False(File.Exists(IndexPath));
    }

    [Fact]
    public void Set_UnknownStoryKey_ErrorsWithoutWrites()
    {
        int exit = SetCommand.Set(_root, "M9-002-no-such-story", "todo", branch: null, pr: null);
        Assert.NotEqual(0, exit);
        Assert.False(File.Exists(IndexPath));
    }

    [Fact]
    public void Set_VisMilestoneKey_Accepted()
    {
        string dir = Path.Combine(_root, "PROGRESS", "stories", "VIS-001-visual-polish");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "story.md"),
            "---\n" +
            "story-key: VIS-001-visual-polish\n" +
            "state: todo\n" +
            "lane: full\n" +
            "depends-on: []\n" +
            "---\n" +
            "\n# User Story: Vis story\n");

        int exit = SetCommand.Set(_root, "VIS-001-visual-polish", "new", branch: null, pr: null);
        Assert.Equal(0, exit);
        Assert.Contains("state: new", File.ReadAllText(Path.Combine(dir, "story.md")));
    }

    [Fact]
    public void Set_MalformedStoryMd_NoFrontmatter_ErrorsWithoutWrites()
    {
        File.WriteAllText(StoryPath, "# no frontmatter here\n");
        int exit = SetCommand.Set(_root, "M7-001-test-story", "todo", branch: null, pr: null);
        Assert.NotEqual(0, exit);
        Assert.Equal("# no frontmatter here\n", File.ReadAllText(StoryPath));
        Assert.False(File.Exists(IndexPath));
    }

    [Fact]
    public void Set_RegeneratesIndexInSameInvocation()
    {
        int exit = SetCommand.Set(_root, "M7-001-test-story", "in progress", branch: "sdlc/M7-001-test-story", pr: null);
        Assert.Equal(0, exit);
        Assert.True(File.Exists(IndexPath));
        string index = File.ReadAllText(IndexPath);
        Assert.Contains("| M7-001-test-story | Test story | in progress | — | sdlc/M7-001-test-story | — |", index);
        Assert.Contains("Generated by tools/StoryBoard — do not edit", index);
    }
}