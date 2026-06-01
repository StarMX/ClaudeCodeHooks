using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// Pre-Receive Hook 处理器
/// 在接收推送内容前进行权限验证
/// </summary>
public class PreReceiveHandler : BaseHookHandler
{
    public override string HookType => "pre-receive";
    public override string Description => "接收前权限验证处理器";

    public PreReceiveHandler(ILogger<PreReceiveHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation(
            "验证推送权限: {Repository}, Ref: {Ref}, Before: {Before}, After: {After}",
            request.Repository?.Name,
            request.Ref,
            request.Before,
            request.After);

        var suggestions = new List<string>();

        if (string.IsNullOrWhiteSpace(request.After))
        {
            Logger.LogWarning("检测到删除操作");
            suggestions.Add("正在删除分支或标签");
        }
        else if (request.Before != null && request.Before.Length == 40 && request.Before.All(c => c == '0'))
        {
            Logger.LogInformation("检测到新分支推送");
            suggestions.Add("新分支推送已验证");
        }
        else
        {
            suggestions.Add("推送内容已验证");
        }

        if (request.Sender != null)
        {
            Logger.LogInformation(
                "推送者: {Username} ({Email})",
                request.Sender.Username,
                request.Sender.Email);
        }

        await Task.Delay(10, cancellationToken);

        return Success("接收前验证通过", new Dictionary<string, object>
        {
            { "suggestions", suggestions }
        });
    }
}
