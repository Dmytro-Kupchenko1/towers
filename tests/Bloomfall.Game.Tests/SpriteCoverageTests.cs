using System.IO;
using System.Text.Json;
using Bloomfall.Game.View;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-005 Cycle 1 (AC 1/2/4): sprite asset coverage. Data-driven walk over
/// the canonical data/enemies.json + data/frames.json (AC 4), on-disk
/// existence per SpriteRegistry path, exact on-disk counts (20 frame PNGs +
/// 7 enemy PNGs = 27 sprites after GREEN), and a 96×96 pin read straight
/// from each PNG's IHDR chunk.
///
/// 96×96 pin convention (no PIL in xunit): a PNG file starts with the
/// 8-byte signature 89 50 4E 47 0D 0A 1A 0A, immediately followed by the
/// IHDR chunk; width and height are big-endian uint32s at byte offsets 16
/// and 20 of the file.
/// </summary>
public class SpriteCoverageTests
{
    /// <summary>
    /// Pinned test exception (D4): siege_bellow never spawns in any of the 12
    /// waves (data/waves/heartwood.json), is post-MVP per ARCHITECTURE §8 M3b,
    /// and no concept art exists in assets/ — so no sprite is expected on disk.
    /// </summary>
    private static readonly HashSet<string> PinnedNoSpriteEnemies = new() { "siege_bellow" };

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

    /// <summary>
    /// Reads the `id` list out of a canonical data/ JSON file. Robust to the
    /// file shape: the root is an object with $comment-style keys plus the
    /// list under <paramref name="arrayKey"/> ("enemies" / "frames"); a bare
    /// array root is also tolerated. $comment keys are skipped by design —
    /// only the `id` property of each list entry is read.
    /// </summary>
    private static List<string> ReadIds(string dataFileName, string arrayKey)
    {
        // Canonical data lives at repo-root data/ (this story leaves data/
        // untouched, so res/data is identical — read the canonical copy).
        string path = Path.Combine(RepoRoot(), "data", dataFileName);
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = doc.RootElement;
        JsonElement list = root.ValueKind == JsonValueKind.Array ? root : root.GetProperty(arrayKey);
        List<string> ids = new();
        foreach (JsonElement entry in list.EnumerateArray())
            ids.Add(entry.GetProperty("id").GetString()!);
        return ids;
    }

    /// <summary>Reads PNG IHDR width/height: big-endian uint32 at bytes 16/20.</summary>
    private static (int Width, int Height) PngSize(string diskPath)
    {
        byte[] header = new byte[24];
        using (FileStream fs = File.OpenRead(diskPath))
            fs.ReadExactly(header);
        if (header[0] != 0x89 || header[1] != (byte)'P' || header[2] != (byte)'N' || header[3] != (byte)'G')
            throw new InvalidOperationException($"{diskPath} is not a PNG (bad signature)");
        int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
        return (width, height);
    }

