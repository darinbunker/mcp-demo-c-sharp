using System.ComponentModel;
using McpDemo.Integrations.Interfaces;
using McpDemo.Shared.Options;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace McpDemo.Server.Tools;

[McpServerToolType]
public sealed class PostgresTools
{
    private readonly DemoServerOptions _demoOptions;
    private readonly IPostgresService _postgresService;

    public PostgresTools(IPostgresService postgresService, IOptions<DemoServerOptions> demoOptions)
    {
        _postgresService = postgresService;
        _demoOptions = demoOptions.Value;
    }

    [McpServerTool(Name = "db.list_tables"), Description("Lists Postgres tables, optionally limited to one schema.")]
    public async Task<string> ListTables(
        [Description("Optional schema filter")] string? schema,
        CancellationToken cancellationToken = default)
    {
        var tables = await _postgresService.ListTablesAsync(schema, cancellationToken);
        return DemoTextFormatter.FormatTables(tables);
    }

    [McpServerTool(Name = "db.run_readonly_query"), Description("Runs a read-only SQL query against Postgres. Only SELECT/CTE statements are allowed.")]
    public async Task<string> RunReadonlyQuery(
        [Description("A SELECT or WITH query")] string sql,
        [Description("Maximum rows to include in the response")] int maxRows = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _postgresService.RunReadonlyQueryAsync(sql, Math.Clamp(maxRows, 1, _demoOptions.DefaultMaxQueryRows), cancellationToken);
        return DemoTextFormatter.FormatQueryResult(result);
    }

    [McpServerTool(Name = "db.explain_query"), Description("Runs EXPLAIN on a read-only SQL statement.")]
    public Task<string> ExplainQuery(
        [Description("A SELECT or WITH query")] string sql,
        CancellationToken cancellationToken = default)
        => _postgresService.ExplainQueryAsync(sql, cancellationToken);
}
