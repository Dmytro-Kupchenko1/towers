using Bloomfall.Game.View;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// Cycle 3: generic view pool with observable reuse (AC 2 — pooled views for
/// enemies, count never grows). Pure bookkeeping; no Godot types.
/// </summary>
public class ViewPoolTests
{
    private sealed class CountedThing
    {
        public int InstanceId { get; init; }
    }

    [Fact]
    public void Acquire_Release_Reacquire_ReusesInstances()
    {
        int created = 0;
        ViewPool<CountedThing> pool = new(() => { created++; return new CountedThing(); });

        CountedThing a = pool.Acquire();
        CountedThing b = pool.Acquire();
        CountedThing c = pool.Acquire();
        Assert.Equal(3, created);
        Assert.Equal(3, pool.TotalCreated);
        Assert.Equal(0, pool.FreeCount);

        pool.Release(a);
        pool.Release(b);
        pool.Release(c);
        Assert.Equal(3, pool.FreeCount);

        // Re-acquire: same instances by reference, no new creations.
        CountedThing ra = pool.Acquire();
        CountedThing rb = pool.Acquire();
        Assert.Equal(3, created);
        Assert.Equal(3, pool.TotalCreated);
        Assert.Contains(ra, new[] { a, b, c });
        Assert.Contains(rb, new[] { a, b, c });
        Assert.NotSame(ra, rb);
    }

    [Fact]
    public void TotalCreated_NeverExceedsMaxConcurrent()
    {
        int created = 0;
        ViewPool<CountedThing> pool = new(() => { created++; return new CountedThing(); });

        // 10 interleaved cycles, at most 3 concurrent: total stays 3.
        for (int cycle = 0; cycle < 10; cycle++)
        {
            CountedThing x = pool.Acquire();
            CountedThing y = pool.Acquire();
            CountedThing z = pool.Acquire();
            Assert.Equal(3, pool.TotalCreated);
            pool.Release(x);
            pool.Release(y);
            pool.Release(z);
            Assert.Equal(3, pool.TotalCreated);
        }
        Assert.Equal(3, created);
        Assert.Equal(3, pool.TotalCreated);
        Assert.Equal(3, pool.FreeCount);
    }
}