    /// <summary>AC 1: every wave-reachable enemy id (data/enemies.json minus the
    /// pinned siege_bellow exception) has its SpriteRegistry sprite on disk,
    /// and the enemies dir holds exactly the 7 expected PNGs (no extras).</summary>
    [Fact]
    public void EnemySprites_AllWaveReachable_ExistOnDisk()
    {
        List<string> ids = ReadIds("enemies.json", "enemies");
        Assert.Equal(8, ids.Count); // pin the roster size

        List<string> missing = new();
        foreach (string id in ids)
        {
            if (PinnedNoSpriteEnemies.Contains(id)) continue;
            string disk = DiskPathFor(SpriteRegistry.PathFor("enemy", id, 0));
            if (!File.Exists(disk)) missing.Add(disk);
        }
        Assert.True(missing.Count == 0,
            $"missing enemy sprites on disk ({missing.Count}): {string.Join(", ", missing)}");

        string dir = Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "res", "sprites", "enemies");
        string[] onDisk = Directory.GetFiles(dir, "*.png")
            .Select(Path.GetFileName).OrderBy(x => x).ToArray();
        string[] expected = ids.Where(id => !PinnedNoSpriteEnemies.Contains(id))
            .Select(id => id + ".png").OrderBy(x => x).ToArray();
        Assert.Equal(expected, onDisk); // pin exactly 7 enemy PNGs
    }

    /// <summary>AC 1: every enemy sprite is padded to exactly 96×96 (IHDR pin).</summary>
    [Fact]
    public void EnemySprites_ArePadded96x96()
    {
        List<string> bad = new();
        foreach (string id in ReadIds("enemies.json", "enemies"))
        {
            if (PinnedNoSpriteEnemies.Contains(id)) continue;
            string disk = DiskPathFor(SpriteRegistry.PathFor("enemy", id, 0));
            if (!File.Exists(disk)) { bad.Add($"{id}: missing on disk"); continue; }
            (int width, int height) = PngSize(disk);
            if (width != 96 || height != 96) bad.Add($"{id}: {width}x{height}");
        }
        Assert.True(bad.Count == 0,
            $"enemy sprites not padded 96x96: {string.Join(", ", bad)}");
    }

    /// <summary>AC 2 (D3): all 5 catalog frames × s0–s3 = 20 frame sprites on
    /// disk, resolved via SpriteRegistry paths.</summary>
    [Fact]
    public void FrameSprites_AllFramesAllStages_ExistOnDisk()
    {
        List<string> frames = ReadIds("frames.json", "frames");
        Assert.Equal(new[] { "bulb", "stalk", "maw", "bloom", "spire" }, frames); // pin the catalog

        List<string> missing = new();
        foreach (string frame in frames)
            for (int stage = 0; stage <= 3; stage++)
            {
                string disk = DiskPathFor(SpriteRegistry.PathFor("frame", frame, stage));
                if (!File.Exists(disk)) missing.Add(disk);
            }
        Assert.True(missing.Count == 0,
            $"missing frame sprites on disk ({missing.Count}): {string.Join(", ", missing)}");
    }

    /// <summary>AC 2: pin exactly 20 frame PNGs (and exactly 7 enemy PNGs —
    /// 27 sprites total after GREEN) in res/sprites/, stems per D2.</summary>
    [Fact]
    public void FrameSprites_PinTwentyFramePngs()
    {
        string dir = Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "res", "sprites", "frames");
        string[] onDisk = Directory.GetFiles(dir, "*.png")
            .Select(Path.GetFileName).OrderBy(x => x).ToArray();

        List<string> expected = new();
        foreach (string frame in ReadIds("frames.json", "frames"))
            for (int stage = 0; stage <= 3; stage++)
                expected.Add($"{frame}_s{stage}.png");

        Assert.Equal(20, onDisk.Length); // pin exactly 20 frame PNGs (D3: 5 frames × s0–s3)
        Assert.Equal(expected.OrderBy(x => x), onDisk);

        string enemyDir = Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "res", "sprites", "enemies");
        Assert.Equal(7, Directory.GetFiles(enemyDir, "*.png").Length); // pin exactly 7 enemy PNGs
    }

    /// <summary>AC 4: data-integrity walk — the canonical data/enemies.json +
    /// data/frames.json drive coverage: every enemy id except the pinned
    /// {siege_bellow} exception and every frame id × s0–s3 resolves via
    /// SpriteRegistry to an existing file; pins the 20-frame count.</summary>
    [Fact]
    public void DataDrivenWalk()
    {
        List<string> enemyIds = ReadIds("enemies.json", "enemies");
        List<string> frameIds = ReadIds("frames.json", "frames");
        Assert.Equal(8, enemyIds.Count);
        Assert.Equal(5, frameIds.Count);
        Assert.Equal(20, frameIds.Count * 4); // pin the 20-frame count (D3)

        List<string> missing = new();
        foreach (string id in enemyIds)
        {
            if (PinnedNoSpriteEnemies.Contains(id)) continue;
            string disk = DiskPathFor(SpriteRegistry.PathFor("enemy", id, 0));
            if (!File.Exists(disk)) missing.Add(disk);
        }
        foreach (string frame in frameIds)
            for (int stage = 0; stage <= 3; stage++)
            {
                string disk = DiskPathFor(SpriteRegistry.PathFor("frame", frame, stage));
                if (!File.Exists(disk)) missing.Add(disk);
            }
        Assert.True(missing.Count == 0,
            $"data-driven sprite walk: {missing.Count} files missing on disk: {string.Join(", ", missing)}");
    }
}