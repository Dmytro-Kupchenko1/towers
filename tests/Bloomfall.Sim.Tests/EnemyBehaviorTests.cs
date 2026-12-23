using System.Linq;
using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Pathing;
using Bloomfall.Sim.Waves;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-004 enemy roster behaviors (ACs 3–5): flying straight-line march across
/// blocked tiles (axis rule, X wins ties), burrower tunnel + first-organism-line
/// latch, spore thief steal/carry/flee. Golden-map fixtures follow the
/// EnemyMarchTests sealed-lane pattern (columns 11–13, rows 0–7 sealed;
/// Heartwood [12,8]; vent_north [12,0]).
/// </summary>
public class EnemyBehaviorTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    private static string GoldenPath => Path.Combine(GoldenDataDir, "maps", "heartwood.json");

    private static MapGrid GoldenGrid() => MapGridLoader.Load(GoldenPath);

    /// <summary>Float-exact tick driving (impl-plan pinned convention).</summary>
    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Seal columns 11–13, rows 0–7 (EnemyMarchTests sealed-lane
    /// pattern): vent_north [12,0] sits inside the wall, Heartwood [12,8]
    /// below it; BFS never enters the wall.</summary>
    private static MapGrid SealedGoldenGrid()
    {
        MapGrid grid = GoldenGrid();
        for (int x = 11; x <= 13; x++)
            for (int y = 0; y <= 7; y++)
                grid.Blocked[x, y] = true;
        return grid;
    }

    // ------------------------------------------------------------- Cycle 3: flying

    [Fact]
    public void Flying_BeelinesStraightAcrossBlockedTiles()
    {
        // M3-004 Cycle 3 (AC 3): a flying enemy ignores the flow field AND
        // Blocked — straight-line axis rule from the sealed vent tile to the
        // Heartwood. [12,0] → [12,8] is Manhattan-exact: 8 tile transitions.
        MapGrid grid = SealedGoldenGrid();

        SimType sim = new(seed: 7, grid);
        sim.BeginWave(); // M3-001: Scouting is frozen — arm wave 1 into Combat
        sim.Field.Recompute(); // manual trigger (plan pin)
        Assert.Equal(FlowField.Unreachable, sim.Field.Distance(new Vec2i(12, 0)));

        // Single ash_moth, due 0 → spawns tick 1 at vent_north [12,0].
        sim.State.Wave = 1;
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(12, 0), new[] { new SpawnEntry("ash_moth", 0) }),
            }),
        });
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["ash_moth"] = new EnemyStats(Hp: 25, LeakDamage: 3, SpeedTilesPerSec: 3.5f, Movement: "flying"),
        };

        // 3.5 t/s × 1/60 ≈ 0.05833/tick → first tile crossing at tick 18
        // (17 × 0.05833 < 1). Landing tile [12,1] is BLOCKED — flying walks
        // straight through the sealed wall.
        AdvanceTicks(sim, 18);
        Assert.Equal(new Vec2i(12, 1), sim.State.Enemies[0].Tile);
        Assert.True(grid.Blocked[12, 1], "fixture: row 1 must be sealed");

        // dx = 0 for the whole run → every transition is a straight Y step:
        // crosses sealed rows 2–7 and lands on Heartwood [12,8] — exactly 8
        // tile transitions. Float accumulation makes the crossings uneven
        // (ticks 18, 35, 52, 69, 86, 103, 120, 138); the last one leaks the
        // moth (Sap 100 − 3) and completes wave 1 → Ready parks the sim.
        AdvanceTicks(sim, 120); // tick 138: 8th transition + leak
        Assert.Equal(138, sim.Tick);
        Assert.Empty(sim.State.Enemies); // leaked on the Heartwood tile
        Assert.Equal(97, sim.State.SapLevel);
    }

    [Fact]
    public void FlyingMovement_AxisRule_XWinsTies_ZeroDeltaReturnsCurrentTile()
    {
        // Unit pin (impl-plan Cycle 3): larger |delta| first, X wins ties,
        // delta-zero returns the current tile. Integer math only.
        var movement = new FlyingMovement();
        FlowField field = new(new MapGrid(13, 9, System.Array.Empty<RootNode>(),
            System.Array.Empty<Vent>(), System.Array.Empty<Lane>(),
            new Heartwood(new Vec2i(12, 8), 100), System.Array.Empty<BranchLatticeSegment>()));
        var enemy = new Enemy { Id = 1, TypeId = "ash_moth", Tile = new Vec2i(4, 4) };

        // Exact tie (|dx| == |dy| == 2) → X wins.
        Assert.Equal(new Vec2i(5, 4), movement.NextTile(enemy, field, new Vec2i(6, 6)));
        // Y dominant → Y step.
        Assert.Equal(new Vec2i(4, 5), movement.NextTile(enemy, field, new Vec2i(5, 8)));
        // X dominant with negative delta → −X step.
        Assert.Equal(new Vec2i(3, 4), movement.NextTile(enemy, field, new Vec2i(0, 6)));
        // Y dominant with negative delta → −Y step.
        Assert.Equal(new Vec2i(4, 3), movement.NextTile(enemy, field, new Vec2i(6, 0)));
        // Delta zero → stay put (no phantom step).
        Assert.Equal(new Vec2i(4, 4), movement.NextTile(enemy, field, new Vec2i(4, 4)));
    }

    // ------------------------------------------------------------- Cycle 4: burrower

    [Fact]
    public void Burrower_TunnelsPastWall_LatchesFirstOrganismLine_Surfaces()
    {
        // M3-004 Cycle 4 (AC 4): the burrower tunnels through the sealed wall
        // while `PassedFirstLine == false`; on entering the organism tile the
        // latch flips; the next step is a flow-field GRADIENT step ([11,7] →
        // [11,8], distance 1), not a blind beeline (which would tie dx=dy=1 →
        // X → [12,7] instead).
        var run = new Bloomfall.Sim.Run(seed: 7, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        for (int x = 11; x <= 13; x++)
            for (int y = 0; y <= 7; y++)
                sim.Grid.Blocked[x, y] = true;
        sim.BeginWave(); // Scouting → Combat (Run ctor armed wave 1, dues anchored at tick 0)
        sim.Field.Recompute();
        sim.SapTricklePerSecond = 0; // isolate the wallet (Run default 0.125 Sap/s)

        // Custom wave 1: single burrower (data: 40 HP / leak 4 / 2.0 t/s →
        // one tile crossing every 30 ticks), vent west of the wall at [10,0].
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(10, 0), new[] { new SpawnEntry("burrower", 0) }),
            }),
        });

        // Organism on Root Node [11,7] — inside the sealed lane. Bare Bulb
        // (no organs): pure latch marker, no firing.
        PlantOutcome outcome = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 7), "bulb", System.Array.Empty<string>()));
        Assert.True(outcome.Ok, outcome.Detail);

        // Beeline from [10,0]: (2,8) Y-dominant → down column 10 (ticks 30–180
        // → [10,1]…[10,6]), tie (2,2) → X → [11,6] at tick 210, then (1,2) →
        // Y → [11,7] (organism tile) at tick 240.
        AdvanceTicks(sim, 210);
        Assert.Equal(new Vec2i(11, 6), sim.State.Enemies[0].Tile);
        Assert.False(sim.State.Enemies[0].PassedFirstLine); // still tunneling

        AdvanceTicks(sim, 30); // tick 240: 8th crossing → organism tile
        Assert.Equal(new Vec2i(11, 7), sim.State.Enemies[0].Tile);
        Assert.True(sim.State.Enemies[0].PassedFirstLine); // latch flipped on entry

        // Gradient step from [11,7]: lowest finite-distance neighbor is [11,8]
        // (distance 1; [10,7] is 3, the wall neighbors are blocked). A blind
        // beeline would tie dx=dy=1 → X → [12,7].
        AdvanceTicks(sim, 30); // tick 270
        Assert.Equal(new Vec2i(11, 8), sim.State.Enemies[0].Tile);

        // Gradient to the Heartwood [12,8] (distance 0) → leak at tick 300
        // (Sap Level 100 − burrower leak 4).
        AdvanceTicks(sim, 30);
        Assert.Equal(300, sim.Tick);
        Assert.Empty(sim.State.Enemies);
        Assert.Equal(96, sim.State.SapLevel);
    }

    [Fact]
    public void Burrower_NoOrganism_KeepsTunnelingUntilLeak()
    {
        // Second pin (impl-plan Cycle 4): a burrower that never touches an
        // organism tile keeps tunneling (beelines) until it leaks — the latch
        // never fires and `PassedFirstLine` stays false.
        MapGrid grid = SealedGoldenGrid();
        SimType sim = new(seed: 7, grid);
        sim.BeginWave();
        sim.Field.Recompute();
        sim.State.Wave = 1;
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(12, 0), new[] { new SpawnEntry("burrower", 0) }),
            }),
        });
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["burrower"] = new EnemyStats(Hp: 40, LeakDamage: 4, SpeedTilesPerSec: 2.0f, Movement: "burrower"),
        };

        // dx = 0 from vent_north [12,0] → straight Y steps through the sealed
        // wall: [12,1] … [12,7] at tick 210 (never latched), Heartwood [12,8]
        // at tick 240 → leak (Sap Level 100 − 4).
        AdvanceTicks(sim, 210);
        Assert.Equal(new Vec2i(12, 7), sim.State.Enemies[0].Tile);
        Assert.False(sim.State.Enemies[0].PassedFirstLine);

        AdvanceTicks(sim, 30);
        Assert.Equal(240, sim.Tick);
        Assert.Empty(sim.State.Enemies);
        Assert.Equal(96, sim.State.SapLevel);
    }

    // ------------------------------------------------------------- Cycle 5: spore thief

    /// <summary>Plant a Bulb on a Root Node and pin its GrowthStage directly
    /// (Sprout 0 / Juvenile 1 / Mature 2).</summary>
    private static void PlantBulb(SimType sim, Vec2i node, string[] organs, int growthStage)
    {
        PlantOutcome outcome = sim.PlantOrganism(new GameCommandPlantOrganism(node, "bulb", organs));
        Assert.True(outcome.Ok, outcome.Detail);
        sim.State.Organisms[^1].GrowthStage = growthStage;
    }

    private static Organism OrganismAt(SimType sim, Vec2i tile) =>
        sim.State.Organisms.First(o => o.Tile == tile);

    /// <summary>Run fixture in Combat on the golden map: wave armed, field
    /// recomputed, trickle off (wallet isolation), script replaced by the
    /// caller. Starting sap 120 pays for at most 3 Bulbs (40 each).</summary>
    private static SimType MakeThiefRun(int seed)
    {
        var run = new Bloomfall.Sim.Run(seed: seed, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.BeginWave();
        sim.Field.Recompute();
        sim.SapTricklePerSecond = 0;
        return sim;
    }

    [Fact]
    public void Thief_StealsFirstSlottedOrganFromMatureOnly()
    {
        // M3-004 Cycle 5 (AC 5): a thief entering a tile with a Mature
        // (GrowthStage >= 2) organism that carries slotted organs takes the
        // FIRST slot-order organ and flees; Juvenile and empty-slot organisms
        // are untouched.
        SimType sim = MakeThiefRun(seed: 7);

        // Three thieves, all 4.0 t/s (crossings every 15 ticks). The open-map
        // gradient funnels the column-12 thieves onto [12,0] → column 12 down:
        // A from [11,0] and B from [13,0] walk column 12 in lockstep;
        // C from vent_east [23,8] marches row 8 west.
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(11, 0), new[] { new SpawnEntry("spore_thief", 0) }),
                new SpawnQueue(new Vec2i(13, 0), new[] { new SpawnEntry("spore_thief", 0) }),
                new SpawnQueue(new Vec2i(23, 8), new[] { new SpawnEntry("spore_thief", 0) }),
            }),
        });

        // Organisms (2 × Bulb 40 = 80 of the 120 starting sap):
        // [12,7] Mature + ["lure"] → A's steal target (B finds it empty);
        // [13,8] Juvenile + ["lure"] → C passes through untouched.
        PlantBulb(sim, new Vec2i(12, 7), new[] { "lure" }, growthStage: 2);
        PlantBulb(sim, new Vec2i(13, 8), new[] { "lure" }, growthStage: 1);

        // t120 (8th crossing): A and B enter [12,7] together. A (id order
        // first) steals slot 0 ("lure") and flees; B sees the now-EMPTY slots
        // (Mature) → no steal. C is at [15,8] on row 8.
        AdvanceTicks(sim, 120);
        Enemy thiefA = sim.State.Enemies[0];
        Enemy thiefB = sim.State.Enemies[1];
        Enemy thiefC = sim.State.Enemies[2];
        Assert.Equal(new Vec2i(12, 7), thiefA.Tile);
        Assert.Equal("lure", thiefA.CarriedSample);
        Assert.True(thiefA.Fleeing);
        Assert.Equal(new Vec2i(12, 7), thiefA.FleeFromTile);
        Assert.Empty(OrganismAt(sim, new Vec2i(12, 7)).OrganSlots); // slot 0 taken

        Assert.Equal(new Vec2i(12, 7), thiefB.Tile);
        Assert.Null(thiefB.CarriedSample); // Mature + EMPTY slots → no steal
        Assert.False(thiefB.Fleeing);
        Assert.Equal(new Vec2i(15, 8), thiefC.Tile);

        // t135: B marches [12,7] → [12,8] → leaks (Sap Level 100 − 2 = 98).
        // A flees to [13,7] (reverse flow-field; see the flee test).
        AdvanceTicks(sim, 15);
        Assert.Equal(2, sim.State.Enemies.Count); // B leaked
        Assert.Equal(98, sim.State.SapLevel);
        Assert.Equal(new Vec2i(13, 7), thiefA.Tile);

        // t150: C enters [13,8] (Juvenile + ["lure"]) → no steal; A marches
        // back to [12,7].
        AdvanceTicks(sim, 15);
        Assert.Equal(new Vec2i(13, 8), thiefC.Tile);
        Assert.Null(thiefC.CarriedSample);
        Assert.False(thiefC.Fleeing);
        Assert.Equal(new[] { "lure" }, OrganismAt(sim, new Vec2i(13, 8)).OrganSlots); // Juvenile untouched
        Assert.Equal(new Vec2i(12, 7), thiefA.Tile);
        Assert.Equal("lure", thiefA.CarriedSample); // carry persists

        // t165: A and C both reach [12,8] → leak (Sap Level 98 − 2 − 2 = 94).
        AdvanceTicks(sim, 15);
        Assert.Equal(165, sim.Tick);
        Assert.Empty(sim.State.Enemies);
        Assert.Equal(94, sim.State.SapLevel);
    }

    [Fact]
    public void Thief_FleesAwayFromHeartwood()
    {
        // M3-004 Cycle 5 (AC 5, impl-plan pinned decision 7): the flee step is
        // a reverse flow field — highest finite-distance neighbor (ties →
        // Vec2i.Orthogonals order); no finite neighbor → beeline away (axis
        // rule, sign flipped). Fleeing clears once the distance strictly
        // exceeds the steal tile's distance; the normal march resumes.
        SimType sim = MakeThiefRun(seed: 7);
        sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(11, 0), new[] { new SpawnEntry("spore_thief", 0) }),
            }),
        });
        PlantBulb(sim, new Vec2i(12, 7), new[] { "lure" }, growthStage: 2);

        // The column-11 spawn funnels onto [12,0] at t15 (d8 tie: +X beats
        // +Y in NextStep order), then straight down column 12: crossings
        // t15…t120 → the thief enters [12,7] (flow-field distance 1) on the
        // 8th crossing and steals slot 0, then flees.
        AdvanceTicks(sim, 120);
        Enemy thief = sim.State.Enemies[0];
        Assert.Equal(new Vec2i(12, 7), thief.Tile);
        Assert.Equal("lure", thief.CarriedSample);
        Assert.True(thief.Fleeing);
        int stealDistance = sim.Field.Distance(new Vec2i(12, 7)); // 1

        // t135: first flee step from [12,7] — neighbors [13,7] d2, [11,7] d2,
        // [12,8] d0, [12,6] d2. Highest is 2; the three-way tie breaks to
        // Vec2i.Orthogonals order (+X first) → [13,7]. Distance strictly
        // increases (2 > 1) → Fleeing clears.
        AdvanceTicks(sim, 15);
        Assert.Equal(new Vec2i(13, 7), thief.Tile);
        Assert.Equal(2, sim.Field.Distance(thief.Tile));
        Assert.True(sim.Field.Distance(thief.Tile) > stealDistance);
        Assert.False(thief.Fleeing); // cleared — normal march resumes

        // t150: normal march resumes from [13,7] — NextStep picks [12,7]
        // (d1; the [12,7]/[13,8] d1 tie breaks to −X, scanned before +Y).
        AdvanceTicks(sim, 15);
        Assert.Equal(new Vec2i(12, 7), thief.Tile);

        // No-finite-neighbor pin: sealed lane (cols 11–13, rows 0–7) — a thief
        // at vent [12,0] has no finite neighbor ([11,0]/[13,0]/[12,1] sealed,
        // [12,−1] out of grid) → beeline away, sign flipped: delta
        // [12,0]−[12,8] = (0,−8) → Y step → [12,−1] at the first crossing.
        SimType sealedSim = new(seed: 7, SealedGoldenGrid());
        sealedSim.BeginWave();
        sealedSim.Field.Recompute();
        sealedSim.State.Wave = 1;
        sealedSim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, pressure: false, sapReward: 0, queues: new[]
            {
                new SpawnQueue(new Vec2i(12, 0), new[] { new SpawnEntry("spore_thief", 0) }),
            }),
        });
        sealedSim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["spore_thief"] = new EnemyStats(30, 2, 4.0f, "ground", false, 0, true, "lure", "beacon"),
        };
        AdvanceTicks(sealedSim, 1); // spawn at [12,0]
        Enemy cornered = sealedSim.State.Enemies[0];
        cornered.Fleeing = true;
        cornered.FleeFromTile = new Vec2i(12, 0);
        AdvanceTicks(sealedSim, 14); // t15: first crossing → beeline away
        Assert.Equal(new Vec2i(12, -1), cornered.Tile);
        AdvanceTicks(sealedSim, 15); // t30: still fleeing → [12,−2]
        Assert.Equal(new Vec2i(12, -2), cornered.Tile);
    }

    [Fact]
    public void Thief_CarryState_Serializes()
    {
        // M3-004 Cycle 5 (AC 5): the carry state rides RunState through a
        // JsonSerializer round-trip (mercy checkpoint / replay dependency).
        RunState state = new();
        state.Enemies.Add(new Enemy
        {
            Id = 1,
            TypeId = "spore_thief",
            Tile = new Vec2i(10, 7),
            CarriedSample = "lure",
            Fleeing = true,
            FleeFromTile = new Vec2i(11, 7),
        });

        string json = JsonSerializer.Serialize(state);
        RunState restored = JsonSerializer.Deserialize<RunState>(json)!;

        Assert.Single(restored.Enemies);
        Assert.Equal("lure", restored.Enemies[0].CarriedSample);
        Assert.True(restored.Enemies[0].Fleeing);
        Assert.Equal(new Vec2i(11, 7), restored.Enemies[0].FleeFromTile);
    }
}