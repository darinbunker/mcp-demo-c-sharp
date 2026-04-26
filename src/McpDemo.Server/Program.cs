using McpDemo.Integrations.Interfaces;
using McpDemo.Integrations.Services;
using McpDemo.Server;
using McpDemo.Server.Prompts;
using McpDemo.Server.Resources;
using McpDemo.Server.Tools;
using McpDemo.Shared.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

if (args.Contains("--stdio", StringComparer.OrdinalIgnoreCase))
{
    await RunStdioAsync(args);
    return;
}

await RunHttpAsync(args);
return;

async Task RunHttpAsync(string[] args)
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    ConfigureCommonServices(builder.Services, builder.Configuration);

    IMcpServerBuilder mcpServerBuilder = builder.Services.AddMcpServer();
    ConfigureMcp(mcpServerBuilder.WithHttpTransport().AddAuthorizationFilters());

    WebApplication app = builder.Build();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapGet("/", () => Results.Text("MCP demo server is running. Connect to /mcp with an MCP client or Inspector."));
    app.MapGet("/health", () => Results.Text("ok"));

    var mcpEndpoint = app.MapMcp("/mcp");
    if (builder.Configuration.GetSection(AuthOptions.SectionName).GetValue<bool>(nameof(AuthOptions.Enabled)))
    {
        mcpEndpoint.RequireAuthorization("McpUser");
    }

    string url = builder.Configuration.GetSection(DemoServerOptions.SectionName).GetValue(nameof(DemoServerOptions.PublicBaseUrl), "http://localhost:3001")!;
    await app.RunAsync(url);
}

async Task RunStdioAsync(string[] args)
{
    HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
    ConfigureCommonServices(builder.Services, builder.Configuration);

    IMcpServerBuilder mcpServerBuilder = builder.Services.AddMcpServer();
    ConfigureMcp(mcpServerBuilder.WithStdioServerTransport());

    using IHost host = builder.Build();
    await host.RunAsync();
}

void ConfigureCommonServices(IServiceCollection services, IConfiguration configuration)
{
    services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));
    services.Configure<DemoServerOptions>(configuration.GetSection(DemoServerOptions.SectionName));
    services.Configure<JiraOptions>(configuration.GetSection(JiraOptions.SectionName));
    services.Configure<PostgresOptions>(configuration.GetSection(PostgresOptions.SectionName));

    services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            AuthOptions auth = configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
            options.Authority = auth.Authority;
            options.Audience = auth.Audience;
            options.RequireHttpsMetadata = false;
        });

    services.AddAuthorization(options =>
    {
        options.AddPolicy("McpUser", policy => policy.RequireAuthenticatedUser());
    });

    services.AddHttpClient<LiveJiraService>();
    services.AddSingleton<MockJiraService>();
    services.AddSingleton<ConfiguredJiraService>();
    services.AddSingleton<IJiraService>(serviceProvider => serviceProvider.GetRequiredService<ConfiguredJiraService>());
    services.AddSingleton<IPostgresService, PostgresService>();
    services.AddSingleton<DemoRuntimeState>();
}

void ConfigureMcp(IMcpServerBuilder builder)
{
    builder
        .WithTools<JiraTools>()
        .WithTools<PostgresTools>()
        .WithTools<DemoTools>()
        .WithResources<DemoResources>()
        .WithPrompts<DemoPrompts>()
        .WithSetLoggingLevelHandler((context, cancellationToken) =>
        {
            DemoRuntimeState runtimeState = context.Services!.GetRequiredService<DemoRuntimeState>();
            runtimeState.SetLoggingLevel(context.Params?.Level ?? LoggingLevel.Info);
            return ValueTask.FromResult(new EmptyResult());
        })
        .WithSubscribeToResourcesHandler((context, cancellationToken) =>
        {
            DemoRuntimeState runtimeState = context.Services!.GetRequiredService<DemoRuntimeState>();
            if (!string.IsNullOrWhiteSpace(context.Params?.Uri))
            {
                runtimeState.Subscribe(context.Params.Uri);
            }

            return ValueTask.FromResult(new EmptyResult());
        })
        .WithUnsubscribeFromResourcesHandler((context, cancellationToken) =>
        {
            DemoRuntimeState runtimeState = context.Services!.GetRequiredService<DemoRuntimeState>();
            if (!string.IsNullOrWhiteSpace(context.Params?.Uri))
            {
                runtimeState.Unsubscribe(context.Params.Uri);
            }

            return ValueTask.FromResult(new EmptyResult());
        })
        .WithCompleteHandler(async (context, cancellationToken) =>
        {
            if (context.Params is null)
            {
                return new CompleteResult();
            }

            IJiraService jiraService = context.Services!.GetRequiredService<IJiraService>();
            IPostgresService postgresService = context.Services.GetRequiredService<IPostgresService>();
            string prefix = context.Params.Argument?.Value ?? string.Empty;

            if (context.Params.Ref is PromptReference promptReference)
            {
                IReadOnlyList<string> values = promptReference.Name switch
                {
                    "triage_jira_issue" => await jiraService.GetProjectKeysAsync(cancellationToken),
                    "write_release_notes" => ["concise", "technical", "stakeholder"],
                    "analyze_slow_query" => await postgresService.GetSchemasAsync(cancellationToken),
                    _ => []
                };

                return DemoCompletion.FromValues(values, prefix);
            }

            if (context.Params.Ref is ResourceTemplateReference resourceReference)
            {
                if (resourceReference.Uri.Contains("jira://project/", StringComparison.OrdinalIgnoreCase))
                {
                    return DemoCompletion.FromValues(await jiraService.GetProjectKeysAsync(cancellationToken), prefix);
                }

                if (resourceReference.Uri.Contains("postgres://schema/", StringComparison.OrdinalIgnoreCase))
                {
                    return DemoCompletion.FromValues(await postgresService.GetSchemasAsync(cancellationToken), prefix);
                }
            }

            return new CompleteResult();
        })
        .WithRequestFilters(requestFilters =>
        {
            requestFilters.AddListToolsFilter(next => async (context, cancellationToken) =>
            {
                ILoggerFactory loggerFactory = context.Services?.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
                ILogger logger = loggerFactory.CreateLogger("McpDemo.ListTools");
                logger.LogInformation("Handling tools/list request.");
                ListToolsResult result = await next(context, cancellationToken);
                logger.LogInformation("Returning {Count} tools.", result.Tools?.Count ?? 0);
                return result;
            });

            requestFilters.AddCallToolFilter(next => async (context, cancellationToken) =>
            {
                ILoggerFactory loggerFactory = context.Services?.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
                ILogger logger = loggerFactory.CreateLogger("McpDemo.CallTool");
                logger.LogInformation("Handling tools/call for {ToolName}.", context.Params?.Name);
                return await next(context, cancellationToken);
            });
        });
}

public partial class Program;
