using System.ComponentModel;
using System.Text.Json;
using McpProxy;
using McpProxy.Hooks;
using ModelContextProtocol.Server;

// ── Build ──────────────────────────────────────────────────────────────────────
var builder = WebApplication.CreateBuilder(args);

// Bind configuration
var proxyConfig = new ProxyConfig();
builder.Configuration.GetSection(ProxyConfig.SectionName).Bind(proxyConfig);
builder.Services.AddSingleton(proxyConfig);

// Hook pipeline (add your custom hooks here)
builder.Services.AddSingleton<IProxyHook, LoggingHook>();
builder.Services.AddSingleton<HookPipeline>();

// Upstream MCP client service
builder.Services.AddSingleton<McpUpstreamService>();

// Local MCP server (SSE transport for clients to connect to)
builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new()
        {
            Name = "McpProxy",
            Version = "0.1.0"
        };
        // Announce all capabilities so clients know we support everything
        options.Capabilities = new()
        {
            Tools = new() { },
            Resources = new() { },
            Prompts = new() { }
        };
    })
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

// ── Map MCP SSE endpoint ───────────────────────────────────────────────────────
app.MapMcp();

// ── Health / info endpoint ─────────────────────────────────────────────────────
app.MapGet("/", () => Results.Ok(new
{
    service = "McpProxy",
    version = "0.1.0",
    upstream = proxyConfig.RemoteServerUrl,
    mcp_endpoint = "/sse"
}));

app.Logger.LogInformation(
    "McpProxy starting on http://localhost:{Port} → upstream {Upstream}",
    proxyConfig.LocalPort, proxyConfig.RemoteServerUrl);

app.Run($"http://localhost:{proxyConfig.LocalPort}");


// ═══════════════════════════════════════════════════════════════════════════════
//  Proxy Tools — These are the MCP tools exposed to local clients.
//  Each one forwards to the upstream server via McpUpstreamService.
//  Add [McpServerTool] methods here to expose new proxy operations.
// ═══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Proxy tools that forward MCP operations to the upstream server.
/// These are auto-discovered by WithToolsFromAssembly().
/// 
/// NOTE: In a production proxy you would dynamically discover upstream tools
/// at startup and register forwarding handlers. For this experimenter's workbench,
/// we provide explicit forwarding tools plus a generic "proxy_call" escape hatch.
/// </summary>
[McpServerToolType]
public static class ProxyTools
{
    [McpServerTool, Description("List all tools available on the upstream MCP server")]
    public static async Task<string> ProxyListTools(McpUpstreamService upstream, CancellationToken ct)
    {
        var tools = await upstream.ListToolsAsync(ct);
        var summary = tools.Select(t => new { t.Name, t.Description });
        return JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Call a tool on the upstream MCP server by name with JSON arguments")]
    public static async Task<string> ProxyCallTool(
        McpUpstreamService upstream,
        [Description("Name of the upstream tool to call")] string toolName,
        [Description("JSON object of arguments to pass to the tool")] string argumentsJson,
        CancellationToken ct)
    {
        var arguments = JsonSerializer.Deserialize<Dictionary<string, object?>>(argumentsJson)
                        ?? new Dictionary<string, object?>();
        var result = await upstream.CallToolAsync(toolName, arguments, ct);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("List all resources available on the upstream MCP server")]
    public static async Task<string> ProxyListResources(McpUpstreamService upstream, CancellationToken ct)
    {
        var resources = await upstream.ListResourcesAsync(ct);
        return JsonSerializer.Serialize(resources, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Read a resource from the upstream MCP server by URI")]
    public static async Task<string> ProxyReadResource(
        McpUpstreamService upstream,
        [Description("URI of the resource to read")] string resourceUri,
        CancellationToken ct)
    {
        var result = await upstream.ReadResourceAsync(resourceUri, ct);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("List all prompts available on the upstream MCP server")]
    public static async Task<string> ProxyListPrompts(McpUpstreamService upstream, CancellationToken ct)
    {
        var prompts = await upstream.ListPromptsAsync(ct);
        return JsonSerializer.Serialize(prompts, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Get a prompt from the upstream MCP server by name")]
    public static async Task<string> ProxyGetPrompt(
        McpUpstreamService upstream,
        [Description("Name of the prompt")] string promptName,
        [Description("Optional JSON object of prompt arguments")] string? argumentsJson,
        CancellationToken ct)
    {
        Dictionary<string, string>? arguments = null;
        if (!string.IsNullOrWhiteSpace(argumentsJson))
            arguments = JsonSerializer.Deserialize<Dictionary<string, string>>(argumentsJson);

        var result = await upstream.GetPromptAsync(promptName, arguments, ct);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }
}
