# Architecture Overview

This project uses a layered architecture to keep the MCP protocol handlers separate from the underlying business logic and integrations.

## Component Diagram

```mermaid
graph TD
    subgraph Client
        Harness(Client Harness)
        Inspector(MCP Inspector)
    end

    subgraph Server [McpDemo.Server]
        Handler(MCP Handlers)
        Transport(Transport: HTTP/Stdio)
    end

    subgraph Logic [McpDemo.Integrations]
        Jira(Jira Service)
        Postgres(Postgres Service)
    end

    subgraph infra
        DB[(Postgres DB)]
        Auth[Keycloak]
    end

    Inspector -- HTTP --> Transport
    Harness -- HTTP/Stdio --> Transport
    Transport --> Handler
    Handler --> Logic
    Logic --> DB
    Logic --> Auth
```

## Dual-Demo Design

The repository is designed to be used in two primary ways:

1.  **Standard MCP Usage**: Using the MCP Inspector or an LLM client to call tools, read resources, and use prompts. This covers the majority of "Client -> Server" communication.
2.  **Harness-Driven Usage**: Using the `McpDemo.ClientHarness` to exercise features that require the client to be active and responsive, such as:
    - **Roots**: The server asks the client for its project roots.
    - **Sampling**: The server asks the client to generate text using its own model.
    - **Elicitation**: The server asks the client for structured user input.

## Project Layout

- **McpDemo.Server**: Uses the official `ModelContextProtocol.AspNetCore` package to host the server. Handlers are registered in `Program.cs`.
- **McpDemo.Integrations**: Contains the actual logic for talking to external systems. It uses a "Mock by Default" strategy so that the demo works out of the box without real API keys.
- **McpDemo.Shared**: Contains POCOs, Constants (like the specific resource URIs), and Option classes for structured configuration.
