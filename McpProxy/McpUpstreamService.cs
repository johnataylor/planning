using System.Text.Json;
using McpProxy.Hooks;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol.Transport;

namespace McpProxy;

/// <summary>
/// Manages the upstream MCP client connection to the remote server.
/// Provides typed forwarding methods that route through the hook pipeline.
/// </summary>
public sealed class McpUpstreamService : IAsyncDisposable
{
    private readonly ProxyConfig _config;
    private readonly HookPipeline _hooks;
    private readonly ILogger<McpUpstreamService> _logger;
    private IMcpClient? _client;
    private readonly SemaphoreSlim _connectLock = new(1, 1);

    public McpUpstreamService(ProxyConfig config, HookPipeline hooks, ILogger<McpUpstreamService> logger)
    {
        _config = config;
        _hooks = hooks;
        _logger = logger;
    }

    /// <summary>Lazily connect to the upstream MCP server.</summary>
    public async Task<IMcpClient> GetClientAsync(CancellationToken ct = default)
    {
        if (_client is not null) return _client;

        await _connectLock.WaitAsync(ct);
        try
        {
            if (_client is not null) return _client;

            _logger.LogInformation("Connecting to upstream MCP server at {Url}", _config.RemoteServerUrl);

            var transportOptions = new SseClientTransportOptions
            {
                Endpoint = new Uri(_config.RemoteServerUrl),
                Name = "McpProxy-Upstream"
            };

            var transport = new SseClientTransport(transportOptions);
            _client = await McpClientFactory.CreateAsync(transport, cancellationToken: ct);

            _logger.LogInformation("Connected to upstream MCP server. Server: {Name}",
                _client.ServerInfo?.Name ?? "(unknown)");
            return _client;
        }
        finally
        {
            _connectLock.Release();
        }
    }

    /// <summary>List tools from upstream, running through hooks.</summary>
    public async Task<IList<McpClientTool>> ListToolsAsync(CancellationToken ct = default)
    {
        var ctx = new HookContext { Method = "tools/list", Direction = MessageDirection.ClientToProxy };
        await _hooks.RunRequestHooksAsync(ctx, ct);

        var client = await GetClientAsync(ct);
        var tools = await client.ListToolsAsync(ct);

        var resCtx = new HookContext
        {
            Method = "tools/list",
            Direction = MessageDirection.UpstreamToProxy,
            Result = JsonSerializer.SerializeToElement(tools.Select(t => new { t.Name, t.Description }))
        };
        await _hooks.RunResponseHooksAsync(resCtx, ct);

        return tools;
    }

    /// <summary>Call a tool on upstream, running through hooks.</summary>
    public async Task<object?> CallToolAsync(
        string toolName, Dictionary<string, object?> arguments, CancellationToken ct = default)
    {
        var ctx = new HookContext
        {
            Method = "tools/call",
            Direction = MessageDirection.ClientToProxy,
            Params = JsonSerializer.SerializeToElement(new { name = toolName, arguments })
        };
        await _hooks.RunRequestHooksAsync(ctx, ct);

        if (ctx.ShortCircuit)
        {
            _logger.LogDebug("Hook short-circuited tools/call for {Tool}", toolName);
            return ctx.Result;
        }

        var client = await GetClientAsync(ct);
        var result = await client.CallToolAsync(toolName, arguments, ct);

        var resCtx = new HookContext
        {
            Method = "tools/call",
            Direction = MessageDirection.UpstreamToProxy,
            Result = JsonSerializer.SerializeToElement(result)
        };
        await _hooks.RunResponseHooksAsync(resCtx, ct);

        return result;
    }

    /// <summary>List resources from upstream.</summary>
    public async Task<object?> ListResourcesAsync(CancellationToken ct = default)
    {
        var ctx = new HookContext { Method = "resources/list", Direction = MessageDirection.ClientToProxy };
        await _hooks.RunRequestHooksAsync(ctx, ct);

        var client = await GetClientAsync(ct);
        var resources = await client.ListResourcesAsync(ct);

        var resCtx = new HookContext
        {
            Method = "resources/list",
            Direction = MessageDirection.UpstreamToProxy,
            Result = JsonSerializer.SerializeToElement(resources.Select(r => new { r.Name, r.Uri }))
        };
        await _hooks.RunResponseHooksAsync(resCtx, ct);

        return resources;
    }

    /// <summary>Read a resource from upstream.</summary>
    public async Task<object?> ReadResourceAsync(string uri, CancellationToken ct = default)
    {
        var ctx = new HookContext
        {
            Method = "resources/read",
            Direction = MessageDirection.ClientToProxy,
            Params = JsonSerializer.SerializeToElement(new { uri })
        };
        await _hooks.RunRequestHooksAsync(ctx, ct);

        var client = await GetClientAsync(ct);
        var result = await client.ReadResourceAsync(uri, ct);

        var resCtx = new HookContext
        {
            Method = "resources/read",
            Direction = MessageDirection.UpstreamToProxy,
            Result = JsonSerializer.SerializeToElement(result)
        };
        await _hooks.RunResponseHooksAsync(resCtx, ct);

        return result;
    }

    /// <summary>List prompts from upstream.</summary>
    public async Task<object?> ListPromptsAsync(CancellationToken ct = default)
    {
        var ctx = new HookContext { Method = "prompts/list", Direction = MessageDirection.ClientToProxy };
        await _hooks.RunRequestHooksAsync(ctx, ct);

        var client = await GetClientAsync(ct);
        var prompts = await client.ListPromptsAsync(ct);

        var resCtx = new HookContext
        {
            Method = "prompts/list",
            Direction = MessageDirection.UpstreamToProxy,
            Result = JsonSerializer.SerializeToElement(prompts.Select(p => new { p.Name, p.Description }))
        };
        await _hooks.RunResponseHooksAsync(resCtx, ct);

        return prompts;
    }

    /// <summary>Get a prompt from upstream.</summary>
    public async Task<object?> GetPromptAsync(
        string name, Dictionary<string, string>? arguments = null, CancellationToken ct = default)
    {
        var ctx = new HookContext
        {
            Method = "prompts/get",
            Direction = MessageDirection.ClientToProxy,
            Params = JsonSerializer.SerializeToElement(new { name, arguments })
        };
        await _hooks.RunRequestHooksAsync(ctx, ct);

        var client = await GetClientAsync(ct);
        var result = await client.GetPromptAsync(name, arguments, ct);

        var resCtx = new HookContext
        {
            Method = "prompts/get",
            Direction = MessageDirection.UpstreamToProxy,
            Result = JsonSerializer.SerializeToElement(result)
        };
        await _hooks.RunResponseHooksAsync(resCtx, ct);

        return result;
    }

    public async ValueTask DisposeAsync()
    {
        if (_client is IAsyncDisposable disposable)
            await disposable.DisposeAsync();
        _connectLock.Dispose();
    }
}
