namespace Bloomfall.StoryBoard;

/// <summary>
/// CLI host (impl-plan Cycle 5): parses `set` / `report` / `regen` and delegates
/// to the pure cores. Exit codes: 0 = success, 1 = validation/core failure,
/// 2 = usage error (unknown command, missing/unexpected args).
/// </summary>
public static class StoryBoardCli
{
    public static int Run(string[] args, string repoRoot)
    {
        if (args.Length == 0)
            return Usage();

        switch (args[0])
        {
            case "set":
                return Set(args[1..], repoRoot);
            case "report":
                return Report(args[1..], repoRoot);
            case "regen":
                return Regen(args[1..], repoRoot);
            default:
                Console.Error.WriteLine($"error: unknown command '{args[0]}'");
                return Usage();
        }
    }

    private static int Set(string[] args, string repoRoot)
    {
        // set <key> <state> [--branch <branch>] [--pr <pr>]
        if (args.Length < 2)
        {
            Console.Error.WriteLine("error: set needs <story-key> and <state>");
            return Usage();
        }
        string key = args[0];
        string state = args[1];
        string? branch = null;
        string? pr = null;

        for (int i = 2; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--branch":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("error: --branch needs a value");
                        return Usage();
                    }
                    branch = args[++i];
                    break;
                case "--pr":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("error: --pr needs a value");
                        return Usage();
                    }
                    pr = args[++i];
                    break;
                default:
                    Console.Error.WriteLine($"error: unexpected argument '{args[i]}' for set");
                    return Usage();
            }
        }
        return SetCommand.Set(repoRoot, key, state, branch, pr);
    }

    private static int Report(string[] args, string repoRoot)
    {
        if (args.Length > 0)
        {
            Console.Error.WriteLine($"error: report takes no arguments (got '{args[0]}')");
            return Usage();
        }
        Console.Write(ReportCommand.Report(repoRoot));
        return 0;
    }

    private static int Regen(string[] args, string repoRoot)
    {
        if (args.Length > 0)
        {
            Console.Error.WriteLine($"error: regen takes no arguments (got '{args[0]}')");
            return Usage();
        }
        var records = BoardStore.Load(repoRoot);
        string index = IndexGenerator.Generate(records);
        File.WriteAllText(Path.Combine(repoRoot, "PROGRESS", "INDEX.md"), index);
        Console.WriteLine($"Regenerated PROGRESS/INDEX.md from {records.Count} stories.");
        return 0;
    }

    private static int Usage()
    {
        Console.Error.WriteLine(
            "usage: storyboard <command>\n" +
            "  set <story-key> <state> [--branch <branch>] [--pr <pr>]   update a story's frontmatter + regenerate INDEX\n" +
            "  report                                                     print STATUS summary (read-only)\n" +
            "  regen                                                      regenerate PROGRESS/INDEX.md from frontmatter");
        return 2;
    }
}