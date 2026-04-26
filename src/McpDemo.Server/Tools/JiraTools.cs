using System.ComponentModel;
using McpDemo.Integrations.Interfaces;
using ModelContextProtocol.Server;

namespace McpDemo.Server.Tools;

[McpServerToolType]
public sealed class JiraTools
{
    private readonly IJiraService _jiraService;

    public JiraTools(IJiraService jiraService)
    {
        _jiraService = jiraService;
    }

    [McpServerTool(Name = "jira.search_issues"), Description("Searches Jira issues by project and optional text query.")]
    public async Task<string> SearchIssues(
        [Description("The Jira project key")] string projectKey,
        [Description("Optional free-text search query")] string? text = null,
        [Description("Maximum results to return")] int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        var issues = await _jiraService.SearchIssuesAsync(projectKey, text, Math.Clamp(maxResults, 1, 20), cancellationToken);
        return DemoTextFormatter.FormatIssues(issues);
    }

    [McpServerTool(Name = "jira.get_issue"), Description("Gets a single Jira issue by key.")]
    public async Task<string> GetIssue(
        [Description("The Jira issue key")] string issueKey,
        CancellationToken cancellationToken = default)
    {
        var issue = await _jiraService.GetIssueAsync(issueKey, cancellationToken);
        return issue is null ? $"Issue {issueKey} was not found." : DemoTextFormatter.FormatIssue(issue);
    }

    [McpServerTool(Name = "jira.create_issue"), Description("Create a detailed Jira issue with comprehensive formatting. Description supports markdown (headings, bullets, code).")]
    public async Task<string> CreateIssue(
        [Description("The Jira project key (e.g., 'CDJ')")] string projectKey,
        [Description("Brief summary/title of the issue")] string summary,
        [Description("Detailed description of the issue (supports Markdown like ##, -, and ```code```)")] string description,
        [Description("The type of the issue (e.g., 'Bug', 'Task', 'Story'). Defaults to 'Task'.")] string issueType = "Task",
        [Description("Priority level (e.g., 'High', 'Medium', 'Low')")] string? priority = null,
        [Description("List of labels to apply")] string[]? labels = null,
        [Description("Jira Account ID of the person to assign the issue to")] string? assigneeAccountId = null,
        [Description("Parent issue key if this is a subtask")] string? parentKey = null,
        CancellationToken cancellationToken = default)
    {
        var issue = await _jiraService.CreateIssueAsync(
            projectKey, 
            summary, 
            description, 
            issueType, 
            priority, 
            labels, 
            assigneeAccountId, 
            parentKey, 
            cancellationToken);
            
        return $"Successfully created {issueType} {issue.Key} in project {issue.ProjectKey}.";
    }
}
