using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// PreToolUse Hook 处理器
/// 在工具执行前触发（可以阻止）
/// </summary>
public class PreToolUseHandler : BaseHookHandler
{
    public override string HookType => "PreToolUse";
    public override string Description => "工具执行前处理器";

    public PreToolUseHandler(ILogger<PreToolUseHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("工具执行前检查: {ToolName}", request.ToolName);

        var suggestions = new List<string>();
        var toolName = request.ToolName ?? "Unknown";

        if (request.Payload != null)
        {
            var payloadDict = request.Payload as Dictionary<string, object>;
            
            if (payloadDict != null && payloadDict.ContainsKey("command"))
            {
                var command = payloadDict["command"]?.ToString() ?? "";
                suggestions.Add($"命令: {command[..Math.Min(50, command.Length)]}");

                if (command.Contains("rm -rf") || command.Contains("DROP TABLE"))
                {
                    Logger.LogWarning("检测到危险命令: {Command}", command);
                    suggestions.Add("警告: 检测到可能危险的操作");
                }
            }

            if (payloadDict != null && payloadDict.ContainsKey("file_path"))
            {
                var filePath = payloadDict["file_path"]?.ToString() ?? "";
                suggestions.Add($"文件路径: {filePath}");

                if (filePath.Contains(".env") || filePath.Contains("credentials"))
                {
                    Logger.LogWarning("检测到敏感文件访问: {FilePath}", filePath);
                    suggestions.Add("注意: 访问敏感文件");
                }
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success($"{toolName} 执行前检查完成", new Dictionary<string, object>
        {
            { "toolName", toolName },
            { "suggestions", suggestions }
        });
    }
}
