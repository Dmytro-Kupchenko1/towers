using System.Linq;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-004 Cycle 6 (AC 6, GDD §6.1): sample drop resolution — first kill of a
/// type guarantees the primary sample (no draw), repeat kills draw the `drops`
/// stream exactly once at the `sample_drops` chance for the secondary, the
/// rack caps at 6 with overflow converting to Compost, thief carry lands on
/// kill (guaranteed, in addition to the type rules) and is lost on leak.
/// Draw discipline pin: only the `drops` stream ever advances.
/// </summary>
public class DropTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    private static MapGrid GoldenGrid() =>
        MapGridLoader.Load(Path.Combine(GoldenDataDir, "maps", "heartwood.json"));

    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Direct Sim fixture: golden grid, one known enemy type
    /// (cinderling — §6.1 pair thorn/lash) and the golden sample_drops rules
    /// (0.25 chance / cap 6 / overflow 5 Compost).</summary>
    private static SimType MakeDropSim(int seed)
    {
        SimType sim = new(seed: seed, GoldenGrid());
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["cinderling"] = new EnemyStats(
                Hp: 20, LeakDamage: 2, SpeedTilesPerSec: 3.0f, Movement: "ground",
                PrimarySample: "thorn", SecondarySample: "lash"),
        };
        sim.SampleDropRules = new SampleDropRules(0.25, 6, 5);
        return sim;
    }

    private static Enemy DeadCinderling(int id) => new()
    {
        Id = id,
        TypeId = "cinderling",
        Hp = 0,
        Tile = new Vec2i(12, 4),
    };

    [Fact]
    public void FirstKill_GuaranteesPrimary_NoDraw()
    {
        // M3-004 Cycle 6 (AC 6, GDD §6.1): the first kill of a type guarantees
        // its primary sample and records the type — zero RNG draws.
        SimType sim = MakeDropSim(seed: 5);
        var dropsBefore = sim.Streams.Get("drops").GetState();

        sim.ResolveDrops(DeadCinderling(id: 1));

        Assert.Equal(new[] { "thorn" }, sim.State.Samples.Items);
        Assert.Equal(new[] { "cinderling" }, sim.State.FirstKilledTypes);
        Assert.Equal(dropsBefore, sim.Streams.Get("drops").GetState()); // zero draws
    }

    [Fact]
    public void RepeatKill_DrawsFromDropsStream_ExactDrawCount()
    {
        // M3-004 Cycle 6 (AC 6): N repeat kills of a known type → exactly N
        // draws from the `drops` stream (pinned via GetState against a
        // reference Rng advanced N times); rack outcomes match the
        // seed-computed expectation (one Chance(0.25) per repeat kill).
        SimType sim = MakeDropSim(seed: 11);
        sim.State.FirstKilledTypes.Add("cinderling"); // every kill below is a repeat kill
        var dropsBefore = sim.Streams.Get("drops").GetState();

        // Reference stream: same xoshiro state, advanced exactly N draws'
        // worth — the hit sequence the sim must reproduce.
        const int n = 4;
        var reference = new Rng(0);
        reference.SetState(dropsBefore.S0, dropsBefore.S1, dropsBefore.S2, dropsBefore.S3);
        int expectedSecondaries = 0;
        for (int i = 0; i < n; i++)
            if (reference.NextDouble01() < 0.25)
                expectedSecondaries++;

        for (int i = 0; i < n; i++)
            sim.ResolveDrops(DeadCinderling(id: i + 1));

        // Exactly N draws: the stream state equals the reference after N draws.
        Assert.Equal(reference.GetState(), sim.Streams.Get("drops").GetState());
        Assert.Equal(expectedSecondaries, sim.State.Samples.Items.Count);
        Assert.All(sim.State.Samples.Items, item => Assert.Equal("lash", item));
    }

    [Fact]
    public void RackCap_Six_OverflowToFiveCompost()
    {
        // M3-004 Cycle 6 (AC 6, data/enemies.json sample_drops): the rack caps
        // at 6 samples; the 7th converts to 5 Compost instead.
        SimType sim = MakeDropSim(seed: 3);
        sim.SampleDropRules = new SampleDropRules(1.0, 6, 5); // every repeat kill drops
        sim.State.FirstKilledTypes.Add("cinderling");

        for (int i = 0; i < 7; i++)
            sim.ResolveDrops(DeadCinderling(id: i + 1));

        Assert.Equal(6, sim.State.Samples.Items.Count);
        Assert.All(sim.State.Samples.Items, item => Assert.Equal("lash", item));
        Assert.Equal(5, sim.State.Compost.Amount); // overflow sample → 5 Compost
    }

    [Fact]
    public void ThiefCarry_KillDropsSample_Guaranteed()
    {
        // M3-004 Cycle 6 (AC 5/6, pinned decision C9 + §6.1): a carried thief
        // sample lands on the rack on kill — guaranteed, in ADDITION to the
        // type rules (carried first, then the first-kill primary).
        SimType sim = MakeDropSim(seed: 9);
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["spore_thief"] = new EnemyStats(
                Hp: 30, LeakDamage: 2, SpeedTilesPerSec: 4.0f, Movement: "ground",
                SoilPoison: false, Armor: 0, StealsSlottedOrgan: true,
                PrimarySample: "lure", SecondarySample: "beacon"),
        };

        sim.ResolveDrops(new Enemy
        {
            Id = 1,
            TypeId = "spore_thief",
            Hp = 0,
            Tile = new Vec2i(12, 4),
            CarriedSample = "beacon",
        });

        Assert.Equal(new[] { "beacon", "lure" }, sim.State.Samples.Items);
        Assert.Equal(new[] { "spore_thief" }, sim.State.FirstKilledTypes);
    }

    [Fact]
    public void ThiefLeak_LosesSample()
    {
        // M3-004 Cycle 6 (AC 5): the leak path (enemy consumed at the
        // Heartwood) never delivers the carried sample to the rack.
        SimType sim = MakeDropSim(seed: 13);
        sim.State.Phase = RunPhase.Combat;
        sim.EnemyStats = new Dictionary<string, EnemyStats>
        {
            ["spore_thief"] = new EnemyStats(
                Hp: 30, LeakDamage: 2, SpeedTilesPerSec: 4.0f, Movement: "ground",
                SoilPoison: false, Armor: 0, StealsSlottedOrgan: true,
                PrimarySample: "lure", SecondarySample: "beacon"),
        };

        sim.State.Enemies.Add(new Enemy
        {
            Id = 1,
            TypeId = "spore_thief",
            Hp = 30,
            LeakDamage = 2,
            SpeedTilesPerSec = 0f, // stationary on the Heartwood tile
            Movement = "ground",
            Tile = new Vec2i(12, 8),
            CarriedSample = "beacon",
        });

        AdvanceTicks(sim, 1); // leak step consumes the thief (Sap Level 100 − 2)

        Assert.Empty(sim.State.Enemies);
        Assert.Equal(98, sim.State.SapLevel);
        Assert.Empty(sim.State.Samples.Items); // carry lost — never reaches the rack
    }

    [Fact]
    public void DropsStream_Only_Draws()
    {
        // M3-004 Cycle 6 (AC 6, ARCHITECTURE §3.14): across a multi-kill
        // sequence the main Rng and the other four streams stay untouched;
        // only `drops` advances — and by exactly one draw's worth (first kill
        // draws nothing, the repeat kill draws once).
        SimType sim = MakeDropSim(seed: 17);
        var mainBefore = sim.Rng.GetState();
        var dropsBefore = sim.Streams.Get("drops").GetState();
        var othersBefore = RngStreams.StreamNames
            .Where(name => name != "drops")
            .ToDictionary(name => name, name => sim.Streams.Get(name).GetState());

        sim.ResolveDrops(DeadCinderling(id: 1)); // first kill — no draw
        sim.ResolveDrops(DeadCinderling(id: 2)); // repeat kill — exactly one draw

        Assert.Equal(mainBefore, sim.Rng.GetState());
        foreach ((string name, var before) in othersBefore)
            Assert.Equal(before, sim.Streams.Get(name).GetState());

        // Exactly one draw's worth: the reference advanced once matches.
        var reference = new Rng(0);
        reference.SetState(dropsBefore.S0, dropsBefore.S1, dropsBefore.S2, dropsBefore.S3);
        reference.NextUInt64();
        Assert.Equal(reference.GetState(), sim.Streams.Get("drops").GetState());
    }

    [Fact]
    public void ThornKill_ResolvesDrops_ThroughIdOrderDeathSweep()
    {
        // M3-004 Cycle 6 (AC 6) integration: a real Thorn kill through the
        // Id-order death sweep (slot (d), right after RecordCorpseDeath)
        // resolves drops — first cinderling kill guarantees the primary
        // sample onto the run-start rack, zero draws.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.State.Phase = RunPhase.Combat;
        sim.Script = null; // no wave spawns — hand-placed enemy only
        sim.SapTricklePerSecond = 0;

        // Bulb + Thorn on Root Node [12,7]; stationary cinderling (20 HP) at
        // [12,3] (Chebyshev 4 = thorn rng). Thorn 12 DMG → two hits kill.
        PlantOutcome outcome = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok, outcome.Detail);

        sim.State.Enemies.Add(new Enemy
        {
            Id = 1,
            TypeId = "cinderling",
            Hp = 20,
            LeakDamage = 2,
            SpeedTilesPerSec = 0f,
            Movement = "ground",
            Tile = new Vec2i(12, 3),
        });

        var dropsBefore = sim.Streams.Get("drops").GetState();
        AdvanceTicks(sim, 200); // charged fire at t1, flight ~24 ticks, second hit ~t86

        Assert.Empty(sim.State.Enemies);
        Assert.NotEmpty(sim.State.CorpsePiles); // death sweep recorded the corpse
        Assert.Equal(new[] { "cinderling" }, sim.State.FirstKilledTypes);
        // run_start_rack seeds ["thorn", "lure"]; the first cinderling kill
        // guarantees the primary thorn onto the rack.
        Assert.Equal(new[] { "thorn", "lure", "thorn" }, sim.State.Samples.Items);
        Assert.Equal(dropsBefore, sim.Streams.Get("drops").GetState()); // first kill = zero draws
    }
}