# C# MCP Demo Server Plan

## Purpose

Build a reviewable, runnable demo repository that shows how to create an MCP server in C#, exercise the main MCP request families, integrate with realistic external systems, and teach someone else how to install, run, inspect, and extend it.

This plan assumes we are starting from an empty repo.

## Goals

- Show a production-shaped MCP server in C# rather than a minimal "hello world".
- Cover the major MCP request types the current MCP spec and C# SDK expose.
- Keep local development easy: the default run path should work with no auth and minimal setup.
- Still include auth-related code and docs so people can see how HTTP auth would be wired in.
- Demonstrate real outbound integration patterns with Jira and Postgres.
- Include a tutorial, sample requests, and a detailed `README.md` so someone can go from clone to working demo.
- Make it easy to test both with MCP Inspector and with a local C# client harness.

## Recommended Demo Shape

Use a dual-demo architecture:

1. Primary server: ASP.NET Core MCP server over Streamable HTTP.
2. Optional local transport: stdio profile for quick local launches and inspector workflows.
3. Client harness: a small C# console app that connects to the server and exercises server-to-client features such as roots, sampling, and elicitation.

Why this shape:

- HTTP is the best way to demonstrate endpoints, auth wiring, and realistic remote-server behavior.
- Stdio makes local inspection and "launch this process directly" tutorials easy.
- Some MCP features are initiated by the server and need a capable client to demo well; the harness fills that gap.

## Scope Definition For "All MCP Request Types"

For this demo, "all the types of MCP requests" should mean:

- Lifecycle and utility requests:
  - `initialize`
  - `ping`
- Server capabilities exposed to clients:
  - `tools/list`
  - `tools/call`
  - `resources/list`
  - `resources/read`
  - `resources/templates/list`
  - `resources/subscribe`
  - `resources/unsubscribe`
  - `prompts/list`
  - `prompts/get`
  - `completion/complete`
  - `logging/setLevel`
- Server-to-client request flows:
  - `roots/list`
  - `sampling/createMessage`
  - `elicitation/create`
- Important notifications to demonstrate:
  - `notifications/initialized`
  - `notifications/message`
  - `notifications/progress`
  - `notifications/resources/updated`
  - `notifications/resources/list_changed`
  - `notifications/prompts/list_changed`
  - `notifications/tools/list_changed`
  - `notifications/roots/list_changed`
  - cancellation flow via `notifications/cancelled`

I would treat this as "full demo coverage" even if we do not build a custom UI around every notification.

## Proposed Repository Layout

```text
/
├─ src/
│  ├─ McpDemo.Server/
│  ├─ McpDemo.ClientHarness/
│  ├─ McpDemo.Integrations/
│  └─ McpDemo.Shared/
├─ tests/
│  ├─ McpDemo.Server.Tests/
│  └─ McpDemo.IntegrationTests/
├─ docs/
│  ├─ tutorial.md
│  ├─ auth-walkthrough.md
│  ├─ capability-matrix.md
│  └─ architecture.md
├─ samples/
│  ├─ http/
│  ├─ inspector/
│  ├─ env/
│  └─ seed-data/
├─ infra/
│  ├─ docker-compose.yml
│  ├─ postgres/
│  └─ keycloak/
├─ README.md
└─ PLAN.md
```

## Recommended Technical Stack

- .NET 8 LTS for the host projects, assuming the current preview MCP packages support it during bootstrap.
- Official MCP C# SDK:
  - `ModelContextProtocol`
  - `ModelContextProtocol.AspNetCore`
- ASP.NET Core minimal APIs for the HTTP host and auth wiring.
- `HttpClientFactory` for Jira and any mock HTTP integrations.
- `Npgsql` plus either Dapper or plain ADO.NET for Postgres access.
- Docker Compose for local Postgres and optional Keycloak.
- xUnit for tests.

Important note:

- The official C# SDK is still published as a preview package, so the repo should pin exact package versions in central package management and document the versions used.

## Architecture Plan

### 1. Server Host

`McpDemo.Server` will be the main runnable app.

Responsibilities:

- Host the MCP endpoint at `/mcp`.
- Optionally expose a stdio mode via command-line switch or alternate host profile.
- Register tools, prompts, resources, completion handlers, and notification handlers.
- Configure logging, progress reporting, and cancellation.
- Hold auth wiring that is disabled by default.

