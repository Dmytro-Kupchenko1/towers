using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-002 cycle 3 (AC 2, AC 5): textured variant MultiMeshes in GridRenderer.
/// The ground kinds stop being flat SolidColor boxes: GridRenderer consumes
/// the cycle-1 GroundTextures guarded cache (null-on-miss → flat anchor
/// fallback) and sets the texture on the kind materials, and Setup groups the
/// ground-kind cells by GridMeshLayout.VariantFor into per-variant
/// MultiMeshes so the deterministic variant mix (cycle 2, AC 5) is actually
/// drawn. Per-tile UV jitter rides the res/shaders/ground_uv.gdshader
/// uv_offset route (instance colors are ignored in Transform3D format —
/// M3a-007 pin — so variation must be UV/shader or variant MultiMesh sets).
///
/// Text-pin pattern (GridContrastTests): RepoRoot() via BLOOMFALL.sln walk,
/// File.ReadAllText + regex, no Godot instantiation (headless xunit safety).
/// Pins are kept loose enough that the GREEN half can satisfy them
/// naturally: GroundTextures consumed via Get(kind) or the Kinds list,
/// texture via AlbedoTexture or a shader-material route, variant grouping via
/// GridMeshLayout.VariantFor/VariantCount inside the Node3D class region.
/// Existing GridContrastTests albedo consts (TileColor/LaneColor/VentColor/
/// RootNodeColor/HeartwoodColor/VoidColor), AmbientCompensation ≤ 1.0,
/// SeamGap ≥ 8f + `TileSizePx - SeamGap` consumption and the void-slab pins
/// stay green with no edits — the texture work is additive.
/// </summary>
public class GridRendererTextureTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GridRendererPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "GridRenderer.cs");

    private static string GroundTexturesPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "GroundTextures.cs");

    private static string GroundUvShaderPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "res", "shaders", "ground_uv.gdshader");

    /// <summary>
    /// AC 2: GridRenderer.cs consumes the GroundTextures guarded cache and
    /// puts the texture on the kind materials; all six asset kinds
    /// (base/lane/vent/rootnode/heartwood/rot_patch — the GroundTextures.Kinds
    /// list) are referenced, either as literals or by iterating the cache's
    /// Kinds list. RED now: GridRenderer.cs builds solid-color BoxMeshes with
    /// no texture consumption at all.
    /// </summary>
    [Fact]
    public void GridRenderer_UsesGroundTextures()
    {
        string gridSrc = File.ReadAllText(GridRendererPath);
        string textureSrc = File.ReadAllText(GroundTexturesPath);

        // (a) The guarded cache (cycle 1) is consumed — Get(kind) or the Kinds list.
        Match cacheUse = Regex.Match(gridSrc, @"GroundTextures\.(Get|Kinds)");
        Assert.True(cacheUse.Success,
            "GridRenderer.cs must consume the GroundTextures guarded cache " +
            "(GroundTextures.Get(kind) or GroundTextures.Kinds) — AC 2: the ground kinds " +
            "render their tileable textures, not flat anchor colors");

        // (b) The texture lands on the kind materials: StandardMaterial3D
        // AlbedoTexture, or a shader-material route (SetShaderParameter).
        Match textureSet = Regex.Match(gridSrc, @"AlbedoTexture|SetShaderParameter");
        Assert.True(textureSet.Success,
            "GridRenderer.cs must set the ground texture on the kind materials " +
            "(AlbedoTexture = ... or SetShaderParameter on a shader material) — AC 2");

        // (c) All six asset kinds are referenced. Parse the Kinds list from
        // GroundTextures.cs (the canonical six) and require each kind in
        // GridRenderer.cs — as a "kind" literal or via GroundTextures.Kinds
        // iteration (which covers every kind at once).
        Match kinds = Regex.Match(textureSrc, @"Kinds\s*=\s*\{([^}]*)\}");
        Assert.True(kinds.Success, "GroundTextures.cs missing the Kinds array (cycle 1 regression)");
        string[] sixKinds = Regex.Matches(kinds.Groups[1].Value, "\"([a-z_]+)\"")
            .Cast<Match>()
            .Select(m => m.Groups[1].Value)
            .ToArray();
        Assert.Equal(6, sixKinds.Length);

        bool iteratesKinds = Regex.IsMatch(gridSrc, @"GroundTextures\.Kinds");
        foreach (string kind in sixKinds)
        {
            Assert.True(gridSrc.Contains($"\"{kind}\"") || iteratesKinds,
                $"GridRenderer.cs must reference ground kind \"{kind}\" — as a \"{kind}\" literal " +
                "or by iterating GroundTextures.Kinds (AC 2: all six ground kinds get their texture)");
        }
    }

    /// <summary>
    /// AC 5: Setup groups the ground-kind cells by GridMeshLayout.VariantFor
    /// into per-variant MultiMeshes. VariantFor( is defined in the pure-core
    /// GridMeshLayout region of the same file (cycle 2), so the pin checks the
    /// Node3D class region (from `class GridRenderer` onward) for the
    /// consumption — currently the builder only groups by feature kind and
    /// never calls the variant mix.
    /// </summary>
    [Fact]
    public void GridRenderer_GroupsByVariant()
    {
        string gridSrc = File.ReadAllText(GridRendererPath);

        int classIdx = gridSrc.IndexOf("class GridRenderer", StringComparison.Ordinal);
        Assert.True(classIdx >= 0, "GridRenderer.cs missing the GridRenderer Node3D class");
        string nodeRegion = gridSrc[classIdx..];

        Match variantUse = Regex.Match(nodeRegion, @"VariantFor\s*\(");
        Assert.True(variantUse.Success,
            "GridRenderer's Node3D builder (Setup) must consume GridMeshLayout.VariantFor(...) — " +
            "AC 5: ground cells are grouped by variant bucket into per-variant MultiMeshes, so the " +
            "deterministic variant mix from cycle 2 is actually drawn");
        Assert.Contains("VariantCount", nodeRegion);
        Match multimeshUse = Regex.Match(nodeRegion, @"MultiMesh");
        Assert.True(multimeshUse.Success,
            "per-variant MultiMesh construction expected in the GridRenderer builder");
    }

    /// <summary>
    /// AC 2/AC 5: the per-tile UV-offset route — res/shaders/ground_uv.gdshader
    /// exists with a `uv_offset` uniform and `UV + uv_offset` fragment
    /// sampling (instance colors are ignored by the renderer in Transform3D
    /// format — M3a-007 pin — so the jitter must ride the shader UV). RED now:
    /// the shader file does not exist yet (the art half authors it in GREEN).
    /// </summary>
    [Fact]
    public void GridRenderer_ShaderUvOffsetPin()
    {
        string shaderPath = GroundUvShaderPath;
        Assert.True(File.Exists(shaderPath),
            $"res/shaders/ground_uv.gdshader is missing ({shaderPath}) — AC 2/AC 5: the " +
            "ground_uv shader carries the uv_offset uniform for per-tile UV variation");

        string src = File.ReadAllText(shaderPath);

        Assert.Matches(new Regex(@"uniform\s+vec2\s+uv_offset"),
            "ground_uv.gdshader must declare `uniform vec2 uv_offset` (the per-tile UV jitter uniform)");
        Assert.Matches(new Regex(@"UV\s*\+\s*uv_offset"),
            "ground_uv.gdshader must sample with `UV + uv_offset` (fragment sampling applies the offset)");
    }
}
