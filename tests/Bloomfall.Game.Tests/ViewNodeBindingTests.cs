using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-003-25d Cycle 4 (AC 5 / D3): entity view nodes become Node3D with
/// YBillboard Sprite3D (guarded SpriteTextures load, placeholder-mesh
/// fallback on null texture). Source-text pins against
/// src/Bloomfall.Game/View/ViewSyncNode.cs — SceneBindingTests pattern:
/// no Godot instantiation (Node2D/Node3D crash headless xunit), read .cs
/// files as text, assert declarations/contains. RED at cycle start: the
/// views are still Node2D `_Draw`.
/// </summary>
public class ViewNodeBindingTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string ViewDir => Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View");

    private static string ReadView(string file) => File.ReadAllText(Path.Combine(ViewDir, file));

    /// <summary>Boot lives in Scenes/, not View/ — GridContrastTests/SpriteQaHookTests
    /// BootCsPath pattern (M3a-007 cycle 4).</summary>
    private static string BootCsPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "Scenes", "Boot.cs");

    private static string ReadBoot() => File.ReadAllText(BootCsPath);

    /// <summary>Brace-matched object-initializer block following an anchor
    /// (e.g. "DirectionalLight3D nightLight = new()") — the initializers hold
    /// no nested braces, so [^}]* up to the closing brace is safe.</summary>
    private static string InitializerBlock(string code, string anchorRegex)
    {
        Match m = Regex.Match(code, anchorRegex + @"[^}]*\}");
        Assert.True(m.Success, $"Boot.cs has no initializer block matching /{anchorRegex}/");
        return m.Value;
    }

    /// <summary>Brace-matched class body for precise per-class pins.</summary>
    private static string ClassBody(string code, string className)
    {
        Match decl = Regex.Match(code, $@"\b(?:partial\s+)?class\s+{className}\b[^{{]*\{{");
        Assert.True(decl.Success, $"ViewSyncNode.cs declares no class {className}");
        int i = decl.Index + decl.Length;
        int depth = 1;
        while (i < code.Length && depth > 0)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}') depth--;
            i++;
        }
        return code[decl.Index..i];
    }

    private static void AssertDeclaredBase(string code, string className, string expectedBase)
    {
        Match decl = Regex.Match(code, $@"\b(?:partial\s+)?class\s+{className}\s*:\s*([A-Za-z_][\w.]*)");
        Assert.True(decl.Success, $"declares no 'class {className} : <Base>'");
        Assert.Equal(expectedBase, decl.Groups[1].Value);
    }

    /// <summary>ViewSyncNode itself is a Node3D wrapper (was Node2D).</summary>
    [Fact]
    public void ViewSyncNode_IsNode3D()
    {
        AssertDeclaredBase(ReadView("ViewSyncNode.cs"), "ViewSyncNode", "Node3D");
    }

    /// <summary>Enemy view: Node3D + Sprite3D with BillboardMode.YBillboard,
    /// texture from SpriteTextures.Get("enemy", SpriteKey, 0), placeholder
    /// fallback when the texture is null (M0-003 bug-1: a Sprite3D with a
    /// missing texture renders nothing — the placeholder mesh must draw).</summary>
    [Fact]
    public void EnemyViewNode_YBillboardSprite3D()
    {
        string code = ReadView("ViewSyncNode.cs");
        AssertDeclaredBase(code, "EnemyViewNode", "Node3D");
        string body = ClassBody(code, "EnemyViewNode");
        Assert.Contains("Sprite3D", body);
        Assert.Matches(new Regex(@"BillboardMode\.YBillboard"), body);
        Assert.Matches(new Regex(@"SpriteTextures\.Get\(\s*""enemy""\s*,\s*SpriteKey\s*,\s*0\s*\)"), body);
        Assert.Matches(new Regex(@"texture\s+is\s+(?:not\s+)?null"), body);
        Assert.Matches(new Regex(@"MeshInstance3D|QuadMesh|placeholder", RegexOptions.IgnoreCase), body);
    }

    /// <summary>Organism view: same shape with the frame sprite
    /// SpriteTextures.Get("frame", FrameId, GrowthStage).</summary>
    [Fact]
    public void OrganismViewNode_YBillboardSprite3D()
    {
        string code = ReadView("ViewSyncNode.cs");
        AssertDeclaredBase(code, "OrganismViewNode", "Node3D");
        string body = ClassBody(code, "OrganismViewNode");
        Assert.Contains("Sprite3D", body);
        Assert.Matches(new Regex(@"BillboardMode\.YBillboard"), body);
        Assert.Matches(new Regex(@"SpriteTextures\.Get\(\s*""frame""\s*,\s*FrameId\s*,\s*GrowthStage\s*\)"), body);
        Assert.Matches(new Regex(@"texture\s+is\s+(?:not\s+)?null"), body);
        Assert.Matches(new Regex(@"MeshInstance3D|QuadMesh|placeholder", RegexOptions.IgnoreCase), body);
    }

    /// <summary>Corpse pile: Node3D, members scaling preserved (cap 2.0,
    /// 0.6 + 0.25·Members), placeholder mesh — no pile sprite cut in M1
    /// (M3a-005 boundary).</summary>
    [Fact]
    public void CorpsePileViewNode_Node3D_MembersScaledPlaceholder()
    {
        string code = ReadView("ViewSyncNode.cs");
        AssertDeclaredBase(code, "CorpsePileViewNode", "Node3D");
        string body = ClassBody(code, "CorpsePileViewNode");
        Assert.Matches(new Regex(@"MathF\.Min\(\s*2(?:\.0)?f?\s*,\s*0\.6(?:\.0)?f?\s*\+\s*0\.25(?:\.0)?f?\s*\*\s*Members"), body);
        Assert.Matches(new Regex(@"MeshInstance3D|QuadMesh"), body);
    }

    /// <summary>Projectile view: Node3D + placeholder mesh.</summary>
    [Fact]
    public void ProjectileViewNode_Node3D_Placeholder()
    {
        string code = ReadView("ViewSyncNode.cs");
        AssertDeclaredBase(code, "ProjectileViewNode", "Node3D");
        string body = ClassBody(code, "ProjectileViewNode");
        Assert.Matches(new Regex(@"MeshInstance3D|QuadMesh"), body);
    }

    /// <summary>D3 bottom-center anchor: entity views anchor at
    /// TileCenterWorld with the SpriteQuadOffset (0, 48, 0) half-cell offset
    /// (96 px cell bottom-center), and PixelsToUnits stays 1 (1 world unit =
    /// 1 legacy px).</summary>
    [Fact]
    public void Sprite3D_BottomCenterAnchor_Pinned()
    {
        string code = ReadView("ViewSyncNode.cs");
        Assert.Contains("TileCenterWorld", code);
        Assert.Contains("SpriteQuadOffset", code);
        Assert.Matches(new Regex(@"PixelsToUnits\s*=\s*1(?:\.0)?f?\b"), code);
    }

    // ── M3a-007-25d cycle 4: Boot.cs depth-pass source pins ──────────────
    // KeyLight shadows + environment SSAO + camera yaw. VIS-003 cycle 2:
    // NightLight → angled KeyLight (name-specific anchor — the light pins
    // anchor on the first DirectionalLight3D initializer block, and KeyLight
    // is declared before FillLight per the step-4 evaluation note); SSAO
    // re-tuned to tile scale.

    /// <summary>KeyLight must cast shadows with extents covering the grid:
    /// ShadowEnabled = true, DirectionalShadowMaxDistance pinned at 4000
    /// (≥ 2600 = grid view-depth span; Risk 4: extents re-checked for the
    /// angled direction — kept, GUI confirms), DirectionalShadowMode set to an
    /// orthogonal variant (GodotSharp enum spelling is compile-verified by
    /// GREEN — regex accepts any *Ortho* name).</summary>
    [Fact]
    public void Boot_Light_ShadowsEnabled_ExtentsCoverGrid()
    {
        string code = ReadBoot();
        string light = InitializerBlock(code, @"DirectionalLight3D\s+keyLight\s*=\s*new\s*\(\s*\)");
        Assert.Contains("KeyLight", light);
        Assert.Matches(new Regex(@"ShadowEnabled\s*=\s*true"), light);
        Match maxDist = Regex.Match(light, @"DirectionalShadowMaxDistance\s*=\s*(\d+(?:\.\d+)?)f?\b");
        Assert.True(maxDist.Success,
            "Boot.cs KeyLight has no DirectionalShadowMaxDistance assignment");
        double dist = double.Parse(maxDist.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(dist >= 2600.0,
            $"DirectionalShadowMaxDistance = {dist} must be ≥ 2600 (grid view-depth span)");
        Assert.Equal(4000.0, dist); // plan pin: exactly 4000
        Assert.Matches(new Regex(@"DirectionalShadowMode\s*=\s*[\w.]*Ortho\w*"), light);
    }

    /// <summary>Environment SSAO on, re-tuned to tile scale (VIS-003 cycle 2,
    /// AC 2; BUG-02 re-tune QA loop 1; BUG-06 re-tune QA loop 2): SsaoEnabled =
    /// true, SsaoRadius ∈ [8, 24] — tile pitch is 64 world units
    /// (ViewMath.TileSizePx), extrusion depth 16. QA TC-07 loop 2 measured the
    /// vent_east base ring 62.3/255 BRIGHTER than soil (161.0 vs 98.7 — the
    /// warm fog + ember glow haze paints it; fog-off control −0.3 = SSAO 16/2.0
    /// yields no measurable contact darkening at the lifted vent base). The
    /// re-tune pairs radius 20 (covers the 8-unit ground seam gap — BUG-05 —
    /// and the marker-base ring) with intensity 3.0 (pinned exact — the contact
    /// darkening must read ≥ 2/255: expected ring ≤ soil − 2 fog-on ≈ 88–96 vs
    /// 98.7, fog-off ≈ 66–72 vs 74.8), and GridRenderer gives the tiles a real
    /// seam (SeamGap inset — GridContrastTests pin).</summary>
    [Fact]
    public void Boot_Environment_SsaoEnabled()
    {
        string code = ReadBoot();
        string env = InitializerBlock(code, @"Godot\.Environment\s+\w+\s*=\s*new\s*\(\s*\)");
        Assert.Matches(new Regex(@"SsaoEnabled\s*=\s*true"), env);
        Match radius = Regex.Match(env, @"SsaoRadius\s*=\s*(\d+(?:\.\d+)?)f?\b");
        Assert.True(radius.Success, "Boot.cs environment has no SsaoRadius assignment");
        double r = double.Parse(radius.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(r, 8.0, 24.0);
        Assert.Equal(20.0, r); // BUG-06: 20 covers the 8-unit seam gap + marker-base ring
        Match intensity = Regex.Match(env, @"SsaoIntensity\s*=\s*(\d+(?:\.\d+)?)f?\b");
        Assert.True(intensity.Success, "Boot.cs environment has no SsaoIntensity assignment");
        Assert.Equal(3.0, double.Parse(intensity.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Camera rotation uses pitch AND yaw:
    /// RotationDegrees = new Vector3(-(90 − PitchDegreesFromVertical),
    /// YawDegrees, 0f); Near = 1f / Far = 6000f kept (cycle-6 far-plane fix).</summary>
    [Fact]
    public void Boot_Camera_RotationUsesPitchAndYaw()
    {
        string code = ReadBoot();
        string cam = InitializerBlock(code, @"_camera\s*=\s*new\s+Camera3D");
        Assert.Matches(new Regex(
            @"RotationDegrees\s*=\s*new\s+Vector3\(\s*-\(\s*90f?\s*-\s*ViewMath\.PitchDegreesFromVertical\s*\)\s*,\s*ViewMath\.YawDegrees\s*,\s*0f?\s*\)"),
            cam);
        Assert.Matches(new Regex(@"Near\s*=\s*1(?:\.0)?f?\b"), cam);
        Assert.Matches(new Regex(@"Far\s*=\s*6000(?:\.0)?f?\b"), cam);
    }
}