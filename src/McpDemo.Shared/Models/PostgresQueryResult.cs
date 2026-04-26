namespace McpDemo.Shared.Models;

public sealed record PostgresQueryResult(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, string?>> Rows);
