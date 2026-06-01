using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// TeammateIdle Hook 处理器
/// 当代理团队成员空闲时触发
/// </summary>
public class TeammateIdleHandler : BaseHookHandler
{
    public override string HookType => "TeammateIdle";
    public override string Description => "团队成员空闲处理器";

    public TeammateIdleHandler(ILogger<TeammateIdleHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("团队成员空闲: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("agent_id"))
            {
                var agentId = request.Metadata["agent_id"]?.ToString() ?? "";
                suggestions.Add($"空闲成员: {agentId}");
                Logger.LogInformation("团队成员 {AgentId} 空闲", agentId);
            }

            if (request.Metadata.ContainsKey("available_tasks"))
            {
                var availableTasksValue = request.Metadata["available_tasks"];
                if (availableTasksValue is IEnumerable<object> availableTasks)
                {
                    var taskCount = availableTasks.Count();
                    suggestions.Add($"可用任务数: {taskCount}");
                }
            }

            if (request.Metadata.ContainsKey("current_task"))
            {
                var currentTask = request.Metadata["current_task"]?.ToString() ?? "";
                suggestions.Add($"当前任务: {currentTask}");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("空闲状态已处理", new Dictionary<string, object>
        {
            { "requestId", request.RequestId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
