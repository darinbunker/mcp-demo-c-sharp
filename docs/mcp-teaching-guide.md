# Teach MCP: A Demo Guide

This guide is designed to help you walk your audience through the Model Context Protocol (MCP). It breaks down the core components of the protocol and maps them directly to the steps in our Client Harness.

## 1. Introduction: What is MCP?

The Model Context Protocol (MCP) provides a standardized way for AI models (Clients) to communicate with external data sources and tools (Servers).

**The Analogy:** If an LLM is a chef, MCP is the protocol for how the chef asks for ingredients (Resources), recipes (Prompts), and kitchen appliances (Tools), regardless of which grocery store or kitchen they're in.

## 2. Core Concepts (Demo Step-by-Step)

The `McpDemo.ClientHarness` is built specifically to demonstrate these concepts sequentially. Here is how to present them:

### Step 1: Handshake and Discovery (Capabilities)
*To run: `dotnet run --project src/McpDemo.ClientHarness -- --step=1`*

**The Concept:** Before any real work begins, the Client and Server must greet each other. They exchange capabilities—essentially saying, "Here's what I can do, what can you do?"
**What to highlight:** 
- The client sees what the server supports (e.g., does it have tools? resources? can it stream progress?).
- Notice how the client discovers the available tools and server capabilities dynamically.

### Step 2: Resources & Prompts (Context & Instructions)
*To run: `dotnet run --project src/McpDemo.ClientHarness -- --step=2`*

**The Concept:**
- **Resources:** These are static pieces of context the server exposes. Think of it like reading a file or pulling a database row into the LLM's context. (e.g., `docs://runbook/quickstart`)
- **Prompts:** These are server-defined templates for getting the LLM started. Instead of the user writing a huge prompt, the server provides a pre-baked instruction set.
**What to highlight:**
- The server provides the LLM with immediate access to specific context without needing a complex API call first.

### Step 3: Tools (Actions)
*To run: `dotnet run --project src/McpDemo.ClientHarness -- --step=3`*

**The Concept:** Tools allow the LLM to take actions. While resources are for reading passively, tools let the LLM mutate state or perform complex queries.
**What to highlight:**
- Look at the `db.list_tables` or `jira.search` tool. 
- The schema is provided upfront during Discovery, so the LLM already knows exactly what arguments to pass (validation is strictly typed).

### Step 4: Subscriptions & Progress (Interactive Workloads)
*To run: `dotnet run --project src/McpDemo.ClientHarness -- --step=4`*

**The Concept:** MCP isn't just request-response. It supports streaming and events.
- **Resource Subscriptions:** The client can stay updated if a resource changes.
- **Progress Notifications:** If a tool takes 30 seconds to run, the server uses JSON-RPC progress callbacks so the user isn't blindly waiting.
**What to highlight:**
- The real-time feedback mechanism. AI interactions are typically long-running, so streaming progress is critical for UX.

### Step 5: Server-to-Client Requests (Full Collaboration)
*To run: `dotnet run --project src/McpDemo.ClientHarness -- --step=5`*

**The Concept:** Usually the Client asks the Server for data. But MCP allows the Server to ask the Client for context!
- **Roots:** The client tells the server what local directories the user is working in.
- **Sampling:** The server asks the client (the LLM) to generate a response internally (e.g., "Hey LLM, I am the server, write a summary for me").
**What to highlight:**
- This is true bi-directional collaboration. The server is not just a dumb data pipe; it can leverage the AI on the client side to accomplish its own tasks!

## 3. Advanced Features (Optional)
If your demo has time, you can also cover:
- **Authentication:** How MCP supports standard patterns (e.g., passing JWT tokens in HTTP headers or via custom auth flows).
- **Dual Transport:** MCP supports both standard HTTP with Server-Sent Events (SSE) and direct Stdio (standard input/output) for deeply integrated tools like Claude Desktop.
