# Authentication Walkthrough

The MCP Demo Server demonstrates how to secure an HTTP-based MCP endpoint using standard ASP.NET Core JWT authentication.

## How it works

1.  **Transport Level**: The `ModelContextProtocol.AspNetCore` package allows attaching authorization filters to the MCP endpoint.
2.  **Configuration**: Auth is controlled via the `Auth:Enabled` flag in `appsettings.json` or environment variables.
3.  **Keycloak**: We provide a Keycloak instance in `docker-compose.yml` to act as the Identity Provider (IdP).

## Enabling Auth Mode

1.  Set `Auth__Enabled=true` in your `.env`.
2.  Start the Keycloak container:
    ```bash
    docker-compose -f infra/docker-compose.yml up keycloak -d
    ```
3.  Restart the server.
4.  Attempts to POST to `/mcp` will now return `401 Unauthorized` without a valid Bearer token.

## Testing with Auth

To test this, you would need to:
1.  Log in to Keycloak (admin/admin).
2.  Configure a client and a user.
3.  Obtain a JWT token.
4.  Include `Authorization: Bearer <token>` in your MCP requests.

*Note: For a simple local demo, the Client Harness is not yet configured to perform OAuth login, so this walkthrough primarily shows how to **wire in** the protection on the server side.*

## Policy Mapping

You can see the wiring in `Program.cs`:

```csharp
mcpEndpoint.RequireAuthorization("McpUser");
```

This ensures that only authenticated users with a valid token can interact with the protocol.
