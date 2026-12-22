using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Waves;

/// <summary>One pending spawn: enemy table id due at <see cref="DueTick"/>
/// (0-indexed tick; released when `DueTick &lt;= TickClock.Tick`, so the first
/// entry releases on tick 1 — impl-plan pinned convention).</summary>
public sealed record SpawnEntry(string EnemyId, int DueTick);

/// <summary>
/// A wave's spawn schedule from one vent. Releases due entries exactly once
/// each; wave 1 (Appendix B) is the only wave with composition in M0.
/// </summary>
public sealed class SpawnQueue
{
    public Vec2i VentTile { get; }

    /// <summary>Map vent id this queue drains (M3-001 AC 9 Ready-preview
    /// grouping; empty on hand-built test queues).</summary>
    public string VentId { get; }

    private readonly List<SpawnEntry> _pending;

    public SpawnQueue(Vec2i ventTile, IEnumerable<SpawnEntry> entries, string ventId = "")
    {
        VentTile = ventTile;
        VentId = ventId;
        _pending = new List<SpawnEntry>(entries);
        _pending.Sort((a, b) => a.DueTick.CompareTo(b.DueTick));
    }

    /// <summary>Pending (unreleased) entries — pure peek for the Ready preview
    /// (M3-001 AC 9); no mutation, no release.</summary>
    public IReadOnlyList<SpawnEntry> PendingEntries => _pending;

    /// <summary>True when every entry has been released (M2-003 Cycle 6:
    /// wave-completion input — all queues of the active wave exhausted).</summary>
    public bool IsExhausted => _pending.Count == 0;

    /// <summary>Pops and returns entries with `DueTick &lt;= tick`, each once.</summary>
    public List<SpawnEntry> ReleaseDue(long tick)
    {
        var released = new List<SpawnEntry>();
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            if (_pending[i].DueTick <= tick)
            {
                released.Add(_pending[i]);
                _pending.RemoveAt(i);
            }
        }
        released.Reverse();
        return released;
    }
}