namespace Bloomfall.Sim.Core;

/// <summary>
/// Minimal typed pub/sub bus. The sim publishes events (wave started,
/// organism went Feral, dream fired...); the view/UI subscribes.
/// Plain C# only — no Godot types cross this boundary.
/// </summary>
public sealed class EventBus<TPayload>
{
    private readonly List<Action<TPayload>> _subscribers = new();

    public void Subscribe(Action<TPayload> handler) => _subscribers.Add(handler);

    public void Publish(TPayload payload)
    {
        foreach (var handler in _subscribers)
            handler(payload);
    }
}