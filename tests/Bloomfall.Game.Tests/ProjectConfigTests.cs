using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-003-25d impl-plan Cycle 5 (AC 2, AC 8 local half): text pin on
/// `src/Bloomfall.Game/project.godot` — both renderer keys must be
/// `forward_plus` (eval note 2: desktop AND mobile switched together, no
/// deliberate-choice ambiguity) and no `gl_compatibility` may remain.
/// Pure text parse, no Godot types instantiated (headless xunit safety,
/// SceneBindingTests pattern: RepoRoot() via BLOOMFALL.sln walk).
/// </summary>
public class ProjectConfigTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string ProjectGodotPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "project.godot");

    /// <summary>
    /// AC 2: desktop renderer key is forward_plus AND the mobile override is
    /// forward_plus — both keys switched (eval note 2). Whitespace-tolerant
    /// around `=`, exact on the key strings.
    /// </summary>
    [Fact]
    public void Renderer_IsForwardPlus()
    {
        string text = File.ReadAllText(ProjectGodotPath);

        // Desktop key: renderer/rendering_method="forward_plus" (mobile line
        // carries `rendering_method.mobile` before `=`, so it cannot match here).
        Regex desktopKey = new(@"renderer/rendering_method\s*=\s*""forward_plus""");
        Assert.True(desktopKey.IsMatch(text),
            "project.godot missing renderer/rendering_method=\"forward_plus\"");

        // Mobile override: renderer/rendering_method.mobile="forward_plus"
        // (dot escaped — it is a literal key character, not a wildcard).
        Regex mobileKey = new(@"renderer/rendering_method\.mobile\s*=\s*""forward_plus""");
        Assert.True(mobileKey.IsMatch(text),
            "project.godot missing renderer/rendering_method.mobile=\"forward_plus\" (eval note 2: both keys switched)");
    }

    /// <summary>
    /// AC 2: the gl_compatibility renderer is fully gone — no occurrence of
    /// the string anywhere in project.godot.
    /// </summary>
    [Fact]
    public void Renderer_NoGlCompatibilityLeft()
    {
        string text = File.ReadAllText(ProjectGodotPath);
        Assert.DoesNotContain("gl_compatibility", text);
    }
}
