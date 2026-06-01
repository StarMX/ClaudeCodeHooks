using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// Notification Hook 处理器
/// 当 Claude 发送通知时触发
/// </summary>
public class NotificationHandler : BaseHookHandler
{
    public override string HookType => "Notification";
    public override string Description => "通知处理器";

    public NotificationHandler(ILogger<NotificationHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("处理通知: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("message"))
            {
                var message = request.Metadata["message"]?.ToString() ?? "";
                suggestions.Add($"通知内容: {message[..Math.Min(50, message.Length)]}...");
                Logger.LogInformation("通知: {Message}", message);
            }

            if (request.Metadata.ContainsKey("type"))
            {
                var type = request.Metadata["type"]?.ToString() ?? "";
                suggestions.Add($"通知类型: {type}");
            }

            if (request.Metadata.ContainsKey("severity"))
            {
                var severity = request.Metadata["severity"]?.ToString() ?? "info";
                suggestions.Add($"严重性: {severity}");
                
                if (severity == "error" || severity == "warning")
                {
                    Logger.LogWarning("重要通知: {Severity}", severity);
                }
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("通知已处理", new Dictionary<string, object>
        {
            { "requestId", request.RequestId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
