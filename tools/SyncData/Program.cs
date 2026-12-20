// SyncData — copies the canonical data/ tree into
// src/Bloomfall.Game/res/data for export builds (ARCHITECTURE §2).

string repoRoot = FindRepoRoot(AppContext.BaseDirectory);
string src = Path.Combine(repoRoot, "data");
string dest = Path.Combine(repoRoot, "src", "Bloomfall.Game", "res", "data");

if (!Directory.Exists(src))
{
    Console.Error.WriteLine($"No data dir at {src}");
    return 1;
}

Directory.CreateDirectory(dest);
foreach (string file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
{
    string target = Path.Combine(dest, Path.GetRelativePath(src, file));
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.Copy(file, target, overwrite: true);
}

Console.WriteLine($"Synced data/ → {dest}");
return 0;

static string FindRepoRoot(string start)
{
    DirectoryInfo? dir = new(start);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
        dir = dir.Parent;
    return dir?.FullName ?? start;
}