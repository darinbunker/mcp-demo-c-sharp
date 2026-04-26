using System.ComponentModel;
using System.Text.Json;
using McpDemo.Integrations.Interfaces;
using McpDemo.Shared;
using McpDemo.Shared.Options;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace McpDemo.Server.Resources;

[McpServerResourceType]
public sealed class DemoResources
{
    private readonly DemoRuntimeState _runtimeState;
    private readonly DemoServerOptions _demoOptions;
    private readonly IJiraService _jiraService;
    private readonly IPostgresService _postgresService;

    public DemoResources(
        DemoRuntimeState runtimeState,
        IOptions<DemoServerOptions> demoOptions,
        IJiraService jiraService,
        IPostgresService postgresService)
    {
        _runtimeState = runtimeState;
        _demoOptions = demoOptions.Value;
        _jiraService = jiraService;
        _postgresService = postgresService;
    }

    [McpServerResource(UriTemplate = DemoUris.QuickstartRunbook, Name = "Quickstart Runbook", MimeType = "text/markdown")]
    [Description("Returns a short quickstart resource for the demo server.")]
    public string QuickstartRunbook()
        => """
        1. Start Postgres with `docker compose -f infra/docker-compose.yml up -d postgres`.
        2. Run the server with `dotnet run --project src/McpDemo.Server`.
        3. Connect MCP Inspector or the client harness to `http://localhost:3001/mcp`.
        4. Try `jira.search_issues`, `db.list_tables`, `prompts/get`, and `resources/read`.
        5. Run the harness demo to exercise roots, sampling, and elicitation.
        """;

    [McpServerResource(UriTemplate = DemoUris.RuntimeStatus, Name = "Runtime Status", MimeType = "application/json")]
    [Description("Returns runtime state for the MCP demo server.")]
    public string RuntimeStatus()
        => JsonSerializer.Serialize(new
        {
            _demoOptions.ServerName,
            _runtimeState.ResourceVersion,
            _runtimeState.CurrentLoggingLevel,
            subscriptions = _runtimeState.Subscriptions.Keys.OrderBy(value => value).ToArray()
        }, new JsonSerializerOptions { WriteIndented = true });

    [McpServerResource(UriTemplate = DemoUris.JiraIssueTemplate, Name = "Jira Issue Resource", MimeType = "text/plain")]
    [Description("Reads a Jira issue as a text resource.")]
    public async Task<string> JiraIssue(
        [Description("The Jira issue key")] string key,
        CancellationToken cancellationToken)
    {
        var issue = await _jiraService.GetIssueAsync(key, cancellationToken);
        return issue is null
            ? $"Jira issue {key} was not found."
            : DemoTextFormatter.FormatIssue(issue);
    }

    [McpServerResource(UriTemplate = DemoUris.JiraProjectSummaryTemplate, Name = "Jira Project Summary", MimeType = "application/json")]
    [Description("Returns a small summary of issues in a Jira project.")]
    public async Task<string> JiraProjectSummary(
        [Description("The Jira project key")] string projectKey,
        CancellationToken cancellationToken)
    {
        var issues = await _jiraService.SearchIssuesAsync(projectKey, null, 10, cancellationToken);
        return JsonSerializer.Serialize(new
        {
            projectKey = projectKey.ToUpperInvariant(),
            issueCount = issues.Count,
            issues = issues.Select(issue => new { issue.Key, issue.Summary, issue.Status })
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerResource(UriTemplate = DemoUris.PostgresSchemaTemplate, Name = "Postgres Schema Resource", MimeType = "application/json")]
    [Description("Reads table metadata for a Postgres schema.")]
    public async Task<string> PostgresSchema(
        [Description("The Postgres schema name")] string schema,
        CancellationToken cancellationToken)
    {
        var tables = await _postgresService.ListTablesAsync(schema, cancellationToken);
        return DemoTextFormatter.FormatTables(tables);
    }

    [McpServerResource(UriTemplate = DemoUris.PostgresTableTemplate, Name = "Postgres Table Resource", MimeType = "application/json")]
    [Description("Reads a sample of rows from a Postgres table.")]
    public async Task<string> PostgresTable(
        [Description("The Postgres schema name")] string schema,
        [Description("The Postgres table name")] string table,
        CancellationToken cancellationToken)
    {
        var result = await _postgresService.SampleTableAsync(schema, table, 5, cancellationToken);
        return DemoTextFormatter.FormatQueryResult(result);
    }
}
