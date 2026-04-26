using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using McpDemo.Integrations.Interfaces;
using McpDemo.Shared;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace McpDemo.Server.Tools;

[McpServerToolType]
public sealed class DemoTools
{
    private readonly DemoRuntimeState _runtimeState;
    private readonly IJiraService _jiraService;

    public DemoTools(DemoRuntimeState runtimeState, IJiraService jiraService)
    {
        _runtimeState = runtimeState;
        _jiraService = jiraService;
    }

    [McpServerTool(Name = "demo.long_running_sync"), Description("Runs a long-running operation that emits progress and logging notifications.")]
    public async Task<string> LongRunningSync(
        [Description("The number of progress steps")] int steps,
        [Description("Delay per step in milliseconds")] int delayMs,
        IProgress<ProgressNotificationValue> progress,
        McpServer server,
        CancellationToken cancellationToken = default)
    {
        int effectiveSteps = Math.Clamp(steps, 1, 10);
        int effectiveDelay = Math.Clamp(delayMs, 50, 1_000);

        await SendLogAsync(server, LoggingLevel.Info, $"Starting long-running sync with {effectiveSteps} steps.", cancellationToken);

        for (int i = 1; i <= effectiveSteps; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(effectiveDelay, cancellationToken);
            progress.Report(new ProgressNotificationValue
            {
                Progress = i,
                Total = effectiveSteps,
                Message = $"Completed step {i} of {effectiveSteps}."
            });
        }

        await SendLogAsync(server, LoggingLevel.Info, "Long-running sync completed.", cancellationToken);
        return $"Completed {effectiveSteps} steps.";
    }

    [McpServerTool(Name = "demo.scan_roots_for_context"), Description("Requests roots from the MCP client and returns a short summary.")]
    public async Task<string> ScanRootsForContext(McpServer server, CancellationToken cancellationToken = default)
    {
        try
        {
            ListRootsResult roots = await server.RequestRootsAsync(new ListRootsRequestParams(), cancellationToken);
            if (roots.Roots.Count == 0)
            {
                return "The client reported zero roots.";
            }

            return string.Join(Environment.NewLine, roots.Roots.Select(root => $"- {root.Name ?? "(unnamed)"}: {root.Uri}"));
        }
        catch (Exception ex)
        {
            return $"The client did not satisfy roots/list: {ex.Message}";
        }
    }

    [McpServerTool(Name = "demo.summarize_issue_with_sampling"), Description("Requests client-side model sampling to summarize a Jira issue.")]
    public async Task<string> SummarizeIssueWithSampling(
        [Description("The Jira issue key")] string issueKey,
        McpServer server,
        CancellationToken cancellationToken = default)
    {
        var issue = await _jiraService.GetIssueAsync(issueKey, cancellationToken);
        if (issue is null)
        {
            return $"Issue {issueKey} was not found.";
        }

        ChatResponse response = await server.SampleAsync(
        [
            new ChatMessage(ChatRole.System, "You summarize Jira issues for demo purposes."),
            new ChatMessage(ChatRole.User, $"Summarize the following issue in 3 bullets:\n\n{DemoTextFormatter.FormatIssue(issue)}")
        ], cancellationToken: cancellationToken);

        return response.Text ?? "The client returned an empty sampling response.";
    }

    [McpServerTool(Name = "demo.collect_release_input"), Description("Requests structured user input from the client via elicitation.")]
    public async Task<string> CollectReleaseInput(McpServer server, CancellationToken cancellationToken = default)
    {
        ElicitResult result = await server.ElicitAsync(new ElicitRequestParams
        {
            Message = "Provide a few release-planning values for the MCP demo.",
            RequestedSchema = new ElicitRequestParams.RequestSchema
            {
                Properties = new Dictionary<string, ElicitRequestParams.PrimitiveSchemaDefinition>
                {
                    ["releaseName"] = new ElicitRequestParams.StringSchema
                    {
                        Description = "Release name",
                        Default = "demo-1.0.0"
                    },
                    ["changeWindowHours"] = new ElicitRequestParams.NumberSchema
                    {
                        Description = "Deployment window in hours",
                        Default = 2
                    },
                    ["notifyStakeholders"] = new ElicitRequestParams.BooleanSchema
                    {
                        Description = "Notify stakeholders?",
                        Default = true
                    },
                    ["riskLevel"] = new ElicitRequestParams.UntitledSingleSelectEnumSchema
                    {
                        Description = "Risk level",
                        Enum = ["low", "medium", "high"],
                        Default = "medium"
                    }
                }
            }
        }, cancellationToken);

        return JsonSerializer.Serialize(new
        {
            result.Action,
            accepted = result.IsAccepted,
            result.Content
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "demo.emit_list_changed_notifications"), Description("Sends tools/resources/prompts list-changed notifications and a resource-updated notification.")]
    public async Task<string> EmitListChangedNotifications(McpServer server, CancellationToken cancellationToken = default)
    {
        int newVersion = _runtimeState.BumpResourceVersion();

        await server.SendNotificationAsync(NotificationMethods.ToolListChangedNotification, new ToolListChangedNotificationParams(), cancellationToken: cancellationToken);
        await server.SendNotificationAsync(NotificationMethods.PromptListChangedNotification, new PromptListChangedNotificationParams(), cancellationToken: cancellationToken);
        await server.SendNotificationAsync(NotificationMethods.ResourceListChangedNotification, new ResourceListChangedNotificationParams(), cancellationToken: cancellationToken);
        await server.SendNotificationAsync(NotificationMethods.ResourceUpdatedNotification, new ResourceUpdatedNotificationParams
        {
            Uri = DemoUris.RuntimeStatus
        }, cancellationToken: cancellationToken);

        return $"Emitted list_changed notifications. Runtime resource version is now {newVersion}.";
    }

    [McpServerTool(Name = "demo.subscription_snapshot"), Description("Returns the current in-memory resource subscription snapshot.")]
    public string SubscriptionSnapshot()
        => JsonSerializer.Serialize(new
        {
            count = _runtimeState.Subscriptions.Count,
            uris = _runtimeState.Subscriptions.Keys.OrderBy(uri => uri).ToArray()
        }, new JsonSerializerOptions { WriteIndented = true });

    [McpServerTool(Name = "demo.who_am_i"), Description("Shows the current auth principal as seen by the MCP tool invocation.")]
    public string WhoAmI(ClaimsPrincipal user)
        => JsonSerializer.Serialize(new
        {
            authenticated = user.Identity?.IsAuthenticated ?? false,
            name = user.Identity?.Name ?? "anonymous",
            claims = user.Claims.Select(claim => new { claim.Type, claim.Value }).ToArray()
        }, new JsonSerializerOptions { WriteIndented = true });

    private Task SendLogAsync(McpServer server, LoggingLevel level, string message, CancellationToken cancellationToken)
        => server.SendNotificationAsync(NotificationMethods.LoggingMessageNotification, new LoggingMessageNotificationParams
        {
            Level = level,
            Logger = "McpDemo.Server",
            Data = JsonSerializer.SerializeToElement(new { message })
        }, cancellationToken: cancellationToken);
}
