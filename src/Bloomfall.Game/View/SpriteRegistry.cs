namespace Bloomfall.Game.View;

/// <summary>
/// Pure sprite path registry (M1-004 Cycle 8, AC 3/4): (kind, id, stage) →
/// Godot `res://` path under res/sprites/. Path strings only — no Godot
/// calls; the Node wrappers resolve with ResourceLoader and guard misses
/// (Cycle 9). Wave-1 entries are backed by the committed PNGs from
/// tools/sprite_cut/cut.py (Cycle 7).
/// </summary>
public static class SpriteRegistry
{
    /// <summary>Frames (organisms): stage-suffixed stems, e.g. bulb_s0.</summary>
    public static string PathForFrame(string frameId, int growthStage) =>
        $"res://res/sprites/frames/{frameId}_s{growthStage}.png";

    /// <summary>Enemies: unsuffixed stems, e.g. cinderling.</summary>
    public static string PathForEnemy(string enemyId) =>
        $"res://res/sprites/enemies/{enemyId}.png";

    /// <summary>
    /// Ground tiles (VIS-002 cycle 1, AC 1): kinds base/lane/vent/rootnode/
    /// heartwood/rot_patch → res/sprites/ground/{kind}.png. Pure path string;
    /// the guarded cache (GroundTextures) resolves misses to null.
    /// </summary>
    public static string PathForGround(string kind) =>
        $"res://res/sprites/ground/{kind}.png";

    /// <summary>
    /// kind is "frame" or "enemy"; stage is ignored for enemies (sprite-only
    /// until M3b, story-plan Risk 6).
    /// </summary>
    public static string PathFor(string kind, string id, int growthStage) =>
        kind switch
        {
            "frame" => PathForFrame(id, growthStage),
            "enemy" => PathForEnemy(id),
            _ => throw new System.ArgumentException($"unknown sprite kind '{kind}'"),
        };
}
