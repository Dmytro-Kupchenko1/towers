namespace Bloomfall.Sim.Core;

/// <summary>Integer grid coordinate.</summary>
public readonly record struct Vec2i(int X, int Y)
{
    public static readonly Vec2i Zero = new(0, 0);

    public static Vec2i operator +(Vec2i a, Vec2i b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2i operator -(Vec2i a, Vec2i b) => new(a.X - b.X, a.Y - b.Y);

    public static readonly Vec2i[] Orthogonals =
    {
        new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
    };

    /// <summary>
    /// Chebyshev (king-move) distance in tiles — the single pinned metric for
    /// M1-003: thorn targeting range (`≤ rng`, data/organs.json) and corpse-pile
    /// adjacency (`≤ 1`, GDD §7.1). Pure arithmetic (+ − × ÷), no transcendentals.
    /// </summary>
    public static int ChebyshevDistance(Vec2i a, Vec2i b) =>
        Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}