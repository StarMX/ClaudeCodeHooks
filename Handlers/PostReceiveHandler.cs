using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// Post-Receive Hook 处理器
/// 在接收推送内容后执行部署和通知任务
/// </summary>
public class PostReceiveHandler : BaseHookHandler
{
    public override string HookType => "post-receive";
    public override string Description => "接收后部署通知处理器";

    public PostReceiveHandler(ILogger<PostReceiveHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation(
            "处理接收后任务: {Repository}, Ref: {Ref}",
            request.Repository?.Name,
            request.Ref);

        var suggestions = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.Ref))
        {
            if (request.Ref.Contains("main") || request.Ref.Contains("master"))
            {
                Logger.LogInformation("检测到主分支更新，准备触发部署流程");
                suggestions.Add("主分支更新已记录");
            }
            else if (request.Ref.Contains("heads"))
            {
                suggestions.Add($"分支更新已记录");
            }
        }

        if (request.Commits != null && request.Commits.Any())
        {
            var latestCommit = request.Commits.First();
            Logger.LogInformation(
                "最新提交: {CommitId} - {Message}",
                latestCommit.Id,
                latestCommit.Message);
            suggestions.Add($"最新提交: {latestCommit.Id[..Math.Min(8, latestCommit.Id.Length)]}");
        }

        await Task.Delay(10, cancellationToken);

        return Success("接收后处理完成", new Dictionary<string, object>
        {
            { "suggestions", suggestions }
        });
    }
}
