namespace McpDemo.Shared.Models;

public sealed record JiraIssueSummary(
    string Key,
    string Summary,
    string Status,
    string? Assignee,
    string ProjectKey,
    string Description);
