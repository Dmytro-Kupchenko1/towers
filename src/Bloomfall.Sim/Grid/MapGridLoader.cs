using System.Text.Json;
using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// Loads a map JSON file into a <see cref="MapGrid"/> with schema and referential
/// validation (ARCHITECTURE §3.2, §9). Pure parsing: no Rng streams, no
/// transcendentals — deterministic by construction. Fails fast with
/// <see cref="MapLoadException"/> naming the file, offending field, and rule id.
/// </summary>
public static class MapGridLoader
{
    /// <summary>
    /// Load and validate the map at <paramref name="path"/>.
    /// Throws <see cref="MapLoadException"/> on any schema/referential violation.
    /// </summary>
    public static MapGrid Load(string path)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(File.ReadAllText(path));
        }
        catch (JsonException e)
        {
            throw new MapLoadException(path, "$", "json_parse",
                $"{path}: [json_parse] $ — file is not valid JSON: {e.Message}");
        }

        using (doc)
        {
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new MapLoadException(path, "$", "json_parse",
                    $"{path}: [json_parse] $ — map root must be a JSON object.");

            // id_present
            JsonElement idEl = Require(root, "id", path, "id_present");
            if (idEl.ValueKind != JsonValueKind.String)
                throw new MapLoadException(path, "id", "id_present",
                    $"{path}: [id_present] id — must be a string.");
            string id = idEl.GetString()!;

            // grid_present
            JsonElement grid = Require(root, "grid", path, "grid_present");
            if (grid.ValueKind != JsonValueKind.Object)
                throw new MapLoadException(path, "grid", "grid_present",
                    $"{path}: [grid_present] grid — must be an object with width/height.");

            // grid_dims
            int width = RequirePositiveInt(grid, "width", path);
            int height = RequirePositiveInt(grid, "height", path);

            // heartwood_present — must exist as an object with tile + sap_level.
            if (!root.TryGetProperty("heartwood", out JsonElement heartwoodEl)
                || heartwoodEl.ValueKind != JsonValueKind.Object
                || !heartwoodEl.TryGetProperty("tile", out JsonElement heartwoodTileEl)
                || !heartwoodEl.TryGetProperty("sap_level", out _))
            {
                throw new MapLoadException(path, "heartwood", "heartwood_present",
                    $"{path}: [heartwood_present] heartwood — must be an object with 'tile' and 'sap_level'.");
            }
            var heartwood = new Heartwood(
                ReadTile(heartwoodTileEl),
                heartwoodEl.GetProperty("sap_level").GetInt32());

            // heartwood_bounds — the trunk must be inside the grid.
            if (!InBounds(heartwood.Tile, width, height))
                throw new MapLoadException(path, "heartwood.tile", "heartwood_bounds",
                    $"{path}: [heartwood_bounds] heartwood.tile — {heartwood.Tile} is outside the {width}×{height} grid.");

            // root_node_count — exactly 8 Root Nodes (GDD Appendix B ring).
            JsonElement[] rootNodeEls = ReadArray(root, "root_nodes");
            if (rootNodeEls.Length != 8)
                throw new MapLoadException(path, "root_nodes", "root_node_count",
                    $"{path}: [root_node_count] root_nodes — expected exactly 8 Root Nodes, got {rootNodeEls.Length}.");
            RootNode[] rootNodes = rootNodeEls
                .Select(t => new RootNode(ReadTile(t)))
                .ToArray();

            // vent_count — exactly 2 vents.
            JsonElement[] ventEls = ReadArray(root, "vents");
            if (ventEls.Length != 2)
                throw new MapLoadException(path, "vents", "vent_count",
                    $"{path}: [vent_count] vents — expected exactly 2 vents, got {ventEls.Length}.");
            Vent[] vents = ventEls
                .Select((v, i) => new Vent(
                    v.GetProperty("id").GetString()!,
                    ParseSide(v.GetProperty("side").GetString(), path, i),
                    ReadTile(v.GetProperty("tile"))))
                .ToArray();

            // vent_sides — exactly one north and one east.
            ValidateVentSides(vents, path);

            // tile_bounds — every Root Node and Vent tile inside the grid.
            for (int i = 0; i < rootNodes.Length; i++)
            {
                if (!InBounds(rootNodes[i].Tile, width, height))
                    throw new MapLoadException(path, $"root_nodes[{i}]", "tile_bounds",
                        $"{path}: [tile_bounds] root_nodes[{i}] — {rootNodes[i].Tile} is outside the {width}×{height} grid.");
            }
            for (int i = 0; i < vents.Length; i++)
            {
                if (!InBounds(vents[i].Tile, width, height))
                    throw new MapLoadException(path, $"vents[{i}].tile", "tile_bounds",
                        $"{path}: [tile_bounds] vents[{i}].tile — {vents[i].Tile} is outside the {width}×{height} grid.");
            }

            // tile_distinct — Heartwood → root_nodes → vents; first collision wins.
            var seenTiles = new HashSet<Vec2i> { heartwood.Tile };
            for (int i = 0; i < rootNodes.Length; i++)
            {
                if (!seenTiles.Add(rootNodes[i].Tile))
                    throw new MapLoadException(path, $"root_nodes[{i}]", "tile_distinct",
                        $"{path}: [tile_distinct] root_nodes[{i}] — {rootNodes[i].Tile} duplicates an earlier feature tile.");
            }
            for (int i = 0; i < vents.Length; i++)
            {
                if (!seenTiles.Add(vents[i].Tile))
                    throw new MapLoadException(path, $"vents[{i}].tile", "tile_distinct",
                        $"{path}: [tile_distinct] vents[{i}].tile — {vents[i].Tile} duplicates an earlier feature tile.");
            }

            // lane_count — exactly 2 open lanes converging on the ring.
            JsonElement[] laneEls = ReadArray(root, "lanes");
            if (laneEls.Length != 2)
                throw new MapLoadException(path, "lanes", "lane_count",
                    $"{path}: [lane_count] lanes — expected exactly 2 lanes, got {laneEls.Length}.");
            Lane[] lanes = laneEls
                .Select(l => new Lane(
                    l.GetProperty("id").GetString()!,
                    ReadArray(l, "path").Select(ReadTile).ToArray()))
                .ToArray();

            // lane_bounds — every path tile inside the grid.
            for (int i = 0; i < lanes.Length; i++)
            {
                for (int j = 0; j < lanes[i].Path.Count; j++)
                {
                    if (!InBounds(lanes[i].Path[j], width, height))
                        throw new MapLoadException(path, $"lanes[{i}].path[{j}]", "lane_bounds",
                            $"{path}: [lane_bounds] lanes[{i}].path[{j}] — {lanes[i].Path[j]} is outside the {width}×{height} grid.");
                }
            }

            BranchLatticeSegment[] lattice = ReadArray(root, "lattice")
                .Select(seg => new BranchLatticeSegment(ReadTile(seg[0]), ReadTile(seg[1])))
                .ToArray();

            // lattice_bounds — both endpoints of every segment inside the grid.
            for (int i = 0; i < lattice.Length; i++)
            {
                if (!InBounds(lattice[i].A, width, height) || !InBounds(lattice[i].B, width, height))
                    throw new MapLoadException(path, $"lattice[{i}]", "lattice_bounds",
                        $"{path}: [lattice_bounds] lattice[{i}] — segment {lattice[i].A}–{lattice[i].B} is outside the {width}×{height} grid.");
            }

            // lattice_adjacent — endpoints must be orthogonally adjacent (Manhattan distance 1).
            for (int i = 0; i < lattice.Length; i++)
            {
                int manhattan = Math.Abs(lattice[i].A.X - lattice[i].B.X) + Math.Abs(lattice[i].A.Y - lattice[i].B.Y);
                if (manhattan != 1)
                    throw new MapLoadException(path, $"lattice[{i}]", "lattice_adjacent",
                        $"{path}: [lattice_adjacent] lattice[{i}] — endpoints {lattice[i].A}–{lattice[i].B} are {manhattan} tiles apart, expected exactly 1.");
            }

            // lattice_unique — no repeated unordered endpoint pair.
            var seenPairs = new HashSet<(Vec2i, Vec2i)>();
            for (int i = 0; i < lattice.Length; i++)
            {
                var key = OrderPair(lattice[i].A, lattice[i].B);
                if (!seenPairs.Add(key))
                    throw new MapLoadException(path, $"lattice[{i}]", "lattice_unique",
                        $"{path}: [lattice_unique] lattice[{i}] — segment {key.Item1}–{key.Item2} duplicates an earlier segment.");
            }

            return new MapGrid(width, height, rootNodes, vents, lanes, heartwood, lattice);
        }
    }

    private static JsonElement Require(JsonElement parent, string field, string path, string ruleId)
    {
        if (!parent.TryGetProperty(field, out JsonElement value))
            throw new MapLoadException(path, field, ruleId,
                $"{path}: [{ruleId}] {field} — missing.");
        return value;
    }

    private static int RequirePositiveInt(JsonElement obj, string key, string path)
    {
        string field = $"grid.{key}";
        if (!obj.TryGetProperty(key, out JsonElement value)
            || value.ValueKind != JsonValueKind.Number
            || !value.TryGetInt32(out int result)
            || result <= 0)
        {
            throw new MapLoadException(path, field, "grid_dims",
                $"{path}: [grid_dims] {field} — must be a positive integer.");
        }
        return result;
    }

    private static JsonElement[] ReadArray(JsonElement parent, string field) =>
        parent.GetProperty(field).EnumerateArray().ToArray();

    private static Vec2i ReadTile(JsonElement tile) =>
        new(tile[0].GetInt32(), tile[1].GetInt32());

    private static bool InBounds(Vec2i tile, int width, int height) =>
        tile.X >= 0 && tile.X < width && tile.Y >= 0 && tile.Y < height;

    /// <summary>Canonical (lexicographically smaller) endpoint ordering for pair dedup.</summary>
    private static (Vec2i, Vec2i) OrderPair(Vec2i a, Vec2i b) =>
        a.X < b.X || (a.X == b.X && a.Y <= b.Y) ? (a, b) : (b, a);

    private static VentSide ParseSide(string? side, string path, int index) => side switch
    {
        "north" => VentSide.North,
        "east" => VentSide.East,
        _ => throw new MapLoadException(path, $"vents[{index}].side", "vent_sides",
            $"Unknown vent side '{side}' — expected 'north' or 'east'."),
    };

    /// <summary>The two vents must be exactly one north and one east.</summary>
    private static void ValidateVentSides(Vent[] vents, string path)
    {
        bool hasNorth = vents.Any(v => v.Side == VentSide.North);
        bool hasEast = vents.Any(v => v.Side == VentSide.East);
        if (hasNorth && hasEast)
            return;

        // Exactly 2 vents (vent_count already checked): a missing side means the
        // second vent duplicates the first — report it at index 1.
        int bad = vents[0].Side == vents[1].Side ? 1 : 0;
        throw new MapLoadException(path, $"vents[{bad}].side", "vent_sides",
            $"{path}: [vent_sides] vents[{bad}].side — the two vents must be exactly one north and one east.");
    }
}