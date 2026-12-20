using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

public class SimTests
{
    [Fact]
    public void Advance_StepsExactlyAt60Hz()
    {
        var sim = new SimType(seed: 7);
        sim.Advance(1f);
        Assert.Equal(60, sim.Tick);
    }

    [Fact]
    public void SameSeed_SameInitialState()
    {
        var a = new SimType(seed: 99);
        var b = new SimType(seed: 99);
        Assert.Equal(a.State.Phase, b.State.Phase);
        Assert.Equal(a.Tick, b.Tick);
    }

    [Fact]
    public void SameSeed_Advance_IdenticalState()
    {
        // Determinism contract (ARCHITECTURE §1.3): same seed + same inputs → identical state.
        var a = new Run(seed: 12345);
        var b = new Run(seed: 12345);
        a.Sim.Advance(0.5f);
        b.Sim.Advance(0.5f);
        Assert.Equal(a.Sim.Tick, b.Sim.Tick);
        Assert.Equal(a.Sim.State.Phase, b.Sim.State.Phase);
        Assert.Equal(a.Sim.State.Wave, b.Sim.State.Wave);
        Assert.Equal(a.Sim.State.Sap, b.Sim.State.Sap);
        Assert.Equal(a.Sim.State.Compost, b.Sim.State.Compost);
        Assert.Equal(a.Sim.State.Fertility, b.Sim.State.Fertility);
    }

    [Fact]
    public void RunState_SerializesAndRoundTrips()
    {
        // RunState must stay fully serializable (mercy checkpoints / replays, ARCHITECTURE §3).
        // M0-002: SapLevel + marching enemies must survive the round trip.
        var state = new RunState
        {
            Phase = RunPhase.Scouting, Wave = 3, Sap = 42, Compost = 7, Fertility = 0.5,
            SapLevel = 88,
        };
        state.Enemies.Add(new Enemy
        {
            Id = 1, TypeId = "cinderling", Hp = 20, LeakDamage = 2,
            SpeedTilesPerSec = 3.0f, Tile = new Vec2i(12, 3), Progress = 0.35f,
        });
        string json = JsonSerializer.Serialize(state);
        var restored = JsonSerializer.Deserialize<RunState>(json);
        Assert.NotNull(restored);
        Assert.Equal(state.Phase, restored.Phase);
        Assert.Equal(state.Wave, restored.Wave);
        Assert.Equal(state.Sap, restored.Sap);
        Assert.Equal(state.Compost, restored.Compost);
        Assert.Equal(state.Fertility, restored.Fertility);
        Assert.Equal(88, restored.SapLevel);
        Assert.Single(restored.Enemies);
        Enemy enemy = restored.Enemies[0];
        Assert.Equal(1, enemy.Id);
        Assert.Equal("cinderling", enemy.TypeId);
        Assert.Equal(20, enemy.Hp);
        Assert.Equal(2, enemy.LeakDamage);
        Assert.Equal(3.0f, enemy.SpeedTilesPerSec);
        Assert.Equal(new Vec2i(12, 3), enemy.Tile); // Vec2i record struct: positional ctor, no converters
        Assert.Equal(0.35f, enemy.Progress);
    }
}