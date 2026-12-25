using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Bloomfall.Game.View;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-001 Cycle 1 (AC 1/2/3): sprite cutout integrity — every one of the 27
/// shipped sheets (7 enemies + 5 frames × s0–s3) is a true alpha silhouette,
/// bottom-center anchored in the 96×96 cell, with a dark outline ring and a
/// baked contact shadow below the content's bottom edge.
///
/// Pure-C# PNG decode (AC 5, no PIL in xunit): signature check, IHDR
/// big-endian uint32 width/height at bytes 16/20 (same convention as
/// SpriteCoverageTests.PngSize), fail-loudly on bit depth ≠ 8 / color type ≠ 6
/// (RGBA) / interlace ≠ 0 (Risk 6), IDAT chunks concatenated and inflated via
/// DeflateStream (zlib header skipped), then scanline defilter (bpp = 4, all
/// five filter types). CRC checks skipped — not needed for pixel probes.
///
/// Walk reuses the SpriteCoverageTests pattern: ids from canonical data/ JSON,
/// paths via SpriteRegistry.PathFor, res:// → &lt;repo&gt;/src/Bloomfall.Game/.
/// </summary>
public class SpriteCutoutTests
{
    /// <summary>Pinned exception (same as SpriteCoverageTests): no concept art
    /// exists for siege_bellow, so no sheet is expected on disk.</summary>
    private static readonly HashSet<string> PinnedNoSpriteEnemies = new() { "siege_bellow" };

    private const int Cell = 96;

    // ---- repo walk (SpriteCoverageTests pattern) ----

    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    /// <summary>res:// maps to disk &lt;root&gt;/src/Bloomfall.Game/&lt;path after res://&gt;.</summary>
    private static string DiskPathFor(string resPath) =>
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", resPath.Substring("res://".Length));

    private static List<string> ReadIds(string dataFileName, string arrayKey)
    {
        string path = Path.Combine(RepoRoot(), "data", dataFileName);
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = doc.RootElement;
        JsonElement list = root.ValueKind == JsonValueKind.Array ? root : root.GetProperty(arrayKey);
        List<string> ids = new();
        foreach (JsonElement entry in list.EnumerateArray())
            ids.Add(entry.GetProperty("id").GetString()!);
        return ids;
    }

    /// <summary>The 27 sheet (name, disk path) pairs: 7 enemies + 5 frames × s0–s3.</summary>
    private static List<(string Name, string DiskPath)> AllSheets()
    {
        List<(string, string)> sheets = new();
        foreach (string id in ReadIds("enemies.json", "enemies"))
        {
            if (PinnedNoSpriteEnemies.Contains(id)) continue;
            sheets.Add((id, DiskPathFor(SpriteRegistry.PathFor("enemy", id, 0))));
        }
        foreach (string frame in ReadIds("frames.json", "frames"))
            for (int stage = 0; stage <= 3; stage++)
                sheets.Add(($"{frame}_s{stage}", DiskPathFor(SpriteRegistry.PathFor("frame", frame, stage))));
        Assert.Equal(27, sheets.Count); // pin the walk size
        return sheets;
    }

    // ---- pure-C# PNG RGBA decoder ----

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
    /// Throws loudly (with the filename) on any deviation — Risk 6.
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

    // ---- AC 1 + AC 2 probes ----

    /// <summary>
    /// AC 5 / format pin: the decoder accepts all 27 sheets (8-bit RGBA
    /// non-interlaced) — green from the start unless a regenerated sheet
    /// changes color type (Risk 6: fail loudly, never silently pass).
    /// </summary>
    [Fact]
    public void All27Sheets_PngRgba8_NonInterlaced()
    {
        foreach ((string name, string disk) in AllSheets())
        {
            Assert.True(File.Exists(disk), $"{name}: missing on disk at {disk}");
            (int w, int h, _) = Decode(disk); // throws loudly on format deviation
            Assert.Equal(Cell, w);
            Assert.Equal(Cell, h);
        }
    }

