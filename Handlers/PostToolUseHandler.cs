using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// PostToolUse Hook 处理器
/// 在工具执行成功后触发
/// </summary>
public class PostToolUseHandler : BaseHookHandler
{
    public override string HookType => "PostToolUse";
    public override string Description => "工具执行后处理器";

    public PostToolUseHandler(ILogger<PostToolUseHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("工具执行完成: {ToolName}", request.ToolName);

        var suggestions = new List<string>();
        var toolName = request.ToolName ?? "Unknown";

        if (request.Payload != null)
        {
            var payloadDict = request.Payload as Dictionary<string, object>;
            
            if (payloadDict != null)
            {
                if (payloadDict.ContainsKey("file_path"))
                {
                    var filePath = payloadDict["file_path"]?.ToString() ?? "";
                    suggestions.Add($"文件: {filePath}");
                }

                if (payloadDict.ContainsKey("exit_code"))
                {
                    var exitCode = payloadDict["exit_code"]?.ToString() ?? "0";
                    suggestions.Add($"退出码: {exitCode}");
                }
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success($"{toolName} 执行完成", new Dictionary<string, object>
        {
            { "toolName", toolName },
            { "status", "success" },
            { "suggestions", suggestions }
        });
    }
}
