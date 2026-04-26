using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace McpDemo.Server.Prompts;

[McpServerPromptType]
public sealed class DemoPrompts
{
    [McpServerPrompt(Name = "triage_jira_issue"), Description("Builds a prompt for triaging a Jira issue.")]
    public static IEnumerable<ChatMessage> TriageJiraIssue(
        [Description("The Jira issue key to investigate")] string issueKey,
        [Description("The target audience for the triage note")]
        [AllowedValues("engineer", "manager", "support")]
        string audience = "engineer") =>
    [
        new(ChatRole.System, "You are helping a team triage a Jira issue from an MCP demo server."),
        new(ChatRole.User, $"Summarize issue {issueKey} for a {audience}. Call out risk, next steps, and missing information.")
    ];

    [McpServerPrompt(Name = "write_release_notes"), Description("Generates a release-notes drafting prompt.")]
    public static IEnumerable<ChatMessage> WriteReleaseNotes(
        [Description("The release name or version")] string releaseName,
        [Description("The tone for the release notes")]
        [AllowedValues("concise", "technical", "stakeholder")]
        string tone = "stakeholder") =>
    [
        new(ChatRole.System, "You draft accurate and concise software release notes."),
        new(ChatRole.User, $"Write release notes for {releaseName} in a {tone} tone. Include highlights, operational impact, and rollout notes.")
    ];

    [McpServerPrompt(Name = "analyze_slow_query"), Description("Builds a query-analysis prompt for a Postgres statement.")]
    public static IEnumerable<ChatMessage> AnalyzeSlowQuery(
        [Description("The SQL query to analyze")] string sql,
        [Description("The focus area")]
        [AllowedValues("indexes", "joins", "cardinality")]
        string focus = "indexes") =>
    [
        new(ChatRole.System, "You analyze Postgres queries and execution plans."),
        new(ChatRole.User, $"Analyze the following SQL with a focus on {focus}. Explain the likely bottlenecks and safe optimizations.\n\n{sql}")
    ];
}
