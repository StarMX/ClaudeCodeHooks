using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// SubagentStop Hook 处理器
/// 当子代理停止时触发（可以阻止）
/// </summary>
public class SubagentStopHandler : BaseHookHandler
{
    public override string HookType => "SubagentStop";
    public override string Description => "子代理停止处理器";

    public SubagentStopHandler(ILogger<SubagentStopHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("子代理停止: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("agent_id"))
            {
                var agentId = request.Metadata["agent_id"]?.ToString() ?? "";
                suggestions.Add($"代理ID: {agentId}");
                Logger.LogInformation("子代理 {AgentId} 停止", agentId);
            }

            if (request.Metadata.ContainsKey("agent_transcript_path"))
            {
                var transcriptPath = request.Metadata["agent_transcript_path"]?.ToString() ?? "";
                suggestions.Add($"转录文件: {transcriptPath}");
            }

            if (request.Metadata.ContainsKey("reason"))
            {
                var reason = request.Metadata["reason"]?.ToString() ?? "";
                suggestions.Add($"停止原因: {reason}");
            }

            if (request.Metadata.ContainsKey("tasks_completed"))
            {
                var tasksCompleted = request.Metadata["tasks_completed"];
                suggestions.Add($"完成任务数: {tasksCompleted}");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("子代理停止处理完成", new Dictionary<string, object>
        {
            { "requestId", request.RequestId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
