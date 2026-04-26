# MCP Capability Matrix

This project implements the following capabilities of the Model Context Protocol.

| Capability | Scope | Demo Implementation |
|---|---|---|
| **Tools** | Client -> Server | Jira issue search, SQL execution, dummy long-running task. |
| **Resources** | Client -> Server | Static runbook, dynamic Jira issue content, DB table snapshots. |
| **Prompts** | Client -> Server | Triage instructions, release note templates, SQL analysis. |
| **Completions** | Client -> Server | Autocomplete for project keys, schema names, and prompt arguments. |
| **Logging** | Server -> Client | Sends structured log messages to the client based on set level. |
| **Progress** | Server -> Client | Reported by `demo.long_running_sync` tool. |
| **Cancellation** | Bi-directional | Supported via `CancellationToken` in all handlers. |
| **Roots** | Server -> Client | `demo.scan_roots_for_context` requests roots from the client. |
| **Sampling** | Server -> Client | `demo.summarize_issue_with_sampling` asks client model to summarize text. |
| **Elicitation**| Server -> Client | `demo.collect_release_input` requests structured JSON from the user. |

## Protocol Version
- **Negotiated Version**: `2024-11-05`
- **SDK**: [ModelContextProtocol C# SDK 1.2.0](https://github.com/modelcontextprotocol/csharp-sdk)
