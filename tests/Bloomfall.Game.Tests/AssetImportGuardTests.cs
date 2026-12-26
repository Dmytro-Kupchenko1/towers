using System.IO;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Workflow enabler (notices/workflow-improvements.md, enabler 3 — pinned in
/// VISUAL_UX_BIBLE.md §7): mechanical asset/import invariants for the Godot
/// view layer, so sdlc-visual-critic spends its tokens on aesthetics and the
/// sdlc-tech-artist can't silently ship assets Godot re-imports wrong.
///
/// Invariants:
/// 1. Every .png under res/sprites/ and res/ui/ has a sibling .import file.
/// 2. Every sprite .import pins the texture importer and the lossless-cutout
///    flags: compress/mode=0, mipmaps/generate=false,
///    process/fix_alpha_border=true (VIS-001 sprite-cutout convention).
/// 3. No orphan .import files (every .import's source .png exists on disk).
///
/// Pure file/INI text parsing — no Godot scene tree, runs in CI as-is
/// (same pattern as SpriteRegistryTests/SpriteCutoutTests). .tres Theme/
/// Material parse cleanliness is covered by the CI godot-boot job's
/// SCRIPT ERROR check (BACKLOG-003), not re-probed here.
/// </summary>
public class AssetImportGuardTests
{
    private static string ResRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        string root = Path.Combine(dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found"),
            "src", "Bloomfall.Game", "res");
        Assert.True(Directory.Exists(root), $"missing res/ at {root}");
        return root;
    }

    /// <summary>Asset directories that must follow the sprite-import pins.</summary>
    private static readonly string[] GuardedDirs = { "sprites", "ui" };

    private static IEnumerable<string> GuardedPngs(string resRoot)
    {
        foreach (string sub in GuardedDirs)
        {
            string dir = Path.Combine(resRoot, sub);
            if (!Directory.Exists(dir))
                continue; // res/ui/ lands with VIS-005; sprites/ is the M1-004 set.
            foreach (string png in Directory.EnumerateFiles(dir, "*.png", SearchOption.AllDirectories))
                yield return png;
        }
    }

    [Fact]
    public void EveryGuardedPng_HasSiblingImport()
    {
        string resRoot = ResRoot();
        int count = 0;
        foreach (string png in GuardedPngs(resRoot))
        {
            count++;
            string import = png + ".import";
            Assert.True(File.Exists(import), $"missing .import for {png} — Godot will import it with default (lossy, mipmapped) flags");
        }
        // Regression floor: the VIS-001 cutout set (7 enemies + 5 frames × s0–s3).
        Assert.True(count >= 27, $"expected at least the 27 VIS-001 sprite PNGs, found {count}");
    }

    [Theory]
    [InlineData("compress/mode=0")]           // lossless — cutout edges stay crisp
    [InlineData("mipmaps/generate=false")]    // no mipmap blur on 96px cells
    [InlineData("process/fix_alpha_border=true")] // alpha-cutout border fix (VIS-001)
    public void EverySpriteImport_PinsCutoutFlags(string flag)
    {
        string resRoot = ResRoot();
        foreach (string png in GuardedPngs(resRoot))
        {
            string import = png + ".import";
            if (!File.Exists(import))
                continue; // covered by EveryGuardedPng_HasSiblingImport.
            string[] lines = File.ReadAllLines(import);
            Assert.Contains(lines, line => line.Trim() == flag);
        }
    }

    [Fact]
    public void EverySpriteImport_UsesTextureImporter()
    {
        string resRoot = ResRoot();
        foreach (string png in GuardedPngs(resRoot))
        {
            string import = png + ".import";
            if (!File.Exists(import))
                continue;
            string[] lines = File.ReadAllLines(import);
            Assert.Contains(lines, line => line.Trim() == "importer=\"texture\"");
        }
    }

    [Fact]
    public void NoOrphanImports_UnderGuardedDirs()
    {
        string resRoot = ResRoot();
        foreach (string sub in GuardedDirs)
        {
            string dir = Path.Combine(resRoot, sub);
            if (!Directory.Exists(dir))
                continue;
            foreach (string import in Directory.EnumerateFiles(dir, "*.png.import", SearchOption.AllDirectories))
            {
                string png = import.Substring(0, import.Length - ".import".Length);
                Assert.True(File.Exists(png), $"orphan .import without source png: {import}");
            }
        }
    }
}