using System.Collections.Generic;
using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Rot tile decals (M3a-002 Cycle 5, AC 6 / GDD §7.1; M3a-003-25d Cycle 3:
/// Node3D port): one quad per distinct <see cref="Bloomfall.Sim.RunState.RotTiles"/>
/// tile via <see cref="RotDecalLayout.Projection"/> (deduped,
/// first-occurrence order). Thin Node3D view over the sim state — read-only
/// projection, never writes RunState (ARCHITECTURE §9). Quads are pooled
/// MeshInstance3D on the XZ plane, lifted above the soil tint (plan Risk 8:
/// rot at +3, tint at +2). Textured rot patch via the guarded GroundTextures
/// cache (VIS-002 cycle 5), solid RotColor fallback on miss (GridRenderer
/// pattern); production sprites are M7-002. Wired into Boot — not
/// instantiated in headless tests (M0-003).
/// </summary>
public partial class RotTileView : Node3D
{
    private static readonly Color RotColor = new(0.38f, 0.32f, 0.14f);

    // Plan Risk 8 (z-fighting): rot decals sit above the soil tint (+2).
    private const float RotLift = 3f;

    private Bloomfall.Sim.Run? _run;
    private readonly List<MeshInstance3D> _quads = new();
    private QuadMesh _mesh = null!;
    private StandardMaterial3D _material = null!;

    /// <summary>Point at the run whose rot tiles this view draws (read-only).</summary>
    public void Setup(Bloomfall.Sim.Run run)
    {
        _run = run;
        _mesh = new QuadMesh { Size = new Vector2(ViewMath.TileSizePx, ViewMath.TileSizePx) };
        _material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            AlbedoColor = RotColor,
        };
        // VIS-002 cycle 5 (AC 4): textured rot patch through the guarded
        // GroundTextures cache; null on miss → keep the solid RotColor
        // fallback albedo (headless/missing-file safety).
        // 6c defect 1: on the texture-resolved route the albedo must be WHITE
        // so the rot_patch purple-black mean (0.188,0.133,0.220) shows
        // uncrushed — the olive-brown RotColor multiply was the warm
        // brown-olive on-screen crush (R−B +28.7, veins invisible).
        Texture2D? rotPatch = GroundTextures.Get("rot_patch");
        if (rotPatch is not null)
        {
            _material.AlbedoTexture = rotPatch;
            _material.AlbedoColor = Colors.White;
        }
    }

    /// <summary>Redraw request after a sim tick (Boot drives this): show one
    /// pooled quad per projected decal tile, hide the rest.</summary>
    public void Refresh()
    {
        Bloomfall.Sim.Run? run = _run;
        if (run is null)
            return;

        IReadOnlyList<Vec2i> decals = RotDecalLayout.Projection(run.Sim.State.RotTiles);
        while (_quads.Count < decals.Count)
        {
            MeshInstance3D quad = new() { Mesh = _mesh, MaterialOverride = _material };
            AddChild(quad);
            _quads.Add(quad);
        }
        for (int i = 0; i < _quads.Count; i++)
        {
            MeshInstance3D quad = _quads[i];
            if (i < decals.Count)
            {
                quad.Visible = true;
                quad.Transform = DecalTransform(decals[i]);
            }
            else
            {
                quad.Visible = false;
            }
        }
    }

    /// <summary>
    /// Flat-on-XZ decal transform at the tile center: −90° about X (local
    /// X→world X, local Y→world −Z, local Z→world +Y), lifted above the soil
    /// tint (M0-003 bug-1 invisible-view trap: unshaded material, cull
    /// disabled so the quad actually renders).
    /// </summary>
    private static Transform3D DecalTransform(Vec2i tile)
    {
        Vector3 origin = ViewMath.TileCenterWorld(tile);
        origin.Y = RotLift;
        Basis basis = new(
            new Vector3(1f, 0f, 0f),
            new Vector3(0f, 0f, -1f),
            new Vector3(0f, 1f, 0f));
        return new Transform3D(basis, origin);
    }
}