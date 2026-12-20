// BalanceExport — §15 deliverable: dumps economy numbers to CSV
// for the verifiable economy spreadsheet (GDD §15). Stub.
//
// Usage: dotnet run --project tools/BalanceExport -- [out.csv]

string outPath = args.Length > 0 ? args[0] : "balance.csv";

using var writer = new StreamWriter(outPath);
await writer.WriteLineAsync("metric,value");
// TODO: load data/fertility.json, frames.json, waves/* and emit the full sheet.

Console.WriteLine($"Wrote {outPath}");