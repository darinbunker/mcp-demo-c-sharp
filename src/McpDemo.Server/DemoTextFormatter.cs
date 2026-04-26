using System.Text;
using System.Text.Json;
using McpDemo.Shared.Models;

namespace McpDemo.Server;

internal static class DemoTextFormatter
{
    public static string FormatIssue(JiraIssueSummary issue)
        => $"""
        Key: {issue.Key}
        Project: {issue.ProjectKey}
        Summary: {issue.Summary}
        Status: {issue.Status}
        Assignee: {issue.Assignee ?? "(unassigned)"}
        Description:
        {issue.Description}
        """;

    public static string FormatIssues(IReadOnlyList<JiraIssueSummary> issues)
    {
        if (issues.Count == 0)
        {
            return "No Jira issues matched the request.";
        }

        StringBuilder builder = new();
        foreach (JiraIssueSummary issue in issues)
        {
            builder.AppendLine($"- {issue.Key}: {issue.Summary} [{issue.Status}]");
        }

        return builder.ToString().TrimEnd();
    }

    public static string FormatTables(IReadOnlyList<TableSummary> tables)
    {
        if (tables.Count == 0)
        {
            return "No Postgres tables were found.";
        }

        StringBuilder builder = new();
        foreach (TableSummary table in tables)
        {
            builder.AppendLine($"- {table.Schema}.{table.Name} ({table.TableType})");
        }

        return builder.ToString().TrimEnd();
    }

    public static string FormatQueryResult(PostgresQueryResult result)
        => JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
}
