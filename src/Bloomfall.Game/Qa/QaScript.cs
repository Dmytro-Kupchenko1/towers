using System;
using System.Collections.Generic;

namespace Bloomfall.Game.Qa;

/// <summary>
/// One parsed QA script action: the verb, its args (tokens after the verb),
/// and the 1-based file line number it appeared on (comments and blanks are
/// skipped but still count toward line numbers).
/// Pure core — zero Godot types (InputMapper pattern).
/// </summary>
public readonly record struct QaScriptAction(string Verb, string[] Args, int LineNumber);

/// <summary>
/// QA script parse error carrying the 1-based file line number.
/// Message format: <c>qa-script error: line N: &lt;bad line&gt;</c> + detail.
/// </summary>
public sealed class QaScriptError : Exception
{
    public int LineNumber { get; }

    public QaScriptError(int lineNumber, string message) : base(message)
    {
        LineNumber = lineNumber;
    }
}

/// <summary>
/// BACKLOG-005 (AC 1/AC 2): pure-core parser for the QA script grammar.
/// Exactly six verbs (seed/advance/place/feed/ready/dump-state); '#' comment
/// lines and blank lines are skipped; seed must be the first action
/// (default seed 1234 otherwise — Boot.cs pin). Arity (args after the verb):
/// seed=1, advance=1, place=3 (frame x y), feed=2 (tile x y), ready=0,
/// dump-state=1 (path).
/// </summary>
public static class QaScriptParser
{
    /// <summary>Default seed when the script has no seed action (Boot.cs pin).</summary>
    public const int DefaultSeed = 1234;

    private static readonly string[] AllowedVerbs =
        ["seed", "advance", "place", "feed", "ready", "dump-state"];

    /// <summary>
    /// Parse script text into actions. Throws <see cref="QaScriptError"/> with
    /// the 1-based file line number on unknown verbs, malformed arity,
    /// non-int seed/advance ticks, or a seed line after any other action.
    /// </summary>
    public static IReadOnlyList<QaScriptAction> Parse(string text)
    {
        var actions = new List<QaScriptAction>();
        string[] lines = text.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue; // comments and blanks: no actions, but line numbers count

            int lineNumber = i + 1; // 1-based file line number
            string[] tokens = line.Split(' ', '\t', StringSplitOptions.RemoveEmptyEntries);
            string verb = tokens[0];
            string[] args = tokens.Length > 1 ? tokens[1..] : Array.Empty<string>();

            if (!AllowedVerbs.Contains(verb))
                throw new QaScriptError(lineNumber,
                    $"qa-script error: line {lineNumber}: {line} — unknown verb; allowed verbs: {string.Join(", ", AllowedVerbs)}");

            int expectedArity = ArityOf(verb);
            if (args.Length != expectedArity)
                throw new QaScriptError(lineNumber,
                    $"qa-script error: line {lineNumber}: {line} — '{verb}' expects {expectedArity} arg(s), got {args.Length}; allowed verbs: {string.Join(", ", AllowedVerbs)}");

            if (verb == "seed" && !int.TryParse(args[0], out _))
                throw new QaScriptError(lineNumber,
                    $"qa-script error: line {lineNumber}: {line} — seed expects an integer");

            if (verb == "advance" && !int.TryParse(args[0], out _))
                throw new QaScriptError(lineNumber,
                    $"qa-script error: line {lineNumber}: {line} — advance expects an integer tick count");

            if (verb == "seed" && actions.Count > 0)
                throw new QaScriptError(lineNumber,
                    $"qa-script error: line {lineNumber}: {line} — seed must be the first action");

            actions.Add(new QaScriptAction(verb, args, lineNumber));
        }

        return actions;
    }

    /// <summary>
    /// Read the seed from a parsed script (parser enforces seed-first ordering).
    /// Returns <see cref="DefaultSeed"/> (1234) when the script has no seed action.
    /// </summary>
    public static int ExtractSeed(IReadOnlyList<QaScriptAction> actions)
    {
        foreach (QaScriptAction action in actions)
        {
            if (action.Verb == "seed")
                return int.Parse(action.Args[0]);
        }
        return DefaultSeed;
    }

    private static int ArityOf(string verb) => verb switch
    {
        "seed" => 1,
        "advance" => 1,
        "place" => 3,     // frame x y
        "feed" => 2,      // tile x y
        "ready" => 0,
        "dump-state" => 1, // path
        _ => throw new ArgumentOutOfRangeException(nameof(verb), verb, "not an allowed QA script verb"),
    };
}