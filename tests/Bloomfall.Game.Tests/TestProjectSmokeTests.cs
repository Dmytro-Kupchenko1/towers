using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 1 probe (impl-plan Risk 1): verifies the new net10.0 test project
/// resolves its references headlessly — transitive Bloomfall.Sim, GodotSharp
/// structs, and RunState JSON serializability (AC 6 viability, M0-002
/// knowledge note 3).
/// </summary>
public class TestProjectSmokeTests
{
    [Fact]
    public void Smoke_GodotSharpAndSimReferencesResolve()
    {
        // Transitive Bloomfall.Sim reference (via Bloomfall.Game).
        Assert.Equal(24, new MapGrid().Width);

        // GodotSharp structs usable without the engine.
        Assert.Equal(1f, new Godot.Vector2(1, 2).X);

        // RunState round-trips through JSON (mercy checkpoint / replay depend
        // on this — AC 6 proof vehicle).
        RunState state = new RunState();
        string json = JsonSerializer.Serialize(state);
        RunState? restored = JsonSerializer.Deserialize<RunState>(json);
        Assert.NotNull(restored);
        Assert.Equal(state.SapLevel, restored!.SapLevel);
        Assert.Equal(state.Wave, restored.Wave);
    }
}