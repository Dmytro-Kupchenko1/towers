using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-002 cycle 5 (AC 4): textured rot decals. RotTileView's pooled quads
/// stop being flat SolidColor: Setup loads the cycle-1 `rot_patch` ground
/// texture through the guarded <c>GroundTextures</c> cache (null-on-miss →
/// the solid RotColor fallback albedo stays — headless/missing-file safety)
/// and sets it on the shared material's AlbedoTexture.
///
/// Text-pin pattern (GridContrastTests / GridRendererTextureTests):
/// RepoRoot() via BLOOMFALL.sln walk, File.ReadAllText + Regex.Match +
/// Assert.True(match.Success, msg) (NOT two-arg Assert.Matches — vacuous-pass
/// trap), no Godot instantiation (headless xunit safety).
///
/// Existing RotDecalTests stay green with no edits: RotDecalLayout.Projection
/// dedup/order is untouched (cycle 5 is view-side texture work only).
/// </summary>
public class RotTileViewTexturePins
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string RotTileViewPath =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", "RotTileView.cs");

    /// <summary>
    /// AC 4: RotTileView.cs loads the rot patch through the guarded
    /// GroundTextures cache and puts it on the shared material's
    /// AlbedoTexture, with the solid RotColor kept as the null-miss fallback.
    /// RED now: RotTileView.cs references no GroundTextures and sets no
    /// AlbedoTexture (Setup builds a plain flat StandardMaterial3D with
    /// AlbedoColor = RotColor only).
    /// </summary>
    [Fact]
    public void RotTileView_UsesRotTexture_Guarded()
    {
        string src = File.ReadAllText(RotTileViewPath);

        // (a) The guarded cache (cycle 1) is consumed.
        Match cacheUse = Regex.Match(src, @"GroundTextures\.(Get|Kinds)");
        Assert.True(cacheUse.Success,
            "RotTileView.cs must consume the GroundTextures guarded cache " +
            "(GroundTextures.Get(\"rot_patch\")) — AC 4: the rot decals render the " +
            "rot_patch texture, not the flat placeholder tint");

        // (b) The rot patch kind specifically.
        Match rotPatch = Regex.Match(src, "\"rot_patch\"");
        Assert.True(rotPatch.Success,
            "RotTileView.cs must request the \"rot_patch\" ground kind specifically — " +
            "AC 4: rot decals use the rot patch asset");

        // (c) The texture lands on the material.
        Match textureSet = Regex.Match(src, @"AlbedoTexture");
        Assert.True(textureSet.Success,
            "RotTileView.cs must set the texture on the shared material " +
            "(AlbedoTexture = ...) — AC 4");

        // (d) Headless/missing-file safety: the solid RotColor fallback albedo
        // stays (GroundTextures.Get is null-on-miss).
        Match fallback = Regex.Match(src, @"RotColor");
        Assert.True(fallback.Success,
            "RotTileView.cs must keep RotColor as the fallback albedo when the " +
            "guarded cache returns null — headless/missing-file safety");
    }

    /// <summary>
    /// 6c defect 1 (MAJOR): rot purple-black multiply crush. The
    /// texture-resolved route must set a WHITE AlbedoColor so the rot_patch
    /// texture's own purple-black mean (0.188,0.133,0.220) shows uncrushed;
    /// the olive-brown RotColor (0.38,0.32,0.14) multiplied into the purple
    /// texture was the warm brown-olive crush (on-screen R−B +28.7, veins
    /// invisible). RotColor stays as the texture-miss fallback only (pin (d)
    /// of RotTileView_UsesRotTexture_Guarded covers it — not re-pinned here).
    ///
    /// Pins: (a) literal `AlbedoColor = Colors.White` assignment; (b) the
    /// white assignment sits in the texture-resolved branch — within a bounded
    /// 600-char window after the `rotPatch is not null` guard, both
    /// `AlbedoTexture` and `Colors.White` appear (order-free: the guard block
    /// may use braces or a single statement, either order). RED now: the file
    /// contains no `Colors.White` at all.
    /// </summary>
    [Fact]
    public void RotTileView_WhiteAlbedoOnTexturedRoute()
    {
        string src = File.ReadAllText(RotTileViewPath);

        // (a) White albedo on the texture-resolved route.
        Match whiteAlbedo = Regex.Match(src, @"AlbedoColor\s*=\s*Colors\.White");
        Assert.True(whiteAlbedo.Success,
            "RotTileView.cs must set `_material.AlbedoColor = Colors.White` on the " +
            "texture-resolved rot route so the rot_patch purple-black mean " +
            "(0.188,0.133,0.220) shows uncrushed — 6c defect 1 (MAJOR): the " +
            "RotColor (0.38,0.32,0.14) multiply was the warm brown-olive crush");

        // (b) The white assignment is in the texture-resolved branch: within
        // a bounded window after the guard, both the texture assignment and
        // the white albedo appear (order-free).
        Match guard = Regex.Match(src, @"rotPatch\s+is\s+not\s+null");
        Assert.True(guard.Success,
            "RotTileView.cs must keep the `rotPatch is not null` guarded-cache " +
            "route — the white albedo belongs to the texture-resolved branch");
        int windowLen = Math.Min(600, src.Length - guard.Index);
        string window = src.Substring(guard.Index, windowLen);
        Match textureInGuard = Regex.Match(window, @"AlbedoTexture");
        Assert.True(textureInGuard.Success,
            "The `rotPatch is not null` branch must set AlbedoTexture (guarded " +
            "cache → shared material) — 6c defect 1 route");
        Match whiteInGuard = Regex.Match(window, @"Colors\.White");
        Assert.True(whiteInGuard.Success,
            "The `rotPatch is not null` branch must set Colors.White albedo — " +
            "RotColor (0.38,0.32,0.14) stays as the texture-miss fallback only " +
            "(6c defect 1: purple-black multiply crush)");
    }

    /// <summary>
    /// Plan Risk 8 (z-layer): RotLift = 3 stays a const and the pooled-quad
    /// build (list of pooled MeshInstance3D + DecalTransform + lift above the
    /// soil tint) is unchanged — the texture work is additive, no new motion.
    /// Green now (const + pooling already in place); pinned per plan anyway.
    /// </summary>
    [Fact]
    public void RotTileView_RotLiftThreeKept()
    {
        string src = File.ReadAllText(RotTileViewPath);

        // (a) RotLift stays a const = 3f.
        Match lift = Regex.Match(src, @"const\s+float\s+RotLift\s*=\s*3");
        Assert.True(lift.Success,
            "RotTileView.cs must keep `const float RotLift = 3` — plan Risk 8: " +
            "rot decals sit above the soil tint (+2), z-layer unchanged");

        // (b) The lift is applied in the decal transform.
        Match liftApplied = Regex.Match(src, @"origin\.Y\s*=\s*RotLift");
        Assert.True(liftApplied.Success,
            "DecalTransform must lift the quad by RotLift (origin.Y = RotLift) — " +
            "plan Risk 8");

        // (c) Pooled-quad build unchanged: pooled list + MeshInstance3D quads
        // + DecalTransform consumption.
        Match pooled = Regex.Match(src, @"List<MeshInstance3D>\s+_quads");
        Assert.True(pooled.Length > 0,
            "RotTileView.cs must keep the pooled _quads list — plan Risk 8: " +
            "quad pooling unchanged by the texture work");
        Match transformUse = Regex.Match(src, @"DecalTransform\s*\(");
        Assert.True(transformUse.Success,
            "RotTileView.cs must keep the DecalTransform route for quad placement");
    }
}
