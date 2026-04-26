using McpDemo.Integrations.Interfaces;
using McpDemo.Shared.Models;
using McpDemo.Shared.Options;
using Microsoft.Extensions.Options;

namespace McpDemo.Integrations.Services;

public sealed class ConfiguredJiraService : IJiraService
{
    private readonly JiraOptions _options;
    private readonly LiveJiraService _liveJiraService;
    private readonly MockJiraService _mockJiraService;

    public ConfiguredJiraService(
        IOptions<JiraOptions> options,
        LiveJiraService liveJiraService,
        MockJiraService mockJiraService)
    {
        _options = options.Value;
        _liveJiraService = liveJiraService;
        _mockJiraService = mockJiraService;
    }

    public Task<IReadOnlyList<string>> GetProjectKeysAsync(CancellationToken cancellationToken)
        => Resolve().GetProjectKeysAsync(cancellationToken);

    public Task<IReadOnlyList<JiraIssueSummary>> SearchIssuesAsync(
        string projectKey,
        string? text,
        int maxResults,
        CancellationToken cancellationToken)
        => Resolve().SearchIssuesAsync(projectKey, text, maxResults, cancellationToken);

    public Task<JiraIssueSummary?> GetIssueAsync(string issueKey, CancellationToken cancellationToken)
        => Resolve().GetIssueAsync(issueKey, cancellationToken);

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
        => Resolve().CreateIssueAsync(projectKey, summary, description, issueType, priority, labels, assigneeAccountId, parentKey, cancellationToken);

    private IJiraService Resolve()
        => string.Equals(_options.Mode, "Live", StringComparison.OrdinalIgnoreCase)
            ? _liveJiraService
            : _mockJiraService;
}
