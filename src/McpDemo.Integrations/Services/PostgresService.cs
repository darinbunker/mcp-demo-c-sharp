using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using McpDemo.Integrations.Interfaces;
using McpDemo.Shared.Models;
using McpDemo.Shared.Options;
using Microsoft.Extensions.Options;
using Npgsql;

namespace McpDemo.Integrations.Services;

public sealed class PostgresService : IPostgresService
{
    private static readonly Regex SafeIdentifierPattern = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
    private readonly PostgresOptions _options;

    public PostgresService(IOptions<PostgresOptions> options)
    {
        _options = options.Value;
    }

    public async Task<IReadOnlyList<string>> GetSchemasAsync(CancellationToken cancellationToken)
    {
        if (!CanUseDatabase())
        {
            return [_options.DefaultSchema];
        }

        const string sql = """
            select schema_name
            from information_schema.schemata
            where schema_name not in ('information_schema', 'pg_catalog')
            order by schema_name
            """;

        return await ExecuteListAsync(sql, "schema_name", cancellationToken);
    }

    public async Task<IReadOnlyList<TableSummary>> ListTablesAsync(string? schema, CancellationToken cancellationToken)
    {
        if (!CanUseDatabase())
        {
            return
            [
                new TableSummary(_options.DefaultSchema, "tickets", "BASE TABLE"),
                new TableSummary(_options.DefaultSchema, "release_notes", "BASE TABLE")
            ];
        }

        const string sql = """
            select table_schema, table_name, table_type
            from information_schema.tables
            where (@schema is null or table_schema = @schema)
              and table_schema not in ('information_schema', 'pg_catalog')
            order by table_schema, table_name
            """;

        await using NpgsqlConnection connection = new(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using NpgsqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("schema", (object?)schema ?? DBNull.Value);

        List<TableSummary> tables = [];
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(new TableSummary(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2)));
        }

        return tables;
    }

    public async Task<PostgresQueryResult> RunReadonlyQueryAsync(string sql, int maxRows, CancellationToken cancellationToken)
    {
        EnsureReadonlySql(sql);

        if (!CanUseDatabase())
        {
            return new PostgresQueryResult(
                ["message", "mode"],
                [
                    new Dictionary<string, string?>
                    {
                        ["message"] = "Postgres is not configured yet. Start Docker Compose or update Postgres:ConnectionString.",
                        ["mode"] = _options.EnableMockFallback ? "mock-fallback" : "unavailable"
                    }
                ]);
        }

        await using NpgsqlConnection connection = new(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlCommand command = new(sql, connection);
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        return await ReadTabularAsync(reader, maxRows, cancellationToken);
    }

    public async Task<string> ExplainQueryAsync(string sql, CancellationToken cancellationToken)
    {
        EnsureReadonlySql(sql);

        if (!CanUseDatabase())
        {
            return "Postgres is not configured yet, so this is a mock EXPLAIN response.\nSeq Scan on demo.tickets  (cost=0.00..12.00 rows=4 width=128)";
        }

        await using NpgsqlConnection connection = new(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlCommand command = new($"EXPLAIN (FORMAT TEXT) {sql}", connection);
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<string> lines = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            lines.Add(reader.GetString(0));
        }

        return string.Join(Environment.NewLine, lines);
    }

    public async Task<PostgresQueryResult> SampleTableAsync(
        string schema,
        string table,
        int maxRows,
        CancellationToken cancellationToken)
    {
        EnsureIdentifier(schema, nameof(schema));
        EnsureIdentifier(table, nameof(table));

        string sql = $"select * from \"{schema}\".\"{table}\" limit {Math.Clamp(maxRows, 1, 100)}";
        return await RunReadonlyQueryAsync(sql, maxRows, cancellationToken);
    }

    private bool CanUseDatabase() => !string.IsNullOrWhiteSpace(_options.ConnectionString);

    private static void EnsureIdentifier(string value, string name)
    {
        if (!SafeIdentifierPattern.IsMatch(value))
        {
            throw new ArgumentException($"Invalid SQL identifier for {name}.", name);
        }
    }

    private static void EnsureReadonlySql(string sql)
    {
        string normalized = sql.TrimStart();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("SQL is required.", nameof(sql));
        }

        if (!(normalized.StartsWith("select", StringComparison.OrdinalIgnoreCase) ||
              normalized.StartsWith("with", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("Only read-only SELECT/WITH statements are allowed in this demo.");
        }
    }

    private async Task<IReadOnlyList<string>> ExecuteListAsync(
        string sql,
        string columnName,
        CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = new(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlCommand command = new(sql, connection);

        List<string> items = [];
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(reader.GetString(reader.GetOrdinal(columnName)));
        }

        return items;
    }

    private static async Task<PostgresQueryResult> ReadTabularAsync(
        DbDataReader reader,
        int maxRows,
        CancellationToken cancellationToken)
    {
        List<string> columns = Enumerable.Range(0, reader.FieldCount)
            .Select(reader.GetName)
            .ToList();

        List<IReadOnlyDictionary<string, string?>> rows = [];
        int remaining = Math.Clamp(maxRows, 1, 100);

        while (remaining-- > 0 && await reader.ReadAsync(cancellationToken))
        {
            Dictionary<string, string?> row = new(StringComparer.OrdinalIgnoreCase);
            foreach (string column in columns)
            {
                int ordinal = reader.GetOrdinal(column);
                object? value = await reader.IsDBNullAsync(ordinal, cancellationToken)
                    ? null
                    : reader.GetValue(ordinal);

                row[column] = value?.ToString();
            }

            rows.Add(row);
        }

        return new PostgresQueryResult(columns, rows);
    }
}
