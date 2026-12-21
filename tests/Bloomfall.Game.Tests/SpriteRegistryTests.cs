using System.IO;
using Bloomfall.Game.View;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M1-004 Cycle 8 (AC 3/4): pure path mapping for sprite lookups plus an
/// on-disk existence walk — red until Cycle 7's PNGs are present under
/// src/Bloomfall.Game/res/sprites/.
/// </summary>
public class SpriteRegistryTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    [Fact]
    public void PathFor_Frames_StageSuffixed()
    {
        Assert.Equal("res://res/sprites/frames/bulb_s0.png", SpriteRegistry.PathFor("frame", "bulb", 0));
        Assert.Equal("res://res/sprites/frames/stalk_s0.png", SpriteRegistry.PathFor("frame", "stalk", 0));
        Assert.Equal("res://res/sprites/frames/maw_s0.png", SpriteRegistry.PathFor("frame", "maw", 0));
        Assert.Equal("res://res/sprites/frames/bulb_s2.png", SpriteRegistry.PathFor("frame", "bulb", 2));
    }

    [Fact]
    public void PathFor_Enemies_NoStageSuffix()
    {
        Assert.Equal("res://res/sprites/enemies/cinderling.png", SpriteRegistry.PathFor("enemy", "cinderling", 0));
        Assert.Equal("res://res/sprites/enemies/husk.png", SpriteRegistry.PathFor("enemy", "husk", 0));
    }

    [Fact]
    public void EveryWaveOneSprite_ExistsOnDisk()
    {
        // Cycle 7's committed PNGs must back every registry entry Wave 1 uses.
        string root = RepoRoot();
        string[][] entries =
        {
            new[] { "frame", "bulb", "0" },
            new[] { "frame", "stalk", "0" },
            new[] { "frame", "maw", "0" },
            new[] { "enemy", "cinderling", "0" },
            new[] { "enemy", "husk", "0" },
        };
        foreach (string[] entry in entries)
        {
            string path = SpriteRegistry.PathFor(entry[0], entry[1], int.Parse(entry[2]));
            // res:// maps to src/Bloomfall.Game/ in the Godot project.
            string disk = Path.Combine(root, "src", "Bloomfall.Game",
                path.Substring("res://".Length));
            Assert.True(File.Exists(disk), $"missing sprite on disk: {disk}");
        }
    }
}
