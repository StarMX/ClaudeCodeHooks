using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// PostToolUseFailure Hook 处理器
/// 在工具执行失败后触发
/// </summary>
public class PostToolUseFailureHandler : BaseHookHandler
{
    public override string HookType => "PostToolUseFailure";
    public override string Description => "工具执行失败处理器";

    public PostToolUseFailureHandler(ILogger<PostToolUseFailureHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogError("工具执行失败: {ToolName}", request.ToolName);

        var suggestions = new List<string>();
        var toolName = request.ToolName ?? "Unknown";

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("error"))
            {
                var error = request.Metadata["error"]?.ToString() ?? "";
                suggestions.Add($"错误信息: {error}");
                Logger.LogError("工具 {Tool} 失败原因: {Error}", toolName, error);
            }

            if (request.Metadata.ContainsKey("exit_code"))
            {
                var exitCode = request.Metadata["exit_code"]?.ToString() ?? "";
                suggestions.Add($"退出码: {exitCode}");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success($"{toolName} 失败已记录", new Dictionary<string, object>
        {
            { "toolName", toolName },
            { "status", "failed" },
            { "suggestions", suggestions }
        });
    }
}
