namespace McpProxy;

using McpProxy.Hooks;

/// <summary>
/// Runs all registered IProxyHook instances in order for request/response interception.
/// </summary>
public sealed class HookPipeline
{
    private readonly IEnumerable<IProxyHook> _hooks;
    private readonly ILogger<HookPipeline> _logger;

    public HookPipeline(IEnumerable<IProxyHook> hooks, ILogger<HookPipeline> logger)
    {
        _hooks = hooks;
        _logger = logger;
    }

    /// <summary>
    /// Run all hooks' OnRequestAsync in registration order.
    /// Returns the (possibly mutated) context. If any hook sets ShortCircuit, 
    /// remaining hooks still run but the caller should skip upstream forwarding.
    /// </summary>
    public async Task<HookContext> RunRequestHooksAsync(HookContext context, CancellationToken ct = default)
    {
        foreach (var hook in _hooks)
        {
            try
            {
                await hook.OnRequestAsync(context, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hook {Hook} threw on request for {Method}", hook.GetType().Name, context.Method);
            }
        }
        return context;
    }

    /// <summary>
    /// Run all hooks' OnResponseAsync in registration order.
    /// </summary>
    public async Task<HookContext> RunResponseHooksAsync(HookContext context, CancellationToken ct = default)
    {
        foreach (var hook in _hooks)
        {
            try
            {
                await hook.OnResponseAsync(context, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hook {Hook} threw on response for {Method}", hook.GetType().Name, context.Method);
            }
        }
        return context;
    }
}
