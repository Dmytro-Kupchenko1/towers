using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Waves;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim;

/// <summary>
/// The map section of the checkpoint envelope (M3-003, impl-plan pinned
/// decision 6): map id + the width×height 0/1 Blocked bitmap (row-major,
/// base64). Blocked is never mutated at runtime (grep-verified) — restore
/// rebuilds the grid via the normal Run ctor and verifies bitmap equality,
/// failing loudly on mismatch (future-proofs runtime-mutating maps).
/// </summary>
public sealed class CheckpointMapSection
{
    [JsonPropertyName("map_id")]
    public string MapId { get; set; } = "";

    [JsonPropertyName("blocked_base64")]
    public string BlockedBase64 { get; set; } = "";
}

/// <summary>
/// The Sim-owned transient state section (M3-003, impl-plan pinned decision
/// 7): tick, id counters, trickle accumulator, guard drip, and the projectile
/// free-list pool as its list of ids (id continuity of pooled instances is
/// observable — CombatTests pins pool reuse keeps Id 1 instead of allocating
/// Id 2).
/// </summary>
public sealed class CheckpointSimSection
{
    [JsonPropertyName("next_enemy_id")]
    public int NextEnemyId { get; set; }

    [JsonPropertyName("next_projectile_id")]
    public int NextProjectileId { get; set; }

    [JsonPropertyName("trickle_accum")]
    public double TrickleAccum { get; set; }

    [JsonPropertyName("guard_drip_this_wave")]
    public int GuardDripThisWave { get; set; }

    [JsonPropertyName("projectile_pool_ids")]
    public List<int> ProjectilePoolIds { get; set; } = new();
}

/// <summary>
/// The RNG section (M3-003, impl-plan pinned decision 8 / AC 3): the main Rng
/// (held by the WaveDirector) plus the five ARCHITECTURE §3.14 named streams,
/// four ulong xoshiro256** state words each — every position serialized from
/// day one, even though the named streams are unused until M3-004+.
/// </summary>
public sealed class CheckpointRngSection
{
    [JsonPropertyName("main")]
    public ulong[] Main { get; set; } = new ulong[4];

    [JsonPropertyName("drops")]
    public ulong[] Drops { get; set; } = new ulong[4];

    [JsonPropertyName("wild-graft")]
    public ulong[] WildGraft { get; set; } = new ulong[4];

    [JsonPropertyName("rot-feed")]
    public ulong[] RotFeed { get; set; } = new ulong[4];

    [JsonPropertyName("nightmare-target")]
    public ulong[] NightmareTarget { get; set; } = new ulong[4];

    [JsonPropertyName("contagion")]
    public ulong[] Contagion { get; set; } = new ulong[4];
}

/// <summary>
/// The versioned checkpoint envelope (ARCHITECTURE §5): a versioned JSON
/// snapshot of the full RunState aggregate plus the Sim-owned transient state
/// and every RNG stream position. Fixed property order = class declaration
/// order (single serializer = canonical JSON; the state hash is over it).
/// DreamEvents is deliberately OUT of v1 (impl-plan pinned decision 2): an
/// append-only transient UI notification queue (waves 2/6/10), never read by
/// any sim rule, and no dream wave can fire after wave 11 — a restored run
/// diverging from the original's stale event list is unobservable. The
/// envelope stays extensible via schema_version for later dream-content state
/// (M3-005). SpawnQueue position is absent: derived on restore (pinned
/// decision 3).
///
/// M3-005 (D3, AC 6/AC 8): the dream state rides schema v1 — no bump. The
/// dream RunState members (Modifiers — the STATIC RunModifiers catalog, so it
/// serializes as {}; PendingDreamId; DreamChoices) are embedded wholesale via
/// the RunState section; CodexLog stays Sim-level transient (out of the
/// envelope, like DreamEvents). Pinned by DreamTests.Checkpoint_DreamState
/// RoundTrip (capture at a Tending park; schema_version stays 1).
/// </summary>
public sealed class CheckpointEnvelope
{
    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; } = RunCheckpoint.CurrentSchemaVersion;

    [JsonPropertyName("seed")]
    public int Seed { get; set; }

    [JsonPropertyName("tick")]
    public long Tick { get; set; }

    [JsonPropertyName("map")]
    public CheckpointMapSection Map { get; set; } = new();

    [JsonPropertyName("run_state")]
    public RunState RunState { get; set; } = new();

    [JsonPropertyName("sim")]
    public CheckpointSimSection Sim { get; set; } = new();

    [JsonPropertyName("rng")]
    public CheckpointRngSection Rng { get; set; } = new();
}

