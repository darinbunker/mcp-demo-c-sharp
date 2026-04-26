namespace McpDemo.Shared.Options;

public sealed class JiraOptions
{
    public const string SectionName = "Jira";

    public string Mode { get; set; } = "Mock";

    public string BaseUrl { get; set; } = "https://your-domain.atlassian.net";

    public string Email { get; set; } = string.Empty;

    public string ApiToken { get; set; } = string.Empty;

    public string DefaultProjectKey { get; set; } = "DEMO";
}
