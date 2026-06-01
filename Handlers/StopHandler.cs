using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// Stop Hook 处理器
/// 当 Claude 停止响应时触发（可以阻止）
/// </summary>
public class StopHandler : BaseHookHandler
{
    public override string HookType => "Stop";
    public override string Description => "会话停止处理器";

    public StopHandler(ILogger<StopHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("会话停止: {SessionId}", request.SessionId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("tools_used"))
            {
                var toolsUsedValue = request.Metadata["tools_used"];
                if (toolsUsedValue is IEnumerable<object> toolsUsed)
                {
                    var toolCount = toolsUsed.Count();
                    suggestions.Add($"使用了 {toolCount} 个工具");
                    Logger.LogInformation("会话 {SessionId} 使用了 {Count} 个工具", 
                        request.SessionId, toolCount);
                }
            }

            if (request.Metadata.ContainsKey("reason"))
            {
                var reason = request.Metadata["reason"]?.ToString() ?? "";
                suggestions.Add($"停止原因: {reason}");
            }

            if (request.Metadata.ContainsKey("summary"))
            {
                var summary = request.Metadata["summary"]?.ToString() ?? "";
                suggestions.Add($"摘要: {summary[..Math.Min(100, summary.Length)]}...");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("会话停止处理完成", new Dictionary<string, object>
        {
            { "sessionId", request.SessionId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
