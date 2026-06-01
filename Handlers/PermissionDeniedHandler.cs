using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// PermissionDenied Hook 处理器
/// 当工具被自动模式分类器拒绝时触发
/// </summary>
public class PermissionDeniedHandler : BaseHookHandler
{
    public override string HookType => "PermissionDenied";
    public override string Description => "权限拒绝处理器";

    public PermissionDeniedHandler(ILogger<PermissionDeniedHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogWarning("权限被拒绝: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("tool"))
            {
                var tool = request.Metadata["tool"]?.ToString() ?? "";
                suggestions.Add($"被拒绝的工具: {tool}");
                Logger.LogWarning("工具 {Tool} 被拒绝", tool);
            }

            if (request.Metadata.ContainsKey("reason"))
            {
                var reason = request.Metadata["reason"]?.ToString() ?? "";
                suggestions.Add($"拒绝原因: {reason}");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("权限拒绝已记录", new Dictionary<string, object>
        {
            { "requestId", request.RequestId ?? Guid.NewGuid().ToString() },
            { "status", "denied" },
            { "suggestions", suggestions }
        });
    }
}
