using System.Text.Json;
using System.Text.Json.Nodes;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// Map loader contract (M0-001): golden-file geometry from data/maps/heartwood.json,
/// data-driven dimensions, and fail-fast validation with the MapLoadException
/// (FilePath / Field / RuleId) error contract. Every malformed test injects exactly
/// one defect into an otherwise-valid golden map via <see cref="MutateGolden"/>.
/// </summary>
public class MapGridLoaderTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenPath => Path.Combine(RepoRoot(), "data", "maps", "heartwood.json");

    private static string WriteTemp(string json)
    {
        string path = Path.Combine(Path.GetTempPath(), $"bloomfall-map-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    private static string MutateGolden(Action<JsonNode> mutate)
    {
        string text = File.ReadAllText(GoldenPath);
        JsonNode node = JsonNode.Parse(text)!;
        mutate(node);
        return WriteTemp(node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private static Vec2i[] Tiles(JsonArray array) =>
        array.Select(t => new Vec2i(t![0]!.GetValue<int>(), t![1]!.GetValue<int>())).ToArray();

    // ---------------------------------------------------------------- Cycle 1

    [Fact]
    public void GoldenFile_LoadsPinnedGeometry()
    {
        MapGrid grid = MapGridLoader.Load(GoldenPath);

        Assert.Equal(24, grid.Width);
        Assert.Equal(16, grid.Height);

        Assert.NotNull(grid.Heartwood);
        Assert.Equal(new Vec2i(12, 8), grid.Heartwood!.Tile);
        Assert.Equal(100, grid.Heartwood.SapLevel);

        Assert.Equal(new[]
        {
            new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7),
            new Vec2i(11, 8), new Vec2i(13, 8),
            new Vec2i(11, 9), new Vec2i(12, 9), new Vec2i(13, 9),
        }, grid.RootNodes.Select(r => r.Tile));

        Assert.Equal(2, grid.Vents.Count);
        Assert.Equal("vent_north", grid.Vents[0].Id);
        Assert.Equal(VentSide.North, grid.Vents[0].Side);
        Assert.Equal(new Vec2i(12, 0), grid.Vents[0].Tile);
        Assert.Equal("vent_east", grid.Vents[1].Id);
        Assert.Equal(VentSide.East, grid.Vents[1].Side);
        Assert.Equal(new Vec2i(23, 8), grid.Vents[1].Tile);

        Assert.Equal(2, grid.Lanes.Count);
        Assert.Equal("lane_north", grid.Lanes[0].Id);
        Assert.Equal(new Vec2i(12, 1), grid.Lanes[0].Path[0]);
        Assert.Equal(new Vec2i(12, 6), grid.Lanes[0].Path[^1]);
        Assert.Equal(Enumerable.Range(1, 6).Select(y => new Vec2i(12, y)), grid.Lanes[0].Path);
        Assert.Equal("lane_east", grid.Lanes[1].Id);
        Assert.Equal(new Vec2i(22, 8), grid.Lanes[1].Path[0]);
        Assert.Equal(new Vec2i(14, 8), grid.Lanes[1].Path[^1]);
        Assert.Equal(
            Enumerable.Range(0, 9).Select(i => new Vec2i(22 - i, 8)),
            grid.Lanes[1].Path);

        Assert.Equal(new[]
        {
            new BranchLatticeSegment(new Vec2i(11, 2), new Vec2i(12, 2)),
            new BranchLatticeSegment(new Vec2i(12, 2), new Vec2i(13, 2)),
            new BranchLatticeSegment(new Vec2i(11, 4), new Vec2i(12, 4)),
            new BranchLatticeSegment(new Vec2i(12, 4), new Vec2i(13, 4)),
            new BranchLatticeSegment(new Vec2i(11, 6), new Vec2i(12, 6)),
            new BranchLatticeSegment(new Vec2i(12, 6), new Vec2i(13, 6)),
            new BranchLatticeSegment(new Vec2i(16, 7), new Vec2i(16, 8)),
            new BranchLatticeSegment(new Vec2i(16, 8), new Vec2i(16, 9)),
            new BranchLatticeSegment(new Vec2i(19, 7), new Vec2i(19, 8)),
            new BranchLatticeSegment(new Vec2i(19, 8), new Vec2i(19, 9)),
            new BranchLatticeSegment(new Vec2i(22, 7), new Vec2i(22, 8)),
            new BranchLatticeSegment(new Vec2i(22, 8), new Vec2i(22, 9)),
        }, grid.Lattice);
    }

    [Fact]
    public void DefaultMapGrid_Parameterless_StillEmpty()
    {
        // Regression guard for Sim.cs's `grid ?? new MapGrid()`.
        MapGrid grid = new();
        Assert.Equal(24, grid.Width);
        Assert.Equal(16, grid.Height);
        Assert.NotNull(grid.Blocked);
        Assert.Empty(grid.RootNodes);
        Assert.Empty(grid.Vents);
        Assert.Empty(grid.Lanes);
        Assert.Empty(grid.Lattice);
        Assert.Null(grid.Heartwood);
    }

    [Fact]
    public void LoadsGridSizeFromJson()
    {
        // Dimensions come from the JSON, not the hardcoded default.
        string path = WriteTemp("""
        {
          "id": "mini",
          "grid": { "width": 10, "height": 8 },
          "heartwood": { "tile": [5, 4], "sap_level": 50 },
          "root_nodes": [[4,3],[5,3],[6,3],[4,4],[6,4],[4,5],[5,5],[6,5]],
          "vents": [
            { "id": "v_n", "side": "north", "tile": [5, 0] },
            { "id": "v_e", "side": "east",  "tile": [9, 4] }
          ],
          "lanes": [
            { "id": "lane_n", "path": [[5,1],[5,2]] },
            { "id": "lane_e", "path": [[8,4],[7,4]] }
          ],
          "lattice": [[[4,1],[5,1]]],
          "seasons": "fixed"
        }
        """);
        MapGrid grid = MapGridLoader.Load(path);
        Assert.Equal(10, grid.Width);
        Assert.Equal(8, grid.Height);
        Assert.NotNull(grid.Heartwood);
        Assert.Equal(new Vec2i(5, 4), grid.Heartwood!.Tile);
        Assert.Equal(50, grid.Heartwood.SapLevel);
        Assert.Equal(8, grid.RootNodes.Count);
        Assert.Equal(2, grid.Vents.Count);
        Assert.Equal(2, grid.Lanes.Count);
        Assert.Single(grid.Lattice);
    }

    [Fact]
    public void Blocked_WallSet_IsMutable()
    {
        MapGrid grid = MapGridLoader.Load(GoldenPath);
        grid.Blocked[5, 5] = true;
        Assert.True(grid.Blocked[5, 5]);
        grid.Blocked[5, 5] = false;
        Assert.False(grid.Blocked[5, 5]);
    }

    // ---------------------------------------------------------------- Cycle 2

    [Fact]
    public void MalformedJson_ThrowsJsonParse()
    {
        string path = WriteTemp("{ \"id\": \"heartwood\", ");
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("json_parse", e.RuleId);
        Assert.Equal("$", e.Field);
    }

    [Fact]
    public void MissingId_Throws()
    {
        string path = MutateGolden(n => n["id"] = null);
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("id_present", e.RuleId);
        Assert.Equal("id", e.Field);
    }

    [Fact]
    public void MissingGrid_Throws()
    {
        string path = MutateGolden(n => n["grid"] = null);
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("grid_present", e.RuleId);
        Assert.Equal("grid", e.Field);
    }

    [Theory]
    [InlineData("width", 0)]
    [InlineData("height", -3)]
    public void GridDims_NotPositive_Throws(string dim, int value)
    {
        string path = MutateGolden(n => n["grid"]![dim] = value);
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("grid_dims", e.RuleId);
        Assert.Equal($"grid.{dim}", e.Field);
    }

    // ---------------------------------------------------------------- Cycle 3

    [Theory]
    [InlineData(7)]
    [InlineData(9)]
    public void RootNodeCount_Wrong_Throws(int count)
    {
        string path = MutateGolden(n =>
        {
            JsonArray nodes = (JsonArray)n["root_nodes"]!;
            if (count == 7) nodes.RemoveAt(3);
            else nodes.Add(JsonNode.Parse("[10, 10]"));
        });
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("root_node_count", e.RuleId);
        Assert.Equal("root_nodes", e.Field);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void VentCount_Wrong_Throws(int count)
    {
        string path = MutateGolden(n =>
        {
            JsonArray vents = (JsonArray)n["vents"]!;
            if (count == 1) vents.RemoveAt(1);
            else vents.Add(JsonNode.Parse(JsonSerializer.Serialize(vents[0])));
        });
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("vent_count", e.RuleId);
        Assert.Equal("vents", e.Field);
    }

    [Theory]
    [InlineData("south")]  // unrecognised side string
    [InlineData("north")]  // both vents north — not exactly {north, east}
    public void VentSides_Wrong_Throws(string secondSide)
    {
        string path = MutateGolden(n => n["vents"]![1]!["side"] = secondSide);
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("vent_sides", e.RuleId);
        Assert.Equal("vents[1].side", e.Field);
    }

    // ---------------------------------------------------------------- Cycle 4

    [Fact]
    public void HeartwoodMissing_Throws()
    {
        string path = MutateGolden(n => n["heartwood"] = null);
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("heartwood_present", e.RuleId);
        Assert.Equal("heartwood", e.Field);
    }

    [Fact]
    public void HeartwoodOutOfBounds_Throws()
    {
        string path = MutateGolden(n => n["heartwood"]!["tile"] = JsonNode.Parse("[24, 8]"));
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("heartwood_bounds", e.RuleId);
        Assert.Equal("heartwood.tile", e.Field);
    }

    [Theory]
    [InlineData("root", "[24, 0]", "root_nodes[0]")]
    [InlineData("vent", "[0, 16]", "vents[0].tile")]
    public void FeatureTileOutOfBounds_Throws(string feature, string tileJson, string expectedField)
    {
        string path = MutateGolden(n =>
        {
            if (feature == "root") n["root_nodes"]![0] = JsonNode.Parse(tileJson);
            else n["vents"]![0]!["tile"] = JsonNode.Parse(tileJson);
        });
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("tile_bounds", e.RuleId);
        Assert.Equal(expectedField, e.Field);
    }

    [Fact]
    public void DuplicateFeatureTiles_Throws()
    {
        // root_nodes[0] moved onto the Heartwood tile [12, 8].
        string path = MutateGolden(n => n["root_nodes"]![0] = JsonNode.Parse("[12, 8]"));
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("tile_distinct", e.RuleId);
        Assert.Equal("root_nodes[0]", e.Field);
    }

    // ---------------------------------------------------------------- Cycle 5

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void LaneCount_Wrong_Throws(int count)
    {
        string path = MutateGolden(n =>
        {
            JsonArray lanes = (JsonArray)n["lanes"]!;
            if (count == 1) lanes.RemoveAt(1);
            else lanes.Add(JsonNode.Parse(JsonSerializer.Serialize(lanes[0])));
        });
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("lane_count", e.RuleId);
        Assert.Equal("lanes", e.Field);
    }

    [Fact]
    public void LanePathOutOfBounds_Throws()
    {
        // lane_north's last path tile pushed off the south edge.
        string path = MutateGolden(n => n["lanes"]![0]!["path"]![5] = JsonNode.Parse("[12, 16]"));
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("lane_bounds", e.RuleId);
        Assert.Equal("lanes[0].path[5]", e.Field);
    }

    // ---------------------------------------------------------------- Cycle 6

    [Fact]
    public void LatticeEndpointOutOfBounds_Throws()
    {
        string path = MutateGolden(n => n["lattice"]![0] = JsonNode.Parse("[[24, 2], [25, 2]]"));
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("lattice_bounds", e.RuleId);
        Assert.Equal("lattice[0]", e.Field);
    }

    [Fact]
    public void LatticeNotAdjacent_Throws()
    {
        // Endpoints in bounds but Manhattan distance 10, not 1.
        string path = MutateGolden(n => n["lattice"]![0] = JsonNode.Parse("[[0, 0], [5, 5]]"));
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("lattice_adjacent", e.RuleId);
        Assert.Equal("lattice[0]", e.Field);
    }

    [Fact]
    public void LatticeDuplicate_Throws()
    {
        // Append a copy of lattice[0] → duplicate unordered pair at index 12.
        string path = MutateGolden(n =>
            ((JsonArray)n["lattice"]!).Add(JsonNode.Parse(JsonSerializer.Serialize(n["lattice"]![0]))));
        MapLoadException e = Assert.Throws<MapLoadException>(() => MapGridLoader.Load(path));
        Assert.Equal(path, e.FilePath);
        Assert.Equal("lattice_unique", e.RuleId);
        Assert.Equal("lattice[12]", e.Field);
    }
}