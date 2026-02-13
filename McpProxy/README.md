# McpProxy — MCP Experimenter's Workbench

A local MCP (Model Context Protocol) proxy written in C#/.NET 8 that sits between
an MCP client and a remote MCP server. It logs, intercepts, and optionally modifies
all MCP traffic via a pluggable hook pipeline.

```
┌──────────┐   SSE    ┌──────────┐   SSE    ┌──────────────┐
│  Client  │ ──────── │ McpProxy │ ──────── │ Remote MCP   │
│ (Claude, │ :5100    │          │          │   Server     │
│ Copilot) │ ◄──────  │  hooks   │ ◄──────  │              │
└──────────┘          └──────────┘          └──────────────┘
```

## Quick Start

1. **Configure** the remote server URL in `appsettings.json`:
   ```json
   {
     "Proxy": {
       "LocalPort": 5100,
       "RemoteServerUrl": "https://your-remote-mcp-server.example.com/sse"
     }
   }
   ```

2. **Restore & Run**:
   ```bash
   cd McpProxy
   dotnet restore
   dotnet run
   ```

3. **Connect your MCP client** to `http://localhost:5100/sse`

## Configuration

| Setting | Default | Description |
|---------|---------|-------------|
| `Proxy:LocalPort` | `5100` | Port the proxy listens on |
| `Proxy:RemoteServerUrl` | *(required)* | SSE endpoint of the upstream MCP server |
| `Proxy:RemoteTransportMode` | `ServerSentEvents` | Transport mode for upstream connection |

## Exposed Proxy Tools

The proxy exposes these tools to connected MCP clients:

| Tool | Description |
|------|-------------|
| `ProxyListTools` | List tools available on the upstream server |
| `ProxyCallTool` | Call a tool on upstream by name + JSON args |
| `ProxyListResources` | List upstream resources |
| `ProxyReadResource` | Read an upstream resource by URI |
| `ProxyListPrompts` | List upstream prompts |
| `ProxyGetPrompt` | Get a prompt by name + optional args |

## Hook Pipeline

Hooks intercept every MCP request/response flowing through the proxy. The default
`LoggingHook` logs all traffic. Add your own by implementing `IProxyHook`:

```csharp
using McpProxy.Hooks;

public class MyHook : IProxyHook
{
    public Task OnRequestAsync(HookContext context, CancellationToken ct = default)
    {
        // Inspect/modify context.Method, context.Params
        // Set context.ShortCircuit = true to skip upstream forwarding
        return Task.CompletedTask;
    }

    public Task OnResponseAsync(HookContext context, CancellationToken ct = default)
    {
        // Inspect/modify context.Result
        return Task.CompletedTask;
    }
}
```

Register it in `Program.cs`:
```csharp
builder.Services.AddSingleton<IProxyHook, MyHook>();
```

### HookContext Properties

| Property | Type | Description |
|----------|------|-------------|
| `Method` | `string` | JSON-RPC method (e.g. `tools/call`) |
| `Direction` | `MessageDirection` | Where the message is heading |
| `Params` | `JsonElement?` | Request parameters (mutable) |
| `Result` | `JsonElement?` | Response result (mutable) |
| `ShortCircuit` | `bool` | Set true to skip upstream |
| `Properties` | `Dictionary` | Bag for cross-hook state |
| `Timestamp` | `DateTimeOffset` | When the context was created |

## Experiment Ideas

- **Latency injection**: Add a hook that delays responses by N ms
- **Response mutation**: Modify tool results before they reach the client
- **Capability filtering**: Hide certain tools/resources from clients
- **Request replay**: Log and replay captured requests
- **Caching**: Cache tool results and return from hook on repeat calls
- **A/B testing**: Route certain calls to different upstream servers

## Project Structure

```
McpProxy/
├── McpProxy.csproj          # Project file with MCP SDK references
├── Program.cs               # Host setup, DI, proxy tool definitions
├── ProxyConfig.cs           # Configuration POCO
├── McpUpstreamService.cs    # Upstream MCP client + hook integration
├── HookPipeline.cs          # Chains IProxyHook instances
├── Hooks/
│   ├── IProxyHook.cs        # Hook interface + HookContext
│   └── LoggingHook.cs       # Default logging hook
├── Properties/
│   └── launchSettings.json
├── appsettings.json
└── appsettings.Development.json
```
