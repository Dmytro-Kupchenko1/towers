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
}