using Bloomfall.StoryBoard;
using Xunit;

namespace Bloomfall.Tool.Tests;

/// <summary>
/// CLI host contract (impl-plan Cycle 5): `StoryBoardCli.Run(args, repoRoot)`
/// over a temp fixture repo — set/report/regen dispatch, exit codes, usage on
/// stderr for unknown commands / missing args, no writes on validation failure.
/// </summary>
public class CliTests : IDisposable
{
    private readonly string _root;

    public CliTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "storyboard-cli-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "PROGRESS", "stories", "M7-001-test-story"));
        File.WriteAllText(Path.Combine(_root, "BLOOMFALL.sln"), "");
        File.WriteAllText(Path.Combine(_root, "PROGRESS", "stories", "M7-001-test-story", "story.md"),
            "---\n" +
            "story-key: M7-001-test-story\n" +
            "state: todo\n" +
            "lane: full\n" +
            "---\n" +
            "\n# User Story: CLI test story\n");
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private string StoryPath => Path.Combine(_root, "PROGRESS", "stories", "M7-001-test-story", "story.md");
    private string IndexPath => Path.Combine(_root, "PROGRESS", "INDEX.md");

    /// <summary>Run with stdout/stderr captured into (out, err).</summary>
    private static int RunCaptured(string[] args, string root, out string stdout, out string stderr)
    {
        var outBuf = new StringWriter();
        var errBuf = new StringWriter();
        TextWriter oldOut = Console.Out, oldErr = Console.Error;
        Console.SetOut(outBuf);
        Console.SetError(errBuf);
        int exit;
        try
        {
            exit = StoryBoardCli.Run(args, root);
        }
        finally
        {
            Console.SetOut(oldOut);
            Console.SetError(oldErr);
        }
        stdout = outBuf.ToString();
        stderr = errBuf.ToString();
        return exit;
    }

    [Fact]
    public void Run_Set_UpdatesFrontmatterAndRegeneratesIndex()
    {
        int exit = RunCaptured(
            new[] { "set", "M7-001-test-story", "in progress", "--branch", "sdlc/M7-001-test-story" },
            _root, out _, out _);
        Assert.Equal(0, exit);
        Assert.Contains("state: in progress", File.ReadAllText(StoryPath));
        Assert.Contains("branch: sdlc/M7-001-test-story", File.ReadAllText(StoryPath));
        Assert.Contains("| M7-001-test-story | CLI test story | in progress | — | sdlc/M7-001-test-story | — |",
            File.ReadAllText(IndexPath));
    }

    [Fact]
    public void Run_Set_InvalidState_ExitsNonZero_NoWrites()
    {
        string before = File.ReadAllText(StoryPath);
        int exit = RunCaptured(new[] { "set", "M7-001-test-story", "bogus" }, _root, out _, out _);
        Assert.NotEqual(0, exit);
        Assert.Equal(before, File.ReadAllText(StoryPath));
        Assert.False(File.Exists(IndexPath));
    }

    [Fact]
    public void Run_Report_ExitsZero_WithStatusSummary()
    {
        int exit = RunCaptured(new[] { "report" }, _root, out string stdout, out _);
        Assert.Equal(0, exit);
        Assert.Contains("STATUS — 1 stories", stdout);
        Assert.Contains("VERDICT: DONE — 1 stories", stdout);
    }

    [Fact]
    public void Run_Regen_WritesIndexWithoutStateChange()
    {
        string before = File.ReadAllText(StoryPath);
        int exit = RunCaptured(new[] { "regen" }, _root, out _, out _);
        Assert.Equal(0, exit);
        Assert.Equal(before, File.ReadAllText(StoryPath)); // no state change
        Assert.True(File.Exists(IndexPath));
        Assert.Contains("| M7-001-test-story | CLI test story | todo | — | — | — |",
            File.ReadAllText(IndexPath));
    }

    [Theory]
    [InlineData(new object[] { new string[] { "frobnicate" } })]           // unknown command
    [InlineData(new object[] { new string[] { "set" } })]                  // missing args
    [InlineData(new object[] { new string[] { "set", "M7-001-test-story" } })] // missing state
    [InlineData(new object[] { new string[] { "report", "extra" } })]      // unexpected arg
    public void Run_UnknownCommandOrMissingArgs_UsageExit2(string[] args)
    {
        int exit = RunCaptured(args, _root, out _, out string stderr);
        Assert.Equal(2, exit);
        Assert.Contains("usage", stderr, StringComparison.OrdinalIgnoreCase);
    }
}