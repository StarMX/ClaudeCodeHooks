using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// UserPromptSubmit Hook 处理器
/// 当用户提交提示时触发（可以阻止）
/// </summary>
public class UserPromptSubmitHandler : BaseHookHandler
{
    public override string HookType => "UserPromptSubmit";
    public override string Description => "用户提示提交处理器";

    public UserPromptSubmitHandler(ILogger<UserPromptSubmitHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("处理用户提示提交: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.UserPrompt))
        {
            var promptLength = request.UserPrompt.Length;
            suggestions.Add($"提示长度: {promptLength} 字符");

            if (promptLength > 1000)
            {
                Logger.LogWarning("检测到长提示，可能需要更长的处理时间");
                suggestions.Add("提示较长，已记录");
            }

            Logger.LogInformation("用户提示: {Prompt}", 
                request.UserPrompt.Length > 100 
                    ? request.UserPrompt[..100] + "..." 
                    : request.UserPrompt);
        }

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("tags"))
            {
                suggestions.Add("包含标签信息");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("提示处理完成", new Dictionary<string, object>
        {
            { "promptLength", request.UserPrompt?.Length ?? 0 },
            { "suggestions", suggestions }
        });
    }
}
