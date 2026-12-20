using System.Collections.Generic;
using Godot;

namespace Bloomfall.Game.View;

/// <summary>
/// Node2D wrapper around the pure <see cref="ViewSync"/> core (ARCHITECTURE
/// §2 View/ViewSync.cs): on first sync of a view, creates its Node2D once
/// (AddChild); afterwards only sets Node.Position = RenderPosition. The
/// steady-state path allocates nothing (dictionary iteration + position set;
/// Node2D creation happens once per enemy spawn).
/// </summary>
public partial class ViewSyncNode : Node2D
{
    private readonly ViewSync _viewSync = new();

    /// <summary>The headless-testable sync core (tests drive this directly).</summary>
    public ViewSync ViewSyncCore => _viewSync;

    /// <summary>Sync views to the sim and apply positions to the scene tree.</summary>
    public void SyncViews(Bloomfall.Sim.Run run)
    {
        _viewSync.Sync(run);

        // Detach nodes of released (leaked/consumed) enemies for reuse.
        foreach (EnemyView released in _viewSync.Released)
        {
            if (released.Node is not null)
            {
                RemoveChild(released.Node);
                released.Node = null;
            }
        }

        foreach (KeyValuePair<int, EnemyView> pair in _viewSync.Views)
        {
            EnemyView view = pair.Value;
            if (view.Node is null)
            {
                Node2D node = new();
                AddChild(node);
                view.Node = node;
            }
            view.Node.Position = view.RenderPosition;
        }
    }
}