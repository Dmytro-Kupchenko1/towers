using System.Collections.Generic;
using Godot;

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

    /// <summary>Load (once) the texture for a registry entry; null on miss.</summary>
    public static Texture2D? Get(string kind, string id, int growthStage)
    {
        string key = $"{kind}/{id}/s{growthStage}";
        if (_cache.TryGetValue(key, out Texture2D? cached))
            return cached;

        Texture2D? loaded = null;
        string path = SpriteRegistry.PathFor(kind, id, growthStage);
        if (ResourceLoader.Exists(path))
            loaded = ResourceLoader.Load<Texture2D>(path);
        _cache[key] = loaded;
        return loaded;
    }
}
