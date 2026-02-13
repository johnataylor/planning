using System.Text.Json;

namespace McpProxy.Hooks;

/// <summary>
/// Default hook that logs all MCP JSON-RPC traffic with direction and timestamps.
/// </summary>
public sealed class LoggingHook : IProxyHook
{
    private readonly ILogger<LoggingHook> _logger;

    public LoggingHook(ILogger<LoggingHook> logger)
    {
        _logger = logger;
    }

    public Task OnRequestAsync(HookContext context, CancellationToken cancellationToken = default)
    {
        var arrow = context.Direction == MessageDirection.ClientToProxy ? ">>>" : "--->";
        var paramsPreview = Truncate(context.Params?.ToString(), 200);

        _logger.LogInformation(
            "[{Timestamp:HH:mm:ss.fff}] {Arrow} REQUEST  {Method} {Params}",
            context.Timestamp, arrow, context.Method, paramsPreview);

        return Task.CompletedTask;
    }

    public Task OnResponseAsync(HookContext context, CancellationToken cancellationToken = default)
    {
        var arrow = context.Direction == MessageDirection.UpstreamToProxy ? "<---" : "<<<";
        var resultPreview = Truncate(context.Result?.ToString(), 200);

        _logger.LogInformation(
            "[{Timestamp:HH:mm:ss.fff}] {Arrow} RESPONSE {Method} {Result}",
            context.Timestamp, arrow, context.Method, resultPreview);

        return Task.CompletedTask;
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return "(empty)";
        return value.Length <= maxLength ? value : value[..maxLength] + "…";
    }
}
