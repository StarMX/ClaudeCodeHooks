using ClaudeCodeHooks.Models;
using ClaudeCodeHooks.Handlers;

namespace ClaudeCodeHooks.Services;

public class HookDispatcher
{
    private readonly ILogger<HookDispatcher> _logger;
    private readonly IEnumerable<IHookHandler> _handlers;

    public HookDispatcher(
        ILogger<HookDispatcher> logger,
        IEnumerable<IHookHandler> handlers)
    {
        _logger = logger;
        _handlers = handlers;
    }

    public async Task<HookResponse> DispatchAsync(HookRequest request)
    {
        _logger.LogInformation("分发 Hook 请求: {RequestId}", request.RequestId);

        var hookType = !string.IsNullOrWhiteSpace(request.Action)
            ? request.Action
            : request.EventType;

        var handler = _handlers.FirstOrDefault(h => h.CanHandle(hookType));
        
        if (handler == null)
        {
            _logger.LogWarning("未找到处理程序: {Action}", request.Action);
            return new HookResponse
            {
                Success = false,
                Status = "rejected",
                Message = $"未找到处理程序: {hookType}",
                ProcessedAt = DateTime.UtcNow,
                Timestamp = DateTime.UtcNow
            };
        }

        try
        {
            var result = await handler.HandleAsync(request, CancellationToken.None);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "分发 Hook 失败: {RequestId}", request.RequestId);
            return new HookResponse
            {
                Success = false,
                Status = "rejected",
                Message = $"处理失败: {ex.Message}",
                ProcessedAt = DateTime.UtcNow,
                Timestamp = DateTime.UtcNow
            };
        }
    }
}
