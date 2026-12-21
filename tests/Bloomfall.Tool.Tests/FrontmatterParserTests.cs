using Bloomfall.StoryBoard;
using Xunit;

namespace Bloomfall.Tool.Tests;

/// <summary>
/// Frontmatter parser contract (impl-plan Cycle 1): --- fenced key: value
/// blocks, inline lists, optional keys, malformed-line tolerance, round-trip.
/// Pure text logic — no Godot, no filesystem.
/// </summary>
public class FrontmatterParserTests
{
    private const string FullBlock =
        "---\n" +
        "story-key: M0-001-data-driven-map-load\n" +
        "state: done\n" +
        "lane: full\n" +
        "depends-on: [M0-001, M0-002]\n" +
        "branch: sdlc/M0-001-data-driven-map-load\n" +
        "pr: https://github.com/Dmytro-Kupchenko1/towers/pull/1 (merged)\n" +
        "---\n" +
        "\n# User Story: Test\n";

    [Fact]
    public void Parse_AllCurrentKeys_AreRetrievable()
    {
        var fm = Frontmatter.Parse(FullBlock);
        Assert.Equal("M0-001-data-driven-map-load", fm.Get("story-key"));
        Assert.Equal("done", fm.Get("state"));
        Assert.Equal("full", fm.Get("lane"));
        Assert.Equal("[M0-001, M0-002]", fm.Get("depends-on"));
        Assert.Equal("sdlc/M0-001-data-driven-map-load", fm.Get("branch"));
        Assert.Equal("https://github.com/Dmytro-Kupchenko1/towers/pull/1 (merged)", fm.Get("pr"));
    }

    [Fact]
    public void Parse_InlineList_YieldsItems()
    {
        var fm = Frontmatter.Parse(FullBlock);
        Assert.Equal(new[] { "M0-001", "M0-002" }, fm.GetList("depends-on"));
    }

    [Fact]
    public void Parse_EmptyList_IsEmptyNotError()
    {
        var fm = Frontmatter.Parse("---\nstory-key: M9-001-x\nstate: todo\ndepends-on: []\n---\n");
        Assert.Empty(fm.GetList("depends-on"));
    }

    [Fact]
    public void Parse_MissingOptionalKeys_AbsentNotNullError()
    {
        var fm = Frontmatter.Parse("---\nstory-key: M9-001-x\nstate: todo\n---\n");
        Assert.Null(fm.Get("branch"));
        Assert.Null(fm.Get("pr"));
        Assert.Null(fm.Get("lane"));
        Assert.Equal("todo", fm.Get("state"));
    }

    [Fact]
    public void Parse_NoFrontmatter_IsEmptyParse()
    {
        var fm = Frontmatter.Parse("# just markdown, no fence\n");
        Assert.Empty(fm.Entries);
        Assert.Null(fm.Get("story-key"));
    }

    [Fact]
    public void Parse_MalformedLine_NoColon_IsFlaggedAndSkipped()
    {
        var fm = Frontmatter.Parse("---\nstory-key: M9-001-x\nthis line has no colon\nstate: todo\n---\n");
        Assert.Contains("this line has no colon", fm.MalformedLines);
        Assert.Equal("M9-001-x", fm.Get("story-key"));
        Assert.Equal("todo", fm.Get("state"));
        Assert.Equal(2, fm.Entries.Count);
    }

    [Fact]
    public void RoundTrip_ParseSerializeParse_IsIdentical()
    {
        var fm = Frontmatter.Parse(FullBlock);
        var reparsed = Frontmatter.Parse(fm.Serialize());
        Assert.Equal(fm.Entries, reparsed.Entries);
        Assert.Equal(fm.Serialize(), reparsed.Serialize());
    }

    [Fact]
    public void Serialize_PreservesKeyOrder()
    {
        var fm = Frontmatter.Parse(FullBlock);
        var serialized = fm.Serialize();
        Assert.StartsWith("---\nstory-key:", serialized);
        var lines = serialized.Split('\n');
        Assert.Equal("story-key: M0-001-data-driven-map-load", lines[1].TrimEnd('\r'));
        Assert.Equal("state: done", lines[2].TrimEnd('\r'));
        Assert.Equal("lane: full", lines[3].TrimEnd('\r'));
        Assert.Equal("depends-on: [M0-001, M0-002]", lines[4].TrimEnd('\r'));
        Assert.Equal("branch: sdlc/M0-001-data-driven-map-load", lines[5].TrimEnd('\r'));
    }
}