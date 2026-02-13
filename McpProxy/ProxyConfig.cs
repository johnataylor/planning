namespace McpProxy;

/// <summary>
/// Configuration for the MCP proxy, bound from appsettings.json "Proxy" section.
/// </summary>
public sealed class ProxyConfig
{
    public const string SectionName = "Proxy";

    /// <summary>Port the local MCP server listens on.</summary>
    public int LocalPort { get; set; } = 5100;

    /// <summary>URL of the remote MCP server (SSE endpoint).</summary>
    public string RemoteServerUrl { get; set; } = "https://localhost:5001/sse";

    /// <summary>Transport mode for the remote connection (ServerSentEvents).</summary>
    public string RemoteTransportMode { get; set; } = "ServerSentEvents";
}
