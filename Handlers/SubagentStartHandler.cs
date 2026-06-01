using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// SubagentStart Hook 处理器
/// 当子代理启动时触发
/// </summary>
public class SubagentStartHandler : BaseHookHandler
{
    public override string HookType => "SubagentStart";
    public override string Description => "子代理开始处理器";

    public SubagentStartHandler(ILogger<SubagentStartHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("子代理启动: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("agent_type"))
            {
                var agentType = request.Metadata["agent_type"]?.ToString() ?? "";
                suggestions.Add($"代理类型: {agentType}");
                Logger.LogInformation("子代理类型: {AgentType}", agentType);
            }

            if (request.Metadata.ContainsKey("agent_id"))
            {
                var agentId = request.Metadata["agent_id"]?.ToString() ?? "";
                suggestions.Add($"代理ID: {agentId}");
            }

            if (request.Metadata.ContainsKey("task"))
            {
                var task = request.Metadata["task"]?.ToString() ?? "";
                suggestions.Add($"任务: {task[..Math.Min(50, task.Length)]}...");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("子代理启动处理完成", new Dictionary<string, object>
        {
            { "requestId", request.RequestId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
