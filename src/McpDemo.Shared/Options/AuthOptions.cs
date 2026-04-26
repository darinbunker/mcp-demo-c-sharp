namespace McpDemo.Shared.Options;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public bool Enabled { get; set; }

    public string Authority { get; set; } = "http://localhost:8080/realms/mcp-demo";

    public string Audience { get; set; } = "mcp-demo-server";

    public string RequiredScope { get; set; } = "mcp.demo";
}
