using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-003-25d loop-1 cycle L1-B (BUG-01 MAJOR part 2): base soil renders
/// pixel-identical to the environment clear color and lane-vs-base diff is
/// 6 &lt; 8 (QA TC-10, seed 1234, GUI). QA measured bg (87,60,31) in-run /
/// (83,61,36) capture; Ground_Base albedo == clear color because NO
/// WorldEnvironment exists anywhere (project.godot has no environment
/// section, Boot.tscn is bare Node3D+script, Boot.cs creates none) and the
/// lit StandardMaterial3D albedo is baked kind color × AmbientCompensation(3f)
/// — ×3 clamps Vent/Heartwood/RootNode at full brightness and the dark soil
/// tones land exactly on the clear color.
/// Fix recipe pinned here (GREEN implements): Boot._Ready adds a programmatic
/// WorldEnvironment with solid BackgroundColor (dark night, contrasting the
/// soil) + ambient light; AmbientCompensation retuned ≤ 1.5; SoilTintView
/// TintAlpha ≥ 0.5. QA criteria GREEN verifies empirically: (2c) south row vs
/// bg(5,5) ≥ 10 any channel; (3b) lane vs base ≥ 8.
/// Text-pin pattern (SceneBindingTests/ProjectConfigTests): RepoRoot() via
/// BLOOMFALL.sln walk, no Godot instantiation (headless xunit safety).
/// </summary>
public class GridContrastTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string BootCsPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "Scenes", "Boot.cs");

    private static string SoilTintViewPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "SoilTintView.cs");

    private static string GridRendererPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "GridRenderer.cs");

    /// <summary>
    /// BUG-01 part 2: Boot.cs must create a programmatic WorldEnvironment with
    /// an explicit solid background color (Godot 4.8 Environment.BackgroundColor
    /// property). Today there is no WorldEnvironment anywhere — the environment
    /// clear color is the engine default, which the lit Ground_Base albedo
    /// matches pixel-for-pixel (QA: diff 0 vs required ≥ 10 on south row).
    /// Whitespace-tolerant around `=`, exact on the key strings.
    /// </summary>
    [Fact]
    public void Boot_SetsWorldEnvironment_ExplicitBackground()
    {
        string text = File.ReadAllText(BootCsPath);

        Assert.Contains("WorldEnvironment", text);

        Regex background = new(@"BackgroundColor\s*=\s*new\s+Color");
        Assert.True(background.IsMatch(text),
            "Boot.cs missing explicit Environment.BackgroundColor assignment " +
            "(WorldEnvironment with solid dark-night background required; " +
            "QA TC-10: south row vs bg diff 0 < 10)");
    }

    /// <summary>
    /// BUG-01 part 2: Boot.cs must add ambient light to the new environment
    /// (Godot 4.8 Environment ambient API — AmbientLightEnergy /
    /// AmbientLightSource / AmbientLightColor all contain the substring
    /// `AmbientLight`). Today no lights exist anywhere, so the lit
    /// StandardMaterial3D grid depends entirely on its ×3-baked albedo.
    /// GREEN adapts by compiling.
    /// </summary>
    [Fact]
    public void Boot_AddsAmbientLight()
    {
        string text = File.ReadAllText(BootCsPath);

        Assert.Contains("AmbientLight", text);
    }

    /// <summary>
    /// BUG-01 part 2: SoilTintView lane tint must be ≥ 0.5 alpha — QA measured
    /// lane-vs-base diff 6 &lt; 8 with TintAlpha = 0.35f. Parse the const
    /// (`TintAlpha = <num>f`), whitespace-tolerant.
    /// </summary>
    [Fact]
    public void SoilTint_TintAlpha_AtLeastHalf()
    {
        string text = File.ReadAllText(SoilTintViewPath);

        Regex tintAlpha = new(@"TintAlpha\s*=\s*([\d.]+)f?");
        Match match = tintAlpha.Match(text);
        Assert.True(match.Success, "SoilTintView.cs missing `TintAlpha = <num>f` const");

        float alpha = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.True(alpha >= 0.5f,
            $"SoilTintView TintAlpha = {alpha.ToString(CultureInfo.InvariantCulture)}f < 0.5f " +
            "(QA TC-10: lane vs base diff 6 < 8 at 0.35f)");
    }

    /// <summary>
    /// BUG-01 part 2: GridRenderer AmbientCompensation must be retuned ≤ 1.5 —
    /// the unshaded-equivalent brightness budget. ×3 clamps Vent/Heartwood/
    /// RootNode markers at full brightness (MarkerFor colors 0.55/0.45/0.30 ×
    /// 3 saturate), flattening the contrast between soil and lane. Parse the
    /// const, whitespace-tolerant.
    /// </summary>
    [Fact]
    public void GridRenderer_AmbientCompensation_Retuned()
    {
        string text = File.ReadAllText(GridRendererPath);

        Regex compensation = new(@"AmbientCompensation\s*=\s*([\d.]+)f?");
        Match match = compensation.Match(text);
        Assert.True(match.Success, "GridRenderer.cs missing `AmbientCompensation = <num>f` const");

        float value = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.True(value <= 1.5f,
            $"GridRenderer AmbientCompensation = {value.ToString(CultureInfo.InvariantCulture)}f > 1.5f " +
            "(×3 clamps Vent/Heartwood/RootNode at full brightness; ≤ 1.5 required)");
    }
}
