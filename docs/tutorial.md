# Step-by-Step Tutorial

This tutorial will guide you through exploring the MCP Demo Server features using the MCP Inspector and the Client Harness.

## 1. Setup

Follow the [Quick Start](../README.md#quick-start-http-mode) in the README to get the server running.

## 2. Exploring with MCP Inspector

1.  Connect the Inspector to `http://localhost:3001/mcp`.
2.  **Tools**: Try calling `db.list_tables`. You should see `tickets` and `release_notes`.
3.  **Resources**: Read `docs://runbook/quickstart` to see a static resource example.
4.  **Prompts**: Fetch the `triage_jira_issue` prompt.
5.  **Progress**: Call `demo.long_running_sync` with `steps=5` and `delayMs=500`. Watch the progress bar in the Inspector.

## 3. Server-to-Client Requests with the Harness

The Inspector is primarily a "Client-Initiated" tool. To show the full "evolution" of an MCP session—including the parts where the server asks the *client* for things—we use the `ClientHarness`.

Run these steps in order:

1.  **Step 1 (Discovery)**: `dotnet run --project src/McpDemo.ClientHarness -- --step=1`
    *Shows the initial handshake and capability discovery.*
2.  **Step 2 (Content)**: `dotnet run --project src/McpDemo.ClientHarness -- --step=2`
    *Shows reading Resources and getting Prompts.*
3.  **Step 3 (Actions)**: `dotnet run --project src/McpDemo.ClientHarness -- --step=3`
    *Shows calling a standard Tool (`jira.search_issues`). By default, this uses in-memory mock data, but fully connects to Atlassian Jira if Live mode is enabled in your `.env` file!*
4.  **Step 4 (Interactivity)**: `dotnet run --project src/McpDemo.ClientHarness -- --step=4`
    *Shows Progress bars and Resource Notifications.*
5.  **Step 5 (Full Collaboration)**: `dotnet run --project src/McpDemo.ClientHarness -- --step=5`
    *Shows the "Server-to-Client" requests: Roots, Sampling, and Elicitation.*

## 4. Advanced: Live Jira Integration

By default, the server runs in "Mock" mode so it can run immediately without dependencies. To swap to Live mode and fetch actual Jira data:

1.  Create a Jira API Token at [id.atlassian.com](https://id.atlassian.com/manage-profile/security/api-tokens).
2.  Update your local `.env` file to use the `Jira__` prefix mapping that ASP.NET Core expects:
    ```ini
    Jira__Mode=Live
    Jira__BaseUrl=https://your-domain.atlassian.net
    Jira__Email=your.email@domain.com
    Jira__ApiToken=YOUR_API_TOKEN
    ```
3.  Ensure your `run-server.sh` script is actively sourcing your `.env` file, or load the variables via docker-compose.
4.  Restart the ASP.NET server.
5.  Run Step 3 of the Client Harness (`bash run-client.sh step:3`). The `jira.search_issues` tool will dynamically authenticate and stream back your real Jira tickets via the Model Context Protocol! The `jira.create_issue` tool also fully supports rich Markdown mapping to Jira ADF.

## 5. Advanced: Authentication

See the [Authentication Walkthrough](auth-walkthrough.md) to enable JWT protection.
