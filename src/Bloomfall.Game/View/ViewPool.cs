using System;
using System.Collections.Generic;

namespace Bloomfall.Game.View;

/// <summary>
/// Generic view pool (ARCHITECTURE §7): acquire from a free list or create via
/// the factory; release returns the instance for reuse. Reused containers, no
/// LINQ, no per-call allocation beyond the created instances themselves.
/// </summary>
public sealed class ViewPool<T> where T : class
{
    private readonly Func<T> _factory;
    private readonly Stack<T> _free = new();
    private int _totalCreated;

    public ViewPool(Func<T> factory)
    {
        _factory = factory;
    }

    /// <summary>Total instances created since pool construction (never decreases).</summary>
    public int TotalCreated => _totalCreated;

    /// <summary>Instances currently released and available for reuse.</summary>
    public int FreeCount => _free.Count;

    /// <summary>Take an instance from the free list, or create one if empty.</summary>
    public T Acquire()
    {
        if (_free.Count > 0)
            return _free.Pop();
        _totalCreated++;
        return _factory();
    }

    /// <summary>Return an instance to the pool for reuse.</summary>
    public void Release(T instance) => _free.Push(instance);
}