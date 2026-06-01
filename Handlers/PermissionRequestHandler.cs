using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// PermissionRequest Hook 处理器
/// 当权限对话框出现时触发（可以阻止）
/// </summary>
public class PermissionRequestHandler : BaseHookHandler
{
    public override string HookType => "PermissionRequest";
    public override string Description => "权限请求处理器";

    public PermissionRequestHandler(ILogger<PermissionRequestHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("处理权限请求: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("reason"))
            {
                var reason = request.Metadata["reason"]?.ToString() ?? "";
                suggestions.Add($"原因: {reason}");
                Logger.LogInformation("权限请求原因: {Reason}", reason);
            }

            if (request.Metadata.ContainsKey("tool"))
            {
                var tool = request.Metadata["tool"]?.ToString() ?? "";
                suggestions.Add($"工具: {tool}");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("权限请求已处理", new Dictionary<string, object>
        {
            { "requestId", request.RequestId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
