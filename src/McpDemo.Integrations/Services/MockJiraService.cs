using McpDemo.Integrations.Interfaces;
using McpDemo.Shared.Models;
using McpDemo.Shared.Options;
using Microsoft.Extensions.Options;

namespace McpDemo.Integrations.Services;

public sealed class MockJiraService : IJiraService
{
    private readonly JiraOptions _options;
    private readonly List<JiraIssueSummary> _issues;

    public MockJiraService(IOptions<JiraOptions> options)
    {
        _options = options.Value;
        _issues =
        [
            new JiraIssueSummary(
                "DEMO-101",
                "Add sampling walkthrough",
                "In Progress",
                "Avery Chen",
                "DEMO",
                "Document how the server requests client-side model sampling."),
            new JiraIssueSummary(
                "DEMO-102",
                "Seed Postgres with demo data",
                "To Do",
                "Jordan Rivera",
                "DEMO",
                "Create a schema and a handful of rows for resource and tool examples."),
            new JiraIssueSummary(
                "OPS-17",
                "Review Keycloak compose profile",
                "Done",
                "Taylor Brooks",
                "OPS",
                "Confirm the local auth walkthrough works with the provided realm import.")
        ];
    }

    public Task<IReadOnlyList<string>> GetProjectKeysAsync(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<string>>(["DEMO", "OPS", _options.DefaultProjectKey]);

    public Task<IReadOnlyList<JiraIssueSummary>> SearchIssuesAsync(
        string projectKey,
        string? text,
        int maxResults,
        CancellationToken cancellationToken)
    {
        IEnumerable<JiraIssueSummary> results = _issues
            .Where(issue => string.Equals(issue.ProjectKey, projectKey, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(text))
        {
            results = results.Where(issue =>
                issue.Summary.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                issue.Description.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                issue.Key.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult<IReadOnlyList<JiraIssueSummary>>(results.Take(maxResults).ToList());
    }

    public Task<JiraIssueSummary?> GetIssueAsync(string issueKey, CancellationToken cancellationToken)
        => Task.FromResult(_issues.FirstOrDefault(issue =>
            string.Equals(issue.Key, issueKey, StringComparison.OrdinalIgnoreCase)));

    public Task<JiraIssueSummary> CreateIssueAsync(
        string projectKey,
        string summary,
        string description,
        string issueType = "Task",
        string? priority = null,
        string[]? labels = null,
        string? assigneeAccountId = null,
        string? parentKey = null,
        CancellationToken cancellationToken = default)
    {
        string normalizedProjectKey = projectKey.Trim().ToUpperInvariant();
        string key = $"{normalizedProjectKey}-{_issues.Count(issue => issue.ProjectKey == normalizedProjectKey) + 101}";
        JiraIssueSummary created = new(
            key,
            summary.Trim(),
            "To Do",
            "Demo User",
            normalizedProjectKey,
            description.Trim());

        _issues.Insert(0, created);
        return Task.FromResult(created);
    }
}
