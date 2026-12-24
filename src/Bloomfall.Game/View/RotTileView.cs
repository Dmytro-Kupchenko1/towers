using System.Collections.Generic;
using Bloomfall.Sim.Core;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Rot tile decals (M3a-002 Cycle 5, AC 6 / GDD §7.1): one decal per distinct
/// <see cref="Bloomfall.Sim.RunState.RotTiles"/> tile via <see cref="RotDecalLayout.Projection"/>
/// (deduped, first-occurrence order). Thin Node2D drawer over the sim state —
/// read-only projection, never writes RunState (ARCHITECTURE §9). Placeholder
/// rot tint (GridRenderer pattern); production sprites are M7-002. Wired into
/// Boot in Cycle 7 — not instantiated in headless tests (M0-003).
/// </summary>
public partial class RotTileView : Node2D
{
    private static readonly Color RotColor = new(0.38f, 0.32f, 0.14f);

    private Bloomfall.Sim.Run? _run;

    /// <summary>Point at the run whose rot tiles this view draws (read-only).</summary>
    public void Setup(Bloomfall.Sim.Run run) => _run = run;

    /// <summary>Redraw request after a sim tick (Boot drives this in Cycle 7).</summary>
    public void Refresh() => QueueRedraw();

    public override void _Draw()
    {
        Bloomfall.Sim.Run? run = _run;
        if (run is null)
            return;

        IReadOnlyList<Vec2i> decals = RotDecalLayout.Projection(run.Sim.State.RotTiles);
        float size = ViewMath.TileSizePx;
        foreach (Vec2i tile in decals)
        {
            Rect2 quad = new(tile.X * size, tile.Y * size, size, size);
            DrawRect(quad, RotColor);
            DrawRect(quad, Colors.Black, false, 1f); // subtle outline (GridRenderer pattern)
        }
    }
}