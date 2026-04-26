using McpDemo.Shared.Models;

namespace McpDemo.Integrations.Interfaces;

public interface IPostgresService
{
    Task<IReadOnlyList<string>> GetSchemasAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<TableSummary>> ListTablesAsync(string? schema, CancellationToken cancellationToken);

    Task<PostgresQueryResult> RunReadonlyQueryAsync(string sql, int maxRows, CancellationToken cancellationToken);

    Task<string> ExplainQueryAsync(string sql, CancellationToken cancellationToken);

    Task<PostgresQueryResult> SampleTableAsync(
        string schema,
        string table,
        int maxRows,
        CancellationToken cancellationToken);
}
