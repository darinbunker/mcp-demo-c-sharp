namespace McpDemo.Shared.Options;

public sealed class PostgresOptions
{
    public const string SectionName = "Postgres";

    public string ConnectionString { get; set; } = "Host=localhost;Port=5432;Database=mcpdemo;Username=postgres;Password=postgres";

    public string DefaultSchema { get; set; } = "demo";

    public bool EnableMockFallback { get; set; } = true;
}