/// <summary>
/// Full RunState snapshot/restore (M3-003, ARCHITECTURE §5): the public
/// capture/restore API for the wave-11 mercy checkpoint (§3.10) and its first
/// consumer M6-002 (first-loss mercy refight: capture at the Soloist loss,
/// restore at the refight, then `run.Sim.State.Sap.Grant(20)` — the +20 Sap
/// mercy is a post-restore public-wallet mutation). Restore constructs a
/// fresh <see cref="Run"/> (seed carried in the envelope) and rehydrates it —
/// Script/Director/catalogs/configs/FlowField rebuild deterministically from
/// data; none of that needs snapshotting (impl-plan pinned decision 5).
/// </summary>
public static class RunCheckpoint
{
    public const int CurrentSchemaVersion = 1;

    /// <summary>The one canonical serializer for the envelope (fixed property
    /// order = class declaration order, enums as ints, System.Text.Json
    /// round-trip double formatting — impl-plan pinned decision 9).</summary>
    public static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

    /// <summary>Capture the run's full checkpoint envelope.</summary>
    public static CheckpointEnvelope Capture(Run run)
    {
        SimType sim = run.Sim;

        // Pinned capture convention (impl-plan decision 3 / Risk 1): with a
        // scripted wave armed and in Combat, capture must land at
        // Tick >= WaveActiveSinceTick + 1 (≥ 1 combat tick since arm) — at
        // elapsed 0 the queue derivation would pop due-0 entries the original
        // hasn't released yet. Loud debug assert makes violations loud.
        if (sim.State.Phase == RunPhase.Combat
            && sim.Script is not null
            && sim.Script.TryGetActive(sim.State.Wave, out _))
        {
            Debug.Assert(sim.Tick >= sim.State.WaveActiveSinceTick + 1,
                "checkpoint capture convention violated: Tick >= WaveActiveSinceTick + 1 " +
                "(impl-plan pinned decision 3 — capture at elapsed 0 pops due-0 entries early)");
        }

        var (m0, m1, m2, m3) = sim.Rng.GetState();
        var rng = new CheckpointRngSection
        {
            Main = new[] { m0, m1, m2, m3 },
            Drops = StateOf(sim, "drops"),
            WildGraft = StateOf(sim, "wild-graft"),
            RotFeed = StateOf(sim, "rot-feed"),
            NightmareTarget = StateOf(sim, "nightmare-target"),
            Contagion = StateOf(sim, "contagion"),
        };

        return new CheckpointEnvelope
        {
            SchemaVersion = CurrentSchemaVersion,
            Seed = run.Seed,
            Tick = sim.Tick,
            Map = new CheckpointMapSection
            {
                MapId = MapIdOf(run.DataDir),
                BlockedBase64 = EncodeBlocked(sim.Grid),
            },
            RunState = sim.State,
            Sim = new CheckpointSimSection
            {
                NextEnemyId = sim.NextEnemyId,
                NextProjectileId = sim.NextProjectileId,
                TrickleAccum = sim.TrickleAccum,
                GuardDripThisWave = sim.GuardDripThisWave,
                ProjectilePoolIds = sim.ProjectilePoolIds.ToList(),
            },
            Rng = rng,
        };
    }

    /// <summary>Capture the run as canonical JSON (the hash input format).</summary>
    public static string CaptureJson(Run run) =>
        JsonSerializer.Serialize(Capture(run), SerializerOptions);