### 2. Shared Domain/Contracts

`McpDemo.Shared` will contain:

- option classes
- DTOs
- validation helpers
- common result formatting
- constants for capability names and demo resource URIs

### 3. Integrations Layer

`McpDemo.Integrations` will hold:

- Jira client abstraction and implementation
- Postgres client abstraction and implementation
- mock/fallback providers for local demo mode

### 4. Client Harness

`McpDemo.ClientHarness` will:

- connect to the MCP server over HTTP or stdio
- list tools/resources/prompts
- invoke sample calls
- advertise roots capability
- answer sampling requests
- answer elicitation requests
- log notifications, progress, and cancellation

This harness is the missing piece that will let the tutorial show the full round-trip story, not just client-to-server calls.

## Capability Coverage Matrix

### Lifecycle / Utility

| MCP area | Demo behavior | How to show it |
|---|---|---|
| `initialize` | Negotiates capabilities for tools, resources, prompts, logging, completions | automatic on connect in Inspector and client harness |
| `ping` | Health-check request | sample harness command and optional `.http` example |
| `notifications/initialized` | client sends after initialize | visible in harness logs / inspector |

### Tools

| Tool | Purpose | Related MCP features |
|---|---|---|
| `jira.search_issues` | search Jira issues by JQL | tools, outbound HTTP |
| `jira.get_issue` | retrieve one Jira issue | tools, outbound HTTP |
| `jira.create_issue` | create a demo issue | tools, auth-sensitive example |
| `db.list_tables` | inspect Postgres schema | tools, Postgres |
| `db.run_readonly_query` | run parameterized read-only SQL | tools, validation, safety |
| `db.explain_query` | explain a SQL statement | tools, Postgres |
| `demo.long_running_sync` | emits progress and supports cancellation | tools, progress, cancelled notifications |
| `demo.summarize_issue_with_sampling` | asks the client to summarize content | tools, sampling |
| `demo.collect_release_input` | asks the client for missing values | tools, elicitation |
| `demo.scan_roots_for_context` | requests roots from client and inspects them | tools, roots |

### Resources

| Resource/template | Purpose | Related MCP features |
|---|---|---|
| `jira://issue/{key}` | read issue details as resource content | resources, template completion |
| `jira://project/{projectKey}/summary` | read project summary | resources |
| `postgres://schema/{schema}` | inspect schema metadata | resources |
| `postgres://table/{schema}/{table}` | view sample rows and metadata | resources, templates |
| `docs://runbook/quickstart` | static local setup resource | resources |

Resource-specific demo behaviors:

- `resources/list` returns both static and template-backed resources.
- `resources/read` reads fixed and templated resources.
- `resources/templates/list` advertises the parameterized URIs.
- `resources/subscribe` / `resources/unsubscribe` are implemented for a small in-memory "watch" demo, likely tied to a seeded table or mock Jira issue.
- `notifications/resources/updated` fires when subscribed demo content changes.
- `notifications/resources/list_changed` can be triggered by a refresh/admin tool.

### Prompts

| Prompt | Purpose |
|---|---|
| `triage_jira_issue` | turns an issue into a triage prompt |
| `write_release_notes` | creates a release-notes drafting prompt |
| `analyze_slow_query` | creates a DB performance investigation prompt |

Prompt-specific demo behaviors:

- `prompts/list` lists the prompt catalog.
- `prompts/get` returns prompt messages with arguments filled in.
- `notifications/prompts/list_changed` is triggered by a small runtime toggle or refresh path.

### Completions

Use both automatic and dynamic completion examples:

- automatic completions via allowed values for prompt arguments
- dynamic completions for:
  - Jira project keys
  - issue types
  - Postgres schemas/tables

This gives us a concrete `completion/complete` story that is more realistic than a toy example.

### Logging / Notifications

Demonstrate:

- `logging/setLevel`
- structured message notifications during longer operations
- progress notifications in long-running tools
- cancellation via the harness or inspector timeout behavior

### Server-to-Client Requests

| Request | Demo path |
|---|---|
| `roots/list` | `demo.scan_roots_for_context` asks the client for project roots |
| `sampling/createMessage` | `demo.summarize_issue_with_sampling` asks the client to summarize Jira content |
| `elicitation/create` | `demo.collect_release_input` asks the client for missing release metadata |

