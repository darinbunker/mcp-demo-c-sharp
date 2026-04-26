using McpDemo.Shared.Models;

namespace McpDemo.Integrations.Interfaces;

public interface IJiraService
{
    Task<IReadOnlyList<string>> GetProjectKeysAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<JiraIssueSummary>> SearchIssuesAsync(
        string projectKey,
        string? text,
        int maxResults,
        CancellationToken cancellationToken);

    Task<JiraIssueSummary?> GetIssueAsync(string issueKey, CancellationToken cancellationToken);

    Task<JiraIssueSummary> CreateIssueAsync(
        string projectKey,
        string summary,
        string description,
        string issueType = "Task",
        string? priority = null,
        string[]? labels = null,
        string? assigneeAccountId = null,
        string? parentKey = null,
        CancellationToken cancellationToken = default);
}
