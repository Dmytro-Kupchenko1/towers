using Bloomfall.Sim.Core;

namespace Bloomfall.Sim.Grid;

/// <summary>
/// Candidate branch-wall segment: two orthogonally adjacent tiles that can be
/// grown into walls (maze-TD wall set, ARCHITECTURE §3.2). Data-only here;
/// grow/prune logic is a later milestone.
/// </summary>
public readonly record struct BranchLatticeSegment(Vec2i A, Vec2i B);