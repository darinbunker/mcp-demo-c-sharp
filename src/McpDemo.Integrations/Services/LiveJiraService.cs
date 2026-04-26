using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using McpDemo.Integrations.Interfaces;
using McpDemo.Shared.Models;
using McpDemo.Shared.Options;
using Microsoft.Extensions.Options;

namespace McpDemo.Integrations.Services;

public sealed class LiveJiraService : IJiraService
{
    private readonly HttpClient _httpClient;
    private readonly JiraOptions _options;

    public LiveJiraService(HttpClient httpClient, IOptions<JiraOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;

        string authToken = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.Email}:{_options.ApiToken}"));
        _httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authToken);
        _httpClient.DefaultRequestHeaders.Accept.Clear();
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<IReadOnlyList<string>> GetProjectKeysAsync(CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync("rest/api/3/project/search", cancellationToken);
        response.EnsureSuccessStatusCode();

        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return json.RootElement.GetProperty("values")
            .EnumerateArray()
            .Select(project => project.GetProperty("key").GetString())
            .OfType<string>()
            .OrderBy(key => key)
            .ToList();
    }

    public async Task<IReadOnlyList<JiraIssueSummary>> SearchIssuesAsync(
        string projectKey,
        string? text,
        int maxResults,
        CancellationToken cancellationToken)
    {
        string jql = $"project = {projectKey}";
        if (!string.IsNullOrWhiteSpace(text))
        {
            string escaped = text.Replace("\"", "\\\"", StringComparison.Ordinal);
            jql += $" AND text ~ \"{escaped}\"";
        }

        object body = new
        {
            jql,
            maxResults,
            fields = new[] { "summary", "status", "assignee", "description", "project" }
        };

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "rest/api/3/search/jql",
            body,
            cancellationToken);
        response.EnsureSuccessStatusCode();

        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return json.RootElement.GetProperty("issues")
            .EnumerateArray()
            .Select(MapIssue)
            .ToList();
    }

    public async Task<JiraIssueSummary?> GetIssueAsync(string issueKey, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(
            $"rest/api/3/issue/{issueKey}?fields=summary,status,assignee,description,project",
            cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return MapIssue(json.RootElement);
    }

    public async Task<JiraIssueSummary> CreateIssueAsync(
        string projectKey,
        string summary,
        string description,
        string issueType = "Task",
        string? priority = null,
        string[]? labels = null,
        string? assigneeAccountId = null,
        string? parentKey = null,
        CancellationToken cancellationToken = default)
    {
        var fields = new Dictionary<string, object>
        {
            ["project"] = new { key = projectKey },
            ["summary"] = summary,
            ["issuetype"] = new { name = issueType },
            ["description"] = BuildDescriptionAdf(description)
        };

        if (!string.IsNullOrWhiteSpace(priority))
            fields["priority"] = new { name = priority };

        if (labels != null && labels.Length > 0)
            fields["labels"] = labels.Select(l => l.Replace(" ", "-")).ToArray();

        if (!string.IsNullOrWhiteSpace(assigneeAccountId))
            fields["assignee"] = new { accountId = assigneeAccountId };

        if (!string.IsNullOrWhiteSpace(parentKey))
            fields["parent"] = new { key = parentKey };

        var body = new { fields };

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "rest/api/3/issue",
            body,
            cancellationToken);
            
        if (!response.IsSuccessStatusCode)
        {
            string error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new Exception($"Jira API Error ({response.StatusCode}): {error}");
        }

        using JsonDocument created = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        string key = created.RootElement.GetProperty("key").GetString() ?? "UNKNOWN-0";
        JiraIssueSummary? hydrated = await GetIssueAsync(key, cancellationToken);
        return hydrated ?? new JiraIssueSummary(key, summary, "Created", null, projectKey, description);
    }

    private static JiraIssueSummary MapIssue(JsonElement issue)
    {
        JsonElement fields = issue.GetProperty("fields");
        string? assignee = fields.TryGetProperty("assignee", out JsonElement assigneeElement) &&
                           assigneeElement.ValueKind != JsonValueKind.Null &&
                           assigneeElement.TryGetProperty("displayName", out JsonElement displayName)
            ? displayName.GetString()
            : null;

        string description = fields.TryGetProperty("description", out JsonElement descriptionElement)
            ? descriptionElement.ToString()
            : string.Empty;

        return new JiraIssueSummary(
            issue.GetProperty("key").GetString() ?? "UNKNOWN-0",
            fields.GetProperty("summary").GetString() ?? "(no summary)",
            fields.GetProperty("status").GetProperty("name").GetString() ?? "Unknown",
            assignee,
            fields.GetProperty("project").GetProperty("key").GetString() ?? "UNKNOWN",
            description);
    }

    private static object BuildDescriptionAdf(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return new { type = "doc", version = 1, content = Array.Empty<object>() };
        }

        var content = new List<object>();
        var lines = description.Split('\n');
        var currentListItems = new List<string>();

        void FlushList()
        {
            if (currentListItems.Count > 0)
            {
                content.Add(new
                {
                    type = "bulletList",
                    content = currentListItems.Select(item => new
                    {
                        type = "listItem",
                        content = new[]
                        {
                            new
                            {
                                type = "paragraph",
                                content = new[] { new { type = "text", text = item } }
                            }
                        }
                    }).ToArray()
                });
                currentListItems.Clear();
            }
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            if (line.StartsWith("## "))
            {
                FlushList();
                content.Add(new
                {
                    type = "heading",
                    attrs = new { level = 2 },
                    content = new[] { new { type = "text", text = line.Substring(3).Trim() } }
                });
                continue;
            }

            if (line.StartsWith("### "))
            {
                FlushList();
                content.Add(new
                {
                    type = "heading",
                    attrs = new { level = 3 },
                    content = new[] { new { type = "text", text = line.Substring(4).Trim() } }
                });
                continue;
            }

            if (line.TrimStart().StartsWith("```"))
            {
                FlushList();
                var codeLines = new List<string>();
                i++;
                while (i < lines.Length && !lines[i].TrimStart().StartsWith("```"))
                {
                    codeLines.Add(lines[i]);
                    i++;
                }
                
                if (codeLines.Count > 0)
                {
                    content.Add(new
                    {
                        type = "codeBlock",
                        attrs = new { language = "text" },
                        content = new[] { new { type = "text", text = string.Join('\n', codeLines) } }
                    });
                }
                continue;
            }

            if (line.TrimStart().StartsWith("- "))
            {
                currentListItems.Add(line.TrimStart().Substring(2));
                continue;
            }

            if (!string.IsNullOrWhiteSpace(line))
            {
                FlushList();
                content.Add(new
                {
                    type = "paragraph",
                    content = new[] { new { type = "text", text = line } }
                });
            }
        }

        FlushList();

        if (content.Count == 0)
        {
            content.Add(new
            {
                type = "paragraph",
                content = new[] { new { type = "text", text = description } }
            });
        }

        return new { type = "doc", version = 1, content = content.ToArray() };
    }
}
