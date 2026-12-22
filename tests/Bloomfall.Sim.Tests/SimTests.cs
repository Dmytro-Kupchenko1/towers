using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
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
        // M3-001: the clock only runs during Combat — arm the phase first.
        sim.BeginWave();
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
        Assert.Equal(a.Sim.State.Sap.Amount, b.Sim.State.Sap.Amount);
        Assert.Equal(a.Sim.State.Compost.Amount, b.Sim.State.Compost.Amount);
        Assert.Equal(a.Sim.State.Fertility.Value, b.Sim.State.Fertility.Value);
    }

    [Fact]
    public void RunState_SerializesAndRoundTrips()
    {
        // RunState must stay fully serializable (mercy checkpoints / replays, ARCHITECTURE §3).
        // M0-002: SapLevel + marching enemies must survive the round trip.
        // M1-001: wallets/meter are owned objects — amounts/values must survive too.
        var state = new RunState
        {
            Phase = RunPhase.Scouting, Wave = 3,
            Sap = new SapWallet { Amount = 42 },
            Compost = new CompostWallet { Amount = 7 },
            Fertility = new FertilityMeter { Value = 0.5 },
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
        Assert.Equal(42, restored.Sap.Amount);
        Assert.Equal(7, restored.Compost.Amount);
        Assert.Equal(0.5, restored.Fertility.Value);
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