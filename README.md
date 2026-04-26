# C# MCP Demo Server

A production-shaped Model Context Protocol (MCP) server implemented in C# using ASP.NET Core. 

This repository demonstrates how to build a feature-rich MCP server that integrates with realistic external systems (Jira and Postgres) and exercises the full surface area of the protocol.

## Features

- **Protocol Coverage**: Implements tools, resources, prompts, completions, logging, progress, and cancellation.
- **Server-to-Client Requests**: Demonstrates roots, sampling, and elicitation flows.
- **Integrations**: Includes outbound connectors for Jira (with mock/live modes) and Postgres.
- **Dual Transport**: Supports both Streamable HTTP (default) and Stdio transports.
- **Authentication**: Showcases ASP.NET Core JWT integration (optional).
- **Client Harness**: Includes a dedicated console application to test advanced server-to-client features.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for Postgres and Keycloak)
- [MCP Inspector](https://github.com/modelcontextprotocol/inspector) (recommended for testing)

## Quick Start

### 1. Clone & configure

```bash
git clone https://github.com/your-repo/mcp-demo.git
cd mcp-demo
cp .env.example .env        # then edit .env with your values
```

### 2. Start infrastructure dependencies

```bash
docker-compose -f infra/docker-compose.yml up -d
```

### 3. Start the server

```bash
./run-server.sh
```

The server will start in **HTTP mode** at `http://localhost:3001`.

### 4. Run the client harness

Open a **second terminal** and run:

```bash
./run-client.sh
```

This launches **Step 1** (Discovery) by default. See the [Client Harness](#client-harness) section below for all available steps.

### 5. Connect with Inspector

Open the [MCP Inspector](https://github.com/modelcontextprotocol/inspector) and connect to `http://localhost:3001/mcp`.

---

## Running the Server — `run-server.sh`

The `run-server.sh` script is the recommended way to start the MCP Demo Server. It automatically loads environment variables from your `.env` file and launches the server.

### Usage

```bash
# Start in HTTP mode (default — serves on http://localhost:3001)
./run-server.sh

# Start in Stdio mode (for direct integration with Claude Desktop, etc.)
./run-server.sh --stdio
```

### What it does

1. **Loads `.env`** — If a `.env` file exists in the project root, all variables are exported into the current shell session. This is how the server picks up Jira credentials, Postgres connection strings, and auth settings without hard-coding them.
2. **Selects transport** — Defaults to HTTP. Pass `--stdio` to switch to stdio transport.
3. **Runs `dotnet run`** — Builds and starts `src/McpDemo.Server`.

> **Tip:** If you prefer to run the server directly with `dotnet run`, remember that environment variables from `.env` will **not** be loaded automatically. You would need to `source .env` yourself or set the variables another way.

---

## Running the Client — `run-client.sh`

The `run-client.sh` script launches the **Client Harness**, a step-by-step console app designed to teach you the MCP protocol incrementally.

### Usage

```bash
# Run a specific step (two equivalent syntaxes)
./run-client.sh 1          # pass the step number directly
./run-client.sh step:3     # use the step: prefix

# If no argument is provided, defaults to Step 1
./run-client.sh
```

### Available Steps

| Step | Name | What you'll learn |
|------|------|-------------------|
| **1** | Discovery | How clients handshake and discover server capabilities |
| **2** | Resources & Prompts | Reading static data and instruction templates |
| **3** | Basic Tools | The standard Tool Call (Action) flow |
| **4** | Advanced Protocol | Resource subscriptions and progress notifications for long tasks |
| **5** | Server-to-Client | The server asking the client for context (Roots, Sampling, Elicitation) |

### Example workflow

```bash
# Terminal 1 — start the server
./run-server.sh

# Terminal 2 — walk through each step
./run-client.sh 1
./run-client.sh 2
./run-client.sh 3
./run-client.sh 4
./run-client.sh 5
```

> **Note:** The client connects to `http://localhost:3001/mcp` by default. To target a different endpoint, use `dotnet run` directly:
> ```bash
> dotnet run --project src/McpDemo.ClientHarness -- --endpoint=http://your-server:3001/mcp --step=1
> ```

---

## Project Structure

| Path | Description |
|------|-------------|
| `src/McpDemo.Server` | The main ASP.NET Core host |
| `src/McpDemo.ClientHarness` | Demo client to exercise server-to-client requests |
| `src/McpDemo.Integrations` | Business logic and service clients for Jira and Postgres |
| `src/McpDemo.Shared` | Shared models, options, and constants |
| `infra/` | Docker Compose files for Postgres and Keycloak |
| `docs/` | Architecture docs, tutorials, and capability matrix |
| `run-server.sh` | Convenience script to launch the server |
| `run-client.sh` | Convenience script to launch the client harness |

## Environment Configuration

Copy `.env.example` to `.env` and fill in the values relevant to your setup:

| Variable | Purpose | Default |
|----------|---------|---------|
| `Postgres__ConnectionString` | Postgres connection string | `Host=localhost;Port=5433;...` |
| `Postgres__EnableMockFallback` | Use mock data if Postgres is unavailable | `true` |
| `Jira__BaseUrl` | Jira instance URL (leave blank for mock mode) | *(empty)* |
| `Jira__Email` | Jira account email | *(empty)* |
| `Jira__ApiToken` | Jira API token | *(empty)* |
| `Auth__Enabled` | Enable JWT authentication | `false` |
| `DemoServer__PublicBaseUrl` | The server's public URL | `http://localhost:3001` |

## Further Reading

- [Architecture Overview](docs/architecture.md)
- [Step-by-Step Tutorial](docs/tutorial.md)
- [Authentication Walkthrough](docs/auth-walkthrough.md)
- [Capability Matrix](docs/capability-matrix.md)

## License

MIT