    /// <summary>Deterministic state hash (AC 4): SHA-256 hex over the canonical
    /// envelope JSON. BCL — no Godot, no transcendentals.</summary>
    public static string Hash(string canonicalJson) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson))).ToLowerInvariant();

    /// <summary>Restore a run from canonical JSON. Unknown dataRoot → the Run
    /// repo-root walk (same resolution as a fresh Run).</summary>
    public static Run Restore(string json, string? dataRoot = null)
    {
        CheckpointEnvelope? envelope = JsonSerializer.Deserialize<CheckpointEnvelope>(json, SerializerOptions);
        if (envelope is null)
            throw new InvalidDataException("checkpoint JSON deserialized to null");
        return Restore(envelope, dataRoot);
    }

    /// <summary>Restore a run from an envelope: fresh Run (seed from the
    /// envelope), wholesale RunState replacement, transient rehydration, RNG
    /// state import, grid verify, and armed-wave spawn-queue derivation
    /// (impl-plan pinned decisions 3/5/6/10).</summary>
    public static Run Restore(CheckpointEnvelope envelope, string? dataRoot = null)
    {
        // Version gate (AC 2): unknown/unsupported schema fails loudly.
        if (envelope.SchemaVersion != CurrentSchemaVersion)
            throw new InvalidDataException(
                $"unsupported checkpoint schema_version {envelope.SchemaVersion} " +
                $"(this build supports schema_version {CurrentSchemaVersion})");

        Run run = new Run(envelope.Seed, dataRoot);
        SimType sim = run.Sim;

        // Wholesale RunState replacement (Sim.State has a setter; CombatTests
        // proves the deserialize pattern).
        sim.State = envelope.RunState;

        // Sim-owned transient state (tick, counters, trickle, guard drip, pool).
        sim.ApplyTransientState(envelope.Tick, envelope.Sim.NextEnemyId,
            envelope.Sim.NextProjectileId, envelope.Sim.TrickleAccum,
            envelope.Sim.GuardDripThisWave, envelope.Sim.ProjectilePoolIds);

        // RNG state import: main + the five named streams (AC 3).
        SetState(sim.Rng, envelope.Rng.Main);
        SetState(sim.Streams.Get("drops"), envelope.Rng.Drops);
        SetState(sim.Streams.Get("wild-graft"), envelope.Rng.WildGraft);
        SetState(sim.Streams.Get("rot-feed"), envelope.Rng.RotFeed);
        SetState(sim.Streams.Get("nightmare-target"), envelope.Rng.NightmareTarget);
        SetState(sim.Streams.Get("contagion"), envelope.Rng.Contagion);

        // Grid verify (impl-plan decision 6): map id + Blocked bitmap against
        // the data-rebuilt grid — fail loudly on mismatch.
        string mapId = MapIdOf(run.DataDir);
        if (mapId != envelope.Map.MapId)
            throw new InvalidDataException(
                $"checkpoint map '{envelope.Map.MapId}' != data map '{mapId}' " +
                $"(data/maps/heartwood.json id) — grid cannot be rebuilt");
        VerifyBlocked(sim.Grid, envelope.Map.BlockedBase64, envelope.Map.MapId);

        // SpawnQueue derivation (impl-plan decision 3): for the armed wave's
        // queues in the data-rebuilt Script (fresh, fully pending), pop the
        // leading entries with DueTick <= Tick − WaveActiveSinceTick — the
        // exact set the original released. The spawned enemies are already in
        // the restored RunState.Enemies, so the released entries are discarded.
        if (sim.Script is not null && sim.Script.TryGetActive(sim.State.Wave, out WaveDefinition activeWave))
        {
            long elapsed = envelope.Tick - sim.State.WaveActiveSinceTick;
            foreach (SpawnQueue queue in activeWave.Queues)
                queue.ReleaseDue(elapsed);
        }

        return run;
    }

    private static ulong[] StateOf(SimType sim, string name)
    {
        var (s0, s1, s2, s3) = sim.Streams.Get(name).GetState();
        return new[] { s0, s1, s2, s3 };
    }

    private static void SetState(Rng rng, ulong[] state)
    {
        if (state.Length != 4)
            throw new InvalidDataException($"RNG state must have 4 ulong words, got {state.Length}");
        rng.SetState(state[0], state[1], state[2], state[3]);
    }

    private static string MapIdOf(string dataDir)
    {
        using JsonDocument doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(dataDir, "maps", "heartwood.json")));
        return doc.RootElement.GetProperty("id").GetString()!;
    }

    private static string EncodeBlocked(MapGrid grid)
    {
        var bits = new byte[grid.Width * grid.Height];
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                bits[y * grid.Width + x] = (byte)(grid.Blocked[x, y] ? 1 : 0);
        return Convert.ToBase64String(bits);
    }

    private static void VerifyBlocked(MapGrid grid, string base64, string mapId)
    {
        byte[] bits = Convert.FromBase64String(base64);
        if (bits.Length != grid.Width * grid.Height)
            throw new InvalidDataException(
                $"checkpoint Blocked bitmap length {bits.Length} != grid " +
                $"{grid.Width}×{grid.Height} (map '{mapId}')");
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                if ((bits[y * grid.Width + x] != 0) != grid.Blocked[x, y])
                    throw new InvalidDataException(
                        $"checkpoint Blocked bitmap mismatch at ({x}, {y}) — map '{mapId}' grid diverged");
    }
}