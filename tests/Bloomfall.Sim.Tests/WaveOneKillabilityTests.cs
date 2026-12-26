using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M1-005-wave-one-killable-tuning: wave 1 must be KILLABLE and FEEL like a
/// wave. Locked lever set (impl-plan, probe-verified seed 1234): cinderling
/// speed 3.0 → 5.0 t/s (data/enemies.json), wave-1 spawn_interval_ticks
/// 30 → 240 + wave-2 vent_north group 30 → 60 (data/waves/heartwood.json).
///
/// Bot configuration (impl-plan pinned bots, evaluator note 5):
/// - competent bot (AC 1/6): 3 Bulbs+Thorn on the front-row root nodes
///   (11,7) / (12,7) / (13,7) — 120 Sap = exactly the starting wallet.
/// - naive bot (AC 2): single Bulb+Thorn on (12,7).
///
/// Harness: Run(seed 1234, golden data) + BeginWave + plant commands + a
/// tick loop with the WaveOneLoopTests gone accounting
/// (pileDelta + sapDelta/2 == gone per tick). No auto-Ready here: wave-1
/// completion PARKS Tending and the park tick is the completion pin.
///
/// March math at 5.0 t/s (12 ticks/tile, float-exact): north vent [12,0] →
/// Heartwood [12,8] = 8 tiles = 96 ticks → leak at spawn+95; the ×1.25
/// fertility band gives thorn 15 DMG / 48-tick period / 2-hit kill vs the
/// 20 HP cinderling.
/// </summary>
public class WaveOneKillabilityTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Wave-1 playthrough run: golden map, Combat phase (BeginWave —
    /// wave 1 is pre-armed by the Run ctor), Bulb+Thorn planted on the given
    /// root nodes at tick 0 (before any tick). Wave 1 activates at tick 0.</summary>
    private static Bloomfall.Sim.Run MakeRun(params Vec2i[] rootNodes)
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave();
        foreach (Vec2i node in rootNodes)
        {
            PlantOutcome outcome = run.Sim.PlantOrganism(
                new GameCommandPlantOrganism(node, "bulb", new[] { "thorn" }));
            Assert.True(outcome.Ok, outcome.Detail);
        }
        return run;
    }

    /// <summary>One observed kill: the tick it resolved and the tile of the
    /// age-0 corpse-pile formation (merge joins keep the formation clock and
    /// are counted via TotalDeaths, WaveOneLoopTests convention).</summary>
    private readonly record struct Kill(long Tick, Vec2i Tile);

    /// <summary>Per-tick trace of one driven wave.</summary>
    private sealed class Trace
    {
        public readonly List<long> Spawns = new();
        public readonly List<Kill> Kills = new();
        public readonly List<(long Tick, int SapDamage)> Leaks = new();
        public int TotalDeaths;
        public long ParkTick;
    }

    /// <summary>Drive tick-by-tick until the wave parks Tending (or a terminal
    /// phase lands); no auto-Ready — the park tick IS the wave completion.
    /// Gone accounting per tick: every removal is a death (+1 pile member) or
    /// a leak (−2 SapLevel per cinderling, data/enemies.json).</summary>
    private static Trace DriveUntilPark(SimType sim, int maxTicks)
    {
        var trace = new Trace();
        var seenIds = new HashSet<int>();
        int prevPileMembers = sim.State.CorpsePiles.Sum(p => p.Members);
        int prevSapLevel = sim.State.SapLevel;
        int guard = 0;
        while (sim.State.Phase == RunPhase.Combat && guard < maxTicks)
        {
            var beforeIds = new HashSet<int>(sim.State.Enemies.Select(e => e.Id));
            sim.Advance(TickClock.Dt);
            guard++;
            long tick = sim.Tick;

            foreach (Enemy e in sim.State.Enemies)
                if (seenIds.Add(e.Id))
                    trace.Spawns.Add(tick);

            int pileDelta = sim.State.CorpsePiles.Sum(p => p.Members) - prevPileMembers;
            int sapDelta = prevSapLevel - sim.State.SapLevel;
            int gone = beforeIds.Count - sim.State.Enemies.Count(e => beforeIds.Contains(e.Id));
            Assert.Equal(pileDelta + sapDelta / 2, gone);

            if (pileDelta > 0)
            {
                trace.TotalDeaths += pileDelta;
                foreach (CorpsePile formed in sim.State.CorpsePiles.Where(p => p.AgeSeconds == 0))
                    trace.Kills.Add(new Kill(tick, formed.Tile));
            }
            if (sapDelta > 0)
                trace.Leaks.Add((tick, sapDelta));

            prevPileMembers = sim.State.CorpsePiles.Sum(p => p.Members);
            prevSapLevel = sim.State.SapLevel;
        }
        Assert.True(guard < maxTicks, "wave never completed (no park/terminal transition)");
        trace.ParkTick = sim.Tick;
        return trace;
    }

    // ---------- AC 1 + AC 6: the 3-bulb clean clear ----------

    [Fact]
    public void WaveOne_ThreeBulb_FrontRow_CleanClear_Pinned()
    {
        // AC 1: 3 Bulbs+Thorn on the front row (11,7)/(12,7)/(13,7) = exactly
        // the 120 starting Sap → wave 1 clears with ZERO leaks at SapLevel 100.
        var run = MakeRun(new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7));
        SimType sim = run.Sim;
        Assert.Equal(0, sim.State.Sap.Amount); // 120 − 3 × 40 Bulb frames

        Trace trace = DriveUntilPark(sim, maxTicks: 1700);

        // Spawn pins: 6 × cinderling, dues i×240 (M1-005 wave-1 pacing),
        // due 0 releases at tick 1 (the anchor off-by-one convention).
        Assert.Equal(new long[] { 1, 240, 480, 720, 960, 1200 }, trace.Spawns);

        // 6 kills / 0 leaks: the 240-tick spacing ≥ the volley cadence lets
        // every cinderling die to one volley before its 96-tick march leaks.
        Assert.Equal(6, trace.TotalDeaths);
        Assert.Empty(trace.Leaks);
        Assert.Equal(100, sim.State.SapLevel);

        // Age-0 formations (probe-pinned, seed 1234): spawns 1/240/480/720 die
        // solo at (12,4)/(12,6)/(12,7)/(12,7); spawns 960/1200 join the formed
        // (12,7) pile (merge joins keep the formation clock — counted in
        // TotalDeaths, not as fresh age-0 kills).
        Assert.Equal(
            new[]
            {
                new Kill(54, new Vec2i(12, 4)),
                new Kill(312, new Vec2i(12, 6)),
                new Kill(564, new Vec2i(12, 7)),
                new Kill(804, new Vec2i(12, 7)),
            },
            trace.Kills);

        // Completion: last spawn (1200) dies at 1284 → queues exhausted +
        // field empty → wave 1 parks Tending, +30 Sap reward granted once.
        Assert.Equal(1284L, trace.ParkTick);
        Assert.Equal(1, sim.State.LastRewardedWave);

        // Economy: 0 − 0 + 30 reward + 2 trickle (1284 ticks × 0.125/s ≈ 2.68,
        // integer Sap only crosses whole units) = 32.
        Assert.Equal(32, sim.State.Sap.Amount);
    }

    // ---------- AC 2: the naive 1-bulb leak floor ----------

    [Fact]
    public void WaveOne_OneBulb_FrontRow_LeakFloor_Pinned()
    {
        // AC 2: a single Bulb+Thorn on (12,7) cannot cover the lane cadence at
        // 5.0 t/s — the naive bot leaks. Floor: ≥ 3 leaks, SapLevel ≤ 94.
        // Today (pre-retune: 5 leaks / SapLevel 90) AND after (4 leaks at
        // {336, 576, 816, 1056} / SapLevel 92) this test is green — it is the
        // regression floor that must survive the retune, so it pins the AC
        // bounds, not the exact post-retune schedule.
        var run = MakeRun(new Vec2i(12, 7));
        SimType sim = run.Sim;

        Trace trace = DriveUntilPark(sim, maxTicks: 1700);

        Assert.True(trace.Leaks.Count >= 3,
            $"naive 1-bulb play must leak ≥ 3 (got {trace.Leaks.Count})");
        Assert.True(sim.State.SapLevel <= 94,
            $"naive 1-bulb play must not exceed the 94 SapLevel ceiling (got {sim.State.SapLevel})");
        Assert.True(sim.State.SapLevel > 0, "no defeat");

        // Post-retune empirical schedule (seed 1234): spawns {1, 240, …, 1200};
        // the first (t86) and last (t1285) cinderlings die to the solo thorn,
        // the four middle ones march past (leak at spawn+96).
        Assert.Equal(new long[] { 1, 240, 480, 720, 960, 1200 }, trace.Spawns);
        Assert.Equal(2, trace.TotalDeaths);
        Assert.Equal(new long[] { 336, 576, 816, 1056 }, trace.Leaks.Select(l => l.Tick).ToArray());
        Assert.Equal(92, sim.State.SapLevel);
    }

    // ---------- AC 6: the 20–40 s feel band ----------

    [Fact]
    public void WaveOne_ClearDuration_FeelBand()
    {
        // AC 6: wave 1 clears in 1200–2400 ticks (20–40 s at 60 Hz). Measured
        // (seed 1234, 3-bulb competent bot): 1284 ticks = 21.4 s.
        var run = MakeRun(new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7));
        Trace trace = DriveUntilPark(run.Sim, maxTicks: 2400);

        Assert.InRange(trace.ParkTick, 1200L, 2400L);
        Assert.Equal(1284L, trace.ParkTick); // exact pin (21.4 s)
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
    }

    // ---------- AC 4: lane coverage / engagement position ----------

    [Fact]
    public void FirstEngagement_AtLeast3TilesBeforeHeartwood_Pinned()
    {
        // AC 4 (regression pin, evaluator note 1): the first thorn engagement
        // lands on lane_north well before the Heartwood — geometry unchanged
        // by the retune, so this bites only if rng/root nodes move. The 3-bulb
        // front row kills the first cinderling (spawn 1) at (12,4) on tick 54
        // (latency spawn+53): Chebyshev distance to Heartwood (12,8) = 4 ≥ 3.
        var run = MakeRun(new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7));
        SimType sim = run.Sim;

        Trace trace = DriveUntilPark(sim, maxTicks: 1700);

        Assert.NotEmpty(trace.Kills);
        Kill first = trace.Kills[0];
        Assert.Equal(54L, first.Tick);                      // empirical (cycle-1 pin)
        Assert.Equal(new Vec2i(12, 4), first.Tile);         // lane_north, row 4
        Assert.Equal(12, first.Tile.X);                     // on the north lane column
        Assert.True(first.Tile.Y <= 5, "first engagement must be on lane_north (rows 1–6)");

        Vec2i heartwood = new(12, 8);
        Assert.True(Vec2i.ChebyshevDistance(first.Tile, heartwood) >= 3,
            $"first engagement must land ≥ 3 tiles before the Heartwood (got {Vec2i.ChebyshevDistance(first.Tile, heartwood)})");
    }

    // ---------- AC 5: wave-2 3-leak budget ----------

    [Fact]
    public void Wave2_ThreeBulb_AtMostThreeLeaks_Pinned()
    {
        // AC 5: chain wave 1 → wave 2 (3-bulb front row, auto-Ready at the
        // wave-1 park). Wave 2 arms at anchor 1284: vent_north group (due 0,
        // interval 60 M1-005) releases cinderlings at dues 0–420 → ticks
        // 1285/1344/1404/1464/1524/1584/1644/1704 (due 0 releases at
        // anchor+1, due d >= 30 at anchor+d — spawn-block convention);
        // vent_east group (start_due 180, interval 30 unchanged) releases 2
        // at 1464/1494. The 3 thorns
        // hold the N squad down to ONE leak (the 5th, due 240) and the E pair
        // marches past both thorn covers → exactly 3 leaks ≤ the budget,
        // SapLevel 100 − 6 = 94 > 0 (no defeat).
        var run = MakeRun(new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7));
        SimType sim = run.Sim;

        Trace wave1 = DriveUntilPark(sim, maxTicks: 1700);
        Assert.Equal(1284L, wave1.ParkTick);

        sim.Ready(); // wave 2 arms at anchor 1284
        Assert.Equal(2, sim.State.Wave);
        Assert.Equal(1284L, sim.State.WaveActiveSinceTick);

        Trace wave2 = DriveUntilPark(sim, maxTicks: 2600);

        // Spawn pins: 8 N (dues 0–420 @ 60) + 2 E (dues 180/210 @ 30),
        // due 0 releases at anchor+1, due d ≥ 30 at anchor+d (spawn-block
        // convention; the two 1464 entries are the E due-180 and N due-180
        // releases on the same tick).
        Assert.Equal(
            new long[] { 1285, 1344, 1404, 1464, 1464, 1494, 1524, 1584, 1644, 1704 },
            wave2.Spawns);

        // Exactly 3 leaks: the 5th N cinderling (spawn 1524, leak spawn+96 =
        // 1620) + both E escorts (spawns 1464/1494, leaks spawn+132 =
        // 1596/1626). 7 of the 8 N cinderlings die to the volley.
        Assert.True(wave2.Leaks.Count <= 3,
            $"wave-2 leak budget is 3 (got {wave2.Leaks.Count})");
        Assert.Equal(new long[] { 1596, 1620, 1626 }, wave2.Leaks.Select(l => l.Tick).ToArray());
        Assert.Equal(94, sim.State.SapLevel); // 100 − 3 × 2 cinderling leaks
        Assert.True(sim.State.SapLevel > 0, "no defeat");

        // Wave-2 completion: the last N cinderling (spawn 1704) dies at 1788
        // (kill latency spawn+84, pile-merge join) before its 1800 leak →
        // queues exhausted + field empty.
        Assert.Equal(1788L, wave2.ParkTick);
        Assert.Equal(RunPhase.Tending, sim.State.Phase);
    }

    [Fact]
    public void Wave2_FourthBulb_Unaffordable_Pinned()
    {
        // AC 5 economics (evaluator note 4): wave 2 must be carried by the
        // SAME 3 bulbs — a 4th Bulb+Thorn (40 Sap) is unaffordable at the
        // wave-2 arm and through wave 2. Wallet at the wave-1 park: 0 (3 × 40
        // spent) + 30 wave-1 reward + 2 trickle = 32 < 40; wave 2 accrues +1
        // trickle (480 Combat ticks) → 33 < 40 at completion.
        var run = MakeRun(new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7));
        SimType sim = run.Sim;

        Trace wave1 = DriveUntilPark(sim, maxTicks: 1700);
        Assert.Equal(1284L, wave1.ParkTick);
        Assert.Equal(32, sim.State.Sap.Amount); // cycle-1 pin: 0 + 30 + 2

        sim.Ready(); // wave 2 arms at anchor 1284
        Assert.Equal(32, sim.State.Sap.Amount); // still < 40 at the wave-2 arm

        // The 4th bulb on the free root node (11,8): validation order is
        // phase → frame → organs → root node → occupancy → sockets → sap,
        // so the sap cost is the first (and only) failure.
        PlantOutcome fourth = sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(11, 8), "bulb", new[] { "thorn" }));
        Assert.False(fourth.Ok);
        Assert.Equal(PlantRejection.InsufficientSap, fourth.Rejected);
        Assert.Equal(32, sim.State.Sap.Amount); // wallet untouched by the rejection

        // Drive wave 2 to completion with a raw loop: the wallet stays < 40
        // through EVERY wave-2 Combat tick (32 + the carried trickle
        // accumulator emits +1 at tick 1429 → 33), so wave 2 is provably
        // carried by the same 3 bulbs. Completion grants the +35 wave-2 reward.
        int guard = 0;
        while (sim.State.Phase == RunPhase.Combat && guard < 2600)
        {
            sim.Advance(TickClock.Dt);
            guard++;
            if (sim.State.Phase == RunPhase.Combat)
                Assert.True(sim.State.Sap.Amount < 40,
                    $"4th bulb must stay unaffordable through wave 2 (got {sim.State.Sap.Amount})");
        }
        Assert.True(guard < 2600, "wave 2 never completed");
        // 32 + 1 trickle (accumulator carried from wave 1: 335/480 + 504 wave-2
        // Combat ticks crosses 480 at tick 1429) + 35 wave-2 reward = 68.
        Assert.Equal(68, sim.State.Sap.Amount);
    }

    // ---------- AC 5: wave-4 pressure smoke ----------

    [Fact]
    public void Wave4_Pressure_Smoke_NoCrash_NoSoftlock()
    {
        // AC 5: chain waves 1 → 2 → 3 → 4 with the 3-bulb front row (auto-
        // Ready at each park). Wave 4 (all vent_east: 8 cinderlings dues
        // 0–210 @ 30 + 3 corruptors dues 240–300 @ 30) arms and spawns all
        // 11 enemies at [23,8]; the sim keeps ticking to wave-4 completion —
        // no crash, no soft-lock, SapLevel > 0 (cumulative leaks stay far
        // below the 100-HP defeat budget).
        var run = MakeRun(new Vec2i(11, 7), new Vec2i(12, 7), new Vec2i(13, 7));
        SimType sim = run.Sim;

        // Wave 1: DriveUntilPark is exact (all-cinderling wave → the gone
        // accounting holds). Parks at 1284.
        Trace wave1 = DriveUntilPark(sim, maxTicks: 1700);
        Assert.Equal(1284L, wave1.ParkTick);

        // Waves 2–4: raw loop with auto-Ready at each park (waves 3/4 carry
        // husks (leak 6) and corruptors (leak 3) whose damage breaks the
        // cinderling-only gone accounting in DriveUntilPark).
        var seenIds = new HashSet<int>();
        var wave4Spawns = new List<(long Tick, string TypeId, Vec2i Tile)>();
        long wave4Anchor = -1;
        long wave4Park = -1;
        int guard = 0;
        while (guard < 12000 && wave4Park < 0)
        {
            sim.Advance(TickClock.Dt);
            guard++;

            if (sim.State.Phase == RunPhase.Tending)
            {
                if (sim.State.Wave == 4)
                {
                    wave4Park = sim.Tick; // wave-4 completion — stop here
                    break;
                }
                sim.Ready(); // waves 1–3: auto-Ready re-arms the next wave
                continue;
            }

            if (sim.State.Wave == 4)
            {
                if (wave4Anchor < 0)
                    wave4Anchor = sim.State.WaveActiveSinceTick; // Ready re-arms the same tick
                foreach (Enemy e in sim.State.Enemies)
                    if (seenIds.Add(e.Id))
                        wave4Spawns.Add((sim.Tick, e.TypeId, e.Tile));
            }
        }
        Assert.True(wave4Park > 0, "wave 4 never completed (soft-lock?)");

        // Wave-4 spawn pins: 8 cinderlings (dues 0–210 @ 30 → anchor+1,
        // anchor+30 … anchor+210) + 3 corruptors (dues 240–300 @ 30 →
        // anchor+240/270/300), all at vent_east [23,8].
        Assert.Equal(11, wave4Spawns.Count);
        Assert.All(wave4Spawns, s => Assert.Equal(new Vec2i(23, 8), s.Tile));
        Assert.Equal(8, wave4Spawns.Count(s => s.TypeId == "cinderling"));
        Assert.Equal(3, wave4Spawns.Count(s => s.TypeId == "corruptor"));
        for (int i = 0; i < 8; i++)
            Assert.Equal(wave4Anchor + (i == 0 ? 1 : i * 30), wave4Spawns[i].Tick);
        Assert.Equal(wave4Anchor + 240, wave4Spawns[8].Tick);  // first corruptor
        Assert.Equal(wave4Anchor + 270, wave4Spawns[9].Tick);
        Assert.Equal(wave4Anchor + 300, wave4Spawns[10].Tick); // last corruptor

        // No defeat, no soft-lock: wave 4 parks Tending with SapLevel strictly
        // positive (cumulative leaks across waves 1–4 stay far below 100).
        Assert.True(sim.State.SapLevel > 0,
            $"wave-4 pressure must not defeat the run (got {sim.State.SapLevel})");
        Assert.Equal(RunPhase.Tending, sim.State.Phase);
    }
}