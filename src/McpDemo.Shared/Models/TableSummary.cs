namespace McpDemo.Shared.Models;

public sealed record TableSummary(
    string Schema,
    string Name,
    string TableType);
