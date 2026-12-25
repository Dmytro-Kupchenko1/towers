using System.Collections.Generic;
using Godot;
using GD = Bloomfall.Game.View.SpriteWarnLog;

namespace Bloomfall.Game.View;

/// <summary>
/// Guarded texture cache for sprite lookups (M1-004 Cycle 9, Risk 5): resolves
/// <see cref="SpriteRegistry"/> paths through ResourceLoader once per key,
/// null on miss so Node wrappers can fall back to placeholders instead of
/// crashing the headless boot (CI greps SCRIPT ERROR).
/// </summary>
public static class SpriteTextures
{
    private static readonly Dictionary<string, Texture2D?> _cache = new();

    /// <summary>
    /// Load (once) the texture for a registry entry; null on miss. Frames with
    /// growthStage &gt; 0 fall back to the s0 sheet when the stage sheet is
    /// missing (M3a-005 D5), warning via GD.PrintWarn; the result caches
    /// under the requested {kind}/{id}/s{growthStage} key.
    /// </summary>
    public static Texture2D? Get(string kind, string id, int growthStage)
    {
        string key = $"{kind}/{id}/s{growthStage}";
        if (_cache.TryGetValue(key, out Texture2D? cached))
            return cached;

        Texture2D? loaded = null;
        string path = SpriteRegistry.PathFor(kind, id, growthStage);
        if (ResourceLoader.Exists(path))
            loaded = ResourceLoader.Load<Texture2D>(path);
        if (loaded is null && kind == "frame" && growthStage > 0)
        {
            // Stage-sheet miss → retry the s0 sheet; cache under the
            // requested key so later stage lookups hit the same fallback.
            string fallbackPath = SpriteRegistry.PathForFrame(id, 0);
            if (ResourceLoader.Exists(fallbackPath))
            {
                loaded = ResourceLoader.Load<Texture2D>(fallbackPath);
                GD.PrintWarn($"sprite fallback: {id} s{growthStage} missing → s0");
            }
        }
        _cache[key] = loaded;
        return loaded;
    }
}

/// <summary>
/// GodotSharp 4.8's Godot.GD exposes PushError/PushWarning but no PrintWarn;
/// M3a-005 D5 pins the sprite-fallback warning channel to GD.PrintWarn, so
/// SpriteTextures.cs aliases GD to this shim, which maps it onto PushWarning
/// (same console output).
/// </summary>
internal static class SpriteWarnLog
{
    public static void PrintWarn(string message) => Godot.GD.PushWarning(message);
}
