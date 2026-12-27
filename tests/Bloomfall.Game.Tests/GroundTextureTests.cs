using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Bloomfall.Game.View;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-002 Cycle 1 (AC 1): ground texture assets — seamless painterly albedo
/// tiles for the six ground kinds (base, lane, vent, rootnode, heartwood,
/// rot_patch) under src/Bloomfall.Game/res/sprites/ground/, tileable 64 px
/// source or 128 px, mean albedo near the GridRenderer kind anchors, loaded
/// via SpriteRegistry.PathForGround.
///
/// Pure-C# PNG decode mirrors SpriteCutoutTests (8-bit RGBA non-interlaced,
/// signature/IHDR probes, IDAT concat + DeflateStream inflate, scanline
/// defilter, all five filter types) — no Godot, no PIL. Registry path pin
/// follows the SpriteRegistryTests pattern; PathForGround is probed via
/// reflection so this file compiles before the GREEN half adds the method
/// (RED is then assertion-red, not compile-red, and the rest of the suite
/// stays runnable while the ground PNGs are absent).
/// </summary>
public class GroundTextureTests
{
    /// <summary>The six ground kinds with a texture file each (rot_patch is the
    /// rot decal tile — AC 1 lists it alongside the five kind textures).</summary>
    private static readonly string[] GroundKinds =
        { "base", "lane", "vent", "rootnode", "heartwood", "rot_patch" };

    // ---- tolerances (pinned) ----

    /// <summary>
    /// Tileability seam tolerance: mean per-pixel channel-averaged |Δ| between
    /// the wrapped edge pair (column 0 ↔ column W−1, row 0 ↔ row H−1) must be
    /// ≤ 24/255. Calibration: a hard non-wrapping seam (e.g. a dark border row
    /// or an unwarped noise boundary) spikes the edge-pair mean to ~60+; the
    /// planned procedural/wrapped-noise textures land around 5–15 per seam.
    /// 24 leaves generous headroom for painterly drift while still catching a
    /// real seam. Calibrated against the authored textures by the ART worker.
    /// </summary>
    private const double TileSeamTolerance = 24.0;

    /// <summary>
    /// Mean-albedo tolerance vs the GridRenderer kind anchors: ±0.18 per
    /// channel (≈ 46/255). Painterly textures drift from the flat placeholder
    /// anchors (noise, shading, hue detail), so the anchor is a hue/brightness
    /// pin, not an exact match. Anchors are the GridRenderer consts in hex:
    /// Base #21291F, Lane #574229, Vent #381F14, RootNode #428C47,
    /// Heartwood #4DB842 (unchanged by this story — textures are additive).
    /// </summary>
    private const double AlbedoTolerance = 0.18;

    /// <summary>Per-kind mean-albedo anchors as (R, G, B) in 0..1 (hex form of
    /// the GridRenderer float consts: TileColor (0.13,0.16,0.12) = #21291F,
    /// LaneColor (0.34,0.26,0.16) = #574229, VentColor (0.22,0.12,0.08) =
    /// #381F14, RootNodeColor (0.26,0.55,0.28) = #428C47, HeartwoodColor
    /// (0.30,0.72,0.26) = #4DB842).</summary>
    private static readonly Dictionary<string, (double R, double G, double B)> KindAnchors = new()
    {
        ["base"] = (0x21 / 255.0, 0x29 / 255.0, 0x1F / 255.0),
        ["lane"] = (0x57 / 255.0, 0x42 / 255.0, 0x29 / 255.0),
        ["vent"] = (0x38 / 255.0, 0x1F / 255.0, 0x14 / 255.0),
        ["rootnode"] = (0x42 / 255.0, 0x8C / 255.0, 0x47 / 255.0),
        ["heartwood"] = (0x4D / 255.0, 0xB8 / 255.0, 0x42 / 255.0),
    };

