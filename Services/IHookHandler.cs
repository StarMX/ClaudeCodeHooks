using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Services;

public interface IHookHandler
{
    string HookType { get; }
    string Description { get; }
    bool CanHandle(string hookType);
    Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default);
}