## Jira Integration Plan

Use two modes:

1. `Mock`
2. `Live`

### Mock mode

Default for quick start.

- no credentials required
- data comes from local fixtures or a tiny mock HTTP layer
- keeps the tutorial deterministic

### Live mode

Enabled via environment variables:

- `JIRA_BASE_URL`
- `JIRA_EMAIL`
- `JIRA_API_TOKEN`

Suggested outbound endpoints to demonstrate:

- `GET /rest/api/3/project/search`
- `POST /rest/api/3/search/jql`
- `GET /rest/api/3/issue/{issueIdOrKey}`
- `POST /rest/api/3/issue`

Why this mix:

- enough read and write behavior to feel real
- easy to map into tools and resources
- easy to explain in docs

## Postgres Integration Plan

Use local Docker Compose as the default story.

### Local setup

- Postgres container
- seeded schema and sample data
- connection string in `.env.example`

Suggested DB demo scenarios:

- list schemas/tables
- run safe read-only query
- explain query plan
- read resource content from seeded tables
- emit resource update notification when seeded data changes

Safety constraints for the demo:

- read-only tools by default
- optional write examples clearly marked
- validate SQL mode and parameterization

## Authentication Plan

The server should run without auth by default, but the repo should still show how auth works for HTTP-based MCP servers.

### Default local mode

- auth disabled
- server starts immediately
- tutorials use this path first

### Demo auth mode

- enabled with config flag, for example `Auth:Mode=DemoJwt` or an environment variable
- adds ASP.NET Core authentication/authorization middleware
- applies policy-based protection to MCP endpoints
- returns the correct auth challenge and protected resource metadata for remote clients

### Optional full auth walkthrough

Add an optional Keycloak compose profile and `docs/auth-walkthrough.md` showing:

- protected resource metadata
- OAuth server metadata
- local scope setup
- bearer token validation
- scope-to-capability mapping

Recommendation:

- keep the full OAuth flow optional
- absolutely do not make it part of the default quick-start

## Installation And Run Story

The finished repo should support these flows.

### Flow A: Fastest possible quick start

1. Install .NET SDK.
2. Run Docker Compose for Postgres only.
3. Copy `.env.example` to `.env`.
4. Start the MCP server with auth disabled.
5. Open MCP Inspector and connect over Streamable HTTP.
6. Run sample tool/resource/prompt operations.

### Flow B: Full local demo

1. Start Postgres and optional Keycloak.
2. Start the server.
3. Start the client harness.
4. Exercise roots, sampling, elicitation, progress, and cancellation.

### Flow C: Stdio demo

1. Launch the server in stdio mode.
2. Use MCP Inspector to spawn it directly.
3. Run core tools/prompts/resources.

## README Plan

The `README.md` should be intentionally detailed and written like a workshop guide.

Recommended sections:

1. What this repo is
2. What MCP features it demonstrates
3. Architecture diagram
4. Prerequisites
5. Quick start
6. Environment variables
7. Running with Postgres
8. Running with mock Jira vs live Jira
9. Running with no auth
10. Running with demo auth
11. Using MCP Inspector
12. Using the C# client harness
13. Example MCP requests
14. Capability-by-capability walkthrough
15. Troubleshooting
16. Project structure
17. Extension ideas

The README should include:

- exact commands
- expected output snippets
- screenshots or terminal transcripts where helpful
- sample `mcp.json` entries
- a matrix that maps each demo command to the MCP feature it proves

## Tutorial Plan

Create `docs/tutorial.md` as a "build and explore" tutorial.

Suggested tutorial sequence:

1. Start the dependencies.
2. Run the server in no-auth mode.
3. Connect with MCP Inspector.
4. Call a simple tool.
5. Read a resource.
6. Fetch a prompt.
7. Try completions.
8. Run the long-running tool and watch progress.
9. Trigger cancellation.
10. Run the harness to show roots.
11. Run the harness to show sampling.
12. Run the harness to show elicitation.
13. Switch Jira from mock to live mode.
14. Enable auth mode and verify the protected path.

## Example Assets To Include

- `.env.example`
- `docker-compose.yml`
- sample seed SQL
- `.http` request files for raw JSON-RPC examples
- sample `mcp.json` for inspector/client usage
- screenshots or asciinema-style transcript snippets

