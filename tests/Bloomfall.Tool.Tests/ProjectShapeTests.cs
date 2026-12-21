using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Tool.Tests;

/// <summary>
/// Project-shape guards (impl-plan Cycle 1, AC 7): tools/StoryBoard mirrors
/// tools/SyncData (net8.0, Exe, zero PackageReferences) and
/// Bloomfall.Tool.Tests mirrors Sim.Tests pins + references StoryBoard.
/// XML comments are stripped before scanning (knowledge backlog-001: the Sim
/// arch guard failed on its own comment saying "zero Godot dependencies").
/// </summary>
public class ProjectShapeTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string ReadCsproj(string relativePath)
    {
        string path = Path.Combine(RepoRoot(), relativePath);
        Assert.True(File.Exists(path), $"missing {relativePath}");
        // Strip XML comments so prose like "zero PackageReferences" in a comment
        // can't fool the scanner (knowledge backlog-001).
        return Regex.Replace(File.ReadAllText(path), "<!--.*?-->", string.Empty, RegexOptions.Singleline);
    }

    [Fact]
    public void StoryBoard_Csproj_MirrorsSyncData()
    {
        string csproj = ReadCsproj("tools/StoryBoard/StoryBoard.csproj");
        Assert.Contains("<TargetFramework>net8.0</TargetFramework>", csproj);
        Assert.Contains("<OutputType>Exe</OutputType>", csproj);
        Assert.Contains("<Nullable>enable</Nullable>", csproj);
        Assert.Contains("<ImplicitUsings>enable</ImplicitUsings>", csproj);
        Assert.DoesNotContain("<PackageReference", csproj);
    }

    [Fact]
    public void ToolTests_Csproj_ReferencesStoryBoard_AndMirrorsSimTestsPins()
    {
        string csproj = ReadCsproj("tests/Bloomfall.Tool.Tests/Bloomfall.Tool.Tests.csproj");
        Assert.Contains("../../tools/StoryBoard/StoryBoard.csproj", csproj);
        Assert.Contains("Microsoft.NET.Test.Sdk\" Version=\"17.11.1\"", csproj);
        Assert.Contains("xunit\" Version=\"2.9.2\"", csproj);
        Assert.Contains("xunit.runner.visualstudio\" Version=\"2.8.2\"", csproj);
    }
}