    /// <summary>
    /// AC 1: per sheet — four corner pixels alpha == 0 exactly; the opaque
    /// (alpha ≥ 128) bbox is strictly inside the 96×96 cell (min ≥ 1, max ≤
    /// 94); and the opaque region is a silhouette, not a solid rectangle
    /// (≥ 2 distinct per-row opaque counts, and the topmost opaque row is
    /// narrower than the widest row).
    ///
    /// Geometry pin (approved plan): content bottom row is pinned to 90 with
    /// thumbnail((88, 88)), so full-height sheets occupy rows 3..90 and the
    /// cycle-2 2 px outline ring spans rows 1..92 — min_y = 1 ≥ 1 and
    /// max_y = 92 ≤ 94 keep this probe green in cycle 2's all-green state.
    /// </summary>
    [Fact]
    public void All27Sheets_CornersTransparent_And_Silhouette_NotCard()
    {
        List<string> failures = new();
        foreach ((string name, string disk) in AllSheets())
        {
            (int w, int h, byte[] rgba) = Decode(disk);
            byte alphaAt(int x, int y) => rgba[(y * w + x) * 4 + 3];

            // Corner alpha == 0 exactly.
            if (alphaAt(0, 0) != 0 || alphaAt(w - 1, 0) != 0 ||
                alphaAt(0, h - 1) != 0 || alphaAt(w - 1, h - 1) != 0)
                failures.Add($"{name}: corner alpha != 0");

            // Opaque bbox strictly inside the cell.
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            int[] rowCount = new int[h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (alphaAt(x, y) >= 128)
                    {
                        rowCount[y]++;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            if (maxY < minY) { failures.Add($"{name}: no opaque pixels"); continue; }
            if (minX < 1 || minY < 1 || maxX > 94 || maxY > 94)
                failures.Add($"{name}: opaque bbox ({minX},{minY})-({maxX},{maxY}) not strictly inside cell");

            // Silhouette-not-card: ≥ 2 distinct nonzero per-row counts, and the
            // topmost opaque row is narrower than the widest row.
            List<int> nonzero = rowCount.Where(c => c > 0).Distinct().OrderBy(c => c).ToList();
            if (nonzero.Count < 2)
                failures.Add($"{name}: per-row opaque count constant ({rowCount[minY]}) — solid card, not silhouette");
            else if (rowCount[minY] >= nonzero[^1])
                failures.Add($"{name}: topmost opaque row ({rowCount[minY]}) not narrower than widest row ({nonzero[^1]})");
        }
        Assert.True(failures.Count == 0, "AC 1 cutout failures:\n" + string.Join("\n", failures));
    }

    /// <summary>
    /// AC 2: bottom-center anchoring — bbox center-x within ±6 px of the cell
    /// center (42–54), and the opaque bottom row ≥ 88 (silhouette bottom within
    /// 8 px of the cell bottom). Pinned geometry: cycle 1 yields opaque bottom
    /// 90; cycle 2's outline ring extends it to 92 — both satisfy ≥ 88. The
    /// baked shadow (alpha peak ~110 &lt; 128) is excluded from the opaque bbox
    /// by design, so no shadow special case is needed (Risk 4).
    /// </summary>
    [Fact]
    public void All27Sheets_Anchored_BottomCenter()
    {
        List<string> failures = new();
        foreach ((string name, string disk) in AllSheets())
        {
            (int w, int h, byte[] rgba) = Decode(disk);
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (rgba[(y * w + x) * 4 + 3] >= 128)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            if (maxY < minY) { failures.Add($"{name}: no opaque pixels"); continue; }

            int centerX = (minX + maxX) / 2;
            if (centerX < 42 || centerX > 54)
                failures.Add($"{name}: bbox center-x {centerX} outside 42–54 (±6 of cell center 48)");
            if (maxY < 88)
                failures.Add($"{name}: opaque bottom row {maxY} < 88 (not bottom-anchored)");
        }
        Assert.True(failures.Count == 0, "AC 2 anchoring failures:\n" + string.Join("\n", failures));
    }

    // ---- AC 3 probes (Cycle 2) ----

    /// <summary>Integer luminance L = 0.299R + 0.587G + 0.114B (fixed-point).</summary>
    private static int Luminance(byte r, byte g, byte b) =>
        (299 * r + 587 * g + 114 * b) / 1000;

    /// <summary>
    /// AC 3 (outline half): boundary := alpha ≥ 128 pixels with at least one
    /// 4-neighbor of alpha &lt; 128 (the outline ring sits exactly here after
    /// the 2 px MaxFilter(5) dilation); boundary must be non-empty, and its
    /// mean luminance ≤ interior mean − 25, where interior := alpha ≥ 128
    /// pixels whose 4-neighbors are all alpha ≥ 128. The dark outline
    /// (16, 14, 20), L ≈ 18, satisfies the margin against any sprite
    /// interior; gray-ash family (husk, soloist, ash_moth — Risk 2) is
    /// verified visually at step 6b, with rim-light fallback recorded in the
    /// worklog only if this probe fails on a sheet. Out-of-cell neighbors
    /// count as transparent (alpha &lt; 128).
    /// </summary>
    [Fact]
    public void All27Sheets_DarkOutline_BoundaryDarkerThanInterior()
    {
        List<string> failures = new();
        foreach ((string name, string disk) in AllSheets())
        {
            (int w, int h, byte[] rgba) = Decode(disk);
            bool opaque(int x, int y) =>
                x >= 0 && x < w && y >= 0 && y < h && rgba[(y * w + x) * 4 + 3] >= 128;

            long boundaryCount = 0, boundaryLumSum = 0, interiorCount = 0, interiorLumSum = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!opaque(x, y)) continue;
                    bool isBoundary = !opaque(x - 1, y) || !opaque(x + 1, y) ||
                                      !opaque(x, y - 1) || !opaque(x, y + 1);
                    int l = Luminance(rgba[(y * w + x) * 4], rgba[(y * w + x) * 4 + 1],
                                      rgba[(y * w + x) * 4 + 2]);
                    if (isBoundary) { boundaryCount++; boundaryLumSum += l; }
                    else { interiorCount++; interiorLumSum += l; }
                }

            if (boundaryCount == 0) { failures.Add($"{name}: no boundary pixels"); continue; }
            if (interiorCount == 0) { failures.Add($"{name}: no interior pixels"); continue; }

            double boundaryMean = (double)boundaryLumSum / boundaryCount;
            double interiorMean = (double)interiorLumSum / interiorCount;
            if (boundaryMean > interiorMean - 25)
                failures.Add($"{name}: boundary mean L {boundaryMean:F1} not ≤ interior mean " +
                             $"{interiorMean:F1} − 25 (no dark outline ring)");
        }
        Assert.True(failures.Count == 0, "AC 3 outline failures:\n" + string.Join("\n", failures));
    }

