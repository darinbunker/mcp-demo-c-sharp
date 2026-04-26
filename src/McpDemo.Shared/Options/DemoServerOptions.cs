namespace McpDemo.Shared.Options;

public sealed class DemoServerOptions
{
    public const string SectionName = "Demo";

    public string ServerName { get; set; } = "mcp-demo-csharp";

    public string PublicBaseUrl { get; set; } = "http://localhost:3001";

    public bool EnableRuntimeListChangedNotifications { get; set; } = true;

    public int DefaultMaxQueryRows { get; set; } = 10;
}