## Implementation Phases

### Phase 0: Bootstrap

- create the solution and projects
- pin package versions
- add configuration and options pattern
- add Docker Compose for Postgres
- create base README shell

### Phase 1: Core MCP Server

- implement Streamable HTTP server
- implement stdio option
- add a small starter set of tools/resources/prompts
- add completion handler
- add logging level handler

### Phase 2: Integrations

- add Postgres integration
- add Jira mock mode
- add Jira live mode
- add resource subscription/update flow

### Phase 3: Full Protocol Coverage

- add progress and cancellation demo
- add roots demo
- add sampling demo
- add elicitation demo
- add list-changed notifications where practical

### Phase 4: Auth Demo

- add protected resource metadata support
- add ASP.NET Core auth wiring
- add optional Keycloak profile
- document scope and token validation flow

### Phase 5: Docs And Tutorial Polish

- write detailed README
- write tutorial and auth walkthrough
- add example request files
- add troubleshooting and screenshots

### Phase 6: Testing And Validation

- add unit tests for handlers and integration clients
- add integration tests for HTTP server behavior
- add harness-driven validation checklist
- verify all documented commands from a clean machine

## Testing Strategy

Minimum expected validation:

- unit tests for Jira/Postgres adapters and tool logic
- integration tests for MCP HTTP endpoint startup
- smoke tests for:
  - `tools/list`
  - `tools/call`
  - `resources/list`
  - `resources/read`
  - `prompts/list`
  - `prompts/get`
  - `completion/complete`
- manual walkthrough using Inspector
- harness-based walkthrough for roots, sampling, elicitation, progress, and cancellation

## Risks And Mitigations

### Risk: Jira makes the quick start brittle

Mitigation:

- ship mock Jira mode first
- keep live Jira optional

### Risk: Full auth setup becomes too heavy for a demo

Mitigation:

- keep auth off by default
- separate quick start from auth walkthrough
- document the auth flow without forcing it on every user

### Risk: Some MCP flows are hard to show with Inspector alone

Mitigation:

- include the C# client harness from the start

### Risk: Preview SDK changes

Mitigation:

- pin package versions
- document the exact version used
- isolate SDK-facing code so future updates are easier

## Suggested Order Of Work

If we implement this next, I would do it in this order:

1. Scaffold the solution and server host.
2. Get Streamable HTTP working at `/mcp`.
3. Add one simple tool, one resource, one prompt, and completion.
4. Add Postgres and seeded demo data.
5. Add Jira mock mode.
6. Add client harness.
7. Add roots, sampling, elicitation, progress, and cancellation flows.
8. Add auth scaffolding and optional Keycloak profile.
9. Finish the README, tutorial, and sample request assets.

## Definition Of Done

This plan is complete when the repo can do all of the following:

- start locally with no auth and minimal setup
- connect from MCP Inspector
- demonstrate tools, resources, prompts, completions, logging, progress, and cancellation
- demonstrate server-to-client roots, sampling, and elicitation flows via the harness
- connect to Postgres locally
- run Jira in mock mode and optionally in live mode
- show auth-related code and docs without making auth mandatory for the quick start
- provide a detailed `README.md` and tutorial that let another developer reproduce the demo

## Recommendation

If you want the most convincing demo with the least friction, I would review and approve this shape:

- HTTP-first MCP server
- optional stdio mode
- Postgres local by default
- Jira mock by default, live Jira optional
- auth off by default, full auth walkthrough optional
- include a C# client harness so we can truthfully demonstrate the full protocol surface

That gives you a demo that is realistic, teachable, and still runnable in a short session.

## Reference Links

- Official MCP docs: https://modelcontextprotocol.io/
- Build an MCP server: https://modelcontextprotocol.io/docs/develop/build-server
- MCP server concepts: https://modelcontextprotocol.io/docs/learn/server-concepts
- MCP authorization tutorial: https://modelcontextprotocol.io/docs/tutorials/security/authorization
- MCP C# SDK overview: https://csharp.sdk.modelcontextprotocol.io/
- MCP C# SDK concepts: https://csharp.sdk.modelcontextprotocol.io/concepts/index.html
- MCP Inspector: https://github.com/modelcontextprotocol/inspector
