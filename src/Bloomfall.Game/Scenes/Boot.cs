using Godot;
using Bloomfall.Sim;

namespace Bloomfall.Game.Scenes;

/// <summary>
/// Boot scene: constructs the seeded run and drives the sim from _Process.
/// The sim steps at a fixed 60 Hz internally; rendering interpolates.
/// </summary>
public partial class Boot : Node2D
{
    private Run _run = null!;

    public override void _Ready()
    {
        _run = new Run(seed: 1234);
        GD.Print($"Bloomfall boot — run seeded, phase={_run.Sim.Phase}");
    }

    public override void _Process(double delta) => _run.Sim.Advance((float)delta);
}