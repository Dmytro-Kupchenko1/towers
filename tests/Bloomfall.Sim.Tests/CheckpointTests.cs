using System.Reflection;
using System.Text;
using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-003-runstate-snapshot-restore: full RunState snapshot/restore —
/// versioned JSON envelope (ARCHITECTURE §5), named RNG stream positions
/// (§3.14), deterministic state hash, wave-11 bit-identical checkpoint,
/// mid-combat restore with active projectiles, and the M6-002-ready API.
/// </summary>
public class CheckpointTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Golden-map combat run (M1-003 fixture shape): wave-1 dues live,
    /// Bulb+Thorn planted at Root Node [12,7], phase set directly.</summary>
    private static Bloomfall.Sim.Run MakeCombatRun(int seed = 1234)
    {
        var run = new Bloomfall.Sim.Run(seed: seed, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        var outcome = run.Sim.PlantOrganism(
            new GameCommandPlantOrganism(new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok, outcome.Detail);
        return run;
    }

    /// <summary>Advance one float-exact tick (EnemyMarchTests convention).</summary>
    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    /// <summary>Advance until a projectile is in flight; returns its launch tick or −1.</summary>
    private static long AdvanceUntilProjectile(SimType sim, int maxTicks)
    {
        for (int i = 0; i < maxTicks; i++)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Projectiles.Count > 0)
                return sim.Tick;
        }
        return -1;
    }

    // ---------- Cycle 3: TickClock rehydration seam ----------

    [Fact]
    public void TickClock_SetTick_ResumesCounting()
    {
        var clock = new TickClock();
        clock.SetTick(3227);
        Assert.Equal(3227, clock.Tick);
        Assert.Equal(0f, clock.Alpha); // accumulator reset clean
        int steps = clock.Consume(TickClock.Dt);
        Assert.Equal(1, steps);
        Assert.Equal(3228, clock.Tick);
    }

    // ---------- Cycle 4: Sim transient-state seams ----------

    [Fact]
    public void SimTransientState_SetGet_RoundTrips()
    {
        // The Sim-owned transient state (impl-plan pinned decision 7): tick,
        // id counters, trickle accumulator, guard drip, projectile pool ids —
        // set via the rehydration seam, read back exactly.
        var run = MakeCombatRun();
        SimType sim = run.Sim;

        sim.ApplyTransientState(tick: 3227, nextEnemyId: 7, nextProjectileId: 2,
            trickleAccum: 0.5, guardDripThisWave: 5,
            projectilePoolIds: new[] { 1, 3 });

        Assert.Equal(3227, sim.Tick);
        Assert.Equal(7, sim.NextEnemyId);
        Assert.Equal(2, sim.NextProjectileId);
        Assert.Equal(0.5, sim.TrickleAccum);
        Assert.Equal(5, sim.GuardDripThisWave);
        Assert.Equal(new[] { 1, 3 }, sim.ProjectilePoolIds);
    }

    // ---------- Cycle 5: envelope + capture + hash (AC 1/2/4) ----------

    [Fact]
    public void Capture_ProducesVersionedEnvelope()
    {
        var run = MakeCombatRun();
        AdvanceTicks(run.Sim, 5); // past the elapsed-0 capture boundary

        CheckpointEnvelope envelope = RunCheckpoint.Capture(run);
        string json = RunCheckpoint.CaptureJson(run);
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        // Top-level envelope (ARCHITECTURE §5).
        Assert.Equal(RunCheckpoint.CurrentSchemaVersion, envelope.SchemaVersion);
        Assert.Equal(1, root.GetProperty("schema_version").GetInt32());
        Assert.Equal(1234, envelope.Seed);
        Assert.Equal(1234, root.GetProperty("seed").GetInt32());
        Assert.Equal(run.Sim.Tick, envelope.Tick);
        Assert.Equal(run.Sim.Tick, root.GetProperty("tick").GetInt64());

        // Map section: id + base64 Blocked bitmap.
        Assert.Equal("heartwood", envelope.Map.MapId);
        Assert.Equal("heartwood", root.GetProperty("map").GetProperty("map_id").GetString());
        Assert.False(string.IsNullOrEmpty(envelope.Map.BlockedBase64));
        Assert.Equal(envelope.Map.BlockedBase64,
            root.GetProperty("map").GetProperty("blocked_base64").GetString());

        // RunState section: all 19 properties (M3-004 Cycle 8 adds Samples +
        // FirstKilledTypes).
        string[] expectedProps =
        {
            "Phase", "Wave", "WaveActiveSinceTick", "LastRewardedWave", "Sap",
            "Compost", "Samples", "Fertility", "SapLevel", "Enemies", "Organisms",
            "Projectiles", "CorpsePiles", "RotTiles", "FirstRotBloomFired",
            "ToolCooldowns", "CompostFedThisPhase", "OverfeedTriggered",
            "FirstKilledTypes",
        };
        Assert.Equal(19, expectedProps.Length);
        JsonElement runState = root.GetProperty("run_state");
        foreach (string prop in expectedProps)
            Assert.True(runState.TryGetProperty(prop, out _), $"run_state missing property '{prop}'");
        Assert.Equal(JsonSerializer.Serialize(run.Sim.State),
            JsonSerializer.Serialize(envelope.RunState));

        // Sim transient section.
        JsonElement simSection = root.GetProperty("sim");
        Assert.Equal(run.Sim.NextEnemyId, simSection.GetProperty("next_enemy_id").GetInt32());
        Assert.Equal(run.Sim.NextProjectileId, simSection.GetProperty("next_projectile_id").GetInt32());
        Assert.Equal(run.Sim.TrickleAccum, simSection.GetProperty("trickle_accum").GetDouble());
        Assert.Equal(run.Sim.GuardDripThisWave, simSection.GetProperty("guard_drip_this_wave").GetInt32());
        Assert.Equal(run.Sim.ProjectilePoolIds.Count,
            simSection.GetProperty("projectile_pool_ids").GetArrayLength());

        // RNG section: main + the five §3.14 streams, four ulong states each.
        JsonElement rng = root.GetProperty("rng");
        foreach (string name in new[] { "main", "drops", "wild-graft", "rot-feed", "nightmare-target", "contagion" })
        {
            Assert.True(rng.TryGetProperty(name, out JsonElement stream), $"rng missing '{name}'");
            Assert.Equal(4, stream.GetArrayLength());
        }
    }

    [Fact]
    public void Hash_RoundTripEqual_SingleFieldMutationDifferent()
    {
        var run = MakeCombatRun();
        AdvanceTicks(run.Sim, 5);
        string json = RunCheckpoint.CaptureJson(run);
        string hashBefore = RunCheckpoint.Hash(json);

        // SHA-256 hex over the canonical envelope JSON.
        Assert.Matches("^[0-9a-f]{64}$", hashBefore);

        // Envelope serialize → deserialize → re-serialize round-trip of an
        // identical state: identical canonical JSON → identical hash.
        CheckpointEnvelope envelope = JsonSerializer.Deserialize<CheckpointEnvelope>(json);
        Assert.Equal(json, JsonSerializer.Serialize(envelope, RunCheckpoint.SerializerOptions));
        Assert.Equal(hashBefore, RunCheckpoint.Hash(RunCheckpoint.CaptureJson(run)));

        // Single-field mutation (Sap +1): the hash changes.
        run.Sim.State.Sap.Grant(1);
        Assert.NotEqual(hashBefore, RunCheckpoint.Hash(RunCheckpoint.CaptureJson(run)));
    }

    // ---------- Cycle 6: restore — full rehydration (AC 1) + AC 3 next-draw ----------

    [Fact]
    public void Restore_MutatesEveryField_RestoresEveryField()
    {
        // Drive into mid-combat with entities: wave-1 dues live, Bulb+Thorn
        // planted at [12,7] (M1-003 fixture shape).
        var run = MakeCombatRun();
        long launch = AdvanceUntilProjectile(run.Sim, maxTicks: 120);
        Assert.True(launch > 0, "thorn must fire");
        AdvanceTicks(run.Sim, 5); // enemies marching, projectile in flight
        Assert.NotEmpty(run.Sim.State.Projectiles);
        Assert.NotEmpty(run.Sim.State.Enemies);

        // Capture snapshot values before mutating.
        string stateJsonBefore = JsonSerializer.Serialize(run.Sim.State);
        long tickBefore = run.Sim.Tick;
        int nextEnemyIdBefore = run.Sim.NextEnemyId;
        int nextProjectileIdBefore = run.Sim.NextProjectileId;
        double trickleBefore = run.Sim.TrickleAccum;
        int guardDripBefore = run.Sim.GuardDripThisWave;
        var poolIdsBefore = run.Sim.ProjectilePoolIds.ToList();
        var mainStateBefore = run.Sim.Rng.GetState();
        var streamStatesBefore = new Dictionary<string, (ulong, ulong, ulong, ulong)>();
        foreach (string name in RngStreams.StreamNames)
            streamStatesBefore[name] = run.Sim.Streams.Get(name).GetState();
        string json = RunCheckpoint.CaptureJson(run);
        int pendingBefore = PendingCount(run.Sim); // at capture time (wave still armed)
        Assert.True(pendingBefore >= 0, "wave 1 must still be armed at capture");

        // Mutate every field (all 19 RunState properties + tick + counters +
        // trickle + guard drip + pool ids + all six RNG positions). Advance
        // first (Advance is phase-gated — Phase must still be Combat).
        var rackBefore = run.Sim.State.Samples.Items.ToList();
        var firstKilledBefore = run.Sim.State.FirstKilledTypes.ToList();
        AdvanceTicks(run.Sim, 10); // moves Tick, id counters, trickle
        run.Sim.State.Phase = RunPhase.Tending;
        run.Sim.State.Wave = 99;
        run.Sim.State.WaveActiveSinceTick = 5555;
        run.Sim.State.LastRewardedWave = 42;
        run.Sim.State.Sap.Amount = 999;
        run.Sim.State.Compost.Amount = 777;
        run.Sim.State.Samples.Items.Clear();
        run.Sim.State.Samples.Items.Add("beacon");
        run.Sim.State.FirstKilledTypes.Clear();
        run.Sim.State.FirstKilledTypes.Add("husk");
        run.Sim.State.Fertility.Value = 0.9;
        run.Sim.State.SapLevel = 13;
        run.Sim.State.Enemies.Clear();
        run.Sim.State.Enemies.Add(new Enemy { Id = 999, TypeId = "husk", Hp = 42, Tile = new Vec2i(1, 1) });
        run.Sim.State.Organisms.Clear();
        run.Sim.State.Projectiles.Clear();
        run.Sim.State.CorpsePiles.Clear();
        run.Sim.State.CorpsePiles.Add(new CorpsePile { Tile = new Vec2i(2, 2), Members = 9 });
        run.Sim.State.RotTiles.Clear();
        run.Sim.State.RotTiles.Add(new RotTile { Tile = new Vec2i(3, 3), Source = "corruptor" });
        run.Sim.State.FirstRotBloomFired = true;
        run.Sim.State.ToolCooldowns["sickle"] = 3.5;
        run.Sim.State.CompostFedThisPhase = 66;
        run.Sim.State.OverfeedTriggered = true;
        AdvanceTicks(run.Sim, 10); // moves Tick, id counters, trickle
        run.Sim.ApplyTransientState(tick: 999999, nextEnemyId: 4242, nextProjectileId: 777,
            trickleAccum: 0.25, guardDripThisWave: 17, projectilePoolIds: new[] { 9 });
        for (int i = 0; i < 3; i++)
        {
            run.Sim.Rng.NextUInt64();
            foreach (string name in RngStreams.StreamNames)
                run.Sim.Streams.Get(name).NextUInt64();
        }

        // Restore: fresh Run from the envelope.
        var restored = RunCheckpoint.Restore(json);
        SimType sim = restored.Sim;

        // Umbrella: full RunState JSON byte equality with the capture.
        Assert.Equal(stateJsonBefore, JsonSerializer.Serialize(sim.State));

        // Spot assertions — every captured field restored exactly.
        Assert.Equal(RunPhase.Combat, sim.State.Phase);
        Assert.Equal(tickBefore, sim.Tick);
        Assert.Equal(nextEnemyIdBefore, sim.NextEnemyId);
        Assert.Equal(nextProjectileIdBefore, sim.NextProjectileId);
        Assert.Equal(trickleBefore, sim.TrickleAccum);
        Assert.Equal(guardDripBefore, sim.GuardDripThisWave);
        Assert.Equal(poolIdsBefore, sim.ProjectilePoolIds.ToList());
        Assert.Equal(rackBefore, sim.State.Samples.Items);         // M3-004 Cycle 8
        Assert.Equal(firstKilledBefore, sim.State.FirstKilledTypes); // M3-004 Cycle 8

        // All six RNG states restored exactly (main + five named streams).
        Assert.Equal(mainStateBefore, sim.Rng.GetState());
        foreach (string name in RngStreams.StreamNames)
            Assert.Equal(streamStatesBefore[name], sim.Streams.Get(name).GetState());

        // Grid: bitmap + map id rebuilt and equal.
        Assert.Equal(EncodeGrid(run.Sim.Grid), EncodeGrid(sim.Grid));
        Assert.Equal("heartwood", RunCheckpoint.Capture(restored).Map.MapId);

        // Spawn-queue derivation: the armed wave's pending entries match the
        // original's at capture time (derive-not-snapshot, impl-plan pinned
        // decision 3).
        Assert.Equal(pendingBefore, PendingCount(sim));
    }

    private static string EncodeGrid(MapGrid grid)
    {
        var sb = new StringBuilder();
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                sb.Append(grid.Blocked[x, y] ? '1' : '0');
        return sb.ToString();
    }

    private static int PendingCount(SimType sim)
    {
        if (sim.Script is null || !sim.Script.TryGetActive(sim.State.Wave, out var wave))
            return -1;
        int total = 0;
        foreach (var queue in wave.Queues)
            total += queue.PendingEntries.Count;
        return total;
    }

    [Fact]
    public void Streams_NextDrawIdentical_AfterRestore()
    {
        // AC 3: capture after draws, restore, draw N=100 from each of the five
        // streams + main on both runs — identical sequences.
        var run = MakeCombatRun();
        AdvanceTicks(run.Sim, 1); // capture convention: Tick >= WaveActiveSinceTick + 1
        for (int i = 0; i < 4; i++)
        {
            run.Sim.Rng.NextUInt64();
            foreach (string name in RngStreams.StreamNames)
                run.Sim.Streams.Get(name).NextUInt64();
        }
        string json = RunCheckpoint.CaptureJson(run);
        var restored = RunCheckpoint.Restore(json);

        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(run.Sim.Rng.NextUInt64(), restored.Sim.Rng.NextUInt64());
            foreach (string name in RngStreams.StreamNames)
                Assert.Equal(run.Sim.Streams.Get(name).NextUInt64(),
                    restored.Sim.Streams.Get(name).NextUInt64());
        }
    }

    // ---------- M3-004 Cycle 8: drop/first-kill/carry state survives restore ----------

    [Fact]
    public void Samples_FirstKilledTypes_CarryState_SurviveSnapshotRestore()
    {
        // M3-004 Cycle 8 (AC 8): mid-combat run with rack items (run-start
        // rack + first-kill primary), a recorded first kill, a direct
        // repeat-kill drop draw, and a carrying thief on the field →
        // capture → restore → identical rack / first-kill set / carry state
        // AND identical drops-stream position.
        var run = MakeCombatRun();
        SimType sim = run.Sim;
        AdvanceTicks(sim, 130); // enemy 1 dies ~tick 127 → first-kill guarantee

        Assert.Contains("cinderling", sim.State.FirstKilledTypes);
        Assert.Contains("thorn", sim.State.Samples.Items); // run-start rack + guaranteed primary

        // Direct repeat kill: exactly one `drops` draw (the chance may or may
        // not hit — the draw itself is what the stream position pins).
        sim.ResolveDrops(new Enemy { Id = 999, TypeId = "cinderling", Hp = 0, Tile = new Vec2i(12, 4) });

        // Carrying thief on the field.
        sim.State.Enemies.Add(new Enemy
        {
            Id = 900,
            TypeId = "spore_thief",
            Hp = 30,
            LeakDamage = 2,
            SpeedTilesPerSec = 4.0f,
            Movement = "ground",
            Tile = new Vec2i(11, 4),
            CarriedSample = "beacon",
        });

        var dropsBefore = sim.Streams.Get("drops").GetState();
        var rackBefore = sim.State.Samples.Items.ToList();
        var firstKilledBefore = sim.State.FirstKilledTypes.ToList();
        string json = RunCheckpoint.CaptureJson(run);

        var restored = RunCheckpoint.Restore(json);
        SimType restoredSim = restored.Sim;

        Assert.Equal(rackBefore, restoredSim.State.Samples.Items);
        Assert.Equal(firstKilledBefore, restoredSim.State.FirstKilledTypes);
        Enemy thief = restoredSim.State.Enemies.Single(e => e.Id == 900);
        Assert.Equal("beacon", thief.CarriedSample); // carry state survives
        Assert.Equal(dropsBefore, restoredSim.Streams.Get("drops").GetState());
        Assert.Equal(JsonSerializer.Serialize(sim.State), JsonSerializer.Serialize(restoredSim.State));
    }

    // ---------- Cycle 7: byte-identical re-serialization + schema gate ----------

    [Fact]
    public void Serialize_Deserialize_Reserialize_ByteIdentical()
    {
        // AC 2: the canonical envelope JSON is a fixed point — capture →
        // deserialize → re-serialize with the one serializer produces the
        // exact same bytes (doubles round-trip via System.Text.Json's
        // shortest round-trippable format; enums as ints; fixed property
        // order = class declaration order).
        var run = MakeCombatRun();
        AdvanceUntilProjectile(run.Sim, maxTicks: 120);
        AdvanceTicks(run.Sim, 5);

        string json = RunCheckpoint.CaptureJson(run);
        CheckpointEnvelope envelope = JsonSerializer.Deserialize<CheckpointEnvelope>(json,
            RunCheckpoint.SerializerOptions);
        string rejson = JsonSerializer.Serialize(envelope, RunCheckpoint.SerializerOptions);

        Assert.Equal(json, rejson);
        Assert.Equal(RunCheckpoint.Hash(json), RunCheckpoint.Hash(rejson));

        // Restored run re-captures to the same bytes too (full rehydration
        // fidelity: transient state, pool ids, RNG positions, derived queues).
        var restored = RunCheckpoint.Restore(json);
        Assert.Equal(json, RunCheckpoint.CaptureJson(restored));
    }

    [Fact]
    public void BogusSchemaVersion_ThrowsLoudly()
    {
        // AC 2: an unsupported schema_version fails loudly with the version
        // named — no silent partial restore.
        var run = MakeCombatRun();
        AdvanceTicks(run.Sim, 1);
        string json = RunCheckpoint.CaptureJson(run);

        CheckpointEnvelope envelope = JsonSerializer.Deserialize<CheckpointEnvelope>(json,
            RunCheckpoint.SerializerOptions)!;
        envelope.SchemaVersion = 999;
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => RunCheckpoint.Restore(envelope));
        Assert.Contains("999", e.Message);
        Assert.Contains("schema_version", e.Message);

        // Same gate on the JSON path.
        string bogusJson = json.Replace("\"schema_version\":1", "\"schema_version\":2");
        Assert.Throws<InvalidDataException>(() => RunCheckpoint.Restore(bogusJson));
    }

    // ---------- Cycle 9: mid-combat restore with projectiles (AC 6) ----------

    [Fact]
    public void MidCombatRestore_ProjectilesInFlight_DualRunIdentical()
    {
        // M1-003 pinned combat geometry: wave-1 dues live, Bulb+Thorn at Root
        // Node [12,7]. Advance until a projectile is in flight AND enemies are
        // marching, capture, restore.
        var run = MakeCombatRun();
        long launch = AdvanceUntilProjectile(run.Sim, maxTicks: 120);
        Assert.True(launch > 0, "thorn must fire");
        AdvanceTicks(run.Sim, 5);

        Assert.NotEmpty(run.Sim.State.Projectiles);
        Assert.NotEmpty(run.Sim.State.Enemies);
        Assert.Contains(run.Sim.State.Enemies, e => e.Progress > 0f); // marching

        string json = RunCheckpoint.CaptureJson(run);
        var restored = RunCheckpoint.Restore(json);

        // Capture point: projectile fields + pool/id continuity identical.
        Assert.Equal(JsonSerializer.Serialize(run.Sim.State.Projectiles),
            JsonSerializer.Serialize(restored.Sim.State.Projectiles));
        Assert.Equal(run.Sim.NextProjectileId, restored.Sim.NextProjectileId);
        Assert.Equal(run.Sim.NextEnemyId, restored.Sim.NextEnemyId);
        Assert.Equal(run.Sim.ProjectilePoolIds.ToList(), restored.Sim.ProjectilePoolIds.ToList());

        // Advance both past resolution (hit or fizzle) and beyond: full
        // RunState byte-identical — projectile travel, damage, corpse piles,
        // and pool reuse all resume from the checkpoint.
        AdvanceTicks(run.Sim, 60);
        AdvanceTicks(restored.Sim, 60);
        Assert.Equal(run.Sim.Tick, restored.Sim.Tick);
        Assert.Equal(JsonSerializer.Serialize(run.Sim.State),
            JsonSerializer.Serialize(restored.Sim.State));
        Assert.Equal(RunCheckpoint.Hash(RunCheckpoint.CaptureJson(run)),
            RunCheckpoint.Hash(RunCheckpoint.CaptureJson(restored)));
    }

    // ---------- Cycle 10: public API callable without internals (AC 7) ----------

    [Fact]
    public void Api_CallableWithoutInternals()
    {
        // The M6-002 contract surface is fully public: every API member
        // resolves through reflection with no InternalsVisibleTo — a downstream
        // consumer (Game save/load UI) needs nothing else.
        Assembly sim = typeof(Bloomfall.Sim.Run).Assembly;

        Type checkpointType = sim.GetType("Bloomfall.Sim.RunCheckpoint")!;
        Type envelopeType = sim.GetType("Bloomfall.Sim.CheckpointEnvelope")!;
        Assert.NotNull(checkpointType);
        Assert.NotNull(envelopeType);
        Assert.True(checkpointType.IsPublic && checkpointType.IsAbstract && checkpointType.IsSealed);
        Assert.True(envelopeType.IsPublic);

        foreach (string member in new[] { "Capture", "CaptureJson", "Restore", "Hash" })
        {
            MethodInfo[] methods = checkpointType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name == member).ToArray();
            Assert.NotEmpty(methods);
            Assert.All(methods, m => Assert.True(m.IsPublic));
        }
        Assert.True(checkpointType.GetField("CurrentSchemaVersion") is { IsPublic: true, IsStatic: true });
        Assert.Equal(1, (int)checkpointType.GetField("CurrentSchemaVersion")!
            .GetRawConstantValue()!);

        // End-to-end reflection call: build a run, capture, hash, restore —
        // all through the public surface.
        MethodInfo captureJson = checkpointType.GetMethod("CaptureJson")!;
        MethodInfo hash = checkpointType.GetMethod("Hash")!;
        MethodInfo[] restores = checkpointType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(m => m.Name == "Restore"
                && m.GetParameters() is [var first, ..]
                && first.ParameterType == typeof(string))
            .ToArray();
        Assert.Single(restores);

        var run = MakeCombatRun();
        AdvanceTicks(run.Sim, 1);
        string json = (string)captureJson.Invoke(null, new object[] { run })!;
        string hashValue = (string)hash.Invoke(null, new object[] { json })!;
        Assert.Matches("^[0-9a-f]{64}$", hashValue);

        object restored = restores[0].Invoke(null, new object[] { json, null! })!;
        Assert.Equal(run.Seed, ((Bloomfall.Sim.Run)restored).Seed);
        Assert.Equal(run.Sim.Tick, ((Bloomfall.Sim.Run)restored).Sim.Tick);
    }
}