    /// <summary>
    /// AC 3 (shadow half): let `bottom` = opaque bottom row (max y, alpha ≥
    /// 128); there must exist a row r in (bottom, 96) with ≥ 3 pixels of alpha
    /// ∈ [20, 200] and luminance ≤ 110 — a soft dark shadow band below the
    /// content's bottom edge. Pinned geometry: for full-height sheets `bottom`
    /// = 92 after the 2 px outline, so the shadow must land in rows 93–95 —
    /// the ellipse (~rows 83..94) plus the GaussianBlur(3) tail still yields
    /// ≥ 3 px of alpha ∈ [20, 200] with luminance ≤ 110 there.
    /// </summary>
    [Fact]
    public void All27Sheets_BakedContactShadow_BelowBottom()
    {
        List<string> failures = new();
        foreach ((string name, string disk) in AllSheets())
        {
            (int w, int h, byte[] rgba) = Decode(disk);
            int bottom = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (rgba[(y * w + x) * 4 + 3] >= 128 && y > bottom)
                        bottom = y;
            if (bottom < 0) { failures.Add($"{name}: no opaque pixels"); continue; }

            bool found = false;
            for (int y = bottom + 1; y < h && !found; y++)
            {
                int band = 0;
                for (int x = 0; x < w; x++)
                {
                    int a = rgba[(y * w + x) * 4 + 3];
                    if (a >= 20 && a <= 200 &&
                        Luminance(rgba[(y * w + x) * 4], rgba[(y * w + x) * 4 + 1],
                                  rgba[(y * w + x) * 4 + 2]) <= 110)
                        band++;
                }
                if (band >= 3) found = true;
            }
            if (!found)
                failures.Add($"{name}: no shadow band (≥ 3 px alpha ∈ [20,200], L ≤ 110) " +
                             $"below opaque bottom row {bottom}");
        }
        Assert.True(failures.Count == 0, "AC 3 shadow failures:\n" + string.Join("\n", failures));
    }
}