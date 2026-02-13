using System.Text.Json;

namespace McpProxy.Hooks;

/// <summary>
/// Direction of an MCP message relative to the proxy.
/// </summary>
public enum MessageDirection
{
    /// <summary>Client → Proxy (inbound request from the local MCP client).</summary>
    ClientToProxy,

    /// <summary>Proxy → Upstream (outbound request to the remote MCP server).</summary>
    ProxyToUpstream,

    /// <summary>Upstream → Proxy (response from the remote MCP server).</summary>
    UpstreamToProxy,

    /// <summary>Proxy → Client (response back to the local MCP client).</summary>
    ProxyToClient
}

/// <summary>
/// Context passed through the hook pipeline for a single MCP operation.
/// Hooks can read/modify Method, Params, and Result to intercept or mutate traffic.
/// </summary>
public sealed class HookContext
{
    /// <summary>JSON-RPC method name (e.g. "tools/list", "tools/call").</summary>
    public string Method { get; set; } = string.Empty;

    /// <summary>Direction of this message in the proxy pipeline.</summary>
    public MessageDirection Direction { get; set; }

    /// <summary>The request parameters as a JSON element. Hooks may replace this.</summary>
    public JsonElement? Params { get; set; }

    /// <summary>The response result as a JSON element. Hooks may replace this.</summary>
    public JsonElement? Result { get; set; }

    /// <summary>Timestamp when this context was created.</summary>
    public DateTimeOffset Timestamp { get; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// If set to true by a hook, the proxy will short-circuit and NOT forward to upstream.
    /// The hook must populate Result with the response to return to the client.
    /// </summary>
    public bool ShortCircuit { get; set; }

    /// <summary>Bag for hooks to stash arbitrary state across the pipeline.</summary>
    public Dictionary<string, object?> Properties { get; } = new();
}

/// <summary>
/// Interface for proxy hooks. Implement this to intercept/modify MCP traffic.
/// </summary>
public interface IProxyHook
{
    /// <summary>Called before forwarding a request to the upstream server.</summary>
    Task OnRequestAsync(HookContext context, CancellationToken cancellationToken = default);

    /// <summary>Called after receiving a response from the upstream server.</summary>
    Task OnResponseAsync(HookContext context, CancellationToken cancellationToken = default);
}
