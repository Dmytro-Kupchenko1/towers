using System.Collections.Generic;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Guarded texture cache for ground tiles (VIS-002 cycle 1, AC 1): resolves
/// <see cref="SpriteRegistry.PathForGround"/> paths through ResourceLoader
/// once per kind, null on miss so the MultiMesh/grid view can fall back to
/// the flat GridRenderer anchor colors instead of crashing the headless boot
/// (CI greps SCRIPT ERROR). Mirrors the SpriteTextures pattern — static
/// cache, ResourceLoader.Exists check, no scene-tree requirement, Godot-API
/// light (static calls only).
/// </summary>
public static class GroundTextures
{
    /// <summary>The six ground kinds with a texture tile (AC 1 file pin).</summary>
    public static readonly string[] Kinds =
        { "base", "lane", "vent", "rootnode", "heartwood", "rot_patch" };

    private static readonly Dictionary<string, Texture2D?> _cache = new();

    /// <summary>
    /// Load (once) the texture for a ground kind; null on miss. The art worker
    /// authors the six tileable PNGs under res/sprites/ground/ — until then
    /// every kind resolves null and callers keep the flat anchor fill.
    /// </summary>
    public static Texture2D? Get(string kind)
    {
        if (_cache.TryGetValue(kind, out Texture2D? cached))
            return cached;

        Texture2D? loaded = null;
        string path = SpriteRegistry.PathForGround(kind);
        if (ResourceLoader.Exists(path))
            loaded = ResourceLoader.Load<Texture2D>(path);
        _cache[kind] = loaded;
        return loaded;
    }
}
