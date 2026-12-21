// StoryBoard — PROGRESS story-board tool (set / report / regen).
// Thin host: finds the repo root (walks up to BLOOMFALL.sln, mirroring
// tools/SyncData/Program.cs) and delegates to StoryBoardCli.

using Bloomfall.StoryBoard;

string repoRoot = FindRepoRoot(AppContext.BaseDirectory);
return StoryBoardCli.Run(args, repoRoot);

static string FindRepoRoot(string start)
{
    DirectoryInfo? dir = new(start);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
        dir = dir.Parent;
    return dir?.FullName ?? start;
}