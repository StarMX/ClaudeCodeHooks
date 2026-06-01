using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// SessionStart Hook 处理器
/// 当会话开始、恢复或上下文压缩时触发
/// </summary>
public class SessionStartHandler : BaseHookHandler
{
    public override string HookType => "SessionStart";
    public override string Description => "会话开始处理器";

    public SessionStartHandler(ILogger<SessionStartHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("会话开始/恢复: {SessionId}", request.SessionId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("resumed"))
            {
                suggestions.Add("恢复之前的会话");
                Logger.LogInformation("恢复会话: {SessionId}", request.SessionId);
            }

            if (request.Metadata.ContainsKey("compact"))
            {
                suggestions.Add("上下文已压缩");
                Logger.LogInformation("上下文压缩触发: {SessionId}", request.SessionId);
            }
        }

        if (request.Repository != null)
        {
            suggestions.Add($"当前项目: {request.Repository.Name}");
            Logger.LogInformation("项目: {ProjectName}, 分支: {Branch}", 
                request.Repository.Name, 
                request.Repository.Branch);
        }

        await Task.Delay(10, cancellationToken);

        return Success("会话初始化完成", new Dictionary<string, object>
        {
            { "sessionId", request.SessionId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
