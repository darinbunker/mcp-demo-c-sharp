using System.Text.Json;
using McpDemo.Shared;
using McpDemo.Shared.Options;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

var prettyJsonOptions = new JsonSerializerOptions
{
    WriteIndented = true
};

string endpoint = GetArgument(args, "--endpoint") ?? "http://localhost:3001/mcp";
string stepArg = GetArgument(args, "--step") ?? "1";
bool useStdio = args.Contains("--stdio", StringComparer.OrdinalIgnoreCase);

IClientTransport transport = useStdio
    ? new StdioClientTransport(new StdioClientTransportOptions
    {
        Command = "dotnet",
        Arguments = ["run", "--project", "src/McpDemo.Server", "--", "--stdio"]
    })
    : new HttpClientTransport(new HttpClientTransportOptions
    {
        Endpoint = new Uri(endpoint),
        TransportMode = HttpTransportMode.StreamableHttp
    });

McpClientOptions options = new()
{
    ClientInfo = new Implementation { Name = "mcp-demo-client-harness", Version = "1.0.0" },
    Capabilities = new ClientCapabilities
    {
        Roots = new RootsCapability { ListChanged = true },
        Sampling = new SamplingCapability(),
        Elicitation = new ElicitationCapability { Form = new FormElicitationCapability() }
    },
    Handlers = new McpClientHandlers
    {
        RootsHandler = (_, _) => ValueTask.FromResult(new ListRootsResult
        {
            Roots = [new Root { Uri = "file:///Users/darinbunker/Documents/projects/mcp-demo", Name = "mcp-demo workspace" }]
        }),
        SamplingHandler = (request, _, _) =>
        {
            string prompt = request?.Messages?.LastOrDefault()?.Content?.ToString() ?? "No prompt";
            return ValueTask.FromResult(new CreateMessageResult
            {
                Model = "demo-harness-model",
                Role = Role.Assistant,
                Content = [new TextContentBlock { Text = $"Sampled by harness for: {prompt}" }]
            });
        },
        ElicitationHandler = (request, _) =>
        {
            return ValueTask.FromResult(new ElicitResult
            {
                Action = "accept",
                Content = new Dictionary<string, JsonElement> { ["releaseName"] = JsonSerializer.SerializeToElement("demo-1.0.0") }
            });
        },
        NotificationHandlers = new Dictionary<string, Func<JsonRpcNotification, CancellationToken, ValueTask>>
        {
            [NotificationMethods.LoggingMessageNotification] = (n, _) => { Console.WriteLine($"[Log]: {n.Method}"); return ValueTask.CompletedTask; }
        }
    }
};

await using McpClient client = await McpClient.CreateAsync(transport, options);

Console.WriteLine($"\n>>> MCP LEARNING STEP: {stepArg} <<<\n");

switch (stepArg)
{
    case "1":
        await DoDiscoveryAsync(client);
        break;
    case "2":
        await DoResourcesAndPromptsAsync(client);
        break;
    case "3":
        await DoToolsAsync(client);
        break;
    case "4":
        await DoAdvancedAsync(client);
        break;
    case "5":
        await DoServerToClientAsync(client);
        break;
    default:
        Console.WriteLine("Unknown step. Use 1 through 5.");
        break;
}

async Task DoDiscoveryAsync(McpClient client)
{
    Console.WriteLine("--- Protocol Discovery ---");
    Console.WriteLine("This step shows how a client 'greets' a server and asks what it is capable of.");

    await client.PingAsync();
    Console.WriteLine("- Ping successful.");

    var tools = await client.ListToolsAsync();
    Console.WriteLine($"- Tools found: {tools.Count}");

    var resources = await client.ListResourcesAsync();
    Console.WriteLine($"- Resources found: {resources.Count}");

    var prompts = await client.ListPromptsAsync();
    Console.WriteLine($"- Prompts found: {prompts.Count}");
}

async Task DoResourcesAndPromptsAsync(McpClient client)
{
    Console.WriteLine("--- Resources & Prompts ---");
    Console.WriteLine("This step shows how to read data (Resources) and get instructions (Prompts).");

    Console.WriteLine("\n[Reading static resource: Runbook]");
    var resource = await client.ReadResourceAsync(DemoUris.QuickstartRunbook);
    Console.WriteLine(JsonSerializer.Serialize(resource, prettyJsonOptions));

    Console.WriteLine("\n[Fetching instruction prompt: Triage]");
    var prompt = await client.GetPromptAsync("triage_jira_issue", new Dictionary<string, object?> { ["issueKey"] = "DEMO-101" });
    Console.WriteLine(JsonSerializer.Serialize(prompt, prettyJsonOptions));
}

async Task DoToolsAsync(McpClient client)
{
    Console.WriteLine("--- Tools ---");
    Console.WriteLine("This step allows the client to perform actions on the server.");

    Console.WriteLine("\n[Executing tool: jira.search_issues]");
    var result = await client.CallToolAsync("jira.search_issues", new Dictionary<string, object?> { ["projectKey"] = "CDJ", ["text"] = "Wizard" });
    Console.WriteLine(JsonSerializer.Serialize(result, prettyJsonOptions));
}

async Task DoAdvancedAsync(McpClient client)
{
    Console.WriteLine("--- Advanced: Progress & Subscriptions ---");

    Console.WriteLine("\n[Subscribing to a resource]");
    await using var subscription = await client.SubscribeToResourceAsync(DemoUris.RuntimeStatus, (n, _) =>
    {
        Console.WriteLine($"!!! Resource Update Notification: {n.Uri}");
        return ValueTask.CompletedTask;
    });

    Console.WriteLine("\n[Running long-running tool with Progress reporting]");
    var progress = new Progress<ProgressNotificationValue>(p => Console.WriteLine($"   Progress: {p.Progress}/{p.Total} - {p.Message}"));
    await client.CallToolAsync("demo.long_running_sync", new Dictionary<string, object?> { ["steps"] = 3, ["delayMs"] = 200 }, progress);

    Console.WriteLine("\n[Triggering an update to the subscribed resource]");
    await client.CallToolAsync("demo.emit_list_changed_notifications");
}

async Task DoServerToClientAsync(McpClient client)
{
    Console.WriteLine("--- Advanced: Server-to-Client Requests ---");
    Console.WriteLine("This is the most powerful part of MCP: the server calling back to the client for context.");

    Console.WriteLine("\n[1. Roots Request: Server asking for workspace context]");
    await client.CallToolAsync("demo.scan_roots_for_context");

    Console.WriteLine("\n[2. Sampling Request: Server asking client's LLM to help]");
    await client.CallToolAsync("demo.summarize_issue_with_sampling", new Dictionary<string, object?> { ["issueKey"] = "DEMO-101" });

    Console.WriteLine("\n[3. Elicitation Request: Server asking for user input]");
    await client.CallToolAsync("demo.collect_release_input");
}

string? GetArgument(string[] args, string name)
{
    foreach (string arg in args)
    {
        if (arg.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase)) return arg[(name.Length + 1)..];
    }
    return null;
}
