using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// StopFailure Hook 处理器
/// 当轮次因 API 错误结束时触发
/// </summary>
public class StopFailureHandler : BaseHookHandler
{
    public override string HookType => "StopFailure";
    public override string Description => "停止失败处理器";

    public StopFailureHandler(ILogger<StopFailureHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogError("会话因错误停止: {SessionId}", request.SessionId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("error"))
            {
                var error = request.Metadata["error"]?.ToString() ?? "";
                suggestions.Add($"错误: {error}");
                Logger.LogError("API 错误: {Error}", error);
            }

            if (request.Metadata.ContainsKey("error_code"))
            {
                var errorCode = request.Metadata["error_code"]?.ToString() ?? "";
                suggestions.Add($"错误码: {errorCode}");
            }

            if (request.Metadata.ContainsKey("retry_after"))
            {
                var retryAfter = request.Metadata["retry_after"];
                suggestions.Add($"重试间隔: {retryAfter}秒");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("错误已记录", new Dictionary<string, object>
        {
            { "sessionId", request.SessionId ?? Guid.NewGuid().ToString() },
            { "status", "failure" },
            { "suggestions", suggestions }
        });
    }
}