    // ---- repo walk (SpriteCutoutTests pattern) ----

    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    /// <summary>Ground texture disk dir: src/Bloomfall.Game/res/sprites/ground/.</summary>
    private static string GroundDir() =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "res", "sprites", "ground");

    private static string DiskPathForGround(string kind) =>
        Path.Combine(GroundDir(), $"{kind}.png");

    // ---- pure-C# PNG RGBA decoder (SpriteCutoutTests pattern) ----

    private static int Be32(byte[] b, int off) =>
        (b[off] << 24) | (b[off + 1] << 16) | (b[off + 2] << 8) | b[off + 3];

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        if (pa <= pb && pa <= pc) return a;
        if (pb <= pc) return b;
        return c;
    }

    /// <summary>
    /// Decodes an 8-bit RGBA non-interlaced PNG into a flat RGBA array.
    /// Throws loudly (with the filename) on any deviation — same contract as
    /// SpriteCutoutTests.Decode.
    /// </summary>
    private static (int W, int H, byte[] Rgba) Decode(string diskPath)
    {
        byte[] file = File.ReadAllBytes(diskPath);
        if (file.Length < 33 ||
            file[0] != 0x89 || file[1] != (byte)'P' || file[2] != (byte)'N' || file[3] != (byte)'G' ||
            file[4] != 0x0D || file[5] != 0x0A || file[6] != 0x1A || file[7] != 0x0A)
            throw new InvalidOperationException($"{diskPath}: not a PNG (bad signature)");

        int w = Be32(file, 16);
        int h = Be32(file, 20);
        if (file[24] != 8)
            throw new InvalidOperationException($"{diskPath}: bit depth {file[24]} != 8 (decoder pins 8-bit)");
        if (file[25] != 6)
            throw new InvalidOperationException($"{diskPath}: color type {file[25]} != 6 (decoder pins RGBA)");
        if (file[28] != 0)
            throw new InvalidOperationException($"{diskPath}: interlace {file[28]} != 0 (decoder pins non-interlaced)");

        // Chunk walk: 4-byte length + type + data (+ CRC). Concatenate IDAT.
        using (MemoryStream idat = new())
        {
            int pos = 8;
            while (pos + 8 <= file.Length)
            {
                int len = Be32(file, pos);
                string type = Encoding.ASCII.GetString(file, pos + 4, 4);
                if (type == "IDAT") idat.Write(file, pos + 8, len);
                pos += 12 + len;
                if (type == "IEND") break;
            }

            byte[] zlib = idat.ToArray();
            if (zlib.Length < 3)
                throw new InvalidOperationException($"{diskPath}: no IDAT data");

            // zlib stream: skip the 2-byte header, inflate the raw deflate.
            byte[] scan = new byte[h * (1 + w * 4)];
            int filled = 0;
            using (DeflateStream ds = new(new MemoryStream(zlib, 2, zlib.Length - 2), CompressionMode.Decompress))
            {
                while (filled < scan.Length)
                {
                    int n = ds.Read(scan, filled, scan.Length - filled);
                    if (n == 0) break;
                    filled += n;
                }
            }
            if (filled != scan.Length)
                throw new InvalidOperationException($"{diskPath}: IDAT inflated {filled} bytes, expected {scan.Length}");

            // Scanline defilter, bpp = 4.
            int bpp = 4;
            int stride = w * 4;
            byte[] rgba = new byte[w * h * 4];
            byte[] prev = new byte[stride];
            for (int y = 0; y < h; y++)
            {
                int rowStart = y * (1 + stride);
                int filter = scan[rowStart];
                byte[] line = new byte[stride];
                Array.Copy(scan, rowStart + 1, line, 0, stride);
                switch (filter)
                {
                    case 0: // None
                        break;
                    case 1: // Sub
                        for (int i = bpp; i < stride; i++) line[i] = (byte)(line[i] + line[i - bpp]);
                        break;
                    case 2: // Up
                        for (int i = 0; i < stride; i++) line[i] = (byte)(line[i] + prev[i]);
                        break;
                    case 3: // Average
                        for (int i = 0; i < stride; i++)
                        {
                            int left = i >= bpp ? line[i - bpp] : 0;
                            line[i] = (byte)(line[i] + (left + prev[i]) / 2);
                        }
                        break;
                    case 4: // Paeth
                        for (int i = 0; i < stride; i++)
                        {
                            int left = i >= bpp ? line[i - bpp] : 0;
                            int up = prev[i];
                            int upLeft = i >= bpp ? prev[i - bpp] : 0;
                            line[i] = (byte)(line[i] + Paeth(left, up, upLeft));
                        }
                        break;
                    default:
                        throw new InvalidOperationException($"{diskPath}: unknown scanline filter {filter} on row {y}");
                }
                Array.Copy(line, 0, rgba, y * stride, stride);
                prev = line;
            }
            return (w, h, rgba);
        }
    }

    // ---- AC 1 probes ----

    /// <summary>
    /// AC 1 file pin: every ground kind has a .png under
    /// src/Bloomfall.Game/res/sprites/ground/ with a sibling .import (the
    /// AssetImportGuardTests pins — importer="texture", compress/mode=0,
    /// mipmaps/generate=false, process/fix_alpha_border=true — auto-cover the
    /// new files via res/sprites/ recursive walk).
    /// </summary>
    [Fact]
    public void GroundKinds_FilesExist_AllKinds()
    {
        List<string> failures = new();
        foreach (string kind in GroundKinds)
        {
            string png = DiskPathForGround(kind);
            if (!File.Exists(png))
            {
                failures.Add($"{kind}: missing {png}");
                continue;
            }
            if (!File.Exists(png + ".import"))
                failures.Add($"{kind}: missing sibling import {png}.import");
        }
        Assert.True(failures.Count == 0, "AC 1 ground file failures:\n" + string.Join("\n", failures));
    }

    /// <summary>
    /// AC 1 tileability: decoded size is 64×64 or 128×128 (source pin), and
    /// the wrapped-edge seam proxy — mean per-pixel channel-averaged |Δ|
    /// between column 0 ↔ column W−1 and row 0 ↔ row H−1 — stays ≤
    /// TileSeamTolerance (24/255) on both axes. A hard non-wrapping seam
    /// spikes the mean far above the tolerance; wrapped procedural textures
    /// land well below it (calibration in the const's doc comment).
    /// </summary>
    [Fact]
    public void GroundTextures_Tileable_WrappedEdges()
    {
        List<string> failures = new();
        foreach (string kind in GroundKinds)
        {
            string disk = DiskPathForGround(kind);
            if (!File.Exists(disk))
            {
                failures.Add($"{kind}: missing {disk}");
                continue;
            }
            (int w, int h, byte[] rgba) = Decode(disk);
            if ((w != 64 && w != 128) || (h != 64 && h != 128) || w != h)
            {
                failures.Add($"{kind}: size {w}×{h} not 64×64 or 128×128");
                continue;
            }

            byte At(int x, int y, int ch) => rgba[(y * w + x) * 4 + ch];
            double EdgePairMean(Func<int, int, int> a, Func<int, int, int> b, int n)
            {
                long sum = 0;
                for (int i = 0; i < n; i++)
                {
                    int dr = Math.Abs(a(i, 0) - b(i, 0));
                    int dg = Math.Abs(a(i, 1) - b(i, 1));
                    int db = Math.Abs(a(i, 2) - b(i, 2));
                    sum += dr + dg + db;
                }
                return (double)sum / (n * 3);
            }

            // Column seam: column 0 vs column W−1 (vary y).
            double colSeam = EdgePairMean(
                (y, ch) => At(0, y, ch), (y, ch) => At(w - 1, y, ch), h);
            // Row seam: row 0 vs row H−1 (vary x).
            double rowSeam = EdgePairMean(
                (x, ch) => At(x, 0, ch), (x, ch) => At(x, h - 1, ch), w);

            if (colSeam > TileSeamTolerance)
                failures.Add($"{kind}: column seam mean |Δ| {colSeam:F1} > {TileSeamTolerance} (vertical wrap seam)");
            if (rowSeam > TileSeamTolerance)
                failures.Add($"{kind}: row seam mean |Δ| {rowSeam:F1} > {TileSeamTolerance} (horizontal wrap seam)");
        }
        Assert.True(failures.Count == 0, "AC 1 tileability failures:\n" + string.Join("\n", failures));
    }

    /// <summary>
    /// AC 1 albedo pin: per-kind mean RGB (all pixels, 0..1) within
    /// AlbedoTolerance (±0.18 per channel) of the GridRenderer anchors —
    /// Base #21291F, Lane #574229, Vent #381F14, RootNode #428C47,
    /// Heartwood #4DB842. rot_patch has no GridRenderer anchor: purple-black
    /// own anchor — mean R ≤ 0.25, mean G ≤ 0.25, mean R ≥ mean G, plus the
    /// BUG-02 blue-push: mean B−R ≥ 0.118 (30/255).
    ///
    /// BUG-02 (step 6b loop-1 re-QA, TC-07): the rot decal strip must read
    /// purple-black on screen (R−B &lt; 0) under the VIS-003 warm rig
    /// (ambient (0.75,0.62,0.38), AgX exp 1.0). The rig multiplies R×0.75 vs
    /// B×0.38 in linear, so on-screen R−B &lt; 0 needs texture linear B/R ≳ 3.4,
    /// which at these dark levels means texture mean B−R ≥ +30/255. Loop-1
    /// measured on-screen R−B **+13.6** (strip RGB (57.8,44.1,44.3), meanLum
    /// 47.1) with the old texture mean (48,34,56)/255 = (0.188,0.133,0.220) —
    /// texture B−R only +8/255, too weak to survive the rig + AgX. The GREEN
    /// half (cycle 11 ART) pushes the gen.py rot anchor to ~(36,28,78) with
    /// vein color ~(90,40,150): mean B−R ≈ +42/255 ≥ +30/255.
    /// </summary>
    [Fact]
    public void GroundTextures_MeanAlbedo_NearKindAnchor()
    {
        List<string> failures = new();
        foreach (string kind in GroundKinds)
        {
            string disk = DiskPathForGround(kind);
            if (!File.Exists(disk))
            {
                failures.Add($"{kind}: missing {disk}");
                continue;
            }
            (int w, int h, byte[] rgba) = Decode(disk);

            long rSum = 0, gSum = 0, bSum = 0;
            for (int i = 0; i < w * h; i++)
            {
                rSum += rgba[i * 4];
                gSum += rgba[i * 4 + 1];
                bSum += rgba[i * 4 + 2];
            }
            double mr = (double)rSum / (w * h) / 255.0;
            double mg = (double)gSum / (w * h) / 255.0;
            double mb = (double)bSum / (w * h) / 255.0;

            if (kind == "rot_patch")
            {
                // Purple-black own anchor (no GridRenderer const) + BUG-02
                // blue-push: texture mean B−R ≥ 30/255 (0.118) so the decal
                // reads purple-black (on-screen R−B < 0) under the VIS-003
                // warm rig — see the pin's doc comment for the channel math
                // and the loop-1 measurement (on-screen R−B +13.6 with the
                // old texture B−R +8/255).
                if (mr > 0.25 || mg > 0.25 || mr < mg || mb - mr < 0.118)
                    failures.Add($"rot_patch: mean RGB ({mr:F3},{mg:F3},{mb:F3}) not purple-black " +
                                 "(need R ≤ 0.25, G ≤ 0.25, R ≥ G, B−R ≥ 0.118 = 30/255 BUG-02 blue-push)");
                continue;
            }

            (double ar, double ag, double ab) = KindAnchors[kind];
            if (Math.Abs(mr - ar) > AlbedoTolerance ||
                Math.Abs(mg - ag) > AlbedoTolerance ||
                Math.Abs(mb - ab) > AlbedoTolerance)
                failures.Add($"{kind}: mean RGB ({mr:F3},{mg:F3},{mb:F3}) not within ±{AlbedoTolerance} " +
                             $"of anchor ({ar:F3},{ag:F3},{ab:F3})");
        }
        Assert.True(failures.Count == 0, "AC 1 mean-albedo failures:\n" + string.Join("\n", failures));
    }

    /// <summary>
    /// VIS-002 loop-1 cycle 8 (6c defect 2, MINOR — vent ember accent sub-pixel):
    /// ember specks in vent.png must be authored as 2–3 px blobs so they survive
    /// the 31×20 px on-screen projection (0.61951 px/unit, 128 texels/tile) +
    /// band tint. Mechanical pin on the decoded vent.png:
    ///   ember pixel = R−G ≥ 40 (0..255 byte channels; EMBER_RGB (255,122,46)
    ///   over the cracked-ash vent body (56,31,20) gives r−g ≈ 25 + 108k, so
    ///   center k=0.8 ≈ 111, halo k=0.35 ≈ 63 — both clear +40);
    ///   ≥ 20 connected components (4-neighborhood) of ember pixels;
    ///   EVERY component must contain at least one 2×2 block of all-ember
    ///   pixels (the "2–3 px blob" pin — a single-px cross has no 2×2 block).
    /// Calibration against the current texture: 26 specks as single-px crosses
    /// (center + 4-neighbor halo, 5 px each, ~130 ember px total) → 26 components
    /// (≥ 20 ✓) but 0 contain a 2×2 block → RED now on the block requirement;
    /// GREEN authors 2×2 (or 3×3-core) blobs in tools/ground_gen/gen.py ember_dots().
    /// The mean-albedo vent pin (±0.18/channel of (56,31,20)/255) stays green after
    /// regeneration — build_kind() re-centers the whole-tile mean onto the anchor;
    /// not re-pinned here.
    /// </summary>
    [Fact]
    public void VentTextures_EmberBlobs_Readable()
    {
        string disk = DiskPathForGround("vent");
        Assert.True(File.Exists(disk), $"vent.png missing: {disk}");
        (int w, int h, byte[] rgba) = Decode(disk);

        bool Ember(int x, int y) =>
            rgba[(y * w + x) * 4] - rgba[(y * w + x) * 4 + 1] >= 40;

        // Connected components (4-neighborhood) of ember pixels, flood fill.
        bool[,] seen = new bool[h, w];
        List<List<(int X, int Y)>> components = new();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!Ember(x, y) || seen[y, x]) continue;
                List<(int X, int Y)> cells = new();
                Stack<(int X, int Y)> stack = new();
                stack.Push((x, y));
                seen[y, x] = true;
                while (stack.Count > 0)
                {
                    (int cx, int cy) = stack.Pop();
                    cells.Add((cx, cy));
                    foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx >= 0 && nx < w && ny >= 0 && ny < h && Ember(nx, ny) && !seen[ny, nx])
                        {
                            seen[ny, nx] = true;
                            stack.Push((nx, ny));
                        }
                    }
                }
                components.Add(cells);
            }

        long emberTotal = seen.Cast<bool>().Count(e => e);
        List<string> failures = new();
        if (components.Count < 20)
            failures.Add($"only {components.Count} ember components (need ≥ 20)");

        int blocks2x2 = 0;
        foreach (List<(int X, int Y)> cells in components)
        {
            HashSet<(int X, int Y)> set = new(cells);
            bool hasBlock = false;
            foreach ((int x, int y) in cells)
                if (set.Contains((x + 1, y)) && set.Contains((x, y + 1)) && set.Contains((x + 1, y + 1)))
                {
                    hasBlock = true;
                    break;
                }
            if (hasBlock) blocks2x2++;
            else
                failures.Add($"ember component at ({cells[0].X},{cells[0].Y}) size {cells.Count} has no 2×2 ember block (single-px cross — sub-pixel at 31×20 projection)");
        }
        if (blocks2x2 < components.Count)
            failures.Insert(0, $"only {blocks2x2}/{components.Count} ember components contain a 2×2 block (need every blob to be 2–3 px)");

        Assert.True(failures.Count == 0,
            $"6c defect 2 (vent ember sub-pixel): {emberTotal} ember px (R−G ≥ 40) in {components.Count} components:\n" +
            string.Join("\n", failures));
    }

    /// <summary>
    /// AC 1 registry pin (SpriteRegistryTests pattern): PathForGround maps a
    /// ground kind to res://res/sprites/ground/{kind}.png. Probed via
    /// reflection so this file compiles before the GREEN half adds the method;
    /// the assert message names the missing member explicitly (assertion-red,
    /// not compile-red — the rest of the suite stays runnable meanwhile).
    /// </summary>
    [Fact]
    public void SpriteRegistry_GroundPaths()
    {
        MethodInfo? pathForGround = typeof(SpriteRegistry).GetMethod(
            "PathForGround",
            BindingFlags.Public | BindingFlags.Static,
            binder: null,
            types: new[] { typeof(string) },
            modifiers: null);
        Assert.True(pathForGround is not null,
            "SpriteRegistry.PathForGround(string kind) is not implemented — GREEN adds it (VIS-002 cycle 1)");

        foreach (string kind in GroundKinds)
        {
            string path = (string)pathForGround!.Invoke(null, new object[] { kind })!;
            Assert.Equal($"res://res/sprites/ground/{kind}.png", path);
        }
    }
}