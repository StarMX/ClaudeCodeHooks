using ClaudeCodeHooks.Models;
using ClaudeCodeHooks.Services;

namespace ClaudeCodeHooks.Handlers;

public abstract class BaseHookHandler : IHookHandler
{
    protected readonly ILogger Logger;

    protected BaseHookHandler(ILogger logger)
    {
        Logger = logger;
    }

    public abstract string HookType { get; }
    public abstract string Description { get; }

    public virtual bool CanHandle(string hookType)
    {
        if (string.IsNullOrWhiteSpace(hookType))
        {
            return false;
        }

        var handlerName = GetType().Name;
        var handlerNameWithoutSuffix = handlerName.EndsWith("Handler", StringComparison.OrdinalIgnoreCase)
            ? handlerName[..^"Handler".Length]
            : handlerName;

        var normalizedHookType = NormalizeHandlerName(hookType);
        return normalizedHookType == NormalizeHandlerName(HookType)
            || normalizedHookType == NormalizeHandlerName(handlerName)
            || normalizedHookType == NormalizeHandlerName(handlerNameWithoutSuffix);
    }

    public abstract Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default);

    protected HookResponse Success(string message, Dictionary<string, object>? data = null)
    {
        var now = DateTime.UtcNow;
        return new HookResponse
        {
            Success = true,
            Status = "approved",
            Message = message,
            Data = data,
            Suggestions = ExtractSuggestions(data),
            ProcessedAt = now,
            Timestamp = now
        };
    }

    protected HookResponse Failure(string message)
    {
        var now = DateTime.UtcNow;
        return new HookResponse
        {
            Success = false,
            Status = "rejected",
            Message = message,
            ProcessedAt = now,
            Timestamp = now
        };
    }

    private static string NormalizeHandlerName(string value)
    {
        return new string(value
            .Where(char.IsLetterOrDigit)
            .Select(char.ToLowerInvariant)
            .ToArray());
    }

    private static List<string> ExtractSuggestions(Dictionary<string, object>? data)
    {
        if (data == null || !data.TryGetValue("suggestions", out var suggestionsValue))
        {
            return new List<string>();
        }

        return suggestionsValue switch
        {
            IEnumerable<string> suggestions => suggestions.ToList(),
            IEnumerable<object> suggestions => suggestions.Select(s => s?.ToString() ?? string.Empty)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList(),
            _ => new List<string>()
        };
    }
}
