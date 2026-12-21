using System.IO;
using System.Text.Json;

namespace Bloomfall.Game;

/// <summary>
/// Boot-side wave-completion gate (M1-004 Cycle 9, D3): SpawnQueue exposes no
/// pending query (verified — only VentTile + ReleaseDue), so Boot derives
/// lastDueTick = (count−1) × spawn_interval_ticks from data/waves/heartwood.json
/// and tracks everSpawned by observing State.Enemies becoming non-empty.
/// Pure static: no Godot, no RNG. The reward grant itself is one-shot in Boot.
/// </summary>
public static class WaveRewardGate
{
    /// <summary>Wave-1 spawn schedule parsed from data/waves/heartwood.json.</summary>
    public readonly record struct Wave1Schedule(int Count, int IntervalTicks, long LastDueTick);

    /// <summary>
    /// Parse the wave-1 entry of the heartwood wave table: total composition
    /// count, spawn interval, and the last due tick ((count−1) × interval for
    /// a single-composition wave; max across compositions otherwise).
    /// </summary>
    public static Wave1Schedule ParseWave1Schedule(string heartwoodJsonPath)
    {
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(heartwoodJsonPath));
        int interval = 0;
        int count = 0;
        long lastDue = 0;
        foreach (JsonElement wave in doc.RootElement.GetProperty("waves").EnumerateArray())
        {
            if (wave.GetProperty("wave").GetInt32() != 1)
                continue;
            interval = wave.GetProperty("spawn_interval_ticks").GetInt32();
            foreach (JsonElement comp in wave.GetProperty("composition").EnumerateArray())
            {
                int n = comp.GetProperty("count").GetInt32();
                count += n;
                lastDue = System.Math.Max(lastDue, (long)(n - 1) * interval);
            }
        }
        return new Wave1Schedule(count, interval, lastDue);
    }

    /// <summary>
    /// True once every spawn has released (tick &gt; lastDueTick), the lane is
    /// empty, and at least one enemy actually spawned (guards a zero-tick run).
    /// </summary>
    public static bool IsComplete(int enemyCount, long tick, long lastDueTick, bool everSpawned) =>
        enemyCount == 0 && tick > lastDueTick && everSpawned